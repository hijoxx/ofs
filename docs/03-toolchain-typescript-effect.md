# 03 — Toolchain TypeScript + Effect

> Même stack front / TS que WOW : npm workspaces + **turbo**, TypeScript strict, **Effect 3** (`Context.Tag` pour les ports, `Layer` pour les adapters, `Data.TaggedError` pour les erreurs, `Schema` pour les contrats), React + un équivalent de `@wow/effect-react` (`RemoteData`, hooks), ESLint, Vitest.
> Les blocs complets `@usine/ir`, `@usine/compiler` et `@usine/run-agent` ci-dessous **compilent** (vérifiés avec `tsc --strict --exactOptionalPropertyTypes` contre `effect@3.22`). Le bloc « Composition » est illustratif : il référence des adapters à écrire.

## 1. Packages

```text
ts/
├── packages/
│   ├── ir/              @usine/ir           Effect Schema du modèle canonique → JSON Schema → génération C#
│   ├── spec/            @usine/spec         JSON Schemas du format Usine + fixtures par règle USN
│   ├── compiler/        @usine/compiler     domaine (règles USN-xxx) + ports + use case compileFactory + adapters
│   ├── packs/           @usine/packs        résolution des packs métier, overlays, paramètres (cf. 04)
│   ├── cli/             @usine/cli          @effect/cli : validate | plan | graph | explain | compile | pack
│   ├── lsp/             @usine/lsp          diagnostics USN-xxx, autocomplétion, go-to-definition (worker, stage, runner)
│   ├── vscode/          ofs-vscode        extension (embarque le LSP + visualiseur de blueprint)
│   ├── github-action/   @usine/action       validate + plan commentés sur la PR, benchmark ciblé
│   ├── run-agent/       @usine/run-agent    agent dans la sandbox : prépare le workspace, lance le harness, streame
│   ├── harness-claude-code/ harness-codex/ harness-gemini/   un Layer `Harness` par agent
│   ├── effect-react/    (ou réutiliser @wow/effect-react)
│   └── ui-library/      (ou réutiliser @wow/ui-library)
└── apps/
    └── web/             @usine/web          console : factories, blueprint live, inbox des gates, scores, benchmarks
```

Même découpage hexagonal qu'en C#, appliqué à chaque package TS non trivial :

```text
src/
├── domain/        # pur : types, règles, fonctions sans Effect d'I/O
├── application/   # use cases Effect.gen ; ne dépend que des ports
├── ports/         # Context.Tag (interfaces)
└── adapters/      # Layer concrets (Node FS, yaml, Ajv, HTTP…) + fakes InMemory pour les tests
```

Règles (équivalent TS des règles WOW) :

- pas de `Date.now()`, mais le service `Clock` d'Effect (et `TestClock` en test) ;
- pas d'exception pour une erreur métier : `Effect.fail(new XxxError(...))` avec un `_tag` discriminant ;
- pas de mock : chaque port a un **fake** `Layer` écrit à la main (`InMemoryFactorySource`, `FakeHarness`, …) ;
- tests sociables sur les use cases, nommés `should <outcome> when <condition>` ;
- `dependency-cruiser` remplace NetArchTest : `domain` n'importe rien, `application` n'importe que `domain` et `ports`, et `adapters` n'est importé que par la racine de composition ;
- Stryker JS avec les mêmes seuils que le C#.

## 2. `@usine/ir` : le contrat unique

L'IR est la **seule** chose que le backend C# consomme. On la définit en Effect Schema, puis :

1. `JSONSchema.make(FactoryIr)` → `ir.schema.json` (committé et versionné : `irVersion`) ;
2. génération des records C# (`NJsonSchema` ou `quicktype`) dans `FactoryCatalog.Infrastructure/Compiler/Generated` ;
3. `tests/conformance/*/expected.ir.json` est rejoué des deux côtés (`Usine.Contract.Tests`).

```ts
// @usine/ir — contrat unique TS ↔ C# (exporté en JSON Schema)
import { Schema } from "effect"

export const WorkerName = Schema.NonEmptyString.pipe(Schema.brand("WorkerName"))
export type WorkerName = typeof WorkerName.Type
export const StageName = Schema.NonEmptyString.pipe(
  Schema.filter((s) => !["start", "end", "foreman"].includes(s) && !s.includes("/")),
  Schema.brand("StageName"),
)
export type StageName = typeof StageName.Type
export const SecretName = Schema.NonEmptyString.pipe(Schema.brand("SecretName"))

export const Harness = Schema.Struct({
  type: Schema.NonEmptyString,               // "claude-code" | "codex" | "gemini" | runtime default…
  model: Schema.optional(Schema.String),
  reasoningLevel: Schema.optional(Schema.String),
  auth: Schema.optional(Schema.Struct({
    source: Schema.Literal("secret", "environment"),
    secretName: Schema.optional(SecretName),
  })),
})

/** Config effective d'un worker, héritage (doc 10 §7) déjà appliqué, avec provenance par champ. */
export const ResolvedWorker = Schema.Struct({
  name: WorkerName,
  role: Schema.Literal("foreman", "triage", "spec", "implement", "review", "verify", "custom"),
  instructions: Schema.String,               // corps de worker.md
  harness: Harness,
  runner: Schema.NonEmptyString,
  secrets: Schema.Array(SecretName),
  mcpServers: Schema.Record({ key: Schema.String, value: Schema.Unknown }),
  requiredRepos: Schema.Array(Schema.Struct({ forge: Schema.String, owner: Schema.String, name: Schema.String })),
  networkPolicy: Schema.NullOr(Schema.Struct({
    allowedHosts: Schema.Array(Schema.String),
    deniedHosts: Schema.Array(Schema.String),
  })),
  skills: Schema.Array(Schema.Struct({ name: Schema.String, origin: Schema.Literal("worker", "factory", "pack") })),
  provenance: Schema.Record({ key: Schema.String, value: Schema.String }), // "runner" → "flux.yaml#defaults"
})

export const EdgeTarget = Schema.Union(StageName, Schema.Literal("end"))
export const Edge = Schema.Struct({ to: EdgeTarget, when: Schema.optional(Schema.String) })

export interface StageNode {
  readonly name: StageName
  readonly worker: WorkerName
  readonly dispatch: "inline" | "child-run"  // pré-calculé : stage.worker === scope.worker
  readonly prompt?: string | undefined
  readonly inputs?: string | undefined
  readonly outputs?: string | undefined
  readonly gates: ReadonlyArray<{ readonly name: string; readonly when?: string | undefined; readonly prompt: string; readonly outputs: string }>
  readonly edges: ReadonlyArray<typeof Edge.Type>
  readonly scope?: ScopeNode | undefined     // stage imbriqué
}
export interface ScopeNode {
  readonly worker: WorkerName
  readonly start: ReadonlyArray<StageName>
  readonly stages: ReadonlyArray<StageNode>
}

export const FactoryIr = Schema.Struct({
  irVersion: Schema.Literal("1"),
  specVersion: Schema.Literal("0.1"),
  name: Schema.NonEmptyString,
  modelHash: Schema.String,
  workers: Schema.Array(ResolvedWorker),
  blueprint: Schema.optional(Schema.Unknown),  // ScopeNode (schéma récursif via Schema.suspend en vrai)
  automations: Schema.Array(Schema.Unknown),
  runners: Schema.Array(Schema.Unknown),
  webhooks: Schema.Array(Schema.Unknown),
  scorers: Schema.Array(Schema.Unknown),
  benchmarks: Schema.Array(Schema.Unknown),
  extensions: Schema.Record({ key: Schema.String, value: Schema.Unknown }), // x-* conservés tels quels
})
export type FactoryIr = typeof FactoryIr.Type
```

## 3. `@usine/compiler` : hexagonal en Effect

```ts
// @usine/compiler — hexagonal : domaine pur + ports (Context.Tag) + use case + adapters (Layer)
import { Array as Arr, Context, Data, Effect, Layer } from "effect"
import type { FactoryIr } from "./ir.js"

// ---------- Erreurs typées (codes stables, affichés par la CLI et le LSP) ----------
export class ParseError extends Data.TaggedError("ParseError")<{
  readonly path: string; readonly line: number; readonly message: string
}> {}
export class SchemaViolation extends Data.TaggedError("SchemaViolation")<{
  readonly path: string; readonly pointer: string; readonly message: string
}> {}
export class InvariantViolation extends Data.TaggedError("InvariantViolation")<{
  readonly code: `USN-${string}`; readonly path: string; readonly message: string
}> {}
export class PackResolutionError extends Data.TaggedError("PackResolutionError")<{
  readonly pack: string; readonly reason: string
}> {}
export type CompileError = ParseError | SchemaViolation | InvariantViolation | PackResolutionError

// ---------- Domaine (pur, synchrone, testable sans I/O) ----------
export interface SourceFile { readonly path: string; readonly content: string }
export interface ParsedDocument { readonly path: string; readonly frontmatter: unknown; readonly body?: string }
export interface FactoryTree {
  readonly factory: ParsedDocument
  readonly workers: ReadonlyArray<ParsedDocument>
  readonly automations: ReadonlyArray<ParsedDocument>
  readonly runners: ReadonlyArray<ParsedDocument>
  readonly webhooks: ReadonlyArray<ParsedDocument>
  readonly scorers: ReadonlyArray<ParsedDocument>
  readonly benchmarks: ReadonlyArray<ParsedDocument>
  readonly files: ReadonlySet<string>
}

/** Une règle = un invariant de la spécification (doc 10 §8). */
export interface InvariantRule {
  readonly code: `USN-${string}`
  readonly specRef: string                  // ex. "10§8"
  readonly check: (tree: FactoryTree) => ReadonlyArray<InvariantViolation>
}

export const exactlyOneForeman: InvariantRule = {
  code: "USN-W001",
  specRef: "10§8",
  check: (tree) => {
    const foremen = tree.workers.filter((w) => (w.frontmatter as { workerRole?: string } | null)?.workerRole === "foreman")
    return foremen.length === 1
      ? []
      : [new InvariantViolation({ code: "USN-W001", path: "workers/", message: `Expected exactly one foreman, found ${foremen.length}` })]
  },
}

// ---------- Ports (secondaires) ----------
export class FactorySource extends Context.Tag("@usine/compiler/FactorySource")<FactorySource, {
  readonly list: (root: string) => Effect.Effect<ReadonlyArray<SourceFile>, ParseError>
}>() {}

export class DocumentParser extends Context.Tag("@usine/compiler/DocumentParser")<DocumentParser, {
  /** YAML strict (clés dupliquées refusées), frontmatter `---`, normalisation CRLF → LF. */
  readonly parse: (file: SourceFile) => Effect.Effect<ParsedDocument, ParseError>
}>() {}

export class SchemaValidator extends Context.Tag("@usine/compiler/SchemaValidator")<SchemaValidator, {
  readonly validate: (doc: ParsedDocument) => Effect.Effect<void, SchemaViolation>
}>() {}

export class PackResolver extends Context.Tag("@usine/compiler/PackResolver")<PackResolver, {
  /** Applique les packs métier déclarés en packs (cf. docs/04). Retourne un arbre composé, conforme au modèle. */
  readonly apply: (tree: FactoryTree) => Effect.Effect<FactoryTree, PackResolutionError>
}>() {}

export class InvariantRules extends Context.Tag("@usine/compiler/InvariantRules")<
  InvariantRules, ReadonlyArray<InvariantRule>
>() {}

export class IrEmitter extends Context.Tag("@usine/compiler/IrEmitter")<IrEmitter, {
  /** Héritage, lowering du blueprint, JSON canonique, sha256. */
  readonly emit: (tree: FactoryTree) => Effect.Effect<FactoryIr>
}>() {}

// ---------- Use case ----------
declare const toTree: (docs: ReadonlyArray<ParsedDocument>) => FactoryTree

export const compileFactory = (root: string) =>
  Effect.gen(function* () {
    const source = yield* FactorySource
    const parser = yield* DocumentParser
    const validator = yield* SchemaValidator
    const packs = yield* PackResolver
    const rules = yield* InvariantRules
    const emitter = yield* IrEmitter

    const files = yield* source.list(root)
    const docs = yield* Effect.forEach(files, parser.parse, { concurrency: "unbounded" })
    yield* Effect.forEach(docs, validator.validate, { discard: true })

    const tree = yield* packs.apply(toTree(docs))
    const violations = Arr.flatMap(rules, (rule) => rule.check(tree))
    if (Arr.isNonEmptyReadonlyArray(violations)) return yield* Effect.fail(violations[0])

    return yield* emitter.emit(tree)
  })

// ---------- Adapter de test (fake écrit à la main, pas de mock) ----------
export const InMemoryFactorySource = (files: ReadonlyArray<SourceFile>) =>
  Layer.succeed(FactorySource, { list: () => Effect.succeed(files) })
```

Composition (adapters réels) :

```ts
const NodeCompilerLive = Layer.mergeAll(
  NodeFactorySource,        // @effect/platform FileSystem, ne suit pas les liens symboliques
  YamlDocumentParser,       // `yaml` avec uniqueKeys: true
  AjvSchemaValidator,       // Ajv 2020 + schémas vendorisés de @usine/spec
  PackResolverLive,         // cf. docs/04
  Layer.succeed(InvariantRules, AllOfsV01Rules),
  CanonicalIrEmitter,       // héritage + lowering + sha256
)
compileFactory("./factory").pipe(Effect.provide(NodeCompilerLive))
```

Le backend C# appelle `usine compile --json --packs <lock>` (adapter `NodeOfsCompilerAdapter`) : **une seule implémentation de la spec**.

### Héritage : à implémenter comme une table de stratégies, pas comme des `if`

| Champ | Stratégie | Détail |
|---|---|---|
| `model`, `runner`, `networkPolicy`, `harness.type` | `nullableInherit` | omis ou `null` ⇒ parent |
| `harness.reasoningLevel`, `harness.auth` | `clearable` | omis ⇒ parent ; `null` ⇒ **effacé** |
| `secrets`, `mcpServers` | `replace` | déclaré ⇒ remplace tout ; `[]` / `{}` ⇒ vide |
| `requiredRepos` (automation) | `additive` | automation ∪ worker |
| skills | `shadowByName` | worker > pack > factory |
| `model` vs `harness` | `exclusive` | `model: X` ⇒ `{ type: <runtime default>, model: X }` |

Chaque valeur résolue garde sa **provenance** (`ResolvedWorker.provenance`), qu'on affiche avec `usine explain`.

## 4. `@usine/run-agent` : dans la sandbox

```ts
// @usine/run-agent — tourne DANS la sandbox ; parle au control plane C# (Usine.RunGateway.Api)
import { Context, Data, Effect, Schema, Stream } from "effect"
import { ResolvedWorker } from "./ir.js"

export const TranscriptEvent = Schema.Union(
  Schema.TaggedStruct("Message", { role: Schema.Literal("user", "assistant", "system"), text: Schema.String }),
  Schema.TaggedStruct("ToolCall", { tool: Schema.String, input: Schema.Unknown }),
  Schema.TaggedStruct("ToolResult", { tool: Schema.String, output: Schema.Unknown, isError: Schema.Boolean }),
  Schema.TaggedStruct("Usage", { inputTokens: Schema.Number, outputTokens: Schema.Number, costUsd: Schema.Number }),
  Schema.TaggedStruct("Artifact", { kind: Schema.String, uri: Schema.String }),
)
export type TranscriptEvent = typeof TranscriptEvent.Type

export class HarnessError extends Data.TaggedError("HarnessError")<{ readonly harness: string; readonly cause: unknown }> {}

export interface HarnessSession {
  readonly worker: typeof ResolvedWorker.Type
  readonly prompt: string
  readonly skillsDir: string
  readonly controlMcpUrl: string           // outils factory.* exposés par le control plane
}

/** Port : un harness d'agent (Claude Code, Codex, Gemini CLI, …). Un Layer par implémentation. */
export class Harness extends Context.Tag("@usine/run-agent/Harness")<Harness, {
  readonly type: string
  readonly run: (session: HarnessSession) => Stream.Stream<TranscriptEvent, HarnessError>
}>() {}

/** Port : canal vers le control plane C#. */
export class ControlPlane extends Context.Tag("@usine/run-agent/ControlPlane")<ControlPlane, {
  readonly fetchAssignment: Effect.Effect<HarnessSession>
  readonly publish: (event: TranscriptEvent) => Effect.Effect<void>
  readonly complete: (outputs: unknown) => Effect.Effect<void>
}>() {}

export const runAssignment = Effect.gen(function* () {
  const control = yield* ControlPlane
  const harness = yield* Harness
  const session = yield* control.fetchAssignment
  yield* harness.run(session).pipe(Stream.runForEach(control.publish))
  yield* control.complete({})
})
```

- `HarnessClaudeCodeLive` s'appuie sur le Claude Agent SDK (TS) ; il reçoit les skills dans `.claude/skills` et le MCP `factory.*` dans la config MCP.
- `HarnessCodexLive`, `HarnessGeminiLive` et les autres pilotent le CLI correspondant et parsent sa sortie JSON vers `TranscriptEvent`.
- Le transcript **normalisé** est ce qui rend les scorers et les benchmarks comparables d'un harness à l'autre.

## 5. Front `@usine/web`

React + Vite + `@wow/ui-library` / `@wow/i18n` (même règle WOW : **jamais d'identifiant brut affiché**, tout passe par l'i18n). Les appels API sont des `Effect` consommés via `RemoteData`.

| Écran | Contenu |
|---|---|
| Flux | versions (SHA, `modelHash`), diff sémantique entre versions, statut canary |
| Blueprint live | graphe (rendu de l'IR), position des tâches en cours, déviations surlignées |
| Inbox des gates | gates ouvertes avec contexte et réponse structurée |
| Runs | transcript, coût, artefacts, scores |
| Évaluation | tendances des scorers par worker et par stage, avant/après une version |
| Benchmarks | matrice configuration × task, qualité / coût / latence |
| Packs | catalogue métier, versions, factories qui les utilisent |

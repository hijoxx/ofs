# 02 — Backend C# : bounded contexts, agrégats, ports

> Mêmes conventions que le projet **WOW** (`hijoxx/WOW`, cf. son `CLAUDE.md`) : .NET 10 / C# 14, hexagonal + DDD, `Result<T>` + `TranslationKey`, Snapshot pattern, Outbox + RabbitMQ, Aspire, TDD sociable avec fakes écrits à la main, NetArchTest, Stryker (90–95 %), Testcontainers.
> Ce document ne fait qu'**appliquer** ces règles au domaine Usine : il ne les redéfinit pas.

## 1. Répartition des responsabilités C# / TypeScript

| Côté | Responsabilité | Pourquoi |
|---|---|---|
| **TypeScript + Effect** | Le **modèle** ([10](./10-specification.md)) : parsing YAML / en-têtes, JSON Schema, invariants `USN-*`, héritage, briques et packs → **modèle canonique**. CLI `usine`, LSP / extension VS Code, tâche de pipeline ADO. **Run Agent** dans la sandbox (adapters de harness : Claude Code, Codex, …). **Front** React (`@wow/effect-react`-like). | L'écosystème YAML / JSON Schema / éditeurs / SDK d'agents est natif JS. La toolchain doit tourner **sans backend** (CI, poste dev). |
| **C# / .NET** | Le **runtime** : catalogue des factories, intake d'événements, orchestration des blueprints, gates humaines, exécution des runs, gouvernance, évaluation, benchmarks, amélioration. | Domaine riche et stateful, transactions, outbox, invariants forts : c'est exactement le terrain de l'architecture WOW. |

**Contrat entre les deux** : le **modèle canonique** (JSON, cf. [10 §10](./10-specification.md#10-modèle-canonique-compilé)). Elle est définie une seule fois en Effect Schema (`@usine/ir`), exportée en JSON Schema (`JSONSchema.make`), et les records C# `CanonicalModel.*` sont générés depuis ce JSON Schema. Des tests de contrat de chaque côté rejouent les mêmes fixtures (cf. [03](./03-toolchain-typescript-effect.md)).

Le backend **n'implémente pas** la validation de la spec : il appelle le compilateur TS via un port (`IFactoryCompiler`), ce qui garantit une seule source de vérité.

## 2. Carte des bounded contexts

```mermaid
flowchart LR
  subgraph Core["Cœur"]
    CAT[FactoryCatalog]
    ORC[Orchestration]
    EXE[Execution]
  end
  subgraph Support
    INT[Intake]
    GAT[HumanGates]
    GOV[Governance]
    PAK[PackRegistry]
  end
  subgraph Eval["Amélioration continue"]
    EVA[Evaluation]
    BEN[Benchmarking]
    IMP[Improvement]
  end
  TEN[Tenancy / Identity]

  PAK -- PackVersionPublished --> CAT
  CAT -- FactoryVersionActivated --> INT
  INT -- TaskRequested --> ORC
  ORC -- RunRequested --> GOV
  GOV -- RunAuthorized --> EXE
  EXE -- RunCompleted --> ORC
  ORC -- GateOpened --> GAT
  GAT -- GateAnswered --> ORC
  EXE -- RunCompleted --> EVA
  ORC -- TaskCompleted --> EVA
  BEN -- TaskRequested --> ORC
  EVA -- ScoreRecorded --> IMP
  BEN -- BenchmarkCompleted --> IMP
  IMP -. PR sur le dépôt factory .-> CAT
```

Couplage cross-BC **strictement par événements outbox + ports**, avec des IDs propres à chaque BC (ACL) et aucun import croisé de `*.Domain`, comme dans WOW.

| BC | Rôle | Agrégats principaux | Concepts du modèle couverts |
|---|---|---|---|
| **FactoryCatalog** | Factories, versions compilées, activation, rollout canary | `Factory`, `FactoryVersion` | `flux.yaml` + briques (via le modèle canonique) |
| **PackRegistry** | Packs métier versionnés, publication, compatibilité | `Pack`, `PackVersion` | extension `packs` ([04](./04-metiers.md)) |
| **Intake** | Webhooks entrants, auth, déduplication, schedules, matching des automations | `InboundDelivery`, `Schedule`, `AutomationSubscription` | `webhooks/`, `automations/` (triggers, filter, cron) |
| **Orchestration** | Arbre de tâches, exécution du blueprint, transitions, déviations | `FactoryTask`, `BlueprintExecution` | `blueprint` (stages, `to`, scopes imbriqués), foreman, `spawnableBy` |
| **HumanGates** | Pauses humaines, routage, approbateurs, expiration | `GateRequest` | `gates` |
| **Governance** | Autorisation de chaque run : secrets, egress, identité cloud, budgets, quotas | `RunPolicyDecision`, `Budget` | `secrets`, `networkPolicy`, `cloudProviders`, `mcpServers` |
| **Execution** | Cycle de vie des runs, pools de runners, leases de sandbox | `Run`, `RunnerPool`, `SandboxLease` | `workers/` (harness/model), `runners/`, `requiredRepos` |
| **Evaluation** | Échantillonnage, jugements, scores | `ScoringJob`, `Score` | `scorers/` |
| **Benchmarking** | Suites, matrices, trials, agrégats statistiques | `BenchmarkRun`, `Trial` | `benchmarks/` |
| **Improvement** | Clusters d'échecs, propositions de changement de factory | `FailureCluster`, `ImprovementProposal` | boucle « self-improving factory » |
| **Tenancy** | Tenants, membres, rôles, SSO | `Tenant`, `Member` | — (réutilisation du BC `Identity` de WOW) |

## 3. Structure de la solution (calquée sur WOW)

```text
ofs/
├── CLAUDE.md                          # règles WOW + spécificités Usine
├── Directory.Build.props / Directory.Packages.props
├── Usine.slnx
├── src/
│   ├── Aspire/Usine.AppHost, Usine.ServiceDefaults
│   ├── Kernel.Shared/                 # Result, TranslationKey, AggregateRoot, IUseCase, ICurrentDateTimeProvider…
│   │                                  # → idéalement le même package NuGet que WOW (Hijoxx.Kernel.Shared)
│   ├── FactoryCatalog/
│   │   ├── FactoryCatalog.Domain/
│   │   ├── FactoryCatalog.Application/   (UseCases/, Ports/)
│   │   ├── FactoryCatalog.Infrastructure/(Persistence/{Models,Configurations,Repositories/Fake}, Compiler/, Git/)
│   │   └── FactoryCatalog.Application.UnitTests/
│   ├── Intake/ … Orchestration/ … HumanGates/ … Governance/ … Execution/
│   ├── Evaluation/ … Benchmarking/ … Improvement/ … PackRegistry/ … Tenancy/
│   ├── Providers/                     # adapters secondaires partagés : GitHub, GitLab, Slack, Linear, Jira, Vault, K8s…
│   ├── Api/
│   │   ├── Usine.Api.Shared/
│   │   ├── Usine.Control.Api/           # API publique (REST + HATEOAS, comme Wow.Hateoas)
│   │   ├── Usine.Ingress.Api/           # endpoints webhooks (stateless, scalable à part)
│   │   └── Usine.RunGateway.Api/        # canal Run Agent ↔ control plane (gRPC/WebSocket)
│   └── Workers/
│       ├── Usine.OutboxDispatcher/      # OutboxProcessor par contexte
│       ├── Usine.Scheduler/             # ticks cron (leader-élu)
│       └── Usine.PoolAutoscaler/
├── ts/                                # monorepo npm workspaces + turbo (cf. 03)
│   ├── packages/ir, spec, compiler, cli, lsp, run-agent, harness-*, effect-react, ui-library
│   └── apps/web
└── tests/
    ├── Usine.ArchitectureTest/          # NetArchTest : layering, sealed, primary ctors, naming…
    ├── Usine.Contract.Tests/            # IR : fixtures partagées TS ↔ C#
    ├── Usine.Control.E2E.Tests/
    └── conformance/                   # fixtures par règle USN (valid/ & invalid/)
```

## 4. Shared kernel : ce qu'on réutilise tel quel de WOW

`Result` / `Result<T>` avec `TranslationKey`, `IUseCase<TCommand[, TResult]>`, `IQuery<,>`, `AggregateRoot<TId>`, `IDomainEvent`, `IOutboxUnitOfWork`, `ICurrentDateTimeProvider`, le médiateur maison, la compliance (`[Pii]`, `[Secret]` + redaction), et la librairie HATEOAS.

Ajouts propres à Usine dans `Kernel.Shared` (pur, sans dépendance) :

```csharp
namespace Usine.Kernel.Shared.Factory;

public readonly record struct TenantId(Guid Value);
public readonly record struct FactoryId(Guid Value);
public readonly record struct GitSha       // 40 hex, cf. doc 10 (USN-K201)
{
    public string Value { get; }
    private GitSha(string value) => Value = value;
    public static Result<GitSha> Create(string raw) =>
        raw is { Length: 40 } && raw.All(Uri.IsHexDigit)
            ? Result.Success(new GitSha(raw.ToLowerInvariant()))
            : Result.Failure<GitSha>(KernelErrors.InvalidGitSha);
}
public readonly record struct IrHash(string Value);   // sha256 de l'IR canonique
public readonly record struct WorkerName(string Value);   // identité dérivée du chemin (doc 10 §3)
public readonly record struct StageName(string Value);    // unique globalement, ≠ start/end/foreman
public readonly record struct SecretName(string Value);   // jamais de valeur
```

## 5. Agrégats clés (Domain : synchrone, sans framework, invariants internes)

### 5.1 FactoryCatalog : `FactoryVersion`

```csharp
public sealed class FactoryVersion : AggregateRoot<FactoryVersionId>
{
    private FactoryVersion(...) : base(id) { ... }

    public static Result<FactoryVersion> Register(
        FactoryId factoryId, GitSha sha, ModelHash modelHash, CanonicalModelSummary summary, DateTimeOffset now)
    { /* invariants: sha ↔ modelHash immuables ; status = Compiled ; raise FactoryVersionRegisteredEvent */ }

    public Result Activate(RolloutStrategy strategy, DateTimeOffset now);    // Stable | Canary(percent)
    public Result Promote(DateTimeOffset now);                               // Canary → Stable
    public Result RollBack(RollbackReason reason, DateTimeOffset now);
    public bool Serves(TaskRoutingKey key);                                  // canary par hash — Tell, don't ask

    public FactoryVersionSnapshot ToSnapshot() => ...;
    public static FactoryVersion FromSnapshot(FactoryVersionSnapshot s) => ...;
}
```

Événements : `FactoryVersionRegisteredEvent`, `FactoryVersionActivatedEvent`, `FactoryVersionPromotedEvent`, `FactoryVersionRolledBackEvent`.

### 5.2 Orchestration : `BlueprintExecution`, le cœur du domaine

C'est la **machine à états** du blueprint. L'agrégat ne décide **jamais** du chemin, puisque c'est l'agent qui choisit l'arête en langage naturel (cf. spec). En revanche, il **garantit** que le choix est légal, et il **enregistre** tout.

```csharp
public sealed class BlueprintExecution : AggregateRoot<BlueprintExecutionId>
{
    // Graphe figé issu de l'IR de la FactoryVersion épinglée (value object immuable).
    private readonly BlueprintGraph _graph;
    private readonly ScopeStack _scopes;           // scopes imbriqués
    private readonly List<StageVisit> _visits = [];
    private readonly DeviationPolicy _deviationPolicy;   // Allow | Warn | Deny (politique du flux)

    public static Result<BlueprintExecution> Start(
        FactoryTaskId taskId, BlueprintGraph graph, EntryPoint entry, DeviationPolicy policy, DateTimeOffset now);
        // entry = Start (start.to) | Stage(name) pour une automation / un benchmark ciblant un stage

    public Result<StageDispatch> EnterStage(StageName stage, StageInputs inputs, DateTimeOffset now);
        // → StageDispatch.Inline(worker) | StageDispatch.ChildRun(worker, inputs)  (pré-calculé dans l'IR)

    public Result CompleteStage(StageName stage, StageOutputs outputs, DateTimeOffset now);

    public Result<TransitionOutcome> Transition(StageName from, EdgeTarget to, TransitionReason reason, DateTimeOffset now);
        // to ∈ arêtes sortantes → ok ; to = End → pop scope / TaskCompleted
        // to ∉ arêtes → selon DeviationPolicy : DeviationRecordedEvent ou Failure(OrchestrationErrors.IllegalTransition)

    public Result<GateRequestRef> OpenGate(StageName stage, GateName gate, GateContext context, DateTimeOffset now);
    public Result ResumeAfterGate(GateName gate, GateAnswer answer, DateTimeOffset now);

    public BlueprintExecutionSnapshot ToSnapshot() => ...;
}
```

Événements : `StageEnteredEvent`, `StageCompletedEvent`, `TransitionTakenEvent`, `DeviationRecordedEvent`, `GateRequestedEvent`, `ScopeEndedEvent`, `BlueprintCompletedEvent`.

**Exécution durable sans Temporal** : chaque appel de l'agent (`factory.transition`, …) devient un use case qui charge l'agrégat, le fait muter, puis persiste snapshot + événements dans **une seule transaction outbox**. Une gate ouverte depuis 3 jours, c'est simplement un snapshot en base. Les timeouts sont des messages différés (RabbitMQ delayed exchange ou table `scheduled_messages` scrutée). Résultat : pas de moteur externe, un audit complet, et la discipline WOW préservée.

### 5.3 Orchestration : `FactoryTask`

Arbre logique : racine `FactoryTask`, `RunRef` enfants. Statuts `Received → Running ⇄ WaitingGate → Succeeded | Failed | Cancelled`. Il porte la `FactoryVersionId` **épinglée** (un changement de factory ne touche jamais une tâche en cours) et le `TaskOrigin` (automation, Slack, API, benchmark trial).

### 5.4 Execution : `Run`

```csharp
public sealed class Run : AggregateRoot<RunId>
{
    public static Result<Run> Request(FactoryTaskId task, RunId? parent, ResolvedWorkerConfig config, DateTimeOffset now);
    public Result AssignSandbox(SandboxLeaseId lease, DateTimeOffset now);
    public Result MarkWorkspaceReady(DateTimeOffset now);
    public Result Start(HarnessSessionId session, DateTimeOffset now);
    public Result RecordUsage(TokenUsage usage, Money cost);       // → déclenche BudgetExceededEvent via Governance
    public Result Complete(RunOutputs outputs, TranscriptRef transcript, DateTimeOffset now);
    public Result Fail(RunFailure failure, DateTimeOffset now);
    public Result TimeOut(DateTimeOffset now);
}
```

`ResolvedWorkerConfig` est un value object construit **depuis l'IR** (héritage déjà résolu par le compilateur) : harness, modèle, `reasoningLevel`, runner, noms de secrets, MCP servers, repos, networkPolicy.

### 5.5 HumanGates : `GateRequest`

`Open → Answered | Expired | Escalated`. Invariants : seul un `Approver` éligible peut répondre ; la réponse doit satisfaire le `GateAnswerContract` (texte libre, enum ou JSON Schema selon `answer`) ; pas de double réponse.

### 5.6 Governance : `RunPolicyDecision`

Calcul pur, dans le domaine, à partir de `ResolvedWorkerConfig` + `TenantPolicy` + `Budget` : `Authorize → { SecretGrant[], EgressRules, CloudIdentityGrant?, Limits }` ou `Deny(reason)`. Le moteur de règles externe (Cedar/OPA) est un **port** optionnel pour les règles écrites par les clients.

### 5.7 Evaluation : `Score`

`Score.Record(scorer, scorerVersionHash, target(Run|Stage|Task), label, justification)` ; `passed` est calculé dans le domaine (`score ≥ passingScore`). L'échantillonnage est déterministe (`SamplingDecision.For(runId, scorerName, rate)`), donc reproductible et testable.

## 6. Use cases et ports (Application)

Commandes portant des **types domaine**, pas des primitives (règle WOW). Exemples :

```csharp
// Orchestration.Application/UseCases
public sealed record TakeTransitionCommand(BlueprintExecutionId Execution, StageName From, EdgeTarget To, TransitionReason Reason);

public sealed class TakeTransitionUseCase(
    IBlueprintExecutionRepository executions,
    IOutboxUnitOfWork unitOfWork,
    ICurrentDateTimeProvider clock)
    : IUseCase<TakeTransitionCommand, TransitionOutcome>
{
    public async Task<Result<TransitionOutcome>> HandleAsync(TakeTransitionCommand cmd, CancellationToken ct)
    {
        var execution = await executions.GetById(cmd.Execution, ct);
        if (execution is null) return Result.Failure<TransitionOutcome>(OrchestrationErrors.ExecutionNotFound);

        var outcome = execution.Transition(cmd.From, cmd.To, cmd.Reason, clock.UtcNow);
        if (outcome.IsFailure) return outcome;

        await unitOfWork.SaveAsync(execution, ct);
        return outcome;
    }
}
```

### Ports par BC (interfaces dans `*.Application/Ports/`)

| BC | Port | Adapters (Infrastructure / Providers) |
|---|---|---|
| FactoryCatalog | `IFactoryCompiler` : `Task<Result<CompiledFactory>> Compile(FactorySource source, IReadOnlyList<PackVersionRef> packs, CancellationToken)` | `NodeOfsCompilerAdapter` (sidecar / process `usine compile --json`), `FakeFactoryCompiler` |
| FactoryCatalog | `IFactorySourceReader` : lecture d'un arbre à un SHA donné | `GitHubFactorySourceReader`, `GitLab…`, `LocalDirectory…` |
| Intake | `ITriggerProvider` (normalisation d'événements d'un provider) | `GitHubTriggerProvider`, `LinearTriggerProvider`, `SlackTriggerProvider`, `JiraTriggerProvider`, `CustomWebhookTriggerProvider` |
| Intake | `ISignatureVerifier` (par `signatureScheme`) | `SentrySignatureVerifier`, `StripeSignatureVerifier`, `GitHubSignatureVerifier`, … (registre) |
| Orchestration | `IRunDispatcher` (demande un run, via événement) | outbox → Execution |
| HumanGates | `IGateChannel` : `Notify(GateRequestSnapshot)`, `Cancel(...)` | `SlackGateChannel`, `WebInboxGateChannel`, `EmailGateChannel`, `LinearCommentGateChannel` |
| Governance | `ISecretBroker` : `IssueRunGrant(RunId, IReadOnlyList<SecretName>)` (jamais de valeur dans le domaine) | `VaultSecretBroker`, `AwsSecretsManagerBroker`, `GcpSecretManagerBroker` |
| Governance | `ICloudIdentityFederation` | `GcpWorkloadIdentityAdapter`, `AwsAssumeRoleAdapter` |
| Governance | `IPolicyRuleEngine` (règles client) | `CedarPolicyAdapter`, `OpaPolicyAdapter`, `NoCustomRules` |
| Execution | `IRunnerDriver` : `Lease(RunnerSpec)`, `Release(SandboxLeaseId)` | `DockerRunnerDriver` (dev), `KubernetesRunnerDriver`, `FirecrackerRunnerDriver`, `MacFleetRunnerDriver`, `SelfHostedPullDriver` |
| Execution | `IWorkspacePreparer` | `GitMirrorWorkspacePreparer` |
| Execution | `ITranscriptStore` | `S3TranscriptStore`, `FakeTranscriptStore` |
| Evaluation | `IJudge` : `Judge(Rubric, Labels, TranscriptRef, Artifacts)` | `RunAgentJudge` (lance un run « scorer » dans un runner) |
| Benchmarking | `ITrialLauncher` | outbox → Orchestration |
| Improvement | `IFactoryChangeProposer` : ouvre une PR sur le dépôt factory | `GitHubPullRequestProposer` |

Tous les adapters HTTP suivent le skill WOW **`secondary-adapter-pattern`** (options `ValidateOnStart`, `IHttpClientFactory`, résilience Polly, fakes + `RecordingHttpMessageHandler`, outbox pour les appels mutants).

## 7. Primary adapters (API)

- `Usine.Control.Api` : REST kebab-case + HATEOAS (`/factories/{id}/versions`, `/tasks/{id}`, `/gates/{id}/answer`, `/benchmarks/{id}/runs`, …), avec des contrôleurs minces qui ne font que passer par le médiateur.
- `Usine.Ingress.Api` : `POST /hooks/{tenant}/{factory}/{webhook}` et `POST /forges/{provider}/events`. Il authentifie, déduplique, écrit en outbox et répond `202`, sans aucune logique au-delà.
- `Usine.RunGateway.Api` : canal bidirectionnel avec le **Run Agent** (TS) dans chaque sandbox. Il expose les outils de contrôle `factory.*` (transition, gate, complete) sous forme de serveur **MCP**, et chaque appel est traduit en commande du médiateur.

## 8. Tests (règles WOW, appliquées à Usine)

- **Unitaires sociables** par use case avec de vrais agrégats et des fakes (repositories avec aller-retour snapshot). Nommage `Should_[Outcome]_When_[Condition]`. Exemples :
  - `Should_RecordDeviation_When_TransitionTargetsNonSiblingStage_And_PolicyIsWarn`
  - `Should_Fail_When_TransitionTargetsUnknownStage_And_PolicyIsDeny`
  - `Should_PopScope_When_NestedScopeReachesEnd`
  - `Should_RunInline_When_StageWorkerEqualsScopeWorker`
  - `Should_KeepPinnedVersion_When_FactoryVersionActivatedDuringGate`
- **Intégration** : Testcontainers (Postgres, RabbitMQ), plus Kind/k3d pour le `KubernetesRunnerDriver`.
- **Contrat IR** : les fixtures `tests/conformance/**` compilées par le TS, puis désérialisées et vérifiées en C#.
- **E2E** : `WebApplicationFactory` en boîte noire, et un scénario « webhook → blueprint → gate → réponse → PR (fake forge) ».
- **Architecture** : NetArchTest (layering, `sealed`, primary constructors hors Domain, pas de `DateTime.UtcNow`, pas d'async dans Domain, nommage).
- **Mutation** : Stryker avec la barre WOW (≥ 90 % de couverture et 90–95 % de mutation par BC).

# 14 — La pile « factory » matérialisée dans la structure du code

> Référence : le schéma [`factory-stack.png`](https://github.com/warpdotdev/open-factory-spec/blob/main/docs/assets/factory-stack.png) de l'Open Factory Spec, qui découpe une software factory en 6 couches (00 à 05).
> Ce schéma est **conceptuel**. Ce document dit où chaque case vit concrètement chez nous : dépôts, projets C#, packages TypeScript, app desktop, avec les règles de dépendance qui les relient. Il suit les conventions WOW ([02](./02-bounded-contexts-csharp.md), [03](./03-toolchain-typescript-effect.md)) et la topologie local-first ([09](./09-topologie-et-desktop.md), D-007).

## 1. Le principe : une couche ≠ un dossier, une couche = un rôle hexagonal

En hexagonal, on ne range pas le code « de bas en haut » mais **du domaine vers l'extérieur**. Les 6 couches de la pile se projettent ainsi :

| Couche de la pile | Rôle dans l'hexagone | Où |
|---|---|---|
| **05 Access** | **adapters primaires** (ce qui appelle les use cases) | relais, bot Teams, console web, Usine Desktop |
| **04 Orchestration** | **cœur du domaine** | BCs `Orchestration`, `HumanGates` |
| **03 Improvement** | **BCs consommateurs d'événements** (outbox) | BCs `Evaluation`, `Benchmarking`, `Improvement` |
| **02 Inference** | **adapters secondaires** derrière des ports | passerelle LLM, harnesses |
| **01 Compute & Context** | **BCs de support + adapters secondaires** | BCs `Execution`, `Artifacts`, `Governance`, `SourceOfTruth` ; runners, MCP |
| **00 Factories as code** | **contrat d'entrée** : un format, un compilateur et du contenu dans Git | packages TS du compilateur, BCs `FlowCatalog`, `BrickCatalog`, `Workshop`, dépôts de contenu |

La règle de dépendance découle de ce tableau : **le domaine (04) ne dépend ni de l'accès (05) ni de l'inférence (02)**. Il passe par des ports. L'amélioration (03) n'appelle pas l'orchestration : elle **écoute ses événements**.

## 2. Case par case

### 00 · Factories as code

| Case de la pile | Chez nous | Code |
|---|---|---|
| `factory.yaml` (manifeste) | `flux.yaml` | format : `ts/packages/spec` (JSON Schemas) ; compilation : `ts/packages/compiler` → `ts/packages/ir` (modèle canonique) |
| `workers/`, `stages/`, `skills/` | briques `worker`, `step`, skills | **contenu** dans le dépôt `usine-catalogue` ; manifeste : `ts/packages/bricks` |
| `automations/` | briques `source/*` | contenu dans le catalogue ; exécution : BC `Intake` (couche 05) |
| `scorers/`, `benchmarks/` | briques `scorer/*`, suites de benchmark | contenu dans le catalogue ; exécution : couche 03 |
| (pas dans la pile) | versions, activation, catalogue, atelier | BCs `FlowCatalog`, `BrickCatalog`, `Workshop` |

Le **contenu** (prompts, briques, flux) ne vit pas dans le dépôt du code : il a ses propres dépôts ADO, versionnés et revus en PR. Le **code** ne connaît que le format et le modèle canonique.

### 01 · Compute & Context

| Case | Code | Port → adapters |
|---|---|---|
| Cloud Runners (Linux, macOS, Windows) | BC `Execution` (`Run`, `SandboxLease`, `RunnerPool`) ; nœud local `desktop/usine-node` (Rust) | `IRunnerDriver` → poste, Docker, pool toujours allumé, Kubernetes |
| Skills & MCP | montage des skills : `ts/packages/run-agent` ; outils exposés aux agents : hôte `Usine.Mcp` (outils `factory.*` et outils des connecteurs) | `IToolProvider` → serveurs MCP |
| Agent Traces (transcripts, diffs) | BC `Artifacts` (transcripts, artefacts, lignée) ; format normalisé : `TranscriptEvent` (TS) | `ITranscriptStore`, `IArtifactStore` → Azure Blob, dossier local |
| Governance (secrets, rôles cloud) | BC `Governance` (politiques, budgets, égress) ; redaction : `Kernel.Shared/Compliance` (repris de WOW) | `ISecretBroker` → Key Vault, trousseau OS |
| (ajouté chez nous) sources de vérité | BC `SourceOfTruth` (modèle pivot, claims, écritures idempotentes) | `ISourceOfTruthConnector` → ADO, ERP |

### 02 · Inference

| Case | Code | Port → adapters |
|---|---|---|
| Any Model | hôte `Usine.ModelGateway` (passerelle LLM : routage par sensibilité, budgets, journal) | `IModelProvider` → Anthropic, Azure OpenAI, Mistral, modèle interne |
| Any Agent Harness | `ts/packages/harness-claude-code`, `harness-codex`, `harness-gemini` | port `Harness` (Effect `Context.Tag`), un `Layer` par harness |
| Role Overrides | **pas de code dédié** : résolu par le compilateur (héritage, doc 10 §7), porté par `ResolvedWorkerConfig` | — |

### 03 · Improvement

| Case | Code |
|---|---|
| Scorers (LLM judge) | BC `Evaluation` : `ScoringJob`, `Score`, échantillonnage déterministe ; le juge est un run comme un autre (couche 01) |
| Benchmarks (rejeu de tâches épinglées) | BC `Benchmarking` : `BenchmarkRun`, `Trial` ; rejoue via les use cases d'`Orchestration` |
| Self-Improvement (PR de config) | BC `Improvement` : `FailureCluster`, `ImprovementProposal` ; port `IFlowChangeProposer` → PR sur le dépôt du flux dans ADO |
| Metrics (coût, taux de merge) | projections de lecture dans `Evaluation` + OpenTelemetry (Aspire ServiceDefaults) |

### 04 · Orchestration

| Case | Code |
|---|---|
| Foreman Agent (intake, routage) | côté **domaine** : `BlueprintExecution` (transitions légales, déviations) ; côté **agent** : le worker coordinateur (prompt dans le catalogue) + outils `factory.*` exposés par `Usine.Mcp` |
| Workers (triage, spec, build) | contenu (briques `worker`) ; exécution : `Execution` + `run-agent` ; aucun code par worker |
| Blueprints (étapes, transitions) | BC `Orchestration` : `FactoryTask`, `BlueprintExecution` |
| Human Gates | BC `HumanGates` : `GateRequest` ; port `IGateChannel` → Teams, web, ADO |

### 05 · Access

| Case | Code |
|---|---|
| Chat & Trackers (Slack, Linear, Jira → chez nous Teams, ADO Boards) | hôte `Usine.Relay` : bot Teams (cf. `samples/incident-bot`) ; connecteur ADO dans `SourceOfTruth` |
| Code Forges (GitHub, GitLab → chez nous ADO Repos) | connecteur ADO (PR, pipelines) dans `SourceOfTruth` |
| Automations (events, cron) | BC `Intake` : sources, enveloppe CloudEvents, filtres, routage, claims ; cron : planificateur du runtime |
| Webhooks (Sentry, CI → chez nous Datadog…) | hôte `Usine.Relay` (sans état) → BC `Intake` |
| (ajouté chez nous) interfaces humaines | `ts/apps/web` (console, atelier, inbox) ; `desktop/` (Usine Desktop, Tauri) |

## 3. L'arborescence du dépôt de code

Convention WOW conservée : **un dossier par bounded context**, à plat sous `src/`. La pile apparaît dans les **dossiers de solution** du `.slnx` et dans les **tests d'architecture**, pas dans des dossiers physiques numérotés.

```text
usine/                                   (dépôt de code)
├── CLAUDE.md · Directory.Build.props · Directory.Packages.props · Usine.slnx
├── src/
│   ├── Kernel.Shared/                   Result, TranslationKey, AggregateRoot, compliance (WOW)
│   ├── FlowCatalog/                     00  versions de flux, activation, modèle canonique
│   ├── BrickCatalog/                    00  briques, versions, certification
│   ├── Workshop/                        00  assemblages (brouillon → publié), tiers
│   ├── Execution/                       01  runs, leases, pools ; IRunnerDriver
│   ├── Artifacts/                       01  transcripts, artefacts, lignée
│   ├── Governance/                      01  politiques, budgets, secrets, égress
│   ├── SourceOfTruth/                   01  connecteurs ADO / ERP, modèle pivot, claims
│   ├── Evaluation/                      03  scorers, scores, métriques
│   ├── Benchmarking/                    03  suites, trials
│   ├── Improvement/                     03  clusters d'échecs, propositions de PR
│   ├── Orchestration/                   04  tâches, blueprint, transitions
│   ├── HumanGates/                      04  gates, canaux, approbateurs
│   ├── Intake/                          05  sources, CloudEvents, routage
│   │     └── chaque BC : {BC}.Domain / {BC}.Application / {BC}.Infrastructure / {BC}.Application.UnitTests
│   ├── Providers/                       adapters HTTP partagés : AzureDevOps, Erp, Teams, Datadog, Anthropic…
│   └── Hosts/
│       ├── Usine.Runtime/               runtime (profils « local » sur les postes, « server » optionnel)
│       ├── Usine.Relay/                 05  webhooks + bot Teams, sans état, seul composant exposé
│       ├── Usine.ModelGateway/          02  passerelle LLM
│       └── Usine.Mcp/                   01/04  outils exposés aux agents (factory.*, connecteurs)
├── ts/
│   ├── packages/spec · ir · compiler · bricks · cli · lsp      00
│   ├── packages/run-agent                                       01
│   ├── packages/harness-claude-code · harness-codex · …         02
│   └── apps/web                                                 05
├── desktop/                             Rust + Tauri (comme WOW) : Usine Desktop + nœud local (01, 05)
└── tests/
    ├── Usine.ArchitectureTest/          règles de dépendance entre couches (§4)
    ├── Usine.Contract.Tests/            modèle canonique TS ↔ C#
    └── Usine.E2E.Tests/

usine-catalogue/                         (dépôt de contenu, ADO)     00
├── briques/<type>/<nom>/brick.yaml, worker.md, skills/, rubric.md, benchmarks/
└── metiers/<métier>/policies.yaml

flux-<équipe ou personne>/               (dépôts de contenu, ADO)     00
└── flux/<nom>/flux.yaml, usine.lock, stages/, skills/
```

La pile dans la solution (`Usine.slnx`) :

```xml
<Solution>
  <Folder Name="/00 Factories as code/">
    <Project Path="src/FlowCatalog/FlowCatalog.Domain/FlowCatalog.Domain.csproj" />
    <!-- BrickCatalog, Workshop… -->
  </Folder>
  <Folder Name="/01 Compute &amp; context/">  <!-- Execution, Artifacts, Governance, SourceOfTruth --> </Folder>
  <Folder Name="/02 Inference/">            <!-- Usine.ModelGateway --> </Folder>
  <Folder Name="/03 Improvement/">          <!-- Evaluation, Benchmarking, Improvement --> </Folder>
  <Folder Name="/04 Orchestration/">        <!-- Orchestration, HumanGates --> </Folder>
  <Folder Name="/05 Access/">               <!-- Intake, Usine.Relay --> </Folder>
  <Folder Name="/Hosts/"> … </Folder>
</Solution>
```

## 4. Les règles de dépendance, vérifiées par des tests

En plus des règles WOW (Domain → Kernel seulement, etc.) :

| Règle | Pourquoi |
|---|---|
| Aucun `*.Domain` ne référence un SDK d'éditeur (Microsoft.Agents, Anthropic, Azure DevOps…) | agnosticisme ([11](./11-agnosticisme.md)) |
| `Orchestration` et `HumanGates` ne référencent ni `Intake`, ni les hôtes, ni la passerelle LLM | le cœur ne dépend pas de l'accès ni de l'inférence |
| `Evaluation`, `Benchmarking`, `Improvement` ne référencent aucun `*.Domain` d'un autre BC | l'amélioration consomme des **événements** (outbox), pas des agrégats |
| Les hôtes (`Usine.Relay`, `Usine.Runtime`…) ne référencent que des `*.Application` et `*.Infrastructure` | adapters primaires minces |
| Un BC n'importe jamais le `*.Domain` d'un autre BC | règle WOW : couplage par événements + ports |

Exemple de test (NetArchTest, comme dans WOW) :

```csharp
[Fact]
public void Should_KeepOrchestrationIndependent_When_CheckingDependencies()
{
    TestResult result = Types.InAssembly(typeof(BlueprintExecution).Assembly)
        .ShouldNot()
        .HaveDependencyOnAny("Intake", "Usine.Relay", "Usine.ModelGateway", "Microsoft.Agents")
        .GetResult();

    Assert.True(result.IsSuccessful);
}
```

## 5. Où tourne chaque couche (local-first)

| Couche | Où |
|---|---|
| 05 Access | `Usine.Relay` (central, sans état) pour Teams et les webhooks ; Usine Desktop et la console pour les humains |
| 04 Orchestration | runtime local sur les postes (`Usine.Runtime`, profil « local ») ; coordination entre personnes via ADO |
| 03 Improvement | hub de télémétrie (phase 2, D-008) ; benchmarks lancés depuis un poste ou un nœud toujours allumé |
| 02 Inference | passerelle LLM centrale (sans état métier) ; harnesses lancés sur les postes |
| 01 Compute & Context | postes (nœud local), pool toujours allumé ; secrets dans Key Vault |
| 00 Factories as code | Git (ADO Repos, Azure Artifacts) ; compilateur partout (CLI, atelier, Desktop, CI) |

## 6. Une tranche verticale : l'exemple `samples/incident-bot`

L'exemple de bot d'incidents traverse la pile, avec la même séparation :

| Couche | Dans l'exemple |
|---|---|
| 05 Access | `Incidents.Teams` : bot, cartes, authentification |
| 04 Orchestration | `IncidentDeclaration.Confirm` : gate humaine, 4 yeux |
| 01 Context (sources de vérité) | `AzureDevOpsIncidentTracker`, `ErpIncidentTracker` |
| 00 (règles) | `IncidentRouting` : ce qui serait, dans Usine, une politique et un paramètre de brique |

Dans la plateforme complète, ce code se répartit entre `Usine.Relay` (accès), `HumanGates` (gate) et `SourceOfTruth` (connecteurs), sans changer de forme.

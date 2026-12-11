# 01 — Architecture d'un runtime Open Factory Spec

> Référence : [warpdotdev/open-factory-spec](https://github.com/warpdotdev/open-factory-spec) `v0.1`.
> Ce document propose l'architecture d'un **runtime compatible OFS** : ce qui lit un dépôt `factory.yaml` + `workers/` + `automations/` + … et l'exécute.

## 1. Ce que la spec définit (et ce qu'elle laisse ouvert)

La spec décrit le **quoi** (déclaratif, versionné dans Git), jamais le **comment** (l'infra). Tout ce qu'elle ne fixe pas est à nous :

| Défini par la spec | Laissé au runtime (donc à concevoir ici) |
|---|---|
| Arborescence, identité par chemin, frontmatter YAML + corps Markdown | Parsing robuste, cache, diff entre versions |
| Héritage `workerDefaults → worker → automation`, et `scorerDefaults → scorer` | Le moteur de résolution et la forme compilée (IR) |
| Graphe Blueprint : stages, `to` conditionnels en langage naturel, gates humaines, scopes imbriqués | Le moteur d'exécution durable, l'évaluation des transitions, la reprise après une gate |
| Automations : `provider` / `event` / `filter` / `schedule.cron` | Les catalogues de providers, d'events et de clés de filtre |
| Runners : OS, arch, image, `instanceShape`, `setupCommands` | Le provisioning des sandboxes, le pooling, le scaling |
| Secrets **par nom**, `networkPolicy`, `cloudProviders` (WIF GCP, AWS role) | Le coffre de secrets, le proxy d'egress, la fédération d'identité |
| Scorers (LLM-as-a-judge, labels, `passingScore`, `samplingRate`) | L'échantillonnage, le stockage des scores, l'analytics |
| Benchmarks (matrice `configurations` × `tasks` épinglées sur SHA) | L'orchestration des essais, le calcul coût / qualité / latence |
| Extensions `x-*` partout | **Notre espace pour la variabilité par métier** (voir [04-metiers.md](./04-metiers.md)) |

Principe directeur : **le runtime ne consomme jamais les fichiers bruts**. Il consomme une **Factory IR**, une représentation compilée, validée, résolue et immuable, adressée par hash de contenu.

## 2. Vue d'ensemble : 4 plans

```mermaid
flowchart TB
  subgraph SPEC["① Spec plane (toolchain, offline + CI)"]
    GIT[(Dépôt factory<br/>Git)] --> PARSE[Parser<br/>YAML/frontmatter]
    PARSE --> VALID[Validator<br/>JSON Schema + invariants §5]
    VALID --> RESOLVE[Resolver<br/>héritage §4 + packs métier]
    RESOLVE --> IR[(Factory IR<br/>immuable, hashée)]
  end

  subgraph CTRL["② Control plane (stateful, durable)"]
    REG[Factory Registry<br/>versions / canary]
    ING[Event Ingress<br/>webhooks, forges, Slack, tracker]
    SCHED[Cron Scheduler]
    MATCH[Automation Matcher]
    ORCH[Task Orchestrator<br/>agrégats + outbox]
    BP[Blueprint Engine]
    GATE[Gate Service<br/>human-in-the-loop]
    POL[Policy Engine<br/>spawn, secrets, egress, budget]
  end

  subgraph DATA["③ Data plane (exécution, élastique)"]
    Q[[Queues par pool]]
    POOL[Runner Pools<br/>linux / macos / windows]
    AGENT[Run Agent<br/>dans la sandbox]
    HARN[Harness Adapters<br/>claude-code, codex, gemini, …]
    SEC[Secret Broker]
    EGR[Egress Proxy]
    MCP[MCP Gateway]
    WS[Workspace Preparer<br/>repos, caches]
  end

  subgraph EVAL["④ Evaluation plane"]
    TR[(Transcripts<br/>+ artefacts)]
    SCORE[Scorer Service]
    BENCH[Benchmark Runner]
    AN[Analytics / Dashboards]
    IMP[Improvement Loop<br/>propose des PR sur la factory]
  end

  IR --> REG
  ING --> MATCH
  SCHED --> MATCH
  MATCH --> ORCH
  ORCH <--> BP
  BP <--> GATE
  ORCH --> POL --> Q --> POOL --> AGENT --> HARN
  AGENT --> SEC & EGR & MCP & WS
  AGENT --> TR
  TR --> SCORE --> AN
  BENCH --> ORCH
  AN --> IMP --> GIT
```

### Pourquoi ce découpage

- **Spec plane** : pur, déterministe, sans réseau. Il tourne en CI sur chaque PR de la factory (« terraform plan » des agents).
- **Control plane** : décide quoi exécuter et dans quel ordre. Peu de CPU, beaucoup d'état. On le scale par partitionnement (par tenant / factory).
- **Data plane** : exécute les runs dans des sandboxes jetables. Beaucoup de CPU et de RAM, aucun état durable. On le scale horizontalement par pools de runners.
- **Evaluation plane** : asynchrone et découplé. Il lit les transcripts et ne bloque jamais l'exécution.

## 3. Modèle de domaine (runtime)

```mermaid
erDiagram
  TENANT ||--o{ FACTORY : owns
  FACTORY ||--o{ FACTORY_VERSION : "1 par commit Git"
  FACTORY_VERSION ||--|| FACTORY_IR : compile
  FACTORY_VERSION ||--o{ TASK : "épinglée par"
  EVENT ||--o| TASK : déclenche
  TASK ||--o{ RUN : "arbre de runs (foreman → enfants)"
  RUN ||--o{ STAGE_EXECUTION : "stages inline"
  STAGE_EXECUTION ||--o{ GATE_REQUEST : pause
  RUN ||--|| TRANSCRIPT : produit
  RUN ||--o{ ARTIFACT : produit
  RUN ||--o{ SCORE : "évalué par"
  TASK ||--o{ SCORE : "scopeMode: task"
  BENCHMARK_RUN ||--o{ TRIAL : "configuration × task"
  TRIAL ||--|| TASK : exécute
```

| Entité | Rôle | Remarques |
|---|---|---|
| `FactoryVersion` | Un commit du dépôt factory, compilé | Clé = `(factoryId, gitSha)` + `irHash`. **Chaque Task épingle sa version** : un changement de factory n'affecte jamais une tâche en cours. |
| `Event` | Livraison entrante normalisée | Déduplication par `deliveryIdHeader` (webhooks) ou par l'id natif du provider. |
| `Task` | Unité logique de travail (« corriger ce bug ») | Racine de l'arbre ; cible de `scopeMode: task`. |
| `Run` | Une session d'agent dans une sandbox | `worker`, `harness`, `model`, `runner` résolus. Parent/enfant pour les child runs. |
| `StageExecution` | Passage dans un stage du blueprint | Plusieurs par run si les stages sont inline (même worker). |
| `GateRequest` | Pause humaine | Persistée ; la reprise peut arriver des jours plus tard. |
| `Artifact` | Sortie typée (PR, spec, rapport, …) | URI + type + métadonnées, référencée dans `outputs`. |
| `Score` | Verdict d'un scorer | `label`, `score`, `passed`, justification, version du scorer. |

### Machines à états

```text
Task:  received → matched → queued → running ⇄ waiting_gate → succeeded | failed | cancelled
Run:   pending → provisioning → preparing_workspace → running → finalizing → completed | errored | timed_out
Gate:  open → answered(answer) | expired | escalated
```

## 4. Spec plane : la toolchain

### 4.1 Pipeline de compilation

```text
load(tree) → parse → validateSchemas → validateInvariants → resolvePacks → resolveInheritance → lowerBlueprint → emit IR (+ hash)
```

1. **load** : lecture de l'arbre sans suivre les symlinks (§2), normalisation CRLF → LF (§3).
2. **parse** : YAML strict (**clés dupliquées = erreur**, §3) ; séparation frontmatter / corps pour `worker.md`, `automation.md`, `scorer.md`.
3. **validateSchemas** : JSON Schema 2020-12 (Ajv) avec les schémas officiels vendorisés et versionnés.
4. **validateInvariants** : tout ce que le JSON Schema ne peut pas exprimer. Chaque invariant est une règle nommée avec un code d'erreur stable :
   - `OFS-W001` exactement un `workerRole: foreman` ;
   - `OFS-W002` `spawnableBy` interdit si un `blueprint` existe ; noms existants sinon ;
   - `OFS-R001` tout `runner` référencé existe dans `runners/` ;
   - `OFS-F001` `requiredRepos` ⊂ `repositories`, `codeForge` obligatoire si plusieurs forges ;
   - `OFS-B001` noms de stages uniques globalement, différents de `start`, `end` et `foreman` ;
   - `OFS-B002` `end` atteignable depuis `start` dans chaque scope ;
   - `OFS-B003` containment des workers acyclique, foreman jamais staffé dans un scope imbriqué ;
   - `OFS-B004` `prompt.file` existe et reste dans la racine ;
   - `OFS-A001` automation `stage` ⇒ blueprint existant et pas d'overrides par run ;
   - `OFS-A002` au plus un schedule inline sans `name` ;
   - `OFS-S001` labels de scorer : au moins 2, valeurs uniques, au moins un label ≥ `passingScore` et au moins un < `passingScore` ;
   - `OFS-K001` chaque task listée dans `suite.yaml` a son fichier et réciproquement, SHA sur 40 caractères hexadécimaux ;
   - … (une règle par phrase normative MUST de SPEC.md).
5. **resolveInheritance** : application stricte du §4 :
   - champ omis → hérite ; `null` → hérite pour `model`, `runner`, `networkPolicy` et `harness.type`, mais **efface** pour `harness.reasoningLevel` et `harness.auth` ;
   - `secrets` et `mcpServers` → **remplacement total** (pas de merge), `[]` / `{}` effacent ;
   - `requiredRepos` d'une automation → **additif** à celui du worker ;
   - `model` ⇒ harness par défaut du runtime ; `model` et `harness` mutuellement exclusifs ;
   - skills : `workers/<n>/skills/**` l'emporte sur `skills/**` en cas de collision de nom.
6. **lowerBlueprint** : transformation du graphe en machine à états exécutable (voir §5.3), avec pour chaque stage le mode *inline* ou *child run* pré-calculé.
7. **emit** : IR JSON canonique (clés triées) → `irHash = sha256(...)`. Deux arbres équivalents donnent le même hash.

### 4.2 Produits de la toolchain

| Produit | Usage |
|---|---|
| `ofs validate` | CI de la factory, pre-commit |
| `ofs plan --against <ref>` | Diff **sémantique** entre deux versions résolues (« le worker `implement` passe de sonnet à opus, perd le secret X, gagne l'egress vers Y ») |
| `ofs graph` | Rendu Mermaid / SVG du blueprint (comme le visualiseur de Warp) |
| `ofs explain worker implement` | Configuration effective + provenance de chaque champ (« `runner` vient de `factory.yaml:workerDefaults` ») |
| LSP / extension VS Code | Autocomplétion via les schémas, diagnostics à partir des codes `OFS-*` |
| GitHub Action | `validate` + `plan` commentés sur la PR, + benchmark optionnel (voir §8) |
| Suite de conformité | Fixtures `valid/` et `invalid/` : **la** référence pour tout runtime tiers |

## 5. Control plane

### 5.1 Ingress et automations

```text
HTTP ──► Ingress ──auth(token | url-token | signature)──► normalize ──► EventBus ──► AutomationMatcher ──► TaskOrchestrator
Cron ──► Scheduler ────────────────────────────────────────────────────────┘
```

- **Ingress** : un endpoint par `webhooks/<name>.yaml` (`/hooks/{tenant}/{factory}/{name}`), plus les connecteurs natifs (GitHub/GitLab App, Slack, Linear, Jira, …). L'authentification se fait **avant** toute écriture, et la vérification de signature passe par un registre de `SignatureScheme` (`sentry`, `stripe`, `github`, …).
- **Normalisation** : chaque provider produit un `NormalizedEvent { provider, event, deliveryId, occurredAt, attributes, payload }`. Les clés de `filter` s'évaluent sur `attributes` (sémantique AND, clés absentes = joker, comme dans la spec).
- **Idempotence** : `(provider, deliveryId)` unique, avec une fenêtre de déduplication.
- **Scheduler** : crons en **UTC** (§5.4) et leader-élu (un seul tick par schedule), avec rattrapage configurable des ticks manqués.
- **Matcher** : index `provider/event → automations` par `FactoryVersion` active. Une automation produit une `Task` qui cible soit un worker (le foreman par défaut), soit un `stage`.

### 5.2 Task Orchestrator (exécution durable)

Les tâches durent de quelques minutes à plusieurs jours, à cause des gates humaines. Plutôt qu'un moteur externe (Temporal), on applique le pattern WOW :

- l'état d'une tâche est un **agrégat** (`FactoryTask` et `BlueprintExecution`, cf. [02](./02-bounded-contexts-csharp.md)), persisté en **snapshot** dans Postgres ;
- chaque mutation produit des **événements de domaine** publiés via l'**outbox** (RabbitMQ), ce qui donne un audit complet et une reprise après crash sans perte ;
- les timeouts et les expirations de gate sont des **messages différés** ;
- un run est piloté par heartbeat depuis le Run Agent ; un heartbeat manquant déclenche `RunTimedOut`.

Temporal reste une option si les workflows deviennent très nombreux et complexes, mais il est inutile au départ.

### 5.3 Blueprint Engine

Point clé de la spec : **les transitions sont en langage naturel et c'est le worker du scope qui choisit**. Le moteur ne « décide » pas, il **contraint et enregistre**.

Mécanisme proposé : le worker du scope reçoit des **outils de contrôle** injectés par le runtime (via un serveur MCP interne) :

| Outil | Effet | Garde-fous |
|---|---|---|
| `factory.enter_stage(stage, inputs)` | Démarre un stage : inline (même worker) ou **child run** (worker différent) | `stage` doit être une cible valide depuis l'état courant |
| `factory.complete_stage(outputs)` | Clôt le stage, stocke les `outputs` | Vérifie la présence des outputs attendus (contrat optionnel, voir [04](./04-metiers.md)) |
| `factory.transition(to, reason)` | Suit une arête `to` | `to` ∈ arêtes sortantes ; `reason` est journalisée (l'agent cite la condition `when` retenue) |
| `factory.request_gate(gate, context)` | Ouvre une gate → le workflow se **suspend** | La gate doit appartenir au stage courant |
| `factory.spawn(worker, prompt)` | Child run hors blueprint | Autorisé seulement si pas de blueprint et `spawnableBy` le permet |

- **Inline vs child run** : pré-calculé à la compilation (`stage.worker == scope.worker` ⇒ inline). Un child run reçoit `inputs` comme contexte et renvoie `outputs` comme résultat structuré.
- **Scopes imbriqués** : pile de scopes ; `end` dans un scope rend la main au scope parent.
- **Flexibilité voulue par la spec** : le foreman *peut* dévier, par exemple sauter une étape sur demande explicite. On l'autorise par une arête « hors graphe » journalisée comme **déviation**, et une politique décide `allow | warn | deny` par factory (`x-ofs.blueprint.deviations`).
- **Option d'évaluation assistée** : pour des arêtes à fort enjeu, un `TransitionEvaluator` secondaire (petit modèle) peut vérifier la cohérence `outputs ⇒ when`, puis signaler ou bloquer.

### 5.4 Gate Service

- Une gate ouverte devient une `GateRequest` routée vers un **canal** (Slack, UI web, issue tracker, e-mail) selon `x-ofs.gates.<name>.channel` ou une politique par défaut.
- La réponse est validée contre `outputs` (texte libre en v0.1 ; enum ou JSON Schema via extension), puis le workflow reprend.
- Timeouts, relances et escalade (`expired → escalated`) ; RBAC : qui a le droit de répondre (`x-ofs.gates.<name>.approvers`).

### 5.5 Policy Engine

Évalué **avant** chaque provisioning de run, puis en continu côté data plane :

- **Spawn** : blueprint ou `spawnableBy` (omis = foreman seul ; `[]` = personne).
- **Secrets** : seuls les noms résolus pour ce run sont montables (et jamais les valeurs dans l'IR).
- **Réseau** : `networkPolicy` résolue → règles d'egress (`{}` = tout refuser hors plateforme).
- **Cloud** : jetons de courte durée via WIF GCP / `roleArn` AWS, émis par run.
- **Budgets et quotas** (extension) : coût max par tâche, runs concurrents par automation, tokens par jour et par worker.
- Moteur recommandé : OPA/Rego ou Cedar, pour que les règles d'organisation vivent elles aussi « as code ».

## 6. Data plane

### 6.1 Cycle de vie d'un run

```text
1. Lease d'une sandbox depuis le pool correspondant au runner (os/arch/image/shape)
2. Injection identité : jeton de run court, secrets nommés, creds cloud fédérés
3. Egress proxy configuré avec la networkPolicy résolue
4. Workspace : clone des requiredRepos (worker ∪ automation), repos deferred à la demande
5. setupCommands du runner
6. Montage des skills (worker > factory) + MCP servers résolus (+ MCP interne "factory.*")
7. Lancement du harness (adapter) avec prompt système = corps de worker.md (+ stage prompt)
8. Streaming du transcript + artefacts → Evaluation plane
9. Finalisation : outputs, coût, durée → Orchestrator ; sandbox détruite (ou recyclée si politique)
```

### 6.2 Runner pools

- Un **pool** = une signature `(os, arch, image|macVersion, vcpus, memoryGb, computerUse)`. Plusieurs `runners/*.yaml` identiques partagent le même pool.
- Drivers interchangeables : `docker` (dev local), `kubernetes` (pods + gVisor/Kata), `firecracker` (microVM, démarrage < 1 s via snapshots), `macos-fleet` (Mac mini / EC2 Mac, licences), `windows` (VM), et `self-hosted` (agent installé chez le client, qui fait du pull sur la queue : aucun port entrant).
- **Warm pools** : sandboxes pré-démarrées avec image + `setupCommands` déjà joués + caches de dépendances. Le hash `(image, setupCommands)` sert de clé de snapshot.
- **Caches de repos** : miroirs bare-git par nœud + `git worktree`, ce qui évite un clone complet par run.

### 6.3 Harness adapters

Un harness = un agent (Claude Code, Codex, Gemini CLI, Oz, Pi, …). L'adapter traduit la config OFS vers l'outil :

- `model` / `reasoningLevel` → flags ou SDK de l'outil ;
- `auth.source: secret | environment` → injection de la clé ou des creds ambiants ;
- skills → répertoire attendu par l'outil (`.claude/skills`, etc.) ;
- MCP servers → config native de l'outil ;
- sortie → **transcript normalisé** (messages, tool calls, coûts, tokens), indispensable pour scorer et comparer les harnesses entre eux.

### 6.4 Sécurité

- Sandbox jetable par run, sans secret au repos ; secrets injectés en mémoire ou via un proxy qui ajoute les en-têtes (le modèle ne voit jamais la valeur).
- Egress par défaut fermé si la politique le dit ; journalisation des refus.
- Contenus entrants (issues, webhooks, pages web) marqués comme **non fiables** dans le contexte de l'agent ; les actions sortantes sensibles passent par des gates.
- Isolation multi-tenant stricte : namespaces / VPC par tenant, clés de chiffrement par tenant.

## 7. Evaluation plane

### 7.1 Scorers

- Après chaque run ou stage ou tâche terminé·e, tirage selon `samplingRate` (déterministe : `hash(runId, scorerName) mod 100`), ce qui donne un échantillonnage reproductible.
- Le juge tourne avec `scorerDefaults` (jamais le `model` des workers, §4), dans un runner dédié, avec le transcript, les artefacts et la rubrique.
- Sortie contrainte : un `label` parmi `labels` + justification ; `passed = score ≥ passingScore`.
- Stockage indexé par `(scorerName, scorerVersionHash, factoryVersion, worker, stage)`, ce qui permet de comparer avant et après un changement de prompt.

### 7.2 Benchmarks

- `suite × configurations × tasks × N essais` → matrice de **Trials**.
- Chaque trial = une Task normale, avec `startingRepoRefs` épinglés (SHA), les overrides de `configurations` appliqués **uniquement** aux workers listés, et le reste de la factory identique.
- `correctnessScorer` juge `successCriteria` ; on agrège qualité, coût, latence et taux de réussite, avec intervalles de confiance.
- Ressources : file dédiée à basse priorité, pour ne jamais affamer la production.

### 7.3 Boucle d'amélioration

```text
Scores ↓ → clustering des échecs → hypothèse (prompt/skill/model) → PR sur le dépôt factory
       → CI : validate + plan + benchmark ciblé → revue humaine → merge → canary → mesure
```

C'est la promesse « factory as code » : **toute amélioration est une PR mesurée**.

## 8. Versioning et déploiement des factories

- **Registry** : chaque push sur la branche suivie compile une `FactoryVersion`. Les branches et PR produisent des versions **preview** utilisables en benchmark ou en exécution manuelle.
- **Pinning** : une tâche garde sa version jusqu'au bout (un blueprint qui change en pleine gate ne casse rien).
- **Canary** : `x-ofs.rollout: { strategy: canary, percent: 10 }`. Les nouvelles tâches sont routées par hash, et les scores sont comparés automatiquement. Rollback = revenir au SHA précédent.
- **Gating CI** : une PR qui modifie `workers/implement/**` déclenche le benchmark dont la `stage`/`worker` correspond ; régression > seuil ⇒ check rouge.

## 9. Scalabilité

| Axe | Mécanisme |
|---|---|
| **Débit d'événements** | `Ofs.Ingress.Api` stateless derrière un LB ; RabbitMQ (quorum queues, routage par `tenantId/factoryId`), Kafka si le volume l'exige |
| **Nombre de tâches concurrentes** | Agrégats en snapshot dans Postgres (partitionné par tenant) ; consumers RabbitMQ stateless, scalés horizontalement |
| **Exécution** | Pools de runners autoscalés sur la profondeur de queue par pool ; warm pools ; spot/preemptible pour les benchmarks |
| **Coût LLM** | Rate limiting et budgets par tenant, factory, worker ; routage de modèles ; cache de prompts ; scorers sur petits modèles + échantillonnage |
| **Multi-tenant** | Isolation logique (ACL, clés) + physique optionnelle (cluster dédié) ; quotas ; fairness (WFQ) entre tenants dans les queues |
| **Multi-région** | Control plane par région, données résidentes (`x-ofs.residency`) ; runners au plus près des repos et des données |
| **Organisationnel** | Une factory **par équipe ou domaine**, des **packs** partagés (voir [04-metiers.md](./04-metiers.md)) et un **catalogue** interne de factories et de packs |

Ordres de grandeur visés pour une v1 « entreprise » : 10³ factories, 10⁴ tâches par jour, 10³ runs concurrents. Le goulot réel est le **coût LLM et la capacité des sandboxes**, pas le control plane.

## 10. Choix technologiques (alignés sur le projet WOW)

| Composant | Choix |
|---|---|
| Runtime (control plane, BCs) | **.NET 10 / C# 14**, ASP.NET Core, hexagonal + DDD, médiateur maison, `Result<T>` + `TranslationKey` |
| Persistance | EF Core 10 + PostgreSQL, un `DbContext` et un schéma par BC, Snapshot pattern |
| Messaging | RabbitMQ + Outbox (un dispatcher par contexte) |
| Orchestration locale / observabilité | .NET Aspire + OpenTelemetry (ServiceDefaults) |
| Spec toolchain, CLI, LSP, Run Agent | **TypeScript + Effect** (Schema, Context.Tag, Layer, TaggedError), npm workspaces + turbo |
| Front | React + Vite + `@wow/ui-library`, `@wow/i18n`, `@wow/effect-react` (ou leurs équivalents `@ofs/*`) |
| Transcripts et artefacts | Object storage S3 (MinIO en local) ; analytics ClickHouse ou TimescaleDB (déjà utilisé par WOW) |
| Sandboxes | Docker (dev) → Kubernetes + gVisor/Kata → Firecracker ; runners self-hosted en pull |
| Secrets | Vault / cloud secret managers derrière `ISecretBroker` |
| Policy | règles de domaine (Governance) + port optionnel Cedar/OPA pour les règles client |
| Tests | xUnit + FluentAssertions, fakes écrits à la main, Testcontainers, NetArchTest, Stryker.NET ; Vitest + Stryker JS côté TS |

Détails : [02 — Bounded contexts C#](./02-bounded-contexts-csharp.md), [03 — Toolchain TS/Effect](./03-toolchain-typescript-effect.md), [04 — Métiers](./04-metiers.md), [05 — Roadmap](./05-roadmap.md).

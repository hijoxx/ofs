# 05 — Liste d'implémentation (roadmap)

Chaque lot suit la barre WOW : **TDD**, ≥ 90 % de couverture, 90–95 % de score de mutation par BC ou package, tests d'architecture verts, aucune dette laissée ouverte en fin de lot. Un lot ne se termine que lorsque sa *definition of done* est remplie sur **tout** son périmètre.

## Lot 0 : Fondations du dépôt

- [ ] Squelette du monorepo : `Ofs.slnx`, `Directory.Build.props`, `Directory.Packages.props`, `.editorconfig` (repris de WOW), `ts/` en npm workspaces + turbo
- [ ] `Kernel.Shared` : extraire celui de WOW en package partagé (`Result`, `TranslationKey`, `AggregateRoot`, `IUseCase`, outbox, clock, compliance), ou le copier puis converger
- [ ] `CLAUDE.md` OFS : règles WOW + spécificités (IR = contrat unique, pas de validation de spec côté C#)
- [ ] `tests/Ofs.ArchitectureTest` (NetArchTest) + `dependency-cruiser` côté TS
- [ ] CI : build, test, Stryker (C# et JS), commitlint, husky
- [ ] Aspire AppHost : Postgres, RabbitMQ, MinIO (S3 local)

**DoD** : `dotnet test` et `npm test` verts sur un squelette vide, et règles d'architecture actives.

## Lot 1 : Toolchain de la spec (TS + Effect)

- [ ] `@ofs/spec` : vendorisation des JSON Schemas v0.1 + **suite de conformité** (`valid/`, `invalid/` avec le code d'erreur attendu), construite à partir de chaque MUST de `SPEC.md`
- [ ] `@ofs/compiler` :
  - [ ] lecture de l'arbre (sans suivre les symlinks), normalisation CRLF → LF
  - [ ] parser YAML strict (clés dupliquées) + frontmatter
  - [ ] validation Ajv 2020
  - [ ] invariants `OFS-F*`, `W*`, `R*`, `B*`, `A*`, `S*`, `K*`, `H*` (webhooks)
  - [ ] héritage §4 avec table de stratégies et provenance
  - [ ] lowering du blueprint (inline / child-run, scopes, gates)
  - [ ] émission de l'IR canonique + `irHash`
- [ ] `@ofs/ir` : Effect Schema, puis export JSON Schema, puis génération des records C#
- [ ] `@ofs/cli` : `validate`, `compile --json`, `explain`, `graph` (Mermaid), `plan --against <ref>`
- [ ] GitHub Action : `validate` + `plan` en commentaire de PR
- [ ] Exemples : portage de [`warp-factory-examples`](https://github.com/warpdotdev/warp-factory-examples) dans les fixtures

**DoD** : 100 % des exemples officiels compilent, tous les cas `invalid/` échouent avec le bon code, et l'IR est stable (même arbre ⇒ même hash).

## Lot 2 : Runtime minimal, en local et sans blueprint

- [ ] BC **FactoryCatalog** : `Factory`, `FactoryVersion`, port `IFactoryCompiler` → `NodeOfsCompilerAdapter`, `LocalDirectoryFactorySourceReader`
- [ ] BC **Orchestration** (partie 1) : `FactoryTask` + dispatch au foreman
- [ ] BC **Execution** : `Run`, `IRunnerDriver` → `DockerRunnerDriver`, `IWorkspacePreparer` (clone git)
- [ ] `@ofs/run-agent` + `harness-claude-code`, transcript normalisé → `ITranscriptStore` (MinIO)
- [ ] `Ofs.RunGateway.Api` : assignation, streaming du transcript, `complete`
- [ ] `Ofs.Control.Api` : `POST /tasks` (déclenchement manuel), `GET /tasks/{id}`, `GET /runs/{id}/transcript`
- [ ] child runs hors blueprint avec `spawnableBy` (outil MCP `factory.spawn`)

**DoD** : E2E « POST /tasks → le foreman lance un worker `implement` dans Docker → la PR est ouverte sur un faux forge → transcript consultable ».

## Lot 3 : Blueprints et gates humaines

- [ ] Agrégat `BlueprintExecution` (scopes, transitions, déviations, entrée par stage)
- [ ] Serveur MCP `factory.*` exposé au worker de scope : `enter_stage`, `complete_stage`, `transition`, `request_gate`
- [ ] BC **HumanGates** : `GateRequest`, `IGateChannel` → `WebInboxGateChannel` + `SlackGateChannel`, expiration et escalade (messages différés)
- [ ] Reprise d'une tâche après une gate (snapshot + outbox, sans moteur externe)
- [ ] Front : visualiseur de blueprint live + inbox des gates

**DoD** : le blueprint d'exemple de la spec (triage → spec ⟲ gate → implement → handoff) tourne de bout en bout, y compris le chemin « revise ».

## Lot 4 : Automations et intake

- [ ] BC **Intake** : `Ofs.Ingress.Api`, auth `token | url-token | signature`, registre `ISignatureVerifier`, déduplication par `deliveryIdHeader`
- [ ] `ITriggerProvider` : GitHub (App), Linear, Slack, webhooks custom + **manifestes d'events et de clés de filtre**
- [ ] Matcher (AND, jokers) indexé par version active ; cible `worker` ou `stage`
- [ ] `Ofs.Scheduler` : cron UTC, leader élu, politique de rattrapage
- [ ] `requiredRepos` additifs automation ∪ worker

**DoD** : une issue labellisée `factory-ready` ou un webhook Sentry signé déclenche une tâche ; un rejeu de la même livraison est ignoré.

## Lot 5 : Gouvernance et sécurité

- [ ] BC **Governance** : `RunPolicyDecision`, `ISecretBroker` (Vault), proxy injecteur de secrets, egress proxy par run (`networkPolicy`)
- [ ] `ICloudIdentityFederation` : GCP WIF, AWS AssumeRole (jetons par run)
- [ ] Budgets et quotas (`x-ofs.budget`) : coût par tâche, runs concurrents par automation
- [ ] Redaction des transcripts (réutiliser la compliance WOW : `[Pii]`, `[Secret]`)
- [ ] Audit : journal des événements consultable par tâche

**DoD** : tests d'intégration démontrant qu'un worker ne voit que ses secrets, qu'une egress interdite est bloquée et journalisée, et qu'un budget dépassé arrête le run.

## Lot 6 : Évaluation et benchmarks

- [ ] BC **Evaluation** : échantillonnage déterministe, `IJudge` (run scorer dans un runner), `Score`, `passed`
- [ ] BC **Benchmarking** : matrice `configurations × tasks × N`, épinglage SHA, `correctnessScorer`, agrégats avec IC
- [ ] File basse priorité dédiée aux trials
- [ ] Front : tendances des scorers par worker et par stage et par version ; matrice de benchmark
- [ ] GitHub Action : benchmark ciblé quand une PR touche un worker ou un stage couvert par une suite

**DoD** : une PR qui dégrade le prompt `implement` est détectée en CI par le benchmark.

## Lot 7 : Versioning avancé et scale

- [ ] Rollout canary des `FactoryVersion` (routage par hash, comparaison automatique des scores, rollback)
- [ ] `KubernetesRunnerDriver` (gVisor ou Kata) + `Ofs.PoolAutoscaler` (profondeur de queue par pool), warm pools, cache de miroirs git
- [ ] `SelfHostedPullDriver` (runners chez le client, sans port entrant)
- [ ] Multi-tenant : partitionnement par tenant, fairness des queues, quotas, clés de chiffrement par tenant
- [ ] Harnesses supplémentaires : Codex, Gemini ; runners macOS et Windows
- [ ] Observabilité : OpenTelemetry (Aspire ServiceDefaults), coût par tenant, factory et worker

**DoD** : tests de charge à 1 000 runs concurrents (fakes de harness), et canary + rollback démontrés.

## Lot 8 : Packs métier et adaptabilité

- [ ] `@ofs/packs` : format `pack.yaml`, paramètres (JSON Schema), namespace, montage de scopes, `extensionPoints`, `factory.lock`
- [ ] `ofs compile --flatten` : sortie OFS v0.1 pure (interopérabilité vérifiée par la suite de conformité)
- [ ] BC **PackRegistry** : publication, versions semver, compatibilité, « qui utilise quoi »
- [ ] Policy packs : `four-eyes`, `gdpr/pii-redaction` (règles de compilation et de runtime)
- [ ] Extensions `x-ofs` : `artifacts` typés, `outputsSchema`, réponses de gate structurées, `workspaces` non-Git (via MCP)
- [ ] Premiers packs : `dev/dotnet-hexagonal` (à partir des skills WOW), `core/intake-triage`, `support/ticket-reply`, `legal/contract-review`
- [ ] **Dogfooding** : la factory qui développe OFS est elle-même un dépôt OFS utilisant `dev/dotnet-hexagonal`

**DoD** : une deuxième équipe non-dev monte une factory fonctionnelle **uniquement** en composant des packs et du contenu, sans code.

## Lot 9 : Boucle d'amélioration

- [ ] BC **Improvement** : clustering des échecs (scores < `passingScore`), `ImprovementProposal`
- [ ] `IFactoryChangeProposer` : un worker « factory-engineer » ouvre une PR sur le dépôt factory, et la CI lance validate, plan et benchmark
- [ ] Tableau « hypothèse → PR → effet mesuré »
- [ ] Rédaction des RFC upstream (cf. [04 §9](./04-metiers.md#9-propositions-à-remonter-à-la-spec-rfc-upstream))

## Ordre et parallélisation

```mermaid
flowchart LR
  L0[Lot 0<br/>Fondations] --> L1[Lot 1<br/>Toolchain spec TS]
  L0 --> L2[Lot 2<br/>Runtime minimal]
  L2 --> L3[Lot 3<br/>Blueprints + gates]
  L2 --> L4[Lot 4<br/>Intake / automations]
  L3 --> L5[Lot 5<br/>Gouvernance]
  L3 --> L6[Lot 6<br/>Évaluation / bench]
  L5 --> L7[Lot 7<br/>Scale / canary]
  L1 --> L8[Lot 8<br/>Packs métier]
  L3 --> L8
  L6 --> L9[Lot 9<br/>Amélioration]
```

Les lots 1 (TS) et 2 (C#) avancent en parallèle : le lot 2 démarre avec un `FakeFactoryCompiler` puis bascule sur l'adapter réel dès que `compile --json` est prêt.

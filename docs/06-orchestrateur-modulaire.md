# 06 — Orchestrateur modulaire « IKEA » : briques, atelier, sources de vérité

> Idée de départ : **chaque métier, voire chaque personne, assemble son propre orchestrateur à partir de briques fournies**. Ces orchestrateurs ne stockent pas la vérité métier : ils lisent et écrivent dans des **sources de vérité intermédiaires** (Azure DevOps, l'ERP interne, …).
> Ce document traduit cette idée dans l'architecture des docs [01](./01-architecture.md) à [05](./05-roadmap.md). Il **généralise les packs** du doc [04](./04-metiers.md) : un pack devient une brique de type `step` ou `recipe`.

## 1. La métaphore, traduite dans notre modèle

| IKEA | Chez nous | Forme concrète |
|---|---|---|
| Pièces du catalogue | **Briques** | un paquet de fichiers du modèle (worker, skills, fragment de blueprint, scorer…) + un `brick.yaml` |
| Pas de vis / chevilles standard | **Modèle pivot + sockets typés** | chaque brique déclare ce qu'elle `consumes` et `produces` (`WorkItem`, `BusinessRecord`…) |
| Notice de montage | **Recette** | un blueprint complet « à trous » (*slots*) |
| Le meuble monté | **Un orchestrateur** | un flux compilé en modèle canonique (un coordinateur, son blueprint, ses workers) |
| Les murs de la maison | **Sources de vérité** | Azure DevOps, ERP interne, SharePoint… via des **briques connecteur** |
| Le magasin + l'atelier | **Catalogue + Atelier** | où l'on choisit, assemble, teste et publie |

**Un seul modèle.** Briques, flux et atelier sont décrits par notre spécification ([10](./10-specification.md)) ; un orchestrateur assemblé est compilé en modèle canonique, que le runtime exécute.

## 2. Vue d'ensemble

```mermaid
flowchart TB
  subgraph CAT["Catalogue de briques (versionné, certifié)"]
    BC1[connector/azure-devops]
    BC2[connector/erp-interne]
    BW[worker/analyste-achat]
    BS[step/triage]
    BG[gate/validation-manager]
    BR[recipe/demande-achat]
  end

  subgraph ATELIER["Atelier (assemblage)"]
    UI[Canvas visuel]
    YAML[Édition YAML]
    AS[Assistant conversationnel<br/>= worker 'assembleur']
    CHK[Vérification d'emboîtement<br/>+ politiques]
  end

  subgraph ORCHS["Flux compilés (modèle canonique)"]
    O1[Achats — équipe]
    O2[Dev — équipe produit]
    O3[Perso — Alice]
  end

  RT[Runtime Usine<br/>docs 01-03]

  subgraph SOT["Sources de vérité intermédiaires"]
    ADO[(Azure DevOps<br/>work items, repos, pipelines)]
    ERP[(ERP interne<br/>commandes, fournisseurs…)]
  end

  CAT --> ATELIER --> ORCHS --> RT
  RT <-- "événements entrants<br/>lectures / écritures" --> ADO
  RT <-- "événements entrants<br/>lectures / écritures" --> ERP
```

## 3. Principe fondamental : l'orchestrateur ne possède pas l'état métier

C'est ce qui rend le modèle « IKEA » viable. Si chaque personne monte son orchestrateur, **aucun d'eux ne doit devenir une source de vérité**. Sinon, on obtient N silos incohérents.

| État | Qui le possède | Exemples |
|---|---|---|
| **État métier** | La source de vérité (ADO, ERP) | statut d'un work item, montant d'une commande, fournisseur validé |
| **État d'exécution** | Le runtime Usine | stage courant, gate ouverte, transcript, coût, scores |
| **Lien entre les deux** | Les deux, de façon traçable | le work item porte un lien vers la tâche Usine ; la tâche Usine référence `ado:WorkItem/4521@rev12` |

Conséquences :

- on peut **démonter et remonter** un orchestrateur sans perdre de données métier ;
- un humain peut **toujours** reprendre la main directement dans ADO ou dans l'ERP ;
- deux orchestrateurs différents voient la **même** réalité ;
- l'audit métier reste celui de l'ERP ou d'ADO, et le runtime y ajoute le « qui (quel agent) a fait quoi, et pourquoi ».

## 4. Le catalogue : les types de briques

| Type | Contenu | Devient, une fois compilé |
|---|---|---|
| **connector** | accès à une source de vérité : événements entrants, outils de lecture et d'écriture, canal de gate, mapping vers le modèle pivot | déclencheurs, outils MCP de lecture et d'écriture, scopes, noms de secrets, hôtes autorisés, skills d'usage du système |
| **worker** | agent spécialisé | worker résolu `<ns>.<nom>` (instructions, harness, modèle, droits) + skills |
| **step** | fragment de processus (une ou plusieurs étapes) | scope imbriqué du `blueprint` |
| **gate** | patron de validation humaine (qui, sur quel canal, réponse attendue) | `gates` d'une étape, avec `approvers` et `answer` |
| **scorer** | contrôle qualité | scorer résolu (labels, seuil, échantillonnage, rubrique) |
| **policy** | règle imposée (4 yeux, RGPD, plafond financier) | règles de compilation + règles runtime (BC Governance) |
| **runner** | environnement d'exécution | runner résolu (OS, image, ressources, placement) |
| **recipe** | notice : un blueprint complet avec des **slots** à remplir par d'autres briques | le blueprint du flux, slots remplis |

### Manifeste d'une brique

```yaml
# bricks/connector/erp-interne/brick.yaml
usine: "0.1"
id: connector/erp-interne
version: 2.1.0
kind: connector
owner: team-erp
certification: certified
summary: Lecture et écriture des objets Achats de l'ERP interne (commandes, demandes, fournisseurs).
parameters:
  type: object
  required: [company]
  properties:
    company: { type: string, description: Code société ERP }
    writeMode: { enum: [read-only, via-gate, direct], default: via-gate }
consumes: []
produces:
  - { name: demande, entity: BusinessRecord, subtype: erp.PurchaseRequest }
  - { name: fournisseur, entity: BusinessRecord, subtype: erp.Supplier }
requires:
  secrets: [ERP_API_CLIENT]
  hosts: [erp-api.interne.example]
effects: [read, write-sor, financial]
```

Le schéma de ce manifeste est défini en Effect Schema (`@usine/bricks`, cf. §11), donc validé par la CLI et autocomplété par le LSP.

## 5. Le pas de vis : modèle pivot + sockets typés

Pour que les briques s'assemblent **sans connaître la source de vérité**, on définit un petit **modèle pivot** (anti-corruption layer au sens DDD, comme les ACL entre BCs dans WOW) :

| Entité pivot | Azure DevOps | ERP interne | Autres |
|---|---|---|---|
| `WorkItem` | Work Item (Bug, User Story, Task…) | — | Jira issue, Linear issue, ticket support |
| `BusinessRecord` | — | commande, demande d'achat, facture, article, fournisseur | Salesforce opportunity… |
| `Document` | page Wiki, fichier du repo | pièce jointe GED | SharePoint, Confluence |
| `Approval` | état / approbation (ex. `Approved`) | workflow de validation ERP | Teams approval |
| `CodeChange` | Pull Request ADO Repos | — | GitHub, GitLab |
| `Message` | commentaire de work item | note sur l'objet | Teams, Slack, e-mail |

- Chaque brique déclare des **sockets** typés (`entity` + `subtype` optionnel).
- L'atelier et le compilateur vérifient que **ça s'emboîte** : tout ce qu'une brique `consumes` doit être produit en amont ou fourni par le contexte (le déclencheur, par exemple).
- Une brique générique (`step/triage`) consomme `WorkItem`, et fonctionne donc avec ADO, Jira ou un ticket support sans modification. Une brique spécifique (`worker/analyste-achat`) consomme `erp.PurchaseRequest`, et ne s'emboîte qu'avec le connecteur ERP.

Exemple d'erreur affichée par l'atelier et par `usine validate` :

```text
USN-K101  step/validation-budget ne s'emboîte pas après step/triage :
          il attend BusinessRecord(erp.PurchaseRequest), que rien ne produit en amont.
          → Ajouter connector/erp-interne, ou choisir step/validation-budget-ado.
```

## 6. Les connecteurs de sources de vérité

### 6.1 Anatomie d'une brique connecteur

| Fonction | Rôle | Implémentation runtime |
|---|---|---|
| **Entrée** (events) | transformer les changements de la source en déclencheurs | `ITriggerProvider` (Intake) : service hooks ADO, webhooks ou polling ERP |
| **Lecture** | donner aux agents un accès en lecture **limité** | serveur MCP du connecteur (outils `ado.get_work_item`, `erp.search_supplier`…) avec filtrage des champs |
| **Écriture** | appliquer des changements métier | commandes via le port `ISourceOfTruthConnector`, **jamais** d'accès direct à la base |
| **Gate** | faire valider par un humain **dans son outil habituel** | `IGateChannel` : la gate s'ouvre comme une approbation ADO ou un workflow ERP, et la réponse revient comme événement |
| **Projection** | rendre l'avancement visible dans la source | commentaire, champ « Factory status », lien vers le run |
| **Mapping** | traduire vers et depuis le modèle pivot | ACL dans `SourceOfTruth.Infrastructure/<système>/` |
| **Skills** | apprendre aux agents les conventions du système | `SKILL.md` (ex. « états et champs obligatoires de nos work items ») |

### 6.2 Règles d'écriture (non négociables)

1. **La source de vérité gagne.** Chaque écriture porte la révision attendue (`rev` ADO, ETag ou version ERP). En cas de conflit (un humain a modifié entre-temps), on **relit** et l'agent replanifie : on n'écrase jamais.
2. **Idempotence** : clé `tâche/stage/intention`, pour qu'un retry ne crée jamais deux commandes ERP.
3. **Outbox** : l'intention d'écriture est persistée avec l'état d'exécution (même transaction), puis rejouée de façon fiable (pattern WOW).
4. **Moindre privilège par brique** : le connecteur expose des **scopes** (`erp.purchase-request:read`, `erp.purchase-request:submit`…) et chaque orchestrateur ne reçoit que ceux de ses briques.
5. **Modes d'écriture** (paramètre du connecteur) : `read-only`, puis `via-gate` (toute écriture passe par une validation humaine), puis `direct`. Les politiques imposent le mode minimal selon les `effects` (ex. `financial` ⇒ au moins `via-gate`).
6. **Mode shadow** : un orchestrateur fraîchement assemblé tourne d'abord en lecture seule. Ses écritures sont simulées et journalisées (« voici ce que j'aurais fait »).
7. **Claim** : quand plusieurs orchestrateurs réagissent au même événement (ex. un work item modifié), un seul **revendique** l'objet. Le claim est posé dans la source de vérité (champ ou tag `usine:claimed-by=achats-equipe`), ce qui évite que deux orchestrateurs travaillent sur le même objet.

### 6.3 Azure DevOps

- **Entrée** : service hooks ADO (`workitem.created`, `workitem.updated`, `git.pullrequest.*`, `build.complete`) vers `Usine.Ingress.Api`, avec authentification `token` ou `signature` selon la config du hook.
- **Clés de filtre** publiées par le manifeste du plugin : `project`, `areaPath`, `iterationPath`, `workItemType`, `state`, `tags`, `fields.<ref>`.
- **ADO, c'est aussi la forge** : ADO Repos pour le code (et pour les dépôts de flux et du catalogue), **ADO Pipelines** comme étape de vérification (un outil `ado.run_pipeline` dans une brique `step/verify-pipeline`).
- **Gate** : passage du work item dans un état d'approbation, ou approbation de PR, avec retour par service hook.
- **Projection** : commentaire de work item à chaque transition de stage, lien vers le run, champ personnalisé `Custom.UsineStatus`.

```yaml
# flux.yaml : déclencheur fourni par connector/azure-devops
triggers:
  - source: connector/azure-devops
    event: workitem.updated
    filter:
      project: Plateforme
      workItemType: Bug
      tags: { in: [usine-ready] }
```

### 6.4 ERP interne

L'ERP est souvent le cas le plus délicat (pas toujours de webhooks, API métier partielle). Il faut prévoir plusieurs stratégies d'entrée, au choix du connecteur :

| Capacité de l'ERP | Stratégie d'entrée |
|---|---|
| Webhooks ou bus d'événements | `ITriggerProvider` push (idéal) |
| Table d'événements ou outbox côté ERP | lecture incrémentale (curseur) par `Usine.Scheduler` |
| Base accessible en réplica | CDC (Debezium, par exemple) vers un bus, puis le trigger provider |
| Rien de tout ça | polling delta (`modifiedSince`) par cron, avec un état de curseur persisté |

- **Écriture** : uniquement via l'**API métier** de l'ERP, qui garde les règles de gestion et les contrôles, jamais par SQL direct. Si l'API n'existe pas, la brique `connector/erp-interne` commence en `read-only`, et les écritures passent par un humain (gate + saisie).
- **Données sensibles** : champs financiers et RH filtrés au niveau du serveur MCP du connecteur ; redaction des transcripts (compliance WOW).

### 6.5 Port C# (BC `SourceOfTruth`)

```csharp
// SourceOfTruth.Application/Ports
public interface ISourceOfTruthConnector
{
    SystemId System { get; }
    Task<Result<CanonicalEntity>> Get(CanonicalRef reference, CancellationToken ct);
    IAsyncEnumerable<CanonicalEntity> Query(EntityQuery query, CancellationToken ct);
    Task<Result<CanonicalRef>> Apply(SorCommand command, CancellationToken ct);
        // SorCommand = Ref + Change + IdempotencyKey + ExpectedRevision + Scope
    Task<Result<ClaimOutcome>> TryClaim(CanonicalRef reference, OrchestratorId claimant, CancellationToken ct);
}

// Un adapter par système, chacun avec son ACL de mapping
public sealed class AzureDevOpsConnector(IAzureDevOpsClient client, AdoMapping mapping) : ISourceOfTruthConnector { … }
public sealed class InternalErpConnector(IErpBusinessApi api, ErpMapping mapping) : ISourceOfTruthConnector { … }
```

## 7. Les notices (recettes) et leurs slots

Une recette est un blueprint complet dont certains stages sont des **slots** typés. La personne qui assemble ne choisit que des briques compatibles.

```yaml
# bricks/recipe/demande-achat/brick.yaml (extrait)
kind: recipe
consumes: [{ name: demande, entity: BusinessRecord, subtype: erp.PurchaseRequest }]
produces: [{ name: decision, entity: Approval }]
slots:
  - name: analyse
    accepts: worker
    consumes: [{ name: demande, entity: BusinessRecord, subtype: erp.PurchaseRequest }]
    produces: [{ name: avis, entity: Document }]
  - name: validation
    accepts: gate
    consumes: [{ name: avis, entity: Document }]
    produces: [{ name: decision, entity: Approval }]
```

```yaml
# orchestrateurs/achats-equipe/flux.yaml : ce que l'atelier produit
usine: "0.1"
kind: flux
name: achats-equipe
tier: team                     # personal | team | production
recipe: recipe/demande-achat@^1
bricks:
  - use: connector/erp-interne@^2
    params: { company: "FR01", writeMode: via-gate }
  - use: connector/azure-devops@^1      # pour créer une tâche IT si la demande concerne du matériel
    params: { project: "IT-Support" }
slots:
  analyse: worker/analyste-achat@^1
  validation:
    use: gate/validation-manager@^1
    params: { seuilEur: 5000, approbateurs: "@managers-achats" }
policies: [policy/quatre-yeux-financier@^1]
```

Puis `usine compile` : **flux.yaml + briques → modèle canonique** (workers résolus, blueprint abaissé, sources, politiques effectives) + `usine.lock` + `modelHash`.

Autres notices envisageables :

| Recette | Source(s) de vérité | Slots typiques |
|---|---|---|
| `recipe/bug-to-pr` | ADO (Boards + Repos + Pipelines) | triage, implémentation, revue, vérification par pipeline |
| `recipe/demande-achat` | ERP (+ ADO pour l'IT) | analyse, validation |
| `recipe/rapprochement-factures` | ERP | appariement, anomalies, validation du contrôleur |
| `recipe/reponse-ticket` | ADO ou outil support | classification, rédaction, validation si geste commercial |
| `recipe/veille-hebdo` (perso) | Document / Message | collecte, synthèse (lecture seule) |

## 8. L'atelier : qui assemble quoi, et comment

### 8.1 Rôles

| Rôle | Fait | Ne fait pas |
|---|---|---|
| **Équipe plateforme** | runtime, briques `connector`, `runner`, `policy`, modèle pivot, certification | les processus métier |
| **Fabricants de briques métier** (référents par métier) | `worker`, `step`, `gate`, `scorer`, `recipe` de leur domaine, avec leurs benchmarks | les connecteurs (ils les demandent) |
| **Assembleurs** (équipes, power users) | orchestrateurs d'équipe à partir de recettes et de briques | contourner une politique |
| **Tout le monde** | orchestrateurs **personnels** (lecture seule ou écriture via gate) | écrire directement dans l'ERP |

### 8.2 Trois façons d'assembler, un seul format

1. **Canvas visuel** (front `@usine/web`) : glisser des briques, avec emboîtement vérifié en direct (sockets).
2. **YAML** (`flux.yaml`), avec LSP et autocomplétion.
3. **Assistant conversationnel** : un flux « assembleur » qui reçoit « je veux que chaque demande d'achat > 5 k€ soit analysée puis validée par mon manager » et **propose un `flux.yaml`** en PR. La factory sert ainsi à construire des factories.

Les trois produisent le **même fichier**, versionné dans Git, et donc revu, diffé et annulable.

### 8.3 Cycle de vie d'un orchestrateur

```text
brouillon → validate (emboîtement + politiques) → preview (mode shadow, lecture seule sur la source de vérité)
         → publication tier personal → promotion team (revue par un pair) → promotion production (revue + scorers verts)
```

| Tier | Écriture dans la source de vérité | Validation pour publier | Ressources |
|---|---|---|---|
| `personal` | aucune, ou `via-gate` uniquement | automatique (validate OK) | quota personnel, runners légers |
| `team` | `via-gate` ou `direct` selon les politiques | revue par un pair | quota d'équipe |
| `production` | selon les politiques | revue du propriétaire métier + scorers et benchmarks au-dessus du seuil | pools dédiés, canary |

**Les politiques sont héritées et non retirables** : un orchestrateur personnel ne peut pas enlever `policy/quatre-yeux-financier` imposé au niveau du métier Achats.

## 9. Éviter la prolifération (le revers du « chacun son meuble »)

- **Catalogue visible** : avant d'assembler, l'atelier montre les orchestrateurs existants qui consomment le même déclencheur (« 3 orchestrateurs écoutent déjà les bugs du projet Plateforme »).
- **Claim** dans la source de vérité (§6.2) : jamais deux orchestrateurs sur le même objet.
- **Mesure** : usage, coût, scores par orchestrateur et par brique. Les orchestrateurs inactifs sont archivés automatiquement.
- **Promotion** : un orchestrateur personnel qui marche devient une recette du catalogue (bouton « proposer comme notice »).
- **Briques certifiées = briques testées** : une brique `certified` embarque des fixtures, un scorer et une suite de benchmark. Une nouvelle version doit faire au moins aussi bien que la précédente (CI du catalogue).
- **Semver + `usine.lock`** : la montée de version d'une brique arrive en PR sur chaque orchestrateur qui l'utilise (bot de mise à jour), avec `usine plan` et un benchmark.

## 10. Impact sur l'architecture (docs 01 à 05)

| Élément | Changement |
|---|---|
| BC `PackRegistry` | devient **`BrickCatalog`** : briques, versions, certification, dépendances, statistiques d'usage |
| Nouveau BC **`SourceOfTruth`** | connecteurs, modèle pivot (ACL), claims, intentions d'écriture (outbox), modes `read-only`, `via-gate` et `direct`, shadow |
| Nouveau BC **`Workshop`** (Atelier) | `Assembly` (brouillon → publié), tiers, promotions, propriétaires ; il génère les PR vers les dépôts d'orchestrateurs |
| `Intake` | un événement peut matcher **N orchestrateurs** : fan-out puis claim |
| `HumanGates` | nouveaux canaux : approbation ADO, workflow ERP, Teams |
| `Governance` | scopes par brique, effets (`financial`, `write-sor`) → mode d'écriture minimal imposé |
| Compilateur TS | étape de **composition des briques** avant la validation (vérification des sockets, des slots et des politiques) ; package `@usine/bricks` |
| Scale | beaucoup de **petits** orchestrateurs : modèle canonique en cache par `modelHash`, pools de runners mutualisés, foreman léger (petit modèle) pour les recettes simples |

## 11. Contrat TS des briques (`@usine/bricks`)

Vérifié avec `tsc --strict` contre `effect@3.22`.

```ts
// @usine/bricks — manifeste d'une brique + modèle pivot + port connecteur (côté TS)
import { Context, Data, Effect, Schema, Stream } from "effect"

// ---------- Types d'entités pivot : le "pas de vis" commun entre briques ----------
export const EntityType = Schema.Literal(
  "WorkItem",        // ADO work item, Jira issue, Linear issue, ticket…
  "Document",        // spec, contrat, procédure, rapport
  "BusinessRecord",  // objet ERP : commande, facture, article, fournisseur…
  "Approval",        // décision humaine tracée
  "CodeChange",      // PR / commit
  "Message",         // Slack / Teams / e-mail
)
export type EntityType = typeof EntityType.Type

/** Port typé d'une brique : ce qu'elle consomme / produit. `subtype` affine (ex. "erp.PurchaseOrder"). */
export const Socket = Schema.Struct({
  name: Schema.NonEmptyString,
  entity: EntityType,
  subtype: Schema.optional(Schema.String),
  cardinality: Schema.optionalWith(Schema.Literal("one", "many"), { default: () => "one" as const }),
})

export const BrickKind = Schema.Literal(
  "connector",  // source de vérité : triggers + outils MCP + écriture + canal de gate
  "worker",     // agent spécialisé (worker.md + skills)
  "step",       // fragment de blueprint (scope imbriqué)
  "gate",       // patron de validation humaine
  "scorer",     // évaluation
  "policy",     // règle de gouvernance
  "runner",     // environnement d'exécution
  "recipe",     // "notice IKEA" : assemblage complet à trous
)

export const Certification = Schema.Literal("experimental", "team", "certified")

export const BrickManifest = Schema.Struct({
  usine: Schema.Literal("0.1"),
  id: Schema.String.pipe(Schema.pattern(/^[a-z0-9-]+\/[a-z0-9-]+$/)), // "<domaine>/<nom>"
  version: Schema.String,                                            // semver
  kind: BrickKind,
  owner: Schema.NonEmptyString,                                      // équipe responsable
  certification: Certification,
  summary: Schema.NonEmptyString,
  parameters: Schema.optional(Schema.Unknown),                       // JSON Schema
  consumes: Schema.Array(Socket),
  produces: Schema.Array(Socket),
  requires: Schema.Struct({
    bricks: Schema.optionalWith(Schema.Array(Schema.String), { default: () => [] }), // ex. ["connector/azure-devops@^1"]
    secrets: Schema.optionalWith(Schema.Array(Schema.String), { default: () => [] }),
    hosts: Schema.optionalWith(Schema.Array(Schema.String), { default: () => [] }),  // → networkPolicy.allowedHosts
  }),
  effects: Schema.optionalWith(
    Schema.Array(Schema.Literal("read", "write-sor", "external-send", "prod-change", "financial")),
    { default: () => [] },
  ),
  slots: Schema.optionalWith(Schema.Array(Schema.Struct({                // pour kind = recipe
    name: Schema.NonEmptyString,
    accepts: BrickKind,
    consumes: Schema.Array(Socket),
    produces: Schema.Array(Socket),
  })), { default: () => [] }),
})
export type BrickManifest = typeof BrickManifest.Type

// ---------- Vérification d'emboîtement (le "ça rentre / ça rentre pas") ----------
export class SocketMismatch extends Data.TaggedError("SocketMismatch")<{
  readonly from: string; readonly to: string; readonly missing: ReadonlyArray<string>
}> {}

const key = (s: typeof Socket.Type) => s.subtype ?? s.entity

/** b peut suivre a si tout ce que b consomme est produit par a (ou déjà dans le contexte). */
export const fits = (
  a: BrickManifest, b: BrickManifest, context: ReadonlyArray<typeof Socket.Type> = [],
): Effect.Effect<void, SocketMismatch> => {
  const available = new Set([...a.produces, ...context].flatMap((s) => [key(s), s.entity]))
  const missing = b.consumes.map(key).filter((k) => !available.has(k))
  return missing.length === 0
    ? Effect.void
    : Effect.fail(new SocketMismatch({ from: a.id, to: b.id, missing }))
}

// ---------- Port connecteur côté agent (exposé en outils MCP dans la sandbox) ----------
export interface CanonicalRef { readonly system: string; readonly entity: EntityType; readonly id: string; readonly revision?: string }

export class ConnectorError extends Data.TaggedError("ConnectorError")<{
  readonly system: string
  readonly reason: "not-found" | "forbidden" | "conflict" | "unavailable" | "invalid"
  readonly detail: string
}> {}

export class SourceOfTruth extends Context.Tag("@usine/bricks/SourceOfTruth")<SourceOfTruth, {
  readonly system: string                                              // "azure-devops", "erp-interne"
  readonly get: (ref: CanonicalRef) => Effect.Effect<unknown, ConnectorError>
  readonly query: (entity: EntityType, filter: Record<string, unknown>) => Stream.Stream<unknown, ConnectorError>
  /** Écriture : toujours avec clé d'idempotence + révision attendue (concurrence optimiste). */
  readonly apply: (cmd: {
    readonly ref: CanonicalRef
    readonly change: Record<string, unknown>
    readonly idempotencyKey: string
    readonly expectedRevision?: string
  }) => Effect.Effect<CanonicalRef, ConnectorError>
}>() {}
```

## 12. Ajouts à la roadmap

Les lots 8 (packs) et 4 (intake) du doc [05](./05-roadmap.md) se précisent ainsi :

- **Lot 4 bis : connecteur Azure DevOps** : service hooks, filtres, serveur MCP de lecture, écriture avec `rev`, claim par tag, gate par état, projection par commentaire. C'est le premier connecteur, car ADO sert à la fois de forge et de board, ce qui permet de valider tout le modèle.
- **Lot 8 (refondu) : briques + atelier** : `@usine/bricks`, modèle pivot v1 (`WorkItem`, `Document`, `Approval`, `CodeChange`, `Message`), compilation flux + briques → modèle canonique, BC `BrickCatalog` et `Workshop`, canvas, tiers et promotions, mode shadow.
- **Lot 8 bis : connecteur ERP** : selon les capacités réelles de l'ERP (§6.4), en commençant en `read-only`, puis `via-gate` ; `BusinessRecord` et les sous-types Achats.
- **Lot 9** : assistant d'assemblage conversationnel.

## 13. Questions à trancher avec ton lead

1. **ERP** : existe-t-il une API métier (REST, SOAP, autre) ? Des événements ou une table d'outbox ? Cela détermine la stratégie d'entrée et la possibilité d'écrire.
2. **Azure DevOps** : Services (cloud) ou Server (on-prem) ? Cela change l'auth, les service hooks et l'accessibilité réseau des runners (runners self-hosted à prévoir).
3. **Orchestrateurs personnels** : autorise-t-on l'écriture (via gate) dès le tier `personal`, ou lecture seule uniquement ?
4. **Certification** : qui valide une brique métier ? Le référent métier seul, ou avec l'équipe plateforme ?
5. **Modèle pivot** : on le garde volontairement petit (6 entités). Les sous-types (`erp.PurchaseRequest`…) sont-ils gérés par l'équipe plateforme ou par chaque métier ?

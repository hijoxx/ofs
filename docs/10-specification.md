# 10 — Spécification du modèle Usine (v0.1)

> **Usine** est un nom de travail : il se remplace partout en une commande.
> Ce document est **la** référence du format et du modèle. Le compilateur, le runtime, l'atelier et la CLI l'implémentent ; aucun autre format ne fait foi.
> Il s'inspire de l'[Open Factory Spec](https://github.com/warpdotdev/open-factory-spec) (bonnes idées reprises : §11), **sans en dépendre** (décision [D-001](./00-decisions.md)).

Les mots **DOIT**, **NE DOIT PAS**, **DEVRAIT** et **PEUT** ont le sens normatif habituel.

## 1. Principes

1. **Tout est fichier, tout est versionné** : flux et briques vivent dans des dépôts Git (ADO Repos), sont revus en PR et versionnés.
2. **Ce qui est fait ≠ où c'est exécuté** : un flux décrit le travail ; le placement (poste, pool, cloud) et le fournisseur (modèle, harness) sont des choix de configuration interchangeables.
3. **La vérité métier reste dans les sources de vérité** (ADO, ERP…) : un flux ne stocke pas d'état métier.
4. **Compilé avant d'être exécuté** : le runtime n'exécute que le **modèle canonique** compilé, immuable et identifié par un hash. Il ne lit jamais de YAML.
5. **Cœur strict, extensions préfixées** : toute clé inconnue est une erreur, sauf les clés commençant par `x-` (expérimentations locales, ignorées par le runtime).
6. **Aucun nom d'éditeur dans le cœur du modèle** : les noms de fournisseurs (`claude-code`, `azure-devops`…) n'apparaissent que comme **valeurs** de champs qui sélectionnent un adapter, jamais comme clés ou concepts (cf. [11](./11-agnosticisme.md)).

## 2. Glossaire

| Concept | Définition |
|---|---|
| **Flux** | Un orchestrateur : l'assemblage de briques qui traite un type de travail, du déclencheur au résultat. Appartient à une personne (`personal`) ou à une équipe (`team`, `production`). |
| **Brique** | Unité réutilisable et versionnée du catalogue. 10 types : `source`, `connector`, `tool`, `worker`, `step`, `gate`, `scorer`, `policy`, `runner`, `recipe`. |
| **Recette** | Brique `recipe` : un blueprint complet avec des **slots** typés à remplir par d'autres briques (la « notice »). |
| **Blueprint** | Le graphe de travail : étapes, transitions, gates, scopes imbriqués. |
| **Étape** (stage) | Station du blueprint, confiée à un worker. |
| **Scope** | Groupe d'étapes imbriqué, piloté par un worker ; unité de composition. |
| **Transition** | Arête entre étapes, avec une condition en **langage naturel** évaluée par le worker du scope. |
| **Gate** | Point de validation humaine attaché à une étape. |
| **Worker** | Agent : instructions (Markdown) + harness + modèle + runner + droits. |
| **Socket** | Entrée (`consumes`) ou sortie (`produces`) typée d'une brique, sur une **entité pivot**. |
| **Entité pivot** | Type commun d'échange : `WorkItem`, `BusinessRecord`, `Document`, `Approval`, `CodeChange`, `Message`, `Artifact`, `Signal`. |
| **Artefact** | Sortie lourde et typée (vidéo, document, timeline…), stockée hors transcript, avec lignée et versions. |
| **Politique** | Règle imposée (compilation + exécution), héritée et non retirable par les niveaux inférieurs. |
| **Version** | Un flux compilé à un commit donné : modèle canonique + `modelHash`. Immuable. |
| **Tâche / Run** | Exécution : une tâche (unité logique) se compose de runs (sessions d'agent). |

## 3. Dépôts et arborescence

### 3.1 Dépôt catalogue (un par organisation, ou par métier)

```text
catalogue/
├── usine-catalog.yaml                  # nom, propriétaires, politiques par métier
├── briques/<type>/<nom>/
│   ├── brick.yaml                      # REQUIS : en-tête commun + section du type
│   ├── worker.md                       # type worker
│   ├── scope.yaml                      # type step / recipe (fragment de blueprint)
│   ├── stages/<étape>.md               # prompts d'étapes référencés
│   ├── skills/<skill>/SKILL.md         # format Agent Skills
│   ├── rubric.md                       # type scorer
│   ├── tests/                          # fixtures, cas de validation
│   └── benchmarks/<suite>/{suite.yaml,tasks/*.yaml}
└── metiers/<métier>/policies.yaml      # politiques imposées à tous les flux du métier
```

Identité d'une brique : `<type>/<nom>` (dérivée du chemin), plus une **version semver** publiée (tag Git `<type>/<nom>@<version>`, paquet Azure Artifacts).

### 3.2 Dépôt d'un flux (un par flux, ou un par équipe)

```text
flux/<nom>/
├── flux.yaml                           # REQUIS : l'assemblage
├── usine.lock                          # versions résolues et hash de chaque brique (généré)
├── workers/<nom>/worker.md             # PEUT : workers locaux ou surcharges
├── skills/<skill>/SKILL.md             # PEUT : skills propres au flux
├── stages/<étape>.md                   # PEUT : prompts locaux
└── benchmarks/<suite>/…                # PEUT : benchmarks propres au flux
```

Un fichier local **ombre** le fichier d'une brique au même chemin namespacé, uniquement sur un **point d'extension** déclaré par la brique (§6.3).

## 4. Formats de fichiers

- **YAML** : UTF-8, un seul mapping par document ; les **clés dupliquées DOIVENT être rejetées**.
- **Markdown à en-tête** (`worker.md`, `rubric.md`, prompts) : bloc YAML entre deux lignes `---`, suivi du corps brut (non interprété comme AST). En-tête vide = `{}`. Fins de ligne normalisées en `LF`.
- Les liens symboliques NE DOIVENT PAS être suivis.
- Chaque fichier racine porte sa version de format : `usine: "0.1"`.

## 5. Formats principaux

### 5.1 `flux.yaml`

```yaml
usine: "0.1"
kind: flux
name: formation-alice
owner: alice.martin                  # identité (Entra ID) ; ou équipe
tier: personal                       # personal | team | production
lifetime: persistent                 # persistent | once (tâche ponctuelle : compilée, exécutée une fois, gardée pour l'audit)
origin:                              # d'où vient le flux (audit, amélioration de l'assistant)
  type: prompt                       # prompt | atelier | yaml
  text: "Chaque fois qu'on me demande un tuto dans Teams, …"
views:                               # présentation du suivi, sans effet sur l'exécution
  default: inbox                     # inbox | kanban | blueprint | list | teams-only
  teams: notifications               # none | notifications | gates
description: Vidéos de démo à partir des demandes Teams, publiées dans le LMS.

defaults:                            # hérités par tous les workers du flux (§7)
  model: { provider: anthropic, id: claude-sonnet-4-6 }
  harness: { type: claude-code }     # valeur = sélection d'adapter
  runner: poste-proprietaire
  placement: owner-workstation       # owner-workstation | team-pool | always-on | cloud

recipe: recipe/module-video@^1       # OU un blueprint inline (§5.3)
bricks:
  - use: source/teams@^1
  - use: connector/lms@^1
    params: { writeMode: via-gate }
  - use: tool/playwright-recorder@^1
    params: { targetHost: erp-recette.interne }
slots:
  plan: worker/ingenieur-pedagogique@^1
  relecture:
    use: gate/relecture-artefact@^1
    params: { approvers: [alice.martin] }
policies: [policy/rgpd-pii@^1]       # s'ajoutent à celles du métier (jamais en retirent)
x-notes: "expérimentation : quiz désactivé"   # extension libre, ignorée
```

### 5.2 `brick.yaml` : en-tête commun

```yaml
usine: "0.1"
kind: brick
id: connector/erp-interne            # DOIT égaler <type>/<nom> du chemin
version: 2.1.0
type: connector
owner: team-erp
certification: certified             # experimental | team | certified
summary: Lecture et écriture des objets Achats de l'ERP interne.
parameters: { …JSON Schema… }
consumes: [ { name, entity, subtype?, cardinality? } ]
produces: [ … ]
requires: { bricks: [], secrets: [ERP_API_CLIENT], hosts: [erp-api.interne] }
effects: [read, write-sor, financial] # read | write-sor | external-send | prod-change | financial
extensionPoints: [ … ]               # seuls chemins surchargeables par un flux
<section du type>: { … }             # §5.4
```

### 5.3 Blueprint (dans `scope.yaml` d'une recette ou d'une étape, ou inline dans `flux.yaml`)

```yaml
blueprint:
  worker: coordinateur               # worker qui pilote le scope racine
  start: { to: triage }
  stages:
    triage:
      worker: triage
      prompt: { file: stages/triage.md }
      outputs: { schema: { … } }     # contrat de sortie typé (OPTIONNEL, sinon texte)
      to:
        - { stage: montage, when: "La demande est claire et le plan est validé." }
        - { stage: end, when: "Ce n'est pas une demande de formation." }
    montage:
      slot: montage                  # étape fournie par une brique de slot
      to: relecture
    relecture:
      worker: coordinateur
      gates:
        relecture:
          when: "Toujours."
          prompt: "Relire la démo."
          answer: { enum: [approved, revise], requireComment: false }
          approvers: "{{ params.approvers }}"
          channel: [teams, web]              # teams | web | ado-pr-review | ado-workitem (D-011)
      to:
        - { stage: montage, when: "La gate a répondu « revise »." }
        - { stage: end, when: "La gate a répondu « approved »." }
```

### 5.4 Sections par type de brique

| Type | Section | Contenu principal |
|---|---|---|
| `source` | `source:` | `family`, `reception` (push / pull / subscription + auth), `normalize` (expressions CEL), `events` (et clés de filtre), `aggregation`, `correlation`, `trust` (doc 07) |
| `connector` | `connector:` | `system`, `entities` (mapping pivot), `scopes` (lecture / écriture), `writeModes`, `claim`, `gateChannel`, `projection` (doc 06) |
| `tool` | `tool:` | `level` (cli / mcp / scripting / computer-use / human-handoff), `interface`, `runnerRequirements`, `fallback` (doc 08) |
| `worker` | (fichier `worker.md`) | en-tête : `model`, `harness`, `runner`, `secrets`, `tools`, `networkPolicy` ; corps : instructions |
| `step` | (fichier `scope.yaml`) | un scope de blueprint montable |
| `gate` | `gate:` | `answer`, `approvers`, `channel`, `expiry`, `escalation` |
| `scorer` | `scorer:` + `rubric.md` | `targets` (worker / étape / tâche), `labels` (≥ 2, avec `score`), `passingScore`, `samplingRate` |
| `policy` | `policy:` | règles `compile` et `runtime` (doc 04 §7) |
| `runner` | `runner:` | `os`, `arch`, `image`, `shape`, `setup`, `capabilities`, `placement` |
| `recipe` | `recipe:` + `scope.yaml` | `slots` typés (`accepts`, `consumes`, `produces`) + blueprint |

## 6. Composition

1. **Résolution** : chaque `use:` est résolu dans le catalogue selon semver ; le résultat est figé dans `usine.lock` (version + hash).
2. **Espace de noms** : ce qu'une brique apporte est préfixé par son alias (`legal.redliner`). Les noms d'étapes DOIVENT être uniques dans tout le blueprint résolu.
3. **Surcharges** : uniquement sur les `extensionPoints` déclarés ; sinon erreur `USN-P020`.
4. **Montage** : un `slot:` est remplacé par le scope de la brique ; les invariants du blueprint (§8) sont vérifiés **après** montage.
5. **Emboîtement** : toute entrée (`consumes`) d'une brique DOIT être produite en amont ou fournie par le déclencheur (`USN-K101`).
6. **Politiques** : celles du métier, puis celles du flux, s'additionnent ; aucune ne peut être retirée par un niveau inférieur.

## 7. Héritage des réglages

Chaîne : catalogue (défauts du métier) → `flux.yaml` `defaults` → brique `worker` → surcharge locale du flux.

| Champ | Règle |
|---|---|
| `model`, `runner`, `placement`, `networkPolicy`, `harness.type` | omis ou `null` ⇒ hérite |
| `harness.reasoningLevel`, `harness.auth` | omis ⇒ hérite ; `null` ⇒ **efface** |
| `secrets`, `tools` (MCP) | déclaré ⇒ **remplace** ; `[]` / `{}` ⇒ vide |
| `requiredRepos`, `workspaces` | **additifs** (déclencheur ∪ worker) |
| skills | **ombrage par nom** : flux > brique > catalogue |
| politiques | **additives**, jamais retirables |

Chaque valeur compilée garde sa **provenance** (fichier et champ d'origine), affichée par `usine explain`.

## 8. Invariants (extrait, codes stables)

| Code | Règle |
|---|---|
| `USN-F001` | `flux.yaml` déclare `usine`, `kind: flux`, `name`, `owner`, `tier` |
| `USN-F002` | `tier: personal` ⇒ aucun mode d'écriture `direct` vers une source de vérité |
| `USN-F003` | `lifetime: once` ⇒ aucun déclencheur permanent ; la version éphémère est conservée dans l'historique d'audit |
| `USN-F004` | `origin.type: prompt` ⇒ `origin.text` présent (demande d'origine conservée) |
| `USN-W001` | chaque scope a exactement un worker pilote ; un worker ne pilote pas un scope qui le contient (acyclicité) |
| `USN-B001` | noms d'étapes uniques, non vides, sans `/`, différents de `start` et `end` |
| `USN-B002` | `end` atteignable depuis `start` dans chaque scope |
| `USN-B003` | une arête `to` cible une étape sœur ou `end` ; les arêtes conditionnelles sont évaluées dans l'ordre |
| `USN-B004` | un `prompt.file` existe et reste dans la racine du dépôt |
| `USN-G001` | une gate déclare `prompt`, `answer` et au moins un approbateur |
| `USN-K101` | emboîtement des sockets respecté (§6.5) |
| `USN-P020` | surcharge hors point d'extension |
| `USN-S001` | scorer : ≥ 2 labels uniques, au moins un ≥ et un < `passingScore` ; `samplingRate` ∈ [0, 100] |
| `USN-T010` | les `runnerRequirements` des outils d'un worker sont satisfaits par son runner |
| `USN-X001` | aucun secret en clair ; seulement des **noms** de secrets |
| `USN-K201` | benchmark : chaque tâche épinglée sur un commit (SHA de 40 caractères hexadécimaux) |

La liste complète vit dans le code (une règle = un fichier, avec ses fixtures `valid/` et `invalid/`).

## 9. Sémantique d'exécution du blueprint

- Le **worker du scope** pilote l'exécution. Une étape confiée au **même** worker s'exécute **dans sa session** ; à un **autre** worker, en **run enfant** qui reçoit les entrées et rend les sorties.
- Les **transitions** sont choisies par le worker du scope parmi les arêtes sortantes, à partir des conditions en langage naturel. Le runtime **contraint** (seules les arêtes déclarées sont légales) et **journalise** (raison citée).
- Une **déviation** (arête non déclarée) est soumise à la politique du flux : `allow`, `warn` (journalisée) ou `deny`.
- Une **gate** suspend l'étape jusqu'à une réponse conforme à `answer` ; les arêtes suivantes peuvent tester la réponse.
- **Canaux de gate ADO** (D-011) : avec `ado-pr-review`, la gate correspond au vote des approbateurs sur la PR liée à l'étape (relecteurs obligatoires, votes réinitialisés à chaque push) : « Approuvé » vaut `approved` pour **la révision votée**, « Attend l'auteur » vaut `revise`. Avec `ado-workitem`, la gate est un work item « Validation » assigné à l'approbateur, dont l'état porte la réponse. Dans les deux cas l'état vit dans ADO : la gate survit à l'arrêt du poste qui l'a ouverte, et les minuteurs (relance, expiration, escalade) sont portés par un nœud toujours allumé.
- Un scope imbriqué rend la main au scope parent en atteignant `end`.
- Une étape non reliée à `start` PEUT être la cible directe d'un déclencheur ou d'un benchmark.

## 10. Modèle canonique compilé

`usine compile` : `flux.yaml` + briques (`usine.lock`) → **modèle canonique** JSON (clés triées) → `modelHash = sha256`. Il contient les workers résolus (avec provenance), le blueprint abaissé (mode en ligne / run enfant précalculé), les sources, connecteurs, outils, politiques effectives, scorers et benchmarks. C'est le **seul** contrat entre la toolchain (TS) et le runtime (C#) : défini en Effect Schema, exporté en JSON Schema, généré en C#.

## 11. Ce que nous reprenons d'OFS, et la correspondance

Repris : prompts en Markdown à en-tête YAML, identité par chemin, cœur strict + extensions `x-`, héritage explicite, transitions en langage naturel + gates, scopes imbriqués, secrets par nom, scorers à labels avec seuil, benchmarks épinglés sur commit.

Correspondance (pour la veille, si un adapter devait un jour exister) :

| Usine | Open Factory Spec v0.1 |
|---|---|
| `flux.yaml` + briques | `factory.yaml` + arborescence |
| `defaults` | `workerDefaults` |
| brique `worker` / `worker.md` | `workers/<nom>/worker.md` |
| blueprint, étapes, gates, scopes | `blueprint` (mêmes notions) |
| brique `source` | `automations/` + `webhooks/` |
| brique `runner` | `runners/<nom>.yaml` |
| brique `scorer` | `scorers/<slug>/scorer.md` |
| benchmarks | `benchmarks/<suite>/` |
| worker pilote du scope racine | `foreman` |
| connector, tool, gate, policy, recipe, sockets, artefacts, tiers | — (pas d'équivalent) |

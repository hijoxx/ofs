# 04 — Rendre la factory adaptable par métier (packs, overlays, plugins)

> Les « packs » de ce document sont généralisés en **briques** dans [06 — Orchestrateur modulaire](./06-orchestrateur-modulaire.md) : un pack correspond à une brique `step` ou `recipe`.

## 1. Le constat

OFS v0.1 est **orienté logiciel** dans quelques champs : `repositories` est obligatoire, `codeForges`, l'énumération `workerRole` (`triage | spec | implement | review | verify`), et les exemples de sorties (« URL de PR »). En revanche, **toutes les abstractions de fond sont génériques** :

| Abstraction OFS | Générique ? | Commentaire |
|---|---|---|
| Worker (prompt + harness + sandbox + droits) | ✅ | un juriste IA ou un analyste financier IA reste un worker |
| Skill (`SKILL.md`) | ✅ | procédures métier, checklists, playbooks |
| Blueprint (stages, transitions NL, gates) | ✅ | n'importe quel processus métier avec validation humaine |
| Automation (événement / webhook / cron) | ✅ | Zendesk, Salesforce, DocuSign, SAP, … via webhooks ou providers |
| Runner | ✅ | `computerUse` pour piloter des SaaS sans API |
| Scorer (LLM-as-a-judge) | ✅ | rubrique métier (conformité juridique, ton de marque, exactitude comptable) |
| Benchmark (tâches rejouables épinglées) | ⚠️ | épinglé sur des **SHA Git**, donc il faut versionner les entrées métier dans Git |
| `repositories` / `codeForges` | ⚠️ | spécifique au code, à généraliser (voir §5) |

**Principe : on ne forke jamais la spec.** Toute la variabilité passe par **cinq leviers**, du moins coûteux au plus coûteux :

1. **Contenu** : prompts, skills, rubriques. C'est du Markdown, ça ne demande aucun code.
2. **Packs métier** : des briques réutilisables (workers, skills, stages, scorers, …) composées par le compilateur.
3. **Paramètres** : un pack s'instancie avec des valeurs (groupe d'approbateurs, seuils, langue, juridiction).
4. **Politiques** : règles de gouvernance par métier (RGPD, SOX, HDS), vérifiées à la compilation et au runtime.
5. **Plugins runtime** : nouveaux providers d'événements, canaux de gate, types d'artefacts, harnesses, runners. C'est du code, derrière les **ports** définis en [02](./02-bounded-contexts-csharp.md) et [03](./03-toolchain-typescript-effect.md).

## 2. Modèle en couches

```text
┌────────────────────────────────────────────────────────────┐
│ 5. Overlay d'environnement / d'équipe  (staging, team-emea) │  ← paramètres, modèles, budgets
├────────────────────────────────────────────────────────────┤
│ 4. Factory de l'organisation           (factory.yaml + …)   │  ← assemble packs + contenu local
├────────────────────────────────────────────────────────────┤
│ 3. Packs métier                        (legal, support, …)  │  ← workers, skills, scopes, scorers
├────────────────────────────────────────────────────────────┤
│ 2. Extensions plateforme  x-ofs.*      (packs, artefacts,   │  ← sémantique ajoutée, namespacée
│                                         budgets, gates typées)│
├────────────────────────────────────────────────────────────┤
│ 1. Open Factory Spec v0.1              (strict, inchangée)  │
└────────────────────────────────────────────────────────────┘
          ▼ compilation (@ofs/compiler + @ofs/packs)
   Arbre OFS v0.1 pur (« flatten ») + Factory IR
```

**Garantie d'interopérabilité** : `ofs compile --flatten` produit un arbre **100 % conforme OFS v0.1** (les `x-ofs` restent en extensions, comme la spec l'autorise). On peut donc exécuter une factory composée sur notre runtime **ou** sur un autre runtime compatible (Warp Factories, par exemple).

## 3. Format d'un pack

```text
packs/legal-contract-review/
├── pack.yaml
├── workers/
│   ├── contract-analyst/worker.md
│   └── redliner/worker.md
├── skills/
│   ├── clause-taxonomy/SKILL.md
│   └── playbook-nda/SKILL.md
├── stages/
│   ├── analyse.md
│   └── redline.md
├── scopes/
│   └── contract-review.yaml        # fragment de blueprint = un scope imbriqué
├── scorers/
│   └── clause-coverage/scorer.md
├── automations/
│   └── docusign-envelope/automation.md   # template, activable par paramètre
└── benchmarks/
    └── nda-bench/{suite.yaml,tasks/*.yaml}
```

```yaml
# pack.yaml
x-ofs-pack: "1"
name: legal/contract-review
version: 1.3.0
description: Analyse et redline de contrats selon le playbook juridique de l'entreprise.
compatibility:
  specVersion: "0.1"
  irVersion: "1"
parameters:                          # JSON Schema : validé à la compilation, autocomplété par le LSP
  type: object
  required: [approverGroup, jurisdiction]
  properties:
    approverGroup: { type: string }
    jurisdiction:  { enum: [FR, EU, US-DE, UK] }
    autoApproveBelowEur: { type: number, default: 0 }
    analystModel: { type: string, default: claude-opus-4-6 }
requires:
  secrets: [DOCUSIGN_TOKEN]           # noms seulement
  integrations: [docusign]
  mcpServers: [contracts-repository]
provides:
  scopes: [contract-review]           # montable comme stage imbriqué
  workers: [contract-analyst, redliner]
  scorers: [clause-coverage]
extensionPoints:                      # seuls endroits surchargeables par la factory hôte
  - workers.contract-analyst.instructions.append
  - skills.*                          # ajouter / ombrer des skills
  - scopes.contract-review.gates.legal_signoff.approvers
policies:
  - gdpr/pii-redaction
  - four-eyes/external-send
```

Les fichiers du pack sont des fichiers **OFS standards** dans lesquels on peut interpoler `{{ params.x }}`, mais uniquement dans les valeurs (jamais dans les clés), ce qui préserve la validation par schéma.

## 4. Utilisation dans une factory

```yaml
# factory.yaml (organisation)
schemaVersion: "0.1"
name: acme-legal-ops
repositories:
  - owner: acme-legal
    name: contracts              # les contrats versionnés dans Git (cf. §5)
workerDefaults:
  model: claude-sonnet-4-6
  runner: linux-light

x-ofs:
  packs:
    - use: legal/contract-review@^1.3
      as: legal                  # préfixe de namespace : workers → legal.contract-analyst, etc.
      params:
        approverGroup: "@legal-team"
        jurisdiction: FR
        autoApproveBelowEur: 5000
    - use: core/intake-triage@^2
      as: intake

blueprint:
  worker: foreman
  start: { to: triage }
  stages:
    triage:
      worker: intake.triager
      prompt: { file: stages/triage.md }
      to:
        - stage: contract_review
          when: La demande concerne un contrat à analyser ou à négocier.
        - stage: handoff
          when: Simple question juridique, répondre directement.
    contract_review:
      x-ofs-mount: legal/contract-review   # scope imbriqué fourni par le pack
      to: handoff
    handoff:
      worker: foreman
      prompt: Répondre au demandeur avec la synthèse et le lien vers le redline.
      to: end
```

### Règles de composition (déterministes, faites par le compilateur)

1. **Namespace** : tout ce qu'un pack fournit est préfixé (`legal.contract-analyst`). Les noms de stages restent globalement uniques (§5.3), avec une erreur `OFS-P010` en cas de collision.
2. **Montage** : un `x-ofs-mount` est remplacé par le scope du pack (`worker`, `start`, `stages`). Les scopes imbriqués de la spec sont **l'unité de composition naturelle**, et les invariants (acyclicité, `end` atteignable) sont revérifiés **après** montage.
3. **Surcharges** : uniquement sur les `extensionPoints` déclarés (`OFS-P020` sinon). Un fichier local du même chemin namespacé **ombre** celui du pack (même logique que la précédence des skills).
4. **Héritage** : les workers du pack héritent de `workerDefaults` de la factory hôte, exactement comme les workers locaux (§4).
5. **Lockfile** : `factory.lock` fige les versions résolues et le hash de chaque pack, ce qui rend les builds reproductibles et les mises à jour de pack visibles en PR (`ofs plan` montre le diff).
6. **Politiques** : chaque politique référencée est une règle de compilation et de runtime (voir §7).

## 5. Généraliser les concepts « code » sans casser la spec

| Concept OFS | Lecture logicielle | Lecture générique | Mécanisme |
|---|---|---|---|
| `repositories` | dépôts de code | **espaces de travail versionnés** | Stratégie recommandée : **docs-as-code**, c'est-à-dire mettre les entrées métier (contrats, briefs, procédures, datasets d'échantillon) dans des dépôts Git. On garde ainsi versioning, revue, épinglage SHA pour les benchmarks, et diff. Pour les sources non-Git : `x-ofs.workspaces` (Drive, SharePoint, Notion, S3, CRM), montés via MCP et matérialisés en snapshot pour les benchmarks. |
| PR (sortie typique) | URL de PR | **artefact typé** | `x-ofs.artifacts` : `type` (`pull-request`, `document`, `redline`, `report`, `ticket-reply`, `campaign`), plus un contrat (JSON Schema) que `factory.complete_stage` vérifie |
| `outputs` / `inputs` de stage | texte libre | **contrat de données** | `x-ofs.outputsSchema` optionnel ; le texte libre reste la valeur par défaut (conforme spec) |
| `workerRole` | triage / spec / implement / review / verify | **taxonomie par métier** | `workerRole: custom` + `x-ofs.role: legal.redliner`, pour l'analytics par rôle |
| gates `outputs` | « approved / revise » | **décision structurée** | `x-ofs.answer: { enum: [approved, revise, reject], requireComment: true }` et `x-ofs.approvers` |
| `codeForges` | GitHub / GitLab | **systèmes sources** | providers d'automations et workspaces |
| benchmarks `startingRepoRefs` | SHA de code | **état d'entrée figé** | SHA du dépôt docs-as-code, ou `x-ofs.inputSnapshot` (hash d'un snapshot de workspace) |
| runners | build / test | **poste de travail outillé** | images légères (pas de toolchain), `computerUse` pour les SaaS sans API, outils métier (LibreOffice, pandoc, Python data) |

## 6. Catalogue de packs envisagés

| Métier | Triggers | Workers | Blueprint (scope) | Gates | Scorers | Benchmarks |
|---|---|---|---|---|---|---|
| **Dev .NET hexagonal** (dérivé de WOW) | issue labellisée, PR review demandée, cron « debt audit » | triager, spec-writer, **tdd-implementer**, architecture-reviewer, mutation-verifier | triage → spec → implement⟲review → verify | spec signoff si nouvel agrégat ou BC | respect du layering, couverture ≥ 90 %, mutation ≥ 90 % | tâches réelles WOW épinglées |
| **Data / Analytics** | demande Slack, alerte qualité de données | analyst, sql-author, viz-builder | cadrage → requête → validation → restitution | validation métrique avant diffusion | exactitude SQL, lisibilité | questions historiques avec réponses connues |
| **Juridique** | enveloppe DocuSign, e-mail, ticket | contract-analyst, redliner | analyse → redline → signoff | `legal_signoff` (4 yeux) | couverture des clauses du playbook | NDA et contrats types annotés |
| **Support client** | ticket Zendesk / Intercom | classifier, responder, escalation | classer → répondre / escalader | envoi si remboursement > X € | ton, exactitude, résolution | tickets résolus historiques |
| **Marketing / contenu** | brief Notion, cron éditorial | researcher, writer, seo-reviewer | brief → draft → revue → publication | brand signoff | ton de marque, SEO | briefs passés + articles validés |
| **Finance** | clôture mensuelle (cron), facture reçue | reconciler, controller | rapprochement → anomalies → rapport | contrôleur (SOX, 4 yeux) | exactitude des écritures | clôtures passées |
| **SRE / incident** | webhook Sentry / PagerDuty | investigator, fixer | investigation → mitigation → postmortem | prod change approval | justesse du root cause, MTTR | incidents passés rejoués |
| **RH / recrutement** | candidature ATS | screener, scheduler | tri → synthèse → planification | décision humaine **obligatoire** (pas d'auto-rejet) | équité, respect des critères | — (données sensibles : benchmarks anonymisés) |

> **Point d'appui concret** : les skills de WOW (`.claude/skills/tdd-cycle`, `outbox-pattern`, `secondary-adapter-pattern`, `hateoas-design`, `design-system-*`, `seo-*`, …) sont **déjà** au format `SKILL.md`. Ils se transforment directement en packs `dev/dotnet-hexagonal`, `dev/design-system` et `marketing/seo`. Premier pack à produire : celui qui construit OFS lui-même (*dogfooding*).

## 7. Politiques par métier (policy packs)

Une politique, c'est **des règles de compilation** (vérifiées par `ofs validate`) plus **des règles runtime** (vérifiées par le BC Governance).

```yaml
# policies/four-eyes/external-send/policy.yaml
x-ofs-policy: "1"
name: four-eyes/external-send
compile:
  - rule: OFS-POL-001
    description: Tout stage taggé `x-ofs.effects: [external-send]` doit être précédé d'une gate dont les approbateurs ≠ demandeur.
runtime:
  - deny: egress
    unless: { gateAnswered: true }
    effects: [external-send]
```

Exemples : `gdpr/pii-redaction` (redaction des transcripts, résidence UE, rétention), `sox/four-eyes`, `hds/health-data` (runners dans une région certifiée, pas de modèle hors liste), `brand/tone` (scorer bloquant à 100 % d'échantillonnage).

## 8. Ce qui change sans code, et ce qui en demande

| Changement | Où | Effet | Déploiement |
|---|---|---|---|
| Prompt, skill, rubrique, modèle | dépôt factory (PR) | nouvelle `FactoryVersion` | canary → promotion, **sans redéploiement du runtime** |
| Montée de version d'un pack | `factory.lock` (PR) | diff visible dans `ofs plan` | idem, avec un benchmark ciblé en CI |
| Nouveau métier avec les briques existantes | nouveau pack | — | publication dans le PackRegistry |
| Nouveau système source (SAP, Zendesk…) | **plugin** `ITriggerProvider` (C#) + manifeste d'événements et de clés de filtre (JSON Schema, pour que le LSP les autocomplète) | — | déploiement du runtime |
| Nouveau canal de gate (Teams, WhatsApp) | plugin `IGateChannel` | — | déploiement du runtime |
| Nouveau harness d'agent | Layer `Harness` (TS, run-agent) | — | nouvelle image de run-agent |
| Nouveau type de sandbox | `IRunnerDriver` (C#) | — | déploiement du runtime |

Le SDK de plugins se résume aux **ports** existants, plus un **manifeste** déclaratif (`plugin.yaml` : events, clés de filtre, schémas d'attributs). Le runtime charge les plugins à l'enregistrement, et le LSP et la validation lisent les manifestes.

## 9. Propositions à remonter à la spec (RFC upstream)

Pour réduire notre dépendance aux `x-ofs` à terme :

1. **Composition** : `imports` / `packs` + montage de scopes.
2. **Contrats de sortie typés** pour `outputs` et pour les réponses de gate.
3. **Workspaces** non-Git (généralisation de `repositories`) et `inputSnapshot` pour les benchmarks.
4. **Budgets** (coût et tokens) par worker, automation et tâche.
5. **Effets déclarés** (`effects: [external-send, prod-change]`) pour brancher les politiques.

# 13 — Les exemples de Warp, expliqués et adaptés à notre cas

> Source : [warpdotdev/warp-factory-examples](https://github.com/warpdotdev/warp-factory-examples/tree/main/examples) (licence MIT), 22 factories d'exemple.
> Ces exemples sont écrits pour **Warp Factories** (format `v1alpha1`, proche mais pas identique à l'Open Factory Spec 0.1) et tournent sur l'infrastructure de Warp. Nous n'utilisons ni l'un ni l'autre ([D-001](./00-decisions.md), [D-002](./00-decisions.md)) : ce qui nous intéresse, ce sont **les processus** et **la façon d'écrire les prompts**, qu'on transpose dans notre modèle ([10](./10-specification.md)) avec Azure DevOps, Teams et l'ERP.

## 1. Ce que contient un exemple

Chaque dossier est une factory complète :

```text
factory.yaml                 dépôts, valeurs par défaut, blueprint (étapes, transitions, gates)
workers/<nom>/worker.md      un agent : rôle, harness / modèle, puis ses instructions en Markdown
automations/<nom>/automation.md   un déclencheur (GitHub, Slack, Linear, Jira, cron, webhook) + le prompt envoyé
runners/<nom>.yaml           l'environnement d'exécution (image Docker, CPU, RAM)
webhooks/<nom>.yaml          une source externe authentifiée (scanner de sécurité…)
skills/<nom>/SKILL.md        un savoir-faire réutilisable
scorers/<nom>/scorer.md      une rubrique de notation (LLM-as-a-judge)
```

Correspondance avec notre modèle :

| Warp `v1alpha1` | Usine | Remarque |
|---|---|---|
| `factory.yaml` + arborescence | `flux.yaml` + briques du catalogue | chez nous, on assemble des briques versionnées au lieu de copier des fichiers |
| `workerRole: FOREMAN` | worker coordinateur du scope racine | même rôle : accueillir, router, rendre compte |
| `automations/` + `integrations` (Slack, Linear, GitHub) | briques `source/*` (Teams, ADO, Datadog, ERP, cron) | |
| `webhooks/` | `source/generic-webhook` + relais d'événements | |
| `managedSecret` | secrets **par nom**, passerelle LLM | |
| `workerHost` (worker auto-hébergé) | `placement: owner-workstation` / nœud toujours allumé | notre modèle local-first ([D-007](./00-decisions.md)) |
| `credentialStrategy: EXECUTOR` | l'agent agit **avec les droits de la personne** | même principe que chez nous |
| `scorers/` + `selfImprovement: true` | briques `scorer/*` + boucle d'amélioration | |
| PR GitHub, issue GitHub | PR ADO Repos, work item ADO | |

## 2. Les 22 exemples, et ce qu'ils deviennent chez nous

Priorité : **P0** = à reprendre dès le pilote, **P1** = vague 2, **P2** = inspiration seulement.

### Démarrer et cycles complets

| Exemple | Ce qu'il fait | Adapté chez vous | Prio |
|---|---|---|---|
| `single-repo-quickstart` | issue labellisée → coordinateur → implémenteur → PR revue par un humain | **`ado-to-pr` minimal** : work item ADO tagué `usine-ready` → PR dans ADO Repos. Le premier flux à faire tourner | P0 |
| `warp-default-blueprint` | blueprint « par défaut » de Warp (GitHub, Linear, Slack), avec chercheur, skills, scorers | modèle de recette `dev/default` avec Teams + ADO | P1 |
| `sdlc-issue-to-pr` | intake → triage → spec (gate) → implémentation **ou** build iOS sur macOS → revue (gate) → livraison (gate) → vérification du merge | **la recette dev principale** (`bug-to-pr` / `story-to-pr`). Le worker macOS devient un worker « front React » ou « app mobile » si vous en avez une ; la revue applique les règles WOW | P0 |
| `product-change-implementation` | la spec est écrite **dans une PR brouillon**, un humain approuve **cette révision précise**, puis l'implémentation se fait dans la même PR | **changements réglementaires** : la spec est validée par l'expert métier du secteur (gate) avant d'écrire une ligne ; toute nouvelle révision demande une nouvelle approbation | P0 |

### Entrée du travail

| Exemple | Ce qu'il fait | Adapté chez vous | Prio |
|---|---|---|---|
| `slack-to-pr` | mention du bot dans un canal → réponse et PR dans le même fil | **`teams-to-pr`** : `@Usine` dans un canal Teams (le bot de `samples/incident-bot`) | P0 |
| `linear-to-pr`, `jira-to-pr` | déléguer un ticket à la factory, la PR revient sur le ticket | **`ado-to-pr`** : assigner le work item à l'utilisateur de service « Usine » | P0 |
| `github-assigned-issue` | démarrer par **assignation** plutôt que par label ; explique quand choisir l'un ou l'autre | même choix dans ADO : **tag** (`usine-ready`, simple) ou **assignation** (plus explicite, une personne responsable) | P0 |

### Motifs de blueprint (petits, pédagogiques)

| Exemple | Ce qu'il fait | Adapté chez vous | Prio |
|---|---|---|---|
| `blueprint-linear` | deux étapes : extraire → transmettre | **fiche structurée** : un ticket support ou un message Teams devient une fiche normalisée (client, produit, symptôme) | P1 |
| `blueprint-revision-loop` | brouillon ⇄ auto-vérification jusqu'à ce que le texte respecte la consigne | **notes de version, réponses support, articles** : boucle rédiger → vérifier contre les faits et le pack métier | P0 |
| `blueprint-human-gate` | avant d'écrire un message d'incident, un humain choisit l'audience (clients ou interne) | **communication d'incident** : texte client sans noms internes ni données de cabinet ; texte interne détaillé. Indispensable avec le secret professionnel | P0 |
| `poteto-factory` | démonstration « entreprise » : 9 workers, 3 scopes imbriqués, 20 étapes, gouvernance complète (pour produire… une patate) | référence pour les **scopes imbriqués** et la gouvernance ; pas un cas d'usage | P2 |

### Flux ciblés et sécurité

| Exemple | Ce qu'il fait | Adapté chez vous | Prio |
|---|---|---|---|
| `code-review-only` | un seul worker commente les nouvelles PR, un humain décide | **`revue-pr` sur ADO** : premier gain sans risque (aucune écriture de code) | P0 |
| `ui-verification` | lance l'app dans un navigateur sur une PR ou une issue labellisée, poste captures et vidéo | **QA et support** : reproduire un bug signalé par un client sur la recette (Playwright) ; captures pour la **formation** | P0 |
| `common-automations` | échec de CI → correctif ou issue ; doc à jour après un push ; réaction Slack 🎫 → issue ; audit hebdo des dépendances | **pipeline ADO en échec** → analyse ; **doc produit** à jour ; réaction Teams 🎫 → work item ADO ; audit NuGet / npm hebdomadaire | P0 |
| `cve-remediation` | alerte scanner, Slack ou cron → vérification → PR minimale + tests + rescan ; **gate** si mise à jour cassante | **sécurité de vos SaaS** (et preuves pour les questionnaires sécurité). Le motif *webhook → évaluer → gate → corriger → revue* est aussi le modèle de **l'incident Datadog** | P1 |
| `pqc-migration` | inventaire → plan de migration (gate) → un petit changement revu par la sécurité | **grosses migrations encadrées** : formats de facturation électronique, montée de version .NET, changement de fournisseur | P1 |

### Plusieurs dépôts, harnesses, infrastructure

| Exemple | Ce qu'il fait | Adapté chez vous | Prio |
|---|---|---|---|
| `monorepo-product` | limite la factory à un dossier produit d'un monorepo ; demande la revue des propriétaires si un paquet partagé change | **un flux par produit** (services à la personne, avocats, comptables) si vos produits partagent un dépôt ; revue obligatoire sur le code commun | P0 si monorepo |
| `related-services` | change un contrat d'API et son consommateur : une PR par dépôt, fournisseur d'abord | **API SaaS ↔ front ↔ intégration ERP** : changements de contrat coordonnés | P1 |
| `multi-harness` | coordinateur sur un harness, implémentation avec Claude Code, revue avec Codex | **agnosticisme** ([11](./11-agnosticisme.md)) : un relecteur d'un autre fournisseur que l'implémenteur = revue plus indépendante ; benchmarks entre harnesses | P1 |
| `self-hosted-worker` | Warp coordonne, l'exécution tourne sur vos machines | **notre modèle local-first** : chez nous, il n'y a même pas de coordinateur externe (ADO coordonne) | P0 (principe) |
| `github-skill` | une skill versionnée dans le dépôt, avec ses scripts | **skill ADO** (`az boards`, `az repos`) et skills WOW, versionnées dans le catalogue | P0 |

## 3. Par où commencer : 6 flux pour le pilote

| Ordre | Flux | Inspiré de | Pourquoi d'abord |
|---|---|---|---|
| 1 | `revue-pr` sur ADO | `code-review-only` | aucun risque, valeur immédiate, calibre les scorers |
| 2 | `ado-to-pr` minimal | `single-repo-quickstart` + `github-assigned-issue` | le cycle de base complet, sur des petits bugs |
| 3 | `incident` (Datadog / Teams → ADO) | `cve-remediation` + `blueprint-human-gate` | relie le bot Teams, ADO et la communication client |
| 4 | `story-to-pr` avec spec validée | `sdlc-issue-to-pr` + `product-change-implementation` | la recette dev cible, avec gates |
| 5 | `reproduction-bug` | `ui-verification` | sert la QA, le support et la formation |
| 6 | `maintenance` (pipeline en échec, dépendances, doc) | `common-automations` | automatisations planifiées, faible risque |

## 4. Trois exemples réécrits dans notre format

### 4.1 `ado-to-pr` (d'après `single-repo-quickstart` et `github-assigned-issue`)

```yaml
# flux.yaml
usine: "0.1"
kind: flux
name: ado-to-pr
owner: team-plateforme
tier: team
defaults:
  model: { provider: anthropic, id: claude-sonnet-4-6 }
  harness: { type: claude-code }
  runner: linux-dotnet
  placement: team-pool
triggers:
  - source: connector/azure-devops
    event: workitem.updated
    filter: { project: Plateforme, workItemType: [Bug, User Story], tags: { in: [usine-ready] } }
bricks:
  - use: connector/azure-devops@^1
    params: { writeMode: direct, repos: [plateforme/api, plateforme/web] }
  - use: dev/dotnet-hexagonal@^1            # skills WOW : tdd-cycle, outbox-pattern, …
blueprint:
  worker: coordinateur
  start: { to: implement }
  stages:
    implement:
      worker: tdd-implementer
      inputs: Le work item, son contexte et sa reformulation par le coordinateur.
      outputs: Lien de la PR, commit livré, résultats réels des tests.
      prompt: { file: stages/implement.md }
      to: handoff
    handoff:
      worker: coordinateur
      prompt: Commenter le work item avec la PR. Un humain relit et fusionne toujours ; ne jamais fusionner.
      to: end
```

### 4.2 `incident` (d'après `cve-remediation` et `blueprint-human-gate`)

```yaml
usine: "0.1"
kind: flux
name: incident-saas
owner: team-sre
tier: production
triggers:
  - source: source/datadog          # alertes regroupées et corrélées (doc 07)
    event: monitor.triggered
    filter: { env: prod, severity: high }
  - source: source/teams            # « @Usine incident … » (samples/incident-bot)
    event: mention
bricks:
  - use: connector/azure-devops@^1
  - use: vertical/expertise-comptable@^1     # ou le pack du produit touché
policies: [policy/secret-professionnel@^1, policy/envoi-externe@^1]
blueprint:
  worker: coordinateur
  start: { to: intake }
  stages:
    intake:
      worker: coordinateur
      prompt: |
        Vérifier que l'événement concerne ce flux, sinon s'arrêter sans rien dire.
        Réutiliser le work item « Incident » existant pour ce service et cette fenêtre de temps
        au lieu d'en créer un second.
      to:
        - { stage: end, when: "L'événement ne concerne pas ce flux ou l'incident est déjà résolu." }
        - { stage: investigate, when: "Nouvel incident, ou incident existant avec un nouveau signal." }
    investigate:
      worker: investigateur
      outputs: Cause probable avec preuves (métriques, logs, commits), périmètre clients touchés, confiance.
      prompt: Distinguer les causes confirmées des hypothèses. Ne lire aucun contenu de dossier client.
      to:
        - { stage: mitigate, when: "Une mitigation sûre et réversible est identifiée." }
        - { stage: communicate, when: "Aucune mitigation sûre : informer et escalader." }
    mitigate:
      worker: investigateur
      gates:
        prod-change:
          prompt: Présenter la mitigation, son risque et le retour arrière. Demander une approbation explicite.
          answer: { enum: [approved, rejected] }
          approvers: "@astreinte"
      to:
        - { stage: communicate, when: "prod-change approuvé ou refusé." }
    communicate:
      worker: coordinateur
      gates:
        audience:
          prompt: |
            Montrer les faits. Demander l'audience : clients, canal interne, ou annulation.
            Une question ou une réponse hors sujet laisse la gate ouverte.
          answer: { enum: [clients, interne, annuler] }
      to:
        - { stage: end, when: "audience = annuler." }
        - { stage: write-update, when: "audience = clients ou interne." }
    write-update:
      worker: redacteur
      prompt: |
        Pour les clients : impact et rétablissement, sans nom de composant interne ni donnée de cabinet.
        Pour l'interne : détails techniques complets. Rendre le texte ici, ne pas le publier.
      to: end
```

### 4.3 `changement-reglementaire` (d'après `product-change-implementation`)

Le point clé repris tel quel : **l'approbation porte sur une révision précise de la spec**. Une nouvelle révision demande une nouvelle approbation, et une PR fermée annule l'approbation. Chez vous, l'approbateur est l'**expert métier du secteur** (gate experte), et l'implémentation doit faire passer les **tests de référence des calculs** (doc 12).

```yaml
    spec:
      worker: spec-writer
      outputs: Chemin de la spec commitée, révision, PR brouillon, réponse de la gate avec la révision approuvée.
      gates:
        validation-experte:
          prompt: |
            Lier la PR brouillon et la révision de la spec. Demander à l'expert métier l'approbation
            de CETTE révision, des changements, ou l'annulation. Une nouvelle révision exige une nouvelle réponse.
          answer: { enum: [approved, revise, cancel], requireComment: true }
          approvers: "@experts-expertise-comptable"
      to:
        - { stage: spec, when: "validation-experte = revise." }
        - { stage: end, when: "validation-experte = cancel." }
        - { stage: implement, when: "validation-experte approuve la révision courante." }
```

## 5. Ce qu'il faut vraiment copier : la façon d'écrire les prompts

Ces exemples valent surtout pour leurs **formulations**, rodées en production. À reprendre dans nos recettes et nos skills :

1. **Chaque étape déclare ses entrées et ses sorties** (`inputs`, `outputs`) comme un contrat, même en texte libre.
2. **Le coordinateur ne fait pas le travail** : il reformule la demande en un livrable concret, délègue, vérifie le résultat et rend compte là où la demande est arrivée.
3. **« Si l'événement ne t'est pas adressé, arrête-toi sans rien dire. »** Évite le bruit quand plusieurs flux écoutent la même source.
4. **Une seule question de clarification, puis on s'arrête** si la demande est trop floue.
5. **Gates strictes** : « une question ou une réponse hors sujet laisse la gate ouverte » ; l'approbation porte sur une révision précise ; un message qui ressemble à une approbation sans gate en attente n'autorise rien.
6. **Réutiliser l'existant** : la même branche, la même PR, le même ticket en cas de révision ; ne jamais créer de doublon.
7. **Honnêteté sur les vérifications** : rapporter les résultats réels des tests ; ne jamais présenter un test absent ou en échec comme vérifié ; une livraison n'est pas une preuve de fusion.
8. **Jamais de fusion ni de rejet d'alerte sans humain.**
9. **Chaque worker n'exécute que son étape** et remonte ses questions au coordinateur.
10. **Les balayages planifiés n'ouvrent pas de gate** : ils publient une synthèse pour un humain.
11. **Traçabilité** : un label ou tag (`factory:<alias>`, chez nous `usine:<flux>`) sur tout ce que le flux touche.
12. **Scorers échantillonnés** (par exemple 25 %) avec une rubrique courte et un seuil explicite.

Chez nous, les points 5, 6 et 8 sont **aussi garantis par le code** (gates du runtime, idempotence des connecteurs, politiques) : le prompt guide l'agent, le code empêche l'erreur (cf. `samples/incident-bot`).

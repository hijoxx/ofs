# 11 — Agnosticisme : ports, standards retenus, veille

> Politique de l'entreprise : rester le plus agnostique possible. Ce document dit **où** se joue l'agnosticisme, **sur quoi** on accepte de dépendre, et **comment** on adopte ou retire un standard.

## 1. Principe

Le domaine (modèle Usine, agrégats C#, compilateur TS) **ne connaît aucun éditeur**. Chaque dépendance externe passe par un **port**, avec un ou plusieurs **adapters**. Un nom d'éditeur n'apparaît que :

- dans un adapter (`*.Infrastructure`, `Providers/`, `harness-*`) ;
- comme **valeur** dans un fichier de flux ou de brique (`harness: { type: claude-code }`), qui sélectionne un adapter.

Un test d'architecture (NetArchTest côté C#, dependency-cruiser côté TS) vérifie qu'aucun projet `*.Domain` ou `*.Application` ne référence un SDK d'éditeur.

## 2. Les couches interchangeables

| Couche | Port | Adapters envisagés | Ce qui doit rester vrai si on change |
|---|---|---|---|
| Fournisseur de modèle | `IModelGateway` (passerelle LLM) | Anthropic, Azure OpenAI, Mistral, modèle hébergé en interne | budgets, journaux et quotas inchangés ; **routage par niveau de sensibilité** (`public`, `interne`, `donnees-client`, `sante`) vers les seuls fournisseurs autorisés pour ce niveau (doc 12 §2) |
| Harness d'agent | `Harness` (TS) | Claude Code, Codex, Gemini CLI, harness maison | transcript **normalisé**, donc scorers et benchmarks comparables |
| Exécution | `IRunnerDriver` | poste (nœud local), Docker, Kubernetes, VM | même image et même environnement pour un run donné |
| Sources de vérité | `ISourceOfTruthConnector` | Azure DevOps, ERP interne, Jira… | modèle pivot inchangé, briques génériques inchangées |
| Sources d'événements | `IInboundSource` | Teams, Datadog, Sentry, e-mail… | enveloppe CloudEvents |
| Messagerie / gates | `IGateChannel` | Teams, web, e-mail, ADO | contrat de réponse de gate |
| Secrets | `ISecretBroker` | Azure Key Vault, Vault, trousseau de l'OS | noms de secrets inchangés |
| Stockage d'artefacts | `IArtifactStore` | Azure Blob, S3, dossier local | adressage par hash |
| Dépôts et catalogue | `IFlowSourceReader`, `IBrickRegistry` | ADO Repos + Azure Artifacts, Git générique | identité `type/nom@version` |
| Format de description | (le nôtre est la référence) | adapter d'import ou d'export si un standard s'impose | modèle canonique inchangé |

## 3. Standards sur lesquels on accepte de dépendre

Critères : **ouvert**, **adopté par plusieurs éditeurs**, **non contrôlé par un seul acteur**, **stable**.

| Standard | Usage | Pourquoi |
|---|---|---|
| **Git** | flux, briques, versions, revue | universel |
| **YAML / Markdown / JSON Schema** | format des fichiers, validation, autocomplétion | universels, outillage partout |
| **MCP** (Model Context Protocol) | outils exposés aux agents (connecteurs, Playwright, ERP…) | supporté par la plupart des harness et fournisseurs |
| **SKILL.md** (Agent Skills) | skills et playbooks | format simple, portable entre harness |
| **CloudEvents** | enveloppe des événements entrants | standard CNCF |
| **OpenTelemetry** | traces, métriques, journaux | standard CNCF, déjà utilisé par WOW via Aspire |
| **OpenTimelineIO** | échange de timelines vidéo | standard ASWF, importable dans les outils de montage |
| **OAuth 2 / OIDC, RFC 8628** | identité, device code pour OFS Desktop | standards IETF |
| **CEL** | expressions de normalisation et de filtres | spécification ouverte, implémentations multiples |

Ce sur quoi on **ne dépend pas** : un format de description d'usine d'agents (OFS ou autre), un framework d'orchestration d'agents d'un éditeur, une plateforme hébergée d'exécution d'agents.

## 4. Adopter ou retirer un standard

Une dépendance à un standard s'ajoute par une décision tracée dans [00 — Décisions](./00-decisions.md), avec :

1. le besoin concret (pas « au cas où ») ;
2. les critères du §3 vérifiés ;
3. le port derrière lequel il se place ;
4. le **plan de sortie** : ce qu'il faudrait réécrire pour le retirer (si c'est plus qu'un adapter, la décision est refusée).

## 5. Veille

Une fois par trimestre, revue rapide des standards émergents pour la description de flux d'agents (dont l'Open Factory Spec).

Déclencheurs pour envisager un adapter d'import ou d'export :

- au moins deux éditeurs indépendants l'implémentent ;
- une gouvernance ouverte (fondation, comité multi-acteurs) ;
- une version 1.0 stable ;
- **et** un besoin concret d'interopérabilité chez nous.

Tant que ces conditions ne sont pas réunies : aucune ligne de code.

## 6. Ce qui garantit l'agnosticisme en pratique

- Le **transcript normalisé** (`TranscriptEvent`) : sans lui, changer de harness casserait scorers et benchmarks.
- Le **modèle pivot** : sans lui, changer de source de vérité casserait les briques.
- La **passerelle LLM** : sans elle, changer de fournisseur toucherait chaque poste.
- Les **benchmarks sur vos propres tâches** : ils permettent de comparer objectivement deux fournisseurs ou deux harness avant de basculer.

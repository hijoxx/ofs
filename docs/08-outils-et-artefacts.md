# 08 — Les outils de chaque métier et les artefacts qu'ils produisent

> Exemple : un **formateur** a un métier très différent du dev. Ses flux de travail passent par ses propres outils (Adobe Premiere, Playwright pour enregistrer des démos, générateurs de slides, quiz, LMS…) et produisent des **artefacts** (vidéos, sous-titres, supports, modules e-learning), pas des PR.
> Les docs [06](./06-orchestrateur-modulaire.md) et [07](./07-sources-entree.md) traitent de ce qui **entre** et de **où vit la vérité**. Ce document traite de **avec quoi on travaille** (les outils) et de **ce qu'on produit** (les artefacts).

## 1. Trois questions distinctes par métier

| Question | Brique | Exemple pour le formateur |
|---|---|---|
| D'où vient le travail ? | `source/*` (doc 07) | demande de formation dans Teams, session planifiée dans l'ERP ou le LMS |
| Où vit la vérité ? | `connector/*` (doc 06) | LMS (catalogue de modules), ERP (sessions, inscrits), SharePoint (supports) |
| **Avec quoi travaille-t-on ?** | **`tool/*`** (ce document) | Playwright, ffmpeg, Premiere, générateur de slides, TTS, transcription |
| **Que produit-on ?** | **types d'artefacts** (ce document) | vidéo MP4, timeline, sous-titres SRT/VTT, PPTX, quiz, paquet SCORM |

## 2. Les briques `tool/*` : 5 façons de brancher un outil

Tous les outils ne s'intègrent pas de la même manière. On les classe **de la plus robuste à la plus fragile**, et on choisit toujours la plus haute possible :

| Niveau | Interface | Exemples | Où ça tourne | Fiabilité |
|---|---|---|---|---|
| **1. CLI / bibliothèque** | commande shell, SDK | ffmpeg, pandoc, Remotion, Whisper, ImageMagick, LibreOffice headless | runner Linux du cloud | ⭐⭐⭐⭐⭐ |
| **2. Serveur MCP** | outils typés exposés à l'agent | **Playwright MCP**, MCP Adobe / Canva / Figma s'il existe, MCP maison | runner du cloud ou poste | ⭐⭐⭐⭐ |
| **3. API de scripting de l'app** | script piloté par l'agent | Premiere Pro (ExtendScript/CEP ou UXP selon la version), After Effects, macros Office | **runner avec l'application installée** (Windows/macOS) | ⭐⭐⭐ |
| **4. Computer use** (pilotage GUI) | captures d'écran + clics | toute application sans API | runner `capabilities.computerUse: true` (OFS) | ⭐⭐ |
| **5. Passage de main humain** | l'agent prépare, l'humain finit dans son outil | finition du montage dans Premiere | poste de la personne | ⭐⭐⭐⭐ (fiable, pas automatique) |

**Règle** : un fichier d'échange standard + un outil scriptable vaut mieux que piloter une interface graphique. Exemple : plutôt que de faire « cliquer » un agent dans Premiere, l'agent produit une **timeline au format d'échange** (OpenTimelineIO → FCP XML / EDL, importables dans Premiere), puis le formateur l'ouvre et finit à la main (niveau 5). L'automatisation reste maximale là où elle est fiable.

### Manifeste d'une brique outil

```yaml
# bricks/tool/playwright-recorder/tool.yaml
x-ofs-tool: "1"
id: tool/playwright-recorder
version: 1.2.0
level: mcp                                   # cli | mcp | scripting | computer-use | human-handoff
summary: Navigue dans une application web, prend des captures et enregistre des démos vidéo.
interface:
  mcpServer: { command: npx, args: ["@playwright/mcp", "--save-video=1920x1080"] }
runnerRequirements:
  os: [linux]
  image: mcr.microsoft.com/playwright:jammy  # → runners/<nom>.yaml (dockerImage)
  minVcpus: 2
  network: { allowedHosts: ["{{ params.targetHost }}"] }   # l'app à filmer, rien d'autre
produces:
  - { entity: Artifact, subtype: media.video/webm }
  - { entity: Artifact, subtype: image/png }
skills: [skills/demo-recording/SKILL.md]     # « comment filmer une démo lisible : vitesse, pauses, zoom »
```

```yaml
# bricks/tool/premiere-pro/tool.yaml
x-ofs-tool: "1"
id: tool/premiere-pro
version: 0.3.0
level: scripting                             # repli : human-handoff
summary: Assemble un projet Premiere à partir d'une timeline et exporte selon un preset.
interface:
  scripting: { host: premiere-pro, bridge: uxp-mcp-bridge }   # petit plugin qui expose le scripting en MCP
runnerRequirements:
  os: [windows, macos]
  placement: workstation                     # poste de l'utilisateur (licence nominative)
  gpu: recommended
  license: { product: adobe-premiere-pro, model: named-user }
consumes:
  - { entity: Artifact, subtype: timeline/otio }
produces:
  - { entity: Artifact, subtype: media.video/mp4 }
  - { entity: Artifact, subtype: project/prproj }
fallback: human-handoff                      # si le poste est hors ligne : on livre la timeline + les rushes
```

Le compilateur fait correspondre les `runnerRequirements` des outils d'un worker à un runner OFS (`platform.os`, `capabilities.computerUse`, `instanceShape`), ou signale une erreur : `OFS-T010 : tool/premiere-pro exige windows|macos, mais le runner « linux-standard » du worker « monteur » est linux`.

## 3. Où tournent les outils : trois emplacements

```mermaid
flowchart LR
  subgraph CLOUD["Runners cloud (élastiques)"]
    L[Linux<br/>ffmpeg, Playwright, Whisper, pandoc]
    G[GPU<br/>génération, transcription lourde]
    W[Windows / macOS + computer use<br/>apps sans API, sous licence compatible]
  end
  subgraph POSTE["Poste de l'utilisateur (runner self-hosted)"]
    P[Premiere, outils sous licence nominative,<br/>fichiers locaux, périphériques]
  end
  O[Orchestrateur] --> L & G & W
  O -- "file de travail (pull, sans port entrant)" --> P
  P -- artefacts --> AS[(Artifact Store)]
  L & G & W --> AS
```

| Emplacement | Quand | Points d'attention |
|---|---|---|
| **Cloud Linux** | tout ce qui est CLI ou headless (la majorité) | rien de particulier, c'est le cas nominal |
| **Cloud GPU / Windows / macOS** | GUI ou GPU nécessaires, licence compatible avec une VM partagée | coût, images à maintenir, **licences : beaucoup d'éditeurs interdisent l'usage sur des VM partagées** |
| **Poste de la personne** (runner self-hosted, `SelfHostedPullDriver` du doc 02) | apps sous licence nominative (Adobe), fichiers locaux volumineux, périphériques | le poste **tire** le travail (aucun port entrant), exécute dans un profil restreint, et peut être hors ligne (→ `fallback`) ; la personne voit et peut interrompre |

Pour le formateur, le runner « poste » est un petit agent installé sur sa machine. Il réutilise le pattern du client desktop de WOW (Rust/Tauri : authentification par device code, worker d'arrière-plan, journal local).

## 4. Les artefacts : des objets de premier rang

Une vidéo de 4 Go ne passe ni dans un transcript ni dans un `outputs` texte. Il faut un **Artifact Store**.

| Aspect | Choix |
|---|---|
| **Stockage** | object storage, adressé par contenu (`sha256`), upload multipart ou reprenable (tus, déjà utilisé par WOW : `TusUploadProvider`) |
| **Typage** | `Artifact` dans le modèle pivot, avec `subtype` MIME étendu : `media.video/mp4`, `timeline/otio`, `subtitles/vtt`, `slides/pptx`, `elearning/scorm`, `quiz/qti` |
| **Lignée** | chaque artefact connaît ses parents et le run qui l'a produit : « cette vidéo vient de cette timeline, de ces 3 captures Playwright et de ce script, version 2 » |
| **Aperçus** | générés automatiquement (miniatures, proxy vidéo basse définition, extrait audio, rendu PDF des slides) pour les gates et le front |
| **Versions** | chaque révision après une gate « revise » crée une nouvelle version, avec un diff visuel quand c'est possible |
| **Publication** | l'artefact final est **poussé dans la source de vérité** (LMS, SharePoint, ERP) par le connecteur ; l'Artifact Store n'est qu'un espace de travail |
| **Rétention** | les rushes et intermédiaires expirent ; les finaux et ceux référencés par un benchmark sont conservés |

Côté OFS : un stage déclare ses sorties typées via `x-ofs.artifacts` (doc 04 §5), et `factory.complete_stage` vérifie qu'elles existent dans l'Artifact Store.

### Gates sur artefacts

Une gate de relecture affiche **l'artefact lui-même** : lecteur vidéo avec commentaires horodatés, slides, quiz jouable. La réponse peut être structurée (« revise » + commentaires à 01:42 et 03:10), et ces commentaires reviennent au worker comme `inputs` du stage suivant. Canaux : web (`@ofs/web`) ou Teams (Adaptive Card avec aperçu + lien vers le lecteur).

### Scorers sur artefacts

Les scorers deviennent **multimodaux** : le juge reçoit des images clés de la vidéo, la transcription, les sous-titres et les slides rendues. Rubriques possibles pour le formateur : cohérence avec les objectifs pédagogiques, lisibilité des captures, synchronisation des sous-titres, accessibilité (contraste, sous-titres présents), durée par séquence.

## 5. Exemple complet : la recette du formateur

```yaml
# orchestrateurs/formation-alice/assembly.yaml
x-ofs-assembly: "1"
name: formation-alice
tier: personal
recipe: recipe/module-video@^1
bricks:
  - use: source/teams@^1                 # « @Factory crée un module sur la nouvelle saisie des notes de frais »
  - use: connector/lms@^1                # source de vérité : catalogue de modules
    params: { writeMode: via-gate }
  - use: tool/playwright-recorder@^1
    params: { targetHost: erp-recette.interne.example }   # filmer sur l'environnement de recette, pas la prod
  - use: tool/ffmpeg@^6
  - use: tool/whisper@^1                 # sous-titres
  - use: tool/premiere-pro@^0.3          # finition sur le poste d'Alice
slots:
  plan: worker/ingenieur-pedagogique@^1
  scenario: worker/scenariste-demo@^1
  captation: step/captation-playwright@^1
  montage: step/montage-auto@^1          # ffmpeg/Remotion → MP4 + timeline OTIO
  finition: step/finition-premiere@^0.3  # scripting sur le poste, sinon passage de main
  relecture: gate/relecture-formateur@^1
  publication: step/publication-lms@^1
```

Flux compilé (blueprint OFS) :

```mermaid
flowchart LR
  S((start)) --> plan[Plan pédagogique<br/>objectifs, séquences]
  plan --> scen[Scénario de démo<br/>étapes + texte voix off]
  scen --> capt[Captation<br/>Playwright sur la recette]
  capt --> mont[Montage auto<br/>ffmpeg + sous-titres Whisper]
  mont --> rel{{Gate : relecture<br/>formateur, aperçu vidéo}}
  rel -- revise + commentaires horodatés --> mont
  rel -- finition souhaitée --> fin[Finition Premiere<br/>poste d'Alice / passage de main]
  rel -- approuvé --> pub[Publication LMS<br/>via gate]
  fin --> pub
  pub --> E((end))
```

Ce qui est réutilisable **ailleurs** : `tool/playwright-recorder` sert aussi au dev (vérification visuelle) et au support (captures pour une réponse) ; `gate/relecture-formateur` est une spécialisation de `gate/relecture-artefact`.

## 6. « Apporter son propre outil » : le chemin le plus court pour un nouveau métier

Pour qu'un formateur, un juriste ou un comptable puisse brancher **son** outil sans attendre l'équipe plateforme, on propose 4 chemins, du plus simple au plus complet :

| Chemin | Effort | Ce que la personne fournit |
|---|---|---|
| **Skill seule** | minutes | un `SKILL.md` qui décrit comment faire la tâche dans l'outil (utilisé avec computer use, ou par un humain guidé) |
| **Wrapper CLI** | heures | une commande + un `tool.yaml` de niveau `cli` (image Docker ou `setupCommands`) |
| **Serveur MCP** | jours | un MCP (générateur de squelette fourni : `ofs new tool --mcp`) |
| **Plugin scripting** | jours à semaines | un pont scripting → MCP pour l'application (ex. le plugin UXP pour Premiere), maintenu par un « fabricant de briques » |

Une brique outil créée par une personne démarre en `certification: experimental`, utilisable seulement dans ses orchestrateurs `personal`. Elle est promue quand elle a des tests (fixtures + scorer) et un propriétaire.

## 7. Impact sur l'architecture et la roadmap

| Élément | Changement |
|---|---|
| Modèle pivot (doc 06 §5) | nouvelle entité **`Artifact`** (typée, lignée, versions, aperçus) |
| Nouveau BC **`Artifacts`** | `Artifact`, `ArtifactVersion`, lignée, rétention, génération d'aperçus (workers ffmpeg) ; port `IArtifactStore` (S3, MinIO, Azure Blob) ; upload tus |
| `BrickCatalog` | nouveau type de brique `tool` ; correspondance `runnerRequirements` → runners |
| `Execution` | placement des runs par **contraintes d'outils** (OS, GPU, licence, `workstation`) ; `SelfHostedPullDriver` prioritaire pour les postes ; `fallback` vers un passage de main |
| `HumanGates` | gates sur artefacts : lecteur, commentaires horodatés, réponse structurée |
| `Evaluation` | juges multimodaux (images clés, transcriptions) |
| Run Agent (TS) | gestion des artefacts volumineux (upload reprenable, hash) ; mode « poste » (desktop, cf. WOW Rust/Tauri) |
| Roadmap | **Lot 7** : `SelfHostedPullDriver` + agent poste ; **Lot 8** : briques `tool/*` (ffmpeg, Playwright, Whisper, pandoc), BC Artifacts, gates sur artefacts ; **pilote formateur** = premier métier non-dev, car il exerce les 4 dimensions (sources, vérité, outils, artefacts) |

## 8. Questions ouvertes

1. Quels outils utilise réellement ton formateur, et lesquels ont une API ou un scripting ? (Inventaire pour classer chacun dans les niveaux 1 à 5.)
2. Licences Adobe et autres : usage sur le poste de la personne uniquement, ou licences compatibles avec des VM cloud ?
3. Quel LMS (ou équivalent) sert de source de vérité pour les supports de formation ?
4. Volumétrie média (taille des rushes, durée des vidéos) : elle dimensionne le stockage et les runners GPU.

# 09 — Une app pour tous, des flux par personne : topologie centrale / locale et Usine Desktop

> Questions de départ : *« le builder et les orchestrateurs, c'est deux apps différentes ? »*, *« les graphes et le YAML sont-ils reconstruits pendant l'exécution ? »*, *« si chacun fait son app, faut-il un runtime local ? »*.
> Réponse courte : **une seule app pour tout le monde**, **un runtime central partagé**, **des flux propres à chaque personne**, et un **client desktop** qui embarque les morceaux locaux utiles (atelier, console, nœud d'exécution, mode dev). Il n'y a **jamais de recompilation pendant l'exécution**.

## 1. Le modèle : même app, flux différents

C'est comme un tableur : tout le monde a le même logiciel, mais chacun a ses fichiers. Ici, les « fichiers » sont des **flux** (`flux.yaml` compilés en orchestrateurs).

| Ce qui est commun à tous | Ce qui est propre à chacun |
|---|---|
| L'app (web + desktop), le runtime, le compilateur | Ses **flux personnels** (tier `personal`) |
| Le catalogue de briques (doc 06) | Les **flux d'équipe** où il intervient (assembleur, approbateur) |
| Les politiques du métier (imposées, non retirables) | Ses **gates**, ses **tâches**, ses **artefacts** |
| Les connecteurs vers les sources de vérité | Les paramètres de ses briques (canaux, seuils, hôtes cibles…) |

Ce que voit Alice (formatrice) dans sa console :

| Rubrique | Contenu |
|---|---|
| Mes flux | `formation-alice` (perso), `veille-hebdo` (perso, lecture seule) |
| Flux d'équipe | `catalogue-formation` (équipe), où elle est approbatrice |
| Mes gates | relecture de la démo v2, validation demandée par `catalogue-formation` |
| Mes tâches et artefacts | modules en cours, vidéos, quiz |

Un flux personnel qui marche bien peut être **proposé comme recette** au catalogue, et devenir la brique des autres.

## 2. Conception et exécution : deux espaces, deux moments

| | Atelier (conception) | Orchestrateurs (exécution) |
|---|---|---|
| Rôle | dessiner, valider, tester, publier | faire tourner les tâches |
| Manipule | `flux.yaml`, briques, slots | versions compilées (IR), tâches, runs, gates |
| BCs (doc 02) | Workshop, BrickCatalog, FactoryCatalog | Intake, Orchestration, Execution, HumanGates, Evaluation |
| Analogie | IDE + CI | production |

Côté front, c'est **une seule app** avec deux espaces (bouton « Ouvrir dans l'atelier »). Côté backend, ce sont des BCs séparés, déployables et scalables indépendamment.

### Le cycle d'un changement

```text
Atelier (canvas / YAML / assistant)
   │  enregistre
   ▼
flux.yaml dans Git ──► PR
   │
   ▼  CI : usine compile
flux.yaml + briques → composition → validation (sockets, politiques, invariants) → modèle canonique + modelHash
   │       + usine plan (diff sémantique) + benchmark ciblé
   ▼  merge
FactoryCatalog enregistre une FactoryVersion (immuable)
   │  activation (canary → 100 %)
   ▼
Runtime : charge le modèle canonique (cache par modelHash) ; chaque nouvelle tâche est épinglée à cette version
```

- Modifier un flux en prod crée **une nouvelle version**. Les tâches en cours finissent sur l'ancienne.
- L'activation prend **quelques secondes**, sans redéployer le runtime.
- « Tester à blanc » compile une version **preview** (non activée) et la fait tourner sur le vrai runtime, ou sur le runtime local en mode dev (§5), en lecture seule.
- La validation en direct dans l'atelier utilise **le même compilateur TS** (Effect, pur), exécuté dans le navigateur ou dans l'app desktop.

### Ce qui est figé et ce qui est dynamique

| Figé dans la version compilée | Décidé pendant l'exécution |
|---|---|
| Graphe (étapes, arêtes, gates), briques et versions | **Quelle arête suivre** (le foreman choisit parmi les arêtes autorisées) |
| Prompts, skills, modèles, runners | Étape en ligne ou child run, nombre de boucles |
| Politiques, scopes d'écriture, sources branchées | Réponses aux gates, déviations (journalisées), données lues dans les sources |
| Paramètres des briques | Valeurs des secrets (coffre), capacité des pools de runners |

**On ne recompile jamais pendant l'exécution**, pour 4 raisons : reproductibilité (une tâche = une version = un hash), mesure (scores comparables entre versions), sécurité (politiques vérifiées avant la prod) et performance (le runtime ne lit jamais de YAML).

## 3. Topologie : un runtime central, pas un runtime par personne

| Besoin | Sur le poste | Au centre |
|---|---|---|
| Recevoir Teams, Datadog, ERP | ❌ pas de webhooks entrants, poste éteint la nuit | ✅ toujours joignable |
| Gates, audit, politiques | ❌ contournables, éparpillés | ✅ un seul endroit |
| Écrire dans ADO ou l'ERP | ❌ secrets sur les portables | ✅ coffre, scopes par brique |
| Mises à jour | ❌ N runtimes à maintenir | ✅ un seul déploiement |
| Coût, quotas | ❌ invisibles | ✅ par personne et par flux |

**Un flux inactif ne coûte presque rien au centre** : une IR en cache et quelques entrées dans l'index des automations. Le coût vient des tâches exécutées, pas du nombre de flux. Mille flux personnels ne demandent pas mille runtimes.

```mermaid
flowchart TB
  subgraph DESK["Usine Desktop (une par personne)"]
    AT[Atelier<br/>compilateur TS embarqué]
    CO[Ma console<br/>flux, tâches, gates, artefacts]
    NO[Nœud d'exécution local<br/>outils et fichiers du poste]
    DEV[Mode dev<br/>runtime local de test]
  end
  subgraph CENTRAL["Runtime central (partagé)"]
    IN[Intake<br/>Teams, Datadog, ERP, ADO…]
    OR[Orchestration + Gates<br/>+ Politiques + Audit]
    CX[Connecteurs<br/>sources de vérité]
    RC[Runners cloud<br/>Linux, GPU, Windows]
    EV[Évaluation<br/>+ Catalogue]
  end
  AT -- "PR flux.yaml" --> EV
  CO <-- "API + temps réel" --> OR
  NO -- "pull HTTPS sortant<br/>(aucun port entrant)" --> OR
  OR --> RC
  OR --> CX
  IN --> OR
```

| Où s'exécute une étape | Quand |
|---|---|
| **Runners cloud** | par défaut |
| **Nœud local** (le poste de la personne) | quand une brique l'exige : `placement: workstation` (licence nominative, fichiers locaux, périphérique), cf. doc 08 |
| **Repli** | poste hors ligne : la brique bascule sur son `fallback` (passage de main, attente, runner cloud si autorisé) |

## 4. Usine Desktop

Une app desktop **Tauri + Rust**, sur le même modèle que le client desktop de WOW : authentification par device code (RFC 8628), worker d'arrière-plan, journal local, HTTP sortant uniquement. Le front est le même `@usine/web` (React + `@wow/ui-library`) que la version navigateur.

| Module | Rôle | Techno |
|---|---|---|
| **Accueil « Que doit faire ta factory ? »** | une demande en langage naturel : l'assistant assemble un flux permanent ou lance une tâche ponctuelle, avec les briques communes ; résumé des droits et test à blanc avant activation ; choix de la vue de suivi (Inbox, Kanban, Blueprint, Liste, Teams seulement) | front React + assistant (flux « assembleur ») + compilateur embarqué |
| **Atelier** | construire et modifier ses flux ; validation en direct | front React + compilateur `@usine/compiler` (TS/Effect) embarqué |
| **Ma console** | flux, tâches, gates, artefacts, notifications | front React, API du runtime central |
| **Nœud d'exécution** | exécute les étapes placées sur le poste (Premiere, fichiers locaux, outils sous licence) | runtime Rust (comme `wow-desktop-runtime`) + `@usine/run-agent` (TS) lancé en process, détection des outils installés |
| **Mode dev** | tester un flux localement, sans publier ni coût cloud | runtime C# en **profil local** (§5), lancé comme sidecar |

Le nœud d'exécution est **désactivable** et **visible** : la personne voit ce qui tourne sur sa machine, peut le mettre en pause, et définit ce qu'elle autorise (dossiers accessibles, outils exposés, horaires).

### Sécurité du nœud local

- Il **tire** le travail (pull), aucun port entrant n'est ouvert.
- Il exécute dans un **profil restreint** : dossiers explicitement partagés, outils déclarés dans les briques, egress limité.
- Il ne reçoit **que** les étapes `placement: workstation` des flux de la personne (jamais celles d'un autre).
- Les écritures vers les sources de vérité **passent toujours par le centre** (connecteurs + politiques), jamais depuis le poste.
- Tout est journalisé localement et remonté au centre (audit).

## 5. Le runtime local, c'est le même code : profils d'adapters

L'architecture hexagonale (WOW) permet de faire tourner **le même runtime C#** dans deux profils, qui ne diffèrent que par les adapters branchés sur les ports :

| Port | Profil `server` | Profil `local` (mode dev, desktop) |
|---|---|---|
| Persistance | EF Core + PostgreSQL | EF Core + SQLite |
| Bus / outbox | RabbitMQ | bus en mémoire |
| `IRunnerDriver` | Kubernetes, Firecracker, pools | Docker local, ou process sur le poste |
| `ISecretBroker` | Vault | trousseau de l'OS (credentials de test uniquement) |
| `ISourceOfTruthConnector` | ADO, ERP réels | lecture seule, ou fakes |
| `ITriggerProvider` | webhooks, abonnements | rejeu du journal brut, déclenchement manuel |
| `IGateChannel` | Teams, web, ADO | console desktop |
| `IArtifactStore` | S3 / Azure Blob | dossier local |

- Il n'y a **pas de deuxième runtime à écrire**.
- Les **fakes écrits pour les tests** (règle WOW : pas de mocks) deviennent directement les adapters du profil local.
- Un test d'architecture vérifie que le choix du profil ne se fait **qu'à la racine de composition** (`Usine.AppHost` / `Program.cs`), jamais dans le domaine ni dans l'application.

### Le mode dev (`usine dev`)

```text
usine dev ./flux/formation-alice
  → compile (même compilateur)
  → démarre le runtime en profil local (SQLite, bus mémoire, Docker local)
  → branche les sources en mode rejeu :  --replay teams:#formation --since 7d
  → connecteurs en lecture seule ou fakes : --sor lms=fake, erp=read-only
  → ouvre la console desktop sur la version preview
```

Usages : construire un flux sans réseau, rejouer la semaine passée sur une nouvelle version, déboguer une étape (points d'arrêt entre étapes, inspection des inputs et outputs), et faire tourner les benchmarks d'une brique avant de la proposer au catalogue.

## 6. Plus tard : un mode autonome hors ligne

Pour des automatisations **purement personnelles** sur des données locales (surveiller un dossier, traiter ses propres fichiers), le profil local pourrait tourner en continu sur le poste. Il serait alors limité au tier `personal`, sans aucune écriture dans les sources de vérité partagées, et synchroniserait son journal d'audit au centre quand il est en ligne. Ce n'est pas prévu dans les premiers lots.

## 7. Impact sur la roadmap ([05](./05-roadmap.md))

- **Lot 2** : prévoir dès le départ la **racine de composition par profil** (`server` / `local`) et les fakes réutilisables comme adapters locaux.
- **Lot 7** : le **nœud d'exécution** (`SelfHostedPullDriver` côté serveur, runtime Rust côté poste).
- **Lot 8** : **Usine Desktop** (shell Tauri, atelier et console embarqués, nœud local, mode dev avec rejeu), et la notion de flux personnels et d'équipe dans la console.
- **CLI** : `usine dev`, `usine replay`, et les mêmes commandes accessibles depuis l'app desktop.

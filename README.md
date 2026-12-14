# Usine (nom de travail)

Plateforme **interne** d'orchestration d'agents : chaque personne et chaque équipe assemble ses **flux** à partir d'un catalogue de **briques**. Les flux s'appuient sur les sources de vérité de l'entreprise (Azure DevOps, ERP interne) et sont mesurés en continu.

- **Notre propre modèle**, inspiré de l'[Open Factory Spec](https://github.com/warpdotdev/open-factory-spec) mais sans en dépendre ([D-001](./docs/00-decisions.md)).
- **Agnostique** : aucun éditeur dans le domaine, tout passe par des ports ([11](./docs/11-agnosticisme.md)).
- **Conventions du projet WOW** : C# / .NET 10 hexagonal + DDD pour le runtime, TypeScript + Effect pour la toolchain, le run agent et le front.

> « Usine » est un nom provisoire ([D-009](./docs/00-decisions.md)) : il se remplace partout en une commande.

## Documentation

| Doc | Contenu |
|---|---|
| [00 — Décisions](./docs/00-decisions.md) | Journal des décisions (acceptées, proposées, provisoires) et questions ouvertes |
| [10 — Spécification](./docs/10-specification.md) | **La référence** : modèle, formats (`flux.yaml`, `brick.yaml`, blueprint), composition, héritage, invariants `USN-*`, sémantique d'exécution, modèle canonique |
| [11 — Agnosticisme](./docs/11-agnosticisme.md) | Ports par couche, standards retenus, politique d'adoption et de retrait, veille |
| [01 — Architecture](./docs/01-architecture.md) | Plans (compilation, contrôle, exécution, évaluation), modèle de domaine, exécution des blueprints, sécurité, scaling |
| [02 — Bounded contexts C#](./docs/02-bounded-contexts-csharp.md) | Carte des BCs, structure de la solution, agrégats, use cases, ports et adapters, tests |
| [03 — Toolchain TypeScript + Effect](./docs/03-toolchain-typescript-effect.md) | Packages, modèle canonique (contrat TS ↔ C#), compilateur hexagonal en Effect, run agent et harnesses, front |
| [04 — Métiers](./docs/04-metiers.md) | Adapter les flux à chaque métier : packs, overlays, paramètres, politiques, plugins |
| [05 — Roadmap](./docs/05-roadmap.md) | Liste d'implémentation en 10 lots avec leur definition of done |
| [06 — Orchestrateur modulaire « IKEA »](./docs/06-orchestrateur-modulaire.md) | Briques, modèle pivot et sockets typés, recettes à slots, atelier, connecteurs vers les sources de vérité (ADO, ERP) |
| [07 — Sources d'entrée](./docs/07-sources-entree.md) | Datadog, Teams, ERP, ADO… : pipeline d'ingestion, CloudEvents, connecteur déclaratif CEL, anti-bruit, sécurité |
| [08 — Outils et artefacts](./docs/08-outils-et-artefacts.md) | Outils métier en 5 niveaux d'intégration, où ils tournent, artefacts lourds, exemple du formateur |
| [09 — Topologie et Usine Desktop](./docs/09-topologie-et-desktop.md) | Une app pour tous, des flux par personne ; conception vs exécution ; central vs local ; app desktop ; profils `server` / `local` |
| [12 — Catalogue pour un SaaS de 250 personnes](./docs/12-catalogue-saas-250.md) | Services à la personne, avocats, experts-comptables : contraintes des secteurs, environ 130 briques par métier et par vague, packs verticaux, programmes réglementaires, qui maintient quoi |
| [13 — Exemples Warp adaptés](./docs/13-exemples-warp-adaptes.md) | Les 22 exemples de Warp expliqués, leur équivalent chez vous (ADO, Teams, ERP), 6 flux pour le pilote, 3 flux réécrits dans notre format, et les règles d'écriture des prompts à reprendre |
| [14 — La pile dans le code](./docs/14-pile-dans-le-code.md) | Les 6 couches de la pile « factory » (00 à 05) projetées sur les bounded contexts, packages, hôtes et dépôts ; arborescence ; règles de dépendance testées ; où tourne chaque couche |

## Exemples de code

| Exemple | Contenu |
|---|---|
| [`samples/incident-bot`](./samples/incident-bot) | Bot Teams (Microsoft 365 Agents SDK) qui déclare des incidents dans Azure DevOps ou l'ERP : domaine, use cases, adapters, gate 4 yeux, idempotence, 15 tests. `dotnet test` |
| [`design/maquettes`](./design/maquettes) | Sources de la planche de maquettes (écrans, blueprints, schémas d'architecture) et scripts qui génèrent les graphes |

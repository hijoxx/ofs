# ofs

Runtime et toolchain compatibles avec l'[Open Factory Spec](https://github.com/warpdotdev/open-factory-spec) (v0.1) : définir, exécuter, mesurer et améliorer des « software factories » d'agents **as code**, puis les étendre à d'autres métiers que le développement.

Conventions de code identiques au projet **WOW** : C# / .NET 10 en hexagonal + DDD pour le runtime, TypeScript + Effect pour la toolchain de spec, le Run Agent et le front.

## Proposition d'architecture

| Doc | Contenu |
|---|---|
| [01 — Architecture](./docs/01-architecture.md) | Ce que la spec fixe ou laisse ouvert, les 4 plans (spec, control, data, évaluation), le modèle de domaine, l'exécution des blueprints, la sécurité, le scaling |
| [02 — Bounded contexts C#](./docs/02-bounded-contexts-csharp.md) | Carte des BCs, structure de la solution, agrégats (`BlueprintExecution`, `Run`, …), use cases, ports et adapters, tests |
| [03 — Toolchain TypeScript + Effect](./docs/03-toolchain-typescript-effect.md) | Packages, Factory IR (contrat TS ↔ C#), compilateur hexagonal en Effect, Run Agent et harnesses, front |
| [04 — Métiers](./docs/04-metiers.md) | Adapter la factory à chaque métier : packs, overlays, paramètres, politiques, plugins, généralisation des concepts « code » |
| [05 — Roadmap](./docs/05-roadmap.md) | Liste d'implémentation en 10 lots avec leur definition of done |
| [06 — Orchestrateur modulaire « IKEA »](./docs/06-orchestrateur-modulaire.md) | Catalogue de briques, modèle pivot et sockets typés, recettes à slots, atelier d'assemblage (canvas, YAML, assistant), connecteurs vers les sources de vérité (Azure DevOps, ERP) |
| [07 — Sources d'entrée](./docs/07-sources-entree.md) | Des dizaines de sources (Datadog, Teams, ERP, ADO…) : familles, pipeline d'ingestion, CloudEvents, connecteur déclaratif CEL, agrégation et corrélation anti-bruit, sécurité, scale |
| [08 — Outils et artefacts](./docs/08-outils-et-artefacts.md) | Les outils de chaque métier (Playwright, ffmpeg, Premiere…) en 5 niveaux d'intégration, où ils tournent (cloud, GPU, poste), artefacts lourds, gates et scorers multimodaux, exemple du formateur |
| [09 — Topologie et OFS Desktop](./docs/09-topologie-et-desktop.md) | Une app pour tous, des flux par personne ; conception vs exécution (aucune recompilation au runtime) ; runtime central vs local ; OFS Desktop (atelier, console, nœud local, mode dev) ; même runtime C# en profils `server` / `local` |

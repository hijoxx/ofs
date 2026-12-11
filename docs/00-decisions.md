# 00 — Journal des décisions

> Décisions prises au fil de la conception. Statuts : **Acceptée**, **Proposée** (à confirmer), **Provisoire**, **Remplacée**.
> Toute nouvelle dépendance à un standard ou à un éditeur passe par une entrée ici (cf. [11 §4](./11-agnosticisme.md#4-adopter-ou-retirer-un-standard)).

| # | Décision | Statut | Conséquences | Docs |
|---|---|---|---|---|
| D-001 | **Notre propre modèle et notre propre format**, inspirés de l'Open Factory Spec mais sans dépendance ; pas d'adapter OFS tant qu'aucun besoin concret n'existe | Acceptée | `flux.yaml` + briques = référence ; veille trimestrielle | [10](./10-specification.md), [11](./11-agnosticisme.md) |
| D-002 | **Infrastructure interne**, pas de plateforme hébergée tierce (Warp Factories ou autre) | Acceptée | runtime, catalogue et outils développés en interne | [01](./01-architecture.md) |
| D-003 | **Stack et conventions du projet WOW** : C# / .NET 10 hexagonal + DDD pour le runtime ; TypeScript + Effect pour la toolchain, le run agent et le front ; TDD, mutation ≥ 90 %, tests d'architecture | Acceptée | cf. `CLAUDE.md` de WOW | [02](./02-bounded-contexts-csharp.md), [03](./03-toolchain-typescript-effect.md) |
| D-004 | **Sources de vérité = Azure DevOps et ERP interne** ; les flux ne stockent aucun état métier | Acceptée | connecteurs, modèle pivot, claims, écritures idempotentes | [06](./06-orchestrateur-modulaire.md) |
| D-005 | **Une seule app pour tous, des flux par personne** (personnel / équipe / production), construits à partir d'un catalogue de briques | Acceptée | atelier, catalogue, tiers, politiques héritées | [06](./06-orchestrateur-modulaire.md), [09](./09-topologie-et-desktop.md) |
| D-006 | **Compilé avant exécution, jamais recompilé au runtime** : chaque tâche est épinglée à une version immuable | Acceptée | cycle PR → compile → version → activation | [09 §2](./09-topologie-et-desktop.md#2-conception-et-exécution--deux-espaces-deux-moments) |
| D-007 | **Exécution sur les postes** (Usine Desktop / nœud local) ; **ADO et l'ERP servent de coordinateur** (file, claims, gates, points de reprise) ; un **relais d'événements sans état** pour Teams, Datadog, etc. | Proposée | le runtime central des docs 01, 02 et 09 devient optionnel ; à confirmer avant réécriture de ces docs | [09](./09-topologie-et-desktop.md) |
| D-008 | **Centralisation progressive** selon les besoins : passerelle LLM et télémétrie (phase 2), méta-orchestrateur pour les programmes multi-métiers (phase 3), sur le même runtime placé sur un nœud toujours allumé | Proposée | « centraliser » = décision de placement, pas réécriture | [09](./09-topologie-et-desktop.md) |
| D-009 | **Nom de travail « Usine »** (`usine` en CLI, `@usine/*`, `Usine.*`, codes `USN-xxx`) | Provisoire | remplaçable en une commande | toutes |
| D-010 | **Secteurs clients : services à la personne, avocats, experts-comptables.** La sensibilité des données (santé, secret professionnel) pilote le choix du fournisseur de modèle via la passerelle LLM ; aucune donnée réelle en test (jeux synthétiques) ; tout changement de calcul réglementaire passe par des tests de référence et une gate experte | Proposée | politiques P0 dédiées, 3 packs verticaux, veille réglementaire en flux de production ; à valider avec DPO, RSSI, juristes | [12](./12-catalogue-saas-250.md) |

## Questions ouvertes

1. **D-007** : confirmer le modèle local-first avec ADO / ERP comme coordinateur. Tous les utilisateurs (formateurs compris) ont-ils un compte ADO ?
2. **ERP** : API métier disponible ? Événements ou table d'outbox ? Mécanisme de verrou ou de claim sur un objet ?
3. **Azure DevOps** : Services (cloud) ou Server (sur site) ?
4. **Volumes** : nombre d'événements par jour et pics par source.
5. **Outils métier** : inventaire réel (formateur et autres), et licences (poste uniquement ou VM possibles).
6. **Nom définitif** de la plateforme.
7. **HDS et fournisseurs de modèles** : quels fournisseurs sont acceptables pour les données de santé (SAP) et pour les données couvertes par le secret professionnel ?
8. **Accès support aux données client** : procédure actuelle d'autorisation par le cabinet ou la structure.

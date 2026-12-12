# Exemple : bot Teams qui déclare des incidents dans Azure DevOps ou dans l'ERP

Exemple complet et **compilable** (.NET 10, Microsoft 365 Agents SDK 1.10) qui montre comment Usine
crée des incidents dans une source de vérité depuis Teams, avec les conventions du projet WOW :
hexagonal + DDD, `Result` + `TranslationKey`, snapshots, fakes écrits à la main, tests sociables.

```bash
dotnet test
```

15 tests : 11 sur les use cases (sociables, vrais agrégats, fakes), 4 sur les adapters HTTP (Azure DevOps, ERP).

## Ce que fait le bot

1. Quelqu'un écrit « incident » au bot dans Teams → le bot répond avec un **formulaire** (carte adaptative).
2. À l'envoi, le domaine **route** l'incident :
   - sur notre application SaaS → **Azure DevOps** (work item) ;
   - sur un objet de l'ERP (facture, commande…) → **ERP** (API métier).
3. Si l'incident vise l'ERP, ou s'il est **critique**, il attend une **validation humaine** (gate) :
   la carte devient « Validation requise » avec un bouton pour les approbateurs.
   Pour l'ERP, l'approbateur **ne peut pas être le déclarant** (4 yeux).
4. Sinon il est créé tout de suite ; la carte affiche la référence et un lien.

Garanties :

- **Idempotence** : un double clic ou un retry Teams ne crée jamais deux incidents
  (clé par formulaire ; tag `usine-key-…` côté ADO ; en-tête `Idempotency-Key` côté ERP).
- **Panne de la source de vérité** : la déclaration est gardée, un nouvel essai la crée sans doublon.
- **Aucun secret dans le code** : identité managée pour ADO et pour répondre à Teams.
- **Requêtes entrantes authentifiées** : sans jeton valide de votre tenant, `/api/messages` répond `401`.

## Structure

```text
src/
├── Usine.Kernel.Shared/        Result, TranslationKey, AggregateRoot, IUseCase, horloge
├── Incidents.Domain/           IncidentDeclaration (agrégat), value objects, routage, gate 4 yeux, snapshot
├── Incidents.Application/      DeclareIncidentUseCase, ConfirmIncidentUseCase, ports
├── Incidents.Infrastructure/   AzureDevOpsIncidentTracker, ErpIncidentTracker, repository, DI
└── Incidents.Teams/            adapter primaire : IncidentAgent (SDK Agents), cartes, auth, manifeste
tests/
├── Incidents.Application.UnitTests/     scénarios métier (routage, gate, 4 yeux, idempotence, panne)
└── Incidents.Infrastructure.UnitTests/  requêtes HTTP réellement envoyées à ADO et à l'ERP
```

Le SDK Microsoft n'apparaît **que** dans `Incidents.Teams`. Remplacer Teams par Slack, une console web
ou un webhook ne touche ni le domaine ni les use cases.

## Où vivent les règles métier

| Règle | Où | Pourquoi |
|---|---|---|
| ADO ou ERP selon ce que concerne l'incident | `IncidentRouting` (domaine) | déterministe, testé, identique pour tous les flux |
| Validation obligatoire pour l'ERP et les incidents critiques | `IncidentRouting` + agrégat | politique « écriture via validation » |
| 4 yeux sur l'ERP | `IncidentDeclaration.Confirm` | un agent ou un prompt ne peut pas la contourner |
| Qui peut valider | `ApproverRoster` (domaine) alimenté par un port | en production : un groupe Entra ID |
| Pas de doublon | clé de livraison + adapters idempotents | retries Teams, pannes réseau |

Les agents d'Usine utilisent ces mêmes use cases **comme outils** (exposés en MCP) : l'agent décide
*quand* déclarer un incident ; le code décide *si c'est permis* et *comment* l'écrire.

## Rendre l'app Teams privée à l'entreprise

1. **Entra ID** : créer une inscription d'application **mono-tenant** pour le bot, ou utiliser une identité managée.
2. **Azure Bot** : créer la ressource, type d'application « mono-locataire » (Single Tenant), liée à cette identité ;
   activer le canal Microsoft Teams ; endpoint de messagerie `https://<relais>/api/messages`.
3. **Héberger** `Incidents.Teams` (App Service, Container Apps…) : c'est le seul composant joignable depuis Internet.
   Il n'a besoin, en sortie, que d'ADO et de l'API de l'ERP.
4. **Configurer** `appsettings.json` (section `Bot`, `Connections`, `Incidents`) : aucune valeur secrète.
5. **Manifeste** : compléter `src/Incidents.Teams/manifest/manifest.json`, ajouter deux icônes, zipper.
6. **Publier dans le catalogue de l'organisation** via le centre d'administration Teams
   (applications personnalisées), **jamais** dans le store public. Une stratégie de configuration peut
   pré-installer l'app pour certains groupes seulement.

## Ce qui reste à faire pour la production

- Repository EF Core (PostgreSQL au centre, SQLite sur les postes) à la place du repository en mémoire.
- Outbox : persister « prêt à créer » puis créer de façon asynchrone (pattern WOW), au lieu de l'appel direct.
- Contrat réel de l'API ERP (celui de `ErpIncidentTracker` est une hypothèse).
- Approbateurs issus d'un groupe Entra ID ; carte « Validation requise » envoyée de façon proactive
  au canal d'astreinte, et pas seulement dans la conversation du déclarant.
- Relire `BotAuthentication` avec la documentation Microsoft 365 Agents SDK au moment du déploiement.
- Tests d'architecture (NetArchTest) et mutation (Stryker), comme dans WOW.

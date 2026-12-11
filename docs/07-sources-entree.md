# 07 — Des dizaines de sources en entrée (Datadog, Teams, ERP, …)

> Problème : beaucoup de sources hétérogènes (monitoring, messagerie, ERP, Azure DevOps, e-mail, GED, CI…), chacune avec son format, son authentification, son volume et son niveau de bruit. Il faut pouvoir en ajouter une **sans toucher au runtime**, et éviter qu'une tempête d'alertes Datadog lance 500 agents.
> Ce document détaille le BC **Intake** (docs [01](./01-architecture.md) §5.1 et [02](./02-bounded-contexts-csharp.md)) et les briques `source/*` du doc [06](./06-orchestrateur-modulaire.md).

## 1. Toutes les sources ne se valent pas : 5 familles

| Famille | Exemples | Volume / bruit | Ce qu'on en fait |
|---|---|---|---|
| **Signaux** | Datadog, Sentry, PagerDuty, Azure Monitor, CI en échec | élevé, en rafales | **agréger, corréler, filtrer** avant toute tâche ; souvent matérialiser d'abord un work item dans la source de vérité |
| **Conversations** | Teams (mention du bot, canal surveillé), Slack, e-mail | moyen, intention floue | détecter une **demande** (mention, commande, intention classée) ; répondre dans le fil |
| **Travail / sources de vérité** | Azure DevOps, ERP interne, Jira, outil support | faible à moyen, structuré | déclencheurs directs (changement d'état, création, tag) avec **claim** (doc 06 §6.2) |
| **Documents** | SharePoint, OneDrive, wiki ADO, GED | faible | déclencheurs sur dépôt ou modification de document ; contexte pour les agents |
| **Temps** | cron, fin de mois, fenêtres de clôture | planifié | `schedule.cron` OFS (UTC) |

**Règle de coût** : un **signal** ne doit jamais lancer directement un agent coûteux. Il passe par l'agrégation, puis soit par un worker de triage léger (petit modèle), soit par une matérialisation dans la source de vérité (un work item ADO « Incident »), qui elle déclenche l'orchestrateur.

## 2. Le pipeline d'ingestion (identique pour toutes les sources)

```mermaid
flowchart LR
  subgraph IN["Ofs.Ingress.Api (stateless)"]
    R[Réception<br/>push / pull / subscription] --> A[Authentification<br/>token, signature, OAuth, mTLS]
  end
  A --> RAW[(Journal brut<br/>rétention + rejeu)]
  RAW --> N[Normalisation<br/>→ enveloppe CloudEvents]
  N --> D[Dédup<br/>id de livraison]
  D --> G[Agrégation / debounce<br/>clé de regroupement + fenêtre]
  G --> C[Corrélation<br/>même incident / même objet]
  C --> E[Enrichissement<br/>lien vers l'entité pivot]
  E --> M[Routage<br/>automations de N orchestrateurs]
  M --> CL[Claim]
  CL --> T[Task OFS]
  N -. échec de mapping .-> DLQ[(Dead letter<br/>+ alerte de dérive de schéma)]
```

| Étape | Détail |
|---|---|
| **Réception** | trois modes : *push* (webhook), *pull* (polling ou curseur, typiquement pour l'ERP), *subscription* (abonnement avec renouvellement, typiquement Microsoft Graph pour Teams) |
| **Authentification** | avant toute écriture ; modes OFS `token`, `url-token` et `signature` (`webhooks/*.yaml`), plus OAuth / mTLS pour les sources tirées |
| **Journal brut** | chaque livraison est stockée telle quelle (rétention configurable par source et redaction PII). Cela sert au **rejeu** (nouvelle version d'orchestrateur en mode shadow sur les vrais événements de la semaine) et aux **benchmarks** |
| **Normalisation** | conversion vers une enveloppe commune (§3), déclarative pour la plupart des sources (§4) |
| **Dédup** | `(source, deliveryId)` ; `deliveryIdHeader` OFS pour les webhooks |
| **Agrégation** | `groupBy` (ex. `monitor_id`) + fenêtre (ex. 5 min) : une tempête de 500 alertes devient 1 événement « 500 occurrences » |
| **Corrélation** | `correlationKey` (ex. service + fenêtre de temps, id d'objet ERP) : Datadog + Sentry + message Teams sur le même incident donnent **une** tâche, enrichie au fil de l'eau |
| **Enrichissement** | rattachement à une entité pivot existante (`WorkItem` ADO lié, `BusinessRecord` ERP) |
| **Routage** | index `(source, type)` → automations de **tous** les orchestrateurs, puis évaluation des filtres |
| **Claim** | un seul orchestrateur prend l'objet ; les autres sont notifiés ou ignorent |

Événements de **résolution** : une alerte Datadog « recovered » ou un message « c'est réglé » dans le fil Teams est corrélé à la tâche en cours, qui reçoit un signal (`TaskSignalReceived`). Le worker de scope décide alors d'arrêter, de conclure ou de continuer.

## 3. Enveloppe normalisée : CloudEvents

On ne réinvente pas le format : **CloudEvents 1.0**, avec quelques extensions.

```json
{
  "specversion": "1.0",
  "id": "dd-7f3a…",
  "source": "datadog://acme/monitors/123456",
  "type": "datadog.monitor.triggered",
  "subject": "service:payments-api",
  "time": "2026-12-11T09:12:44Z",
  "datacontenttype": "application/json",
  "data": { "…": "payload d'origine (ou référence au journal brut)" },

  "ofstenant": "acme",
  "ofssourcebrick": "source/datadog@1.4.0",
  "ofsseverity": "high",
  "ofscorrelationkey": "payments-api:2026-12-11T09",
  "ofsgroupcount": 37,
  "ofstrust": "system",
  "ofsattributes": { "service": "payments-api", "env": "prod", "monitorId": "123456", "tags": ["team:pay"] },
  "ofsentityref": "ado:WorkItem/4521"
}
```

- `type` correspond à l'`event` OFS et le préfixe source au `provider` OFS : les automations restent 100 % conformes (`provider: datadog`, `event: monitor.triggered`).
- Les `filter` OFS s'évaluent sur `ofsattributes` (sémantique AND, clés absentes = joker, conforme à la spec).
- `ofstrust` (`system | internal-user | external`) : niveau de confiance du contenu, injecté dans le contexte de l'agent (§7).

## 4. Ajouter une source sans code : le connecteur déclaratif

80 % des sources sont des webhooks JSON. Pour elles, une **brique `source/*`** suffit : un manifeste déclaratif avec des expressions **CEL**, sans aucun code.

```yaml
# bricks/source/datadog/source.yaml
x-ofs-source: "1"
id: source/datadog
family: signal
reception:
  mode: push
  webhook:                       # compilé en webhooks/datadog.yaml (OFS)
    authMode: token
    secretName: DATADOG_WEBHOOK_TOKEN
    deliveryIdHeader: X-Datadog-Delivery-Id   # header personnalisé défini dans le template Datadog
payloadTemplate: |               # à coller dans l'intégration Webhooks de Datadog
  { "id": "$ID", "alertId": "$ALERT_ID", "transition": "$ALERT_TRANSITION",
    "title": "$EVENT_TITLE", "priority": "$PRIORITY", "tags": "$TAGS", "link": "$LINK" }
normalize:                       # expressions CEL évaluées sur le payload
  type: >-
    payload.transition == 'Recovered' ? 'monitor.recovered' : 'monitor.triggered'
  subject: "'service:' + tags.service"
  severity: "payload.priority in ['P1','P2'] ? 'high' : 'low'"
  attributes:
    service: tags.service
    env: tags.env
    monitorId: payload.alertId
    tags: payload.tags.split(',')
  let:
    tags: "payload.tags.split(',').map(t, t.split(':')).filter(p, size(p) == 2).toMap(p, p[0], p[1])"   # fonction CEL fournie par le runtime
events:                          # publié pour le LSP : autocomplétion des events et des clés de filtre
  monitor.triggered: { filterKeys: [service, env, monitorId, tags, severity] }
  monitor.recovered: { filterKeys: [service, env, monitorId], resolves: monitor.triggered }
aggregation:
  groupBy: [attributes.monitorId]
  window: 5m
  maxPerWindow: 1
correlation:
  key: "attributes.service + ':' + string(timestamp(time).getHours())"
read:                            # outils pour les agents (enquête)
  mcpServer: { url: https://mcp.datadoghq.com/… }   # ou serveur MCP interne
  hosts: [api.datadoghq.eu]
trust: system
```

Le compilateur produit les fichiers OFS standards (`webhooks/datadog.yaml`, triggers d'automations) et le runtime charge les règles de normalisation. **Ajouter une source = PR sur le catalogue de briques**, sans redéploiement.

## 5. Les 20 % qui demandent du code : le SDK de source

Pour les sources qui ne se contentent pas d'un webhook (abonnements à renouveler, polling avec curseur, OAuth, pagination), on implémente un plugin C# derrière un port du BC Intake :

```csharp
// Intake.Application/Ports
public interface IInboundSource
{
    SourceId Id { get; }
    ReceptionMode Mode { get; }                     // Push | Pull | Subscription

    // Push : appelé par Ofs.Ingress.Api après authentification
    Result<IReadOnlyList<RawDelivery>> Accept(InboundHttpRequest request);

    // Pull : appelé par Ofs.Scheduler, curseur persisté par le runtime
    Task<Result<PullBatch>> Pull(SourceCursor cursor, CancellationToken ct);

    // Subscription : création + renouvellement avant expiration
    Task<Result<SubscriptionLease>> Subscribe(SubscriptionRequest request, CancellationToken ct);
    Task<Result<SubscriptionLease>> Renew(SubscriptionLease lease, CancellationToken ct);
}

public interface IEventNormalizer           // implémentation générique pilotée par le manifeste CEL,
{                                           // ou spécifique si la source l'exige
    Result<NormalizedEvent> Normalize(RawDelivery delivery, SourceManifest manifest);
}
```

Agrégats Intake associés : `InboundDelivery` (brut, dédup), `SourceSubscription` (lease, expiration, renouvellement), `PullCursor`, `SignalGroup` (agrégation et corrélation, fenêtre ouverte ou fermée).

## 6. Cas concrets

### 6.1 Datadog (signal)

- **Entrée** : intégration Webhooks de Datadog, payload template + header d'authentification (§4).
- **Bruit** : agrégation par moniteur, corrélation par service. Un `monitor.recovered` clôt ou annule la tâche.
- **Lecture** : l'agent d'investigation interroge métriques, logs et traces via le serveur MCP du connecteur (lecture seule, hôtes Datadog dans `networkPolicy`).
- **Recette type** : `recipe/incident` = triage (petit modèle) → création ou mise à jour d'un work item ADO « Incident » (source de vérité) → investigation → proposition de correctif (PR) → gate « prod change ».

### 6.2 Microsoft Teams (conversation + canal de gate)

Teams joue **deux rôles** :

| Rôle | Mécanisme | Remarques |
|---|---|---|
| **Entrée conversationnelle** | **bot Teams** (Bot Framework / Teams SDK) : `@Factory corrige le bug 4521` en canal ou en chat, ou commande | le plus simple et le plus explicite : l'intention est claire et l'utilisateur est identifié (Entra ID) |
| **Surveillance de canal** (optionnel) | **Microsoft Graph change notifications** sur les messages de canal | abonnement **à durée de vie courte, à renouveler en continu** (`IInboundSource.Renew`), consentement admin ou spécifique à la ressource, notifications avec contenu chiffré à déchiffrer ; à réserver aux canaux dédiés (ex. `#support-it`) |
| **Gates** | **Adaptive Cards** avec boutons « Approuver / Réviser » + commentaire | implémentation `TeamsGateChannel : IGateChannel` ; la réponse revient au bot, puis `GateAnswered` |
| **Projection** | réponse dans le fil d'origine : avancement, lien vers la PR ou le work item | le fil Teams est corrélé à la tâche (`ofscorrelationkey` = id de conversation) |

Un message dans un canal surveillé n'est pas forcément une demande. On le fait passer par un **classifieur d'intention** (petit modèle, brique `step/intent-classifier`) avant toute tâche ; sous un seuil de confiance, le bot demande une confirmation.

### 6.3 ERP interne (source de vérité, souvent en pull)

Cf. doc [06 §6.4](./06-orchestrateur-modulaire.md#64-erp-interne) : webhooks si disponibles, sinon curseur, CDC ou polling delta, via `IInboundSource` en mode `Pull`. Les événements ERP sont déjà « propres » (faible bruit) : pas d'agrégation, mais un **claim** systématique.

### 6.4 Les autres sources (même schéma)

| Source | Famille | Mode | Brique |
|---|---|---|---|
| Azure DevOps (Boards, Repos, Pipelines) | travail + signal (build en échec) | push (service hooks) | `source/azure-devops` (dans `connector/azure-devops`) |
| Sentry, Azure Monitor, PagerDuty | signal | push | `source/sentry` (`signatureScheme: sentry`), … |
| E-mail (boîte partagée) | conversation | subscription (Graph) ou IMAP pull | `source/mailbox` |
| SharePoint / OneDrive | document | subscription (Graph) | `source/sharepoint` |
| Formulaires internes, outils maison | variable | push générique | `source/generic-webhook` + mapping CEL |

## 7. Sécurité : tout ce qui entre est potentiellement hostile

Avec beaucoup de sources, la surface d'**injection de prompt** grandit (un message Teams, un titre d'alerte ou une description de work item peuvent contenir des instructions).

- Champ `ofstrust` par source, éventuellement surchargé par l'auteur (`external` pour un e-mail venant de l'extérieur).
- Le contenu est injecté dans le contexte de l'agent **balisé comme donnée non fiable**, jamais comme instruction.
- **Plafond de droits par niveau de confiance** : une tâche née d'une source `external` ne peut pas utiliser d'outils d'écriture sans gate (politique Governance).
- Authentification stricte à l'ingress (rejet avant persistance), rotation des secrets par nom (OFS), IP allowlist quand la source le permet.
- Redaction PII dans le journal brut et dans les transcripts (compliance WOW).

## 8. Scale

| Sujet | Choix |
|---|---|
| **Ingress** | `Ofs.Ingress.Api` stateless, autoscalé ; il répond `202` après écriture dans le journal, sans traitement synchrone |
| **Journal brut à fort volume** | flux append-only partitionné par `tenant/source` : **RabbitMQ Streams** (cohérent avec la stack WOW) ou **Kafka / Azure Event Hubs** si le volume l'exige. Les événements de domaine restent sur RabbitMQ + outbox |
| **Ordre** | garanti par `correlationKey` (même partition), pas globalement |
| **Agrégation / corrélation** | consumers stateful par partition ; fenêtres persistées (agrégat `SignalGroup`) pour survivre aux redémarrages |
| **Routage** | index en mémoire `(tenant, provider, event) → automations` reconstruit à chaque `FactoryVersionActivated` ; filtres CEL **précompilés** |
| **Protection** | rate limit et quota par source et par tenant ; *circuit breaker* : si une source dépasse X tâches par heure, les nouvelles tâches passent en file « à valider » et une alerte est envoyée |
| **Backpressure** | le journal absorbe les pics ; les tâches sont créées au rythme de la capacité des runners |
| **Observabilité** | par source : débit, taux de rejet d'authentification, taux de dédup et d'agrégation, latence ingress → tâche, DLQ, **dérive de schéma** (un champ attendu disparaît du payload) |

## 9. Impact sur la roadmap ([05](./05-roadmap.md))

- **Lot 4 (Intake) étendu** : pipeline complet (journal brut, CloudEvents, dédup, agrégation, corrélation, routage, claim), connecteur déclaratif + CEL, port `IInboundSource` (push, pull, subscription), DLQ et dérive de schéma.
- **Premières sources** : `source/azure-devops`, `source/datadog`, `source/teams` (bot + Adaptive Cards pour les gates), `source/generic-webhook`.
- **Ensuite** : `source/erp-interne` (pull), `source/mailbox`, `source/sharepoint`, `source/sentry`.
- **Rejeu** : `ofs replay --source datadog --since 7d --orchestrator incident@preview --shadow`, pour tester un orchestrateur sur la vraie semaine passée sans rien écrire.

## 10. Questions ouvertes

1. Volume attendu par source (ordre de grandeur événements par jour, pics) : cela décide entre RabbitMQ Streams et Event Hubs / Kafka.
2. Teams : bot seul (explicite, simple), ou aussi surveillance de canaux (plus intrusif, consentements admin) ?
3. Hébergement : tout sur Azure (Event Hubs, Entra ID, Key Vault) vu ADO et Teams, ou neutre ?
4. Liste priorisée des sources pour le premier lot, au-delà de Datadog, Teams, ERP et ADO.

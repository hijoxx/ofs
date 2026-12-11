# 12 — Catalogue de briques pour un éditeur SaaS de 250 personnes (secteur spécialisé)

> Proposition de catalogue initial pour une entreprise tech d'environ 250 personnes qui édite une application SaaS dans un secteur très spécifique (réglementé ou à forte expertise métier).
> Les noms d'outils entre crochets (`[outil support]`, `[CRM]`, `[LMS]`) sont à remplacer par vos outils réels ; tout passe par des connecteurs ([06](./06-orchestrateur-modulaire.md)) et reste interchangeable ([11](./11-agnosticisme.md)).

## 1. Hypothèses

| Population (ordre de grandeur) | Effectif | Outils de référence |
|---|---|---|
| R&D : dev, QA, DevOps/SRE, architecture, data | ~110 | Azure DevOps (Boards, Repos, Pipelines), Datadog, .NET / React |
| Produit et UX | ~15 | ADO, maquettes, `[outil de design]` |
| Support et Customer Success | ~30 | `[outil support]`, ADO, Teams |
| Implémentation / services professionnels (onboarding clients) | ~20 | ADO, `[CRM]`, fichiers clients |
| Formation | ~5 | Premiere, Playwright, `[LMS]`, SharePoint |
| Ventes, avant-vente, marketing | ~35 | `[CRM]`, SharePoint, site web |
| Finance, achats, administration | ~12 | ERP interne |
| RH | ~6 | `[SIRH]`, Teams |
| Juridique, conformité, sécurité (DPO, RSSI) | ~6 | SharePoint, ADO, Datadog |
| IT interne | ~6 | `[outil IT]`, Entra ID |
| Direction | ~5 | Teams, tableaux de bord |

Priorités : **P0** = vague 1 (indispensable au démarrage), **P1** = vague 2, **P2** = vague 3 ou à la demande.

## 2. Le socle transverse (pour tous les métiers)

Maintenu par l'**équipe plateforme**, certifié, utilisé par presque tous les flux.

### 2.1 Sources (d'où vient le travail)

| Brique | Rôle | Prio |
|---|---|---|
| `source/teams` | bot `@Usine` (demandes, commandes), cartes de gate | P0 |
| `source/azure-devops` | changements de work items, PR, builds | P0 |
| `source/schedule` | déclencheurs planifiés (cron UTC) | P0 |
| `source/datadog` | alertes regroupées et corrélées | P0 |
| `source/erp-interne` | changements d'objets ERP (curseur ou polling) | P1 |
| `source/mailbox` | boîte partagée (support, achats, candidatures) | P1 |
| `source/sharepoint` | dépôt ou modification de document | P1 |
| `source/generic-webhook` | tout outil qui sait envoyer un webhook (mapping CEL) | P1 |
| `source/support-tool` | tickets `[outil support]` | P1 |
| `source/crm` | opportunités, comptes `[CRM]` | P2 |

### 2.2 Connecteurs (sources de vérité)

| Brique | Rôle | Écriture | Prio |
|---|---|---|---|
| `connector/azure-devops` | work items, repos, PR, pipelines, wiki ; claims, gates par état | via-gate / direct selon le flux | P0 |
| `connector/erp-interne` | commandes, factures, fournisseurs, notes de frais | lecture seule, puis via-gate | P1 |
| `connector/sharepoint` | documents, versions, métadonnées | via-gate | P1 |
| `connector/support-tool` | tickets, réponses, macros, base de connaissance | via-gate | P1 |
| `connector/lms` | modules de formation, publication | via-gate | P1 |
| `connector/crm` | comptes, contacts, opportunités, activités | via-gate | P2 |
| `connector/sirh` | fiches collaborateurs (champs limités) | lecture seule | P2 |
| `connector/saas-admin` | **votre propre produit** : configuration des tenants clients, feature flags, journaux | lecture seule, puis via-gate | P1 |

> `connector/saas-admin` est spécifique à un éditeur SaaS : il permet aux agents du support, de l'implémentation et de la R&D de lire la configuration réelle d'un client (et plus tard de la modifier sous validation).

### 2.3 Outils

| Brique | Niveau | Usage principal | Prio |
|---|---|---|---|
| `tool/git` | cli | clone, branches, diff | P0 |
| `tool/dotnet-sdk` | cli | build, tests, Stryker | P0 |
| `tool/node` | cli | build front, tests, lint | P0 |
| `tool/playwright` | mcp | tests e2e, reproduction de bugs, captures, vidéos | P0 |
| `tool/office-docs` | cli | lire et produire Word, Excel, PowerPoint, PDF (LibreOffice headless, pandoc) | P0 |
| `tool/sql-readonly` | mcp | requêtes en lecture sur les bases d'analyse (jamais la prod en écriture) | P1 |
| `tool/ffmpeg`, `tool/whisper` | cli | vidéo, sous-titres, transcription de réunions | P1 |
| `tool/premiere-pro` | scripting | finition vidéo sur le poste | P2 |
| `tool/accessibility-audit` | cli | audit d'accessibilité (axe + Playwright) | P1 |
| `tool/sast` | cli | analyse de sécurité du code et des dépendances | P1 |

### 2.4 Runners

| Brique | Pour | Prio |
|---|---|---|
| `runner/poste-proprietaire` | exécution sur le poste du propriétaire du flux (défaut, D-007) | P0 |
| `runner/linux-dotnet` | builds et tests .NET + Node | P0 |
| `runner/linux-light` | flux documentaires (pas de toolchain lourde) | P0 |
| `runner/linux-browser` | Playwright, captures | P0 |
| `runner/always-on` | nœud toujours allumé (incidents, flux d'équipe urgents) | P1 |
| `runner/windows-desktop` | apps Windows, computer use | P2 |

### 2.5 Workers génériques

| Brique | Rôle | Prio |
|---|---|---|
| `worker/coordinateur` | pilote un flux, choisit les transitions | P0 |
| `worker/classifieur-intention` | transforme un message libre en demande typée (ou demande une précision) | P0 |
| `worker/redacteur` | rédaction dans le ton de l'entreprise | P0 |
| `worker/synthetiseur` | résumés de fils, de réunions, de documents longs | P0 |
| `worker/chercheur-interne` | recherche dans le wiki ADO, SharePoint, la base de connaissance | P1 |

### 2.6 Gates et politiques

| Brique | Rôle | Prio |
|---|---|---|
| `gate/validation-simple` | un approbateur, approuver / réviser | P0 |
| `gate/quatre-yeux` | deux approbateurs distincts, différents du demandeur | P0 |
| `gate/relecture-artefact` | lecteur (doc, vidéo, diff) avec commentaires | P0 |
| `gate/prod-change` | changement en production (déploiement, config tenant client) | P0 |
| `policy/secrets-par-nom` | aucun secret en clair, jamais sur les postes | P0 |
| `policy/rgpd-pii` | redaction des transcripts, rétention, données client minimisées | P0 |
| `policy/donnees-client` | aucune donnée client réelle hors des runners autorisés ; jeux anonymisés pour les tests | P0 |
| `policy/envoi-externe` | tout envoi vers un client ou un tiers passe par une gate | P0 |
| `policy/quatre-yeux-financier` | écritures financières ERP : 2 validations | P1 |
| `policy/reglementation-secteur` | règles propres à **votre secteur** (traçabilité, hébergement, validation d'un expert) | P1 |
| `policy/decision-humaine-rh` | aucune décision automatique sur une personne | P1 |

### 2.7 Scorers transverses

| Brique | Mesure | Prio |
|---|---|---|
| `scorer/respect-consignes` | le résultat répond à la demande, sans hors sujet | P0 |
| `scorer/exactitude-sources` | les affirmations sont étayées par les sources lues | P1 |
| `scorer/ton-entreprise` | ton et vocabulaire conformes à la charte | P1 |
| `scorer/donnees-sensibles` | aucune donnée personnelle ou client dans une sortie externe | P0 |

## 3. Briques par métier

### 3.1 R&D : développement (≈ 80 personnes)

| Brique | Type | Rôle | Prio |
|---|---|---|---|
| `recipe/bug-to-pr` | recipe | bug ADO → reproduction → correctif TDD → PR vérifiée | P0 |
| `recipe/story-to-pr` | recipe | user story → spec technique (gate si nouvel agrégat / API publique) → implémentation → PR | P0 |
| `recipe/revue-pr` | recipe | revue automatique d'une PR (layering, tests, sécurité) en commentaires | P0 |
| `recipe/montee-dependances` | recipe | mises à jour de paquets NuGet / npm, tests, PR groupées | P1 |
| `recipe/audit-dette` | recipe | audit périodique (cron) → work items de dette priorisés | P1 |
| `worker/tdd-implementer` | worker | implémente en RED → GREEN, règles WOW | P0 |
| `worker/architecture-reviewer` | worker | hexagonal, DDD, Tell-don't-ask, nommage | P0 |
| `worker/security-reviewer` | worker | OWASP, secrets, dépendances vulnérables | P1 |
| `worker/docs-writer` | worker | doc technique, ADR, wiki ADO | P1 |
| `step/verify-pipeline` | step | lance le pipeline ADO, lit les résultats | P0 |
| `step/mutation-check` | step | Stryker sur le périmètre modifié | P1 |
| `scorer/layering-hexagonal`, `scorer/couverture-mutation` | scorer | barre qualité WOW | P0 |
| skills WOW : `tdd-cycle`, `outbox-pattern`, `secondary-adapter-pattern`, `hateoas-design`… | skills | conventions maison | P0 |

### 3.2 R&D : QA (≈ 10)

| Brique | Rôle | Prio |
|---|---|---|
| `recipe/tests-e2e-depuis-story` | génère et maintient les tests Playwright à partir des critères d'acceptation | P1 |
| `recipe/triage-tests-instables` | analyse les tests instables des pipelines, propose correctifs ou quarantaine **avec gate** | P1 |
| `recipe/campagne-non-regression` | avant release : exécute, résume, ouvre les bugs | P1 |

### 3.3 R&D : DevOps / SRE (≈ 10)

| Brique | Rôle | Prio |
|---|---|---|
| `recipe/incident` | alerte Datadog → work item « Incident » → investigation → mitigation proposée → `gate/prod-change` | P0 |
| `recipe/postmortem` | après résolution : chronologie, causes, actions dans ADO | P1 |
| `recipe/revue-couts-cloud` | rapport mensuel et pistes d'économie | P2 |
| `worker/investigateur` | lit métriques, logs, traces, commits récents | P0 |

### 3.4 R&D : data (≈ 10)

| Brique | Rôle | Prio |
|---|---|---|
| `recipe/question-donnees` | question en langage naturel (Teams) → SQL en lecture seule → réponse + requête justifiée | P1 |
| `recipe/rapport-kpi` | rapport hebdomadaire produit et usage | P1 |
| `scorer/exactitude-sql` | vérifie la requête par rapport à la question | P1 |

### 3.5 Produit et UX (≈ 15)

| Brique | Rôle | Prio |
|---|---|---|
| `recipe/idee-vers-stories` | idée ou besoin client → PRD → découpage en epics et stories ADO (gate PM) | P0 |
| `recipe/synthese-feedback` | agrège tickets support, comptes rendus clients et messages Teams en thèmes priorisés | P1 |
| `recipe/release-notes` | à partir des work items livrés : notes internes, notes client, FAQ | P0 |
| `recipe/veille-secteur` | veille réglementaire et concurrentielle de **votre secteur** (cron) | P1 |
| `recipe/audit-accessibilite` | audit des écrans livrés (Playwright + axe) | P2 |

### 3.6 Support et Customer Success (≈ 30)

| Brique | Rôle | Prio |
|---|---|---|
| `recipe/reponse-ticket` | classification → recherche (base de connaissance, config tenant, historique) → brouillon de réponse → gate agent support | P0 |
| `recipe/bug-depuis-ticket` | reproduction Playwright sur un environnement de recette → work item ADO complet (étapes, captures) | P0 |
| `recipe/maj-base-connaissance` | après résolution : article nouveau ou mis à jour | P1 |
| `recipe/revue-compte-client` | avant un rendez-vous : usage, tickets, risques, opportunités | P1 |
| `scorer/qualite-reponse-support` | exactitude, ton, résolution | P0 |

### 3.7 Implémentation / services professionnels (≈ 20)

| Brique | Rôle | Prio |
|---|---|---|
| `recipe/onboarding-client` | plan de déploiement d'un nouveau client, tâches ADO, suivi | P1 |
| `recipe/import-donnees-client` | fichiers du client → contrôle de qualité → rapport d'anomalies → import via `connector/saas-admin` **avec gate** | P1 |
| `recipe/parametrage-tenant` | cahier de paramétrage → proposition de configuration → `gate/prod-change` | P2 |
| `recipe/compte-rendu-atelier` | transcription d'atelier → compte rendu → actions | P1 |

### 3.8 Formation (≈ 5)

| Brique | Rôle | Prio |
|---|---|---|
| `recipe/module-video` | demande Teams → plan → captation Playwright → montage → relecture → LMS (doc 08) | P0 (pilote) |
| `recipe/maj-tutos-apres-release` | déclenché par `recipe/release-notes` : repère les tutos impactés, propose les mises à jour | P1 |
| `step/quiz` | quiz lié aux objectifs pédagogiques | P1 |

### 3.9 Ventes, avant-vente, marketing (≈ 35)

| Brique | Rôle | Prio |
|---|---|---|
| `recipe/reponse-appel-offres` | cahier des charges → matrice de conformité fonctionnelle → brouillon de réponse (sources : docs produit, réponses passées) → gate avant-vente | P0 |
| `recipe/questionnaire-securite` | questionnaires sécurité et conformité des prospects → réponses sourcées → gate RSSI | P0 |
| `recipe/demo-personnalisee` | scénario de démo adapté au prospect + jeu de données fictif | P2 |
| `recipe/contenu-marketing` | brief → article / page → revue SEO → gate marque (skills `seo-*` de WOW) | P1 |
| `recipe/preparation-rdv` | synthèse compte CRM + actualité du prospect | P2 |

> Pour un SaaS de niche, **appels d'offres et questionnaires sécurité** sont souvent le meilleur retour sur investissement hors R&D : beaucoup de temps d'experts, contenu très répétitif, sources internes disponibles.

### 3.10 Finance, achats, administration (≈ 12)

| Brique | Rôle | Prio |
|---|---|---|
| `recipe/demande-achat` | demande → analyse → `gate/validation-manager` → ERP (doc 06) | P1 |
| `recipe/rapprochement-factures` | factures fournisseurs ↔ commandes ERP, anomalies | P1 |
| `recipe/anomalies-facturation-saas` | contrôle de la facturation clients (abonnements, usage) avant émission | P1 |
| `recipe/cloture-mensuelle` | checklist, contrôles, rapport pour le contrôleur | P2 |

### 3.11 RH (≈ 6)

| Brique | Rôle | Prio |
|---|---|---|
| `recipe/onboarding-collaborateur` | arrivée : tâches IT, accès, matériel, parcours de formation | P1 |
| `recipe/offre-emploi` | fiche de poste → annonce | P2 |
| `recipe/tri-candidatures` | **synthèse seulement**, jamais de rejet automatique (`policy/decision-humaine-rh`) | P2 |

### 3.12 Juridique, conformité, sécurité (≈ 6)

| Brique | Rôle | Prio |
|---|---|---|
| `recipe/revue-contrat-client` | contrat ou DPA client → écarts au playbook → redline → gate juriste | P1 |
| `recipe/preuves-conformite` | collecte périodique de preuves (ADO, pipelines, Datadog, accès) pour les audits (ISO 27001, SOC 2, référentiel du secteur) | P1 |
| `recipe/registre-traitements` | maintien du registre RGPD à partir des changements produit | P2 |
| `recipe/revue-acces` | revue trimestrielle des accès, anomalies, demandes de retrait (gate) | P2 |

### 3.13 IT interne (≈ 6)

| Brique | Rôle | Prio |
|---|---|---|
| `recipe/demande-acces` | demande Teams → vérification du besoin → `gate/quatre-yeux` → création | P1 |
| `recipe/offboarding` | départ : retrait des accès, récupération du matériel, checklist | P1 |

## 4. Programmes transverses (flux qui relient les métiers)

| Programme | Enchaînement | Coordination |
|---|---|---|
| **Release** | stories livrées → `release-notes` → `maj-tutos-apres-release` → `maj-base-connaissance` → contenu marketing | chorégraphie par work items ADO (Epic de release) ; méta-orchestrateur en phase 3 (D-008) |
| **Nouveau client** | signature (CRM) → `onboarding-client` → `import-donnees-client` → `parametrage-tenant` → formation des utilisateurs | Epic ADO par client |
| **Incident majeur** | `incident` → communication client (support, via gate) → `postmortem` → stories correctives | work item « Incident » parent |

## 5. Volume et vagues

| Vague | Contenu | Nombre de briques (environ) |
|---|---|---|
| **Vague 1 (P0)** | socle (sources Teams, ADO, Datadog, schedule ; connecteur ADO ; runners ; gates et politiques de base) + R&D dev + incident + support (réponse, bug depuis ticket) + release notes + appels d'offres et questionnaires sécurité + pilote formation | ~45 |
| **Vague 2 (P1)** | ERP, SharePoint, outil support, LMS, `saas-admin` ; QA, data, implémentation, finance, juridique, IT, RH | ~45 |
| **Vague 3 (P2)** | CRM, flux avancés (paramétrage tenant, démo, clôture, registre), Premiere, Windows | ~20 |

Soit **environ 110 briques** pour couvrir l'entreprise, dont une quarantaine de recettes. Chaque personne n'en assemble que quelques-unes dans ses flux.

## 6. Qui maintient quoi

| Équipe | Briques | Taille indicative |
|---|---|---|
| **Équipe plateforme** | sources, connecteurs, outils, runners, gates et politiques de base, workers génériques, scorers transverses | 3 à 5 personnes au démarrage |
| **Référents métier** (1 par métier, à temps partiel) | recettes, workers et scorers de leur métier, benchmarks sur leurs propres cas | ~10 personnes, 10 à 20 % de leur temps |
| **RSSI / DPO** | politiques (données client, RGPD, réglementation du secteur), revue des connecteurs en écriture | — |

## 7. Pour affiner ce catalogue

1. **Le secteur** : quelle réglementation (hébergement, traçabilité, validation par un expert métier) ? Cela précise `policy/reglementation-secteur` et `recipe/veille-secteur`.
2. **Les outils réels** : outil support, CRM, LMS, SIRH, outil IT. Chacun devient un connecteur.
3. **Le produit lui-même** : existe-t-il une API d'administration des tenants ? C'est la clé de `connector/saas-admin`.
4. **Les irritants mesurés** : où les équipes perdent-elles le plus de temps aujourd'hui ? Ce sont les premières recettes à valider avec un benchmark avant/après.

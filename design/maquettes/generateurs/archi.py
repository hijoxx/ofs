import sys
sys.path.insert(0, '.')
from diag import D, page
OUT='/tmp/claude-0/s/978747805175/scratchpad/canvas/project/'
CARD="background: #FFFFFF; border: 1px solid #C9CED6; border-radius: 10px; padding: 8px 12px; display: flex; align-items: center; justify-content: center; text-align: center; font-size: 13px; line-height: 18px; box-shadow: 0 1px 2px rgba(20,22,26,0.06)"
HOT="background: #F5F8FF; border: 2px solid #2F5BEA; border-radius: 10px; padding: 8px 12px; display: flex; align-items: center; justify-content: center; text-align: center; font-size: 13px; line-height: 18px"
DASH="background: #FFFFFF; border: 2px dashed #8A919E; border-radius: 10px; padding: 8px 12px; display: flex; align-items: center; justify-content: center; text-align: center; font-size: 13px; line-height: 18px"
LBL="color: #3D4350; background: #FFFFFF; border: 1px solid #DDE1E7; border-radius: 999px; font-family: 'JetBrains Mono', monospace; font-size: 11px"
def txt(t, s=None): return f'<span><b>{t}</b>' + (f'<br><span style="color: #5B6270">{s}</span>' if s else '') + '</span>'
def band(d, x, y, w, h, name, bg="#EEF2FB"):
    d.bands.append(f'<div style="position: absolute; left: {x}px; top: {y}px; width: {w}px; height: {h}px; background: {bg}; border-radius: 16px"></div>')
    d.labels.append(f'<div style="position: absolute; left: {x+16}px; top: {y+h-30}px; font-size: 12px; font-weight: 600; color: #3D4350">{name}</div>')
def title(d, t, s):
    d.labels.append(f'<div style="position: absolute; left: 64px; top: 32px; width: {d.w-128}px"><span style="font-family: \'Space Grotesk\', sans-serif; font-size: 24px; font-weight: 600">{t}</span><br><span style="font-size: 13px; color: #5B6270">{s}</span></div>')
D.body0 = D.body
def body(self):
    self.arrows = getattr(self, 'bands', []) + self.arrows
    return D.body0(self, bg="background: #FAFAFB;")
D.body = body
def new(w, h, t):
    d = D(w, h, t); d.bands = []; return d
def lab(d, x, y, w, t): d.label(x, y, w, t, LBL + "; padding: 1px 0")
script = lambda w, h: f'<script type="text/x-dc" data-dc-script data-props=\'{{"$preview":{{"width":{w},"height":{h}}}}}\'>\nclass Component extends DCLogic {{\n  renderVals() {{ return {{}}; }}\n}}\n</script>'

# ---------- 1. Génération à la volée sur le poste ----------
d = new(1680, 1040, 'Génération à la volée sur le poste')
title(d, 'Génération à la volée sur le poste', 'De la demande en langage naturel au flux qui tourne sur le poste, avec les briques communes')
band(d, 48, 128, 952, 640, "Poste de l'utilisateur · Usine Desktop")
band(d, 1140, 128, 380, 640, 'Services partagés (sans état métier)', '#F3EEFC')
C = lambda x, y, t, s=None, st=CARD: d.card(x, y, 240, 96, txt(t, s), st)
C(80, 160, '1 · Prompt', '« Que doit faire ta factory ? »', HOT)
C(400, 160, '2 · Assistant', 'flux « assembleur »')
C(720, 160, 'Catalogue local', 'briques communes, en cache')
C(400, 320, '3 · Compilateur TS', 'composition + invariants USN')
C(80, 320, '4 · Résumé', 'lit / écrit / où / coût', HOT)
C(80, 480, '5 · Runtime local', 'profil local, même code C#')
C(400, 480, "Nœud d'exécution", 'lease, isolation')
C(720, 480, 'Outils du poste', 'Docker, navigateur, Premiere')
R = lambda y, t, s: d.card(1180, y, 300, 96, txt(t, s), CARD)
R(160, 'Passerelle LLM', 'routage par sensibilité, budgets')
R(320, 'ADO Repos + Azure Artifacts', 'dépôts de flux, catalogue versionné')
R(480, "Relais d'événements", 'Teams, Datadog → work items')
R(640, 'Sources de vérité', 'Azure DevOps · ERP interne')
d.seg(320, 208, 399, 208, head=True, aria='Du prompt à l assistant')
d.seg(640, 208, 719, 208, head=True, aria='De l assistant au catalogue local')
d.path([(520, 160), (520, 112), (1330, 112), (1330, 159)], "De l'assistant à la passerelle LLM")
lab(d, 815, 84, 220, 'appels LLM (niveau de sensibilité)')
d.seg(520, 256, 520, 319, head=True, aria='De l assistant au compilateur'); lab(d, 532, 279, 80, 'flux.yaml')
d.seg(400, 368, 321, 368, head=True, aria='Du compilateur au résumé'); lab(d, 328, 340, 64, 'validé')
d.seg(200, 416, 200, 479, head=True, aria='Du résumé au runtime local, après activation'); lab(d, 212, 439, 64, 'activer')
d.seg(320, 528, 399, 528, head=True, aria='Du runtime au nœud d exécution')
d.seg(640, 528, 719, 528, head=True, aria='Du nœud aux outils du poste')
d.path([(1180, 352), (1070, 352), (1070, 208), (961, 208)], 'Des dépôts ADO au catalogue local, synchronisation')
lab(d, 1078, 272, 96, 'synchro')
d.seg(640, 384, 1179, 384, head=True, aria='Du compilateur aux dépôts ADO, version enregistrée'); lab(d, 818, 356, 64, 'version')
d.path([(1330, 576), (1330, 624), (260, 624), (260, 577)], 'Du relais au runtime local, événements')
lab(d, 640, 596, 96, 'événements')
d.path([(200, 576), (200, 688), (1179, 688)], 'Du runtime local aux sources de vérité')
lab(d, 600, 660, 176, 'lecture / écriture (droits)')
d.labels.append('<div style="position: absolute; left: 64px; top: 812px; width: 1552px; font-size: 13px; line-height: 20px; color: #3D4350"><b>Ce qui garantit les règles :</b> l\'assistant n\'assemble que des briques du catalogue ; le compilateur impose les politiques du métier (secret professionnel, santé, écriture via validation) ; rien ne tourne avant le résumé et le test à blanc ; chaque flux est versionné dans ADO avec sa demande d\'origine.<br><b>Pas de runtime central :</b> la coordination entre personnes passe par Azure DevOps et l\'ERP (D-007) ; les services partagés sont sans état métier.</div>')
open(OUT+'ArchiPoste.dc.html','w').write(page(d.title, d.body(), script(1680, 1040)))

# ---------- 2. Topologie local-first ----------
d = new(1680, 1040, 'Topologie local-first')
title(d, 'Topologie local-first', 'Les postes exécutent, Azure DevOps et l\'ERP coordonnent, quelques services sans état complètent')
P = lambda x, t, s, st=CARD: d.card(x, 160, 272, 96, txt(t, s), st)
P(64, 'Poste · Alice', 'formation · flux personnels')
P(384, 'Poste · Karim', 'finance')
P(704, 'Poste · Julien', 'support')
P(1024, '… 250 postes', 'Usine Desktop')
P(1344, 'Nœud toujours allumé', 'incidents, flux urgents', HOT)
d.card(384, 400, 592, 112, txt('Azure DevOps : le coordinateur', 'file de travail, claims, gates, points de reprise, dépôts de flux, catalogue'), HOT)
d.card(1024, 400, 272, 112, txt('ERP interne', 'source de vérité métier'), CARD)
d.card(1344, 400, 272, 112, txt('Passerelle LLM', 'routage par sensibilité, quotas, journal'), CARD)
d.card(64, 640, 272, 96, txt("Relais d'événements", 'sans état · regroupe, déduplique'), CARD)
d.card(704, 640, 272, 96, txt('Télémétrie', 'scores, coûts · phase 2'), DASH)
d.card(1024, 640, 272, 96, txt('Méta-orchestrateur', 'programmes multi-métiers · phase 3'), DASH)
d.card(64, 880, 272, 96, txt('Teams · Datadog · Sentry', 'événements externes'), CARD)
d.path([(200, 256), (200, 456), (383, 456)], 'Du poste d Alice à Azure DevOps'); lab(d, 212, 340, 96, 'work items')
d.seg(520, 256, 520, 399, head=True, aria='Du poste de Karim à Azure DevOps'); lab(d, 532, 320, 152, 'claim · état · reprise')
d.seg(840, 256, 840, 399, head=True, aria='Du poste de Julien à Azure DevOps')
d.seg(1160, 256, 1160, 399, head=True, aria='Des postes à l ERP'); lab(d, 1172, 320, 160, 'droits de la personne')
d.seg(1480, 256, 1480, 399, head=True, aria='Des postes à la passerelle LLM'); lab(d, 1492, 320, 88, 'appels LLM')
d.path([(200, 640), (200, 488), (383, 488)], 'Du relais à Azure DevOps, création de work items'); lab(d, 212, 556, 96, 'work items')
d.seg(200, 880, 200, 737, head=True, aria='Des événements externes au relais'); lab(d, 212, 800, 72, 'webhooks')
d.path([(1160, 640), (1160, 576), (680, 576), (680, 513)], 'Du méta-orchestrateur à Azure DevOps, en phase 3', color='#8A919E', dashed=True)
lab(d, 820, 540, 200, 'pilote les programmes')
d.labels.append('<div style="position: absolute; left: 400px; top: 800px; width: 1216px; font-size: 13px; line-height: 20px; color: #3D4350"><b>Lecture :</b> chaque poste exécute les flux de son propriétaire avec ses propres droits ; les flux d\'équipe sont pris par le premier poste volontaire qui réussit le claim dans ADO ; un poste qui disparaît laisse un point de reprise dans le work item. Les services en pointillés arrivent seulement quand le besoin apparaît (D-008).</div>')
open(OUT+'ArchiTopologie.dc.html','w').write(page(d.title, d.body(), script(1680, 1040)))

# ---------- 3. Cycle de vie d'un flux ----------
d = new(1760, 760, "Cycle de vie d'un flux")
title(d, "Cycle de vie d'un flux", 'Permanent ou ponctuel : toujours généré, compilé et validé avant d\'être exécuté')
K = lambda x, y, t, s=None, st=CARD: d.card(x, y, 240, 96, txt(t, s), st)
K(64, 200, 'Prompt', 'demande en langage naturel', HOT)
K(352, 200, 'Assistant', 'choisit les briques, pose les questions')
K(640, 200, 'flux.yaml', 'origin: prompt')
K(928, 200, 'Compilation', 'composition, invariants, politiques')
d.card(1216, 176, 176, 144, '<span><b>Flux permanent ?</b></span>', "background: #FFF4E5; clip-path: polygon(50% 0, 100% 50%, 50% 100%, 0 50%); display: flex; align-items: center; justify-content: center; text-align: center; font-size: 13px; padding: 24px")
K(1456, 200, 'Test à blanc', 'rejeu, écritures simulées')
K(1456, 400, 'Version immuable', 'Git (ADO) + modelHash')
K(1456, 576, 'Exécutions', 'chaque tâche épinglée à la version', HOT)
K(1184, 400, 'Exécution unique', 'lifetime: once')
K(1184, 576, 'Audit', 'version éphémère conservée')
for x1, x2, a in [(304, 351, 'Du prompt à l assistant'), (592, 639, 'De l assistant au flux.yaml'), (880, 927, 'Du flux.yaml à la compilation'), (1168, 1215, 'De la compilation à la décision')]:
    d.seg(x1, 248, x2, 248, head=True, aria=a)
d.seg(1392, 248, 1455, 248, head=True, aria='Vers le test à blanc, si flux permanent'); lab(d, 1408, 220, 32, 'oui')
d.seg(1304, 320, 1304, 399, head=True, aria='Vers l exécution unique, si tâche ponctuelle'); lab(d, 1316, 352, 32, 'non')
d.seg(1576, 296, 1576, 399, head=True, aria='Du test à blanc à la version, après activation'); lab(d, 1588, 340, 64, 'activer')
d.seg(1576, 496, 1576, 575, head=True, aria='De la version aux exécutions')
d.seg(1304, 496, 1304, 575, head=True, aria='De l exécution unique à l audit')
d.path([(1184, 624), (760, 624), (760, 297)], 'De l audit au flux.yaml, pour garder la tâche comme flux', color='#2F5BEA', dashed=True)
lab(d, 900, 596, 144, 'garder comme flux')
d.labels.append('<div style="position: absolute; left: 928px; top: 312px; width: 240px; text-align: center; font-size: 12px; color: #8A3B00">politiques du métier imposées ici</div>')
d.labels.append('<div style="position: absolute; left: 64px; top: 400px; width: 560px; font-size: 13px; line-height: 20px; color: #3D4350"><b>Modifier un flux</b> = repasser par l\'assistant ou l\'atelier, puis par la compilation : une nouvelle version est créée, les tâches en cours finissent sur l\'ancienne. Rien n\'est jamais recompilé pendant une exécution (D-006).</div>')
open(OUT+'ArchiCycle.dc.html','w').write(page(d.title, d.body(), script(1760, 760)))
print('ok')

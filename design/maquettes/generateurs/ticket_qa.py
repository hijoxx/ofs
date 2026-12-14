import sys, json
sys.path.insert(0, '.')
from diag import D, page
OUT='/tmp/claude-0/s/978747805175/scratchpad/canvas/project/'
MONO="font-family: 'JetBrains Mono', monospace"
AG="background: #FFFFFF; border: 1px solid #C9CED6; border-radius: 10px; padding: 10px 14px; box-shadow: 0 1px 2px rgba(20,22,26,0.06); display: flex; align-items: center"
RT="background: #EEF0F3; border: 1px dashed #8A919E; border-radius: 10px; padding: 10px 14px; display: flex; align-items: center"
HU="background: #F3EEFC; border: 1px solid #C9B6EF; border-radius: 10px; padding: 10px 14px; display: flex; align-items: center"
END="background: #FFFFFF; border: 2px solid #15803D; border-radius: 10px; padding: 10px 14px; display: flex; align-items: center"
IFP="background: #E8EEFD; border: 1px solid #A9BDF5; border-radius: 999px; color: #1E3FB0; " + MONO + "; font-size: 11px; padding: 1px 0"
WHP="background: #FFFFFF; border: 1px solid #C9CED6; border-radius: 999px; color: #3D4350; font-size: 12px; padding: 1px 0"
AMP="background: #FFF4E5; border: 1px solid #F0B37E; border-radius: 999px; color: #8A3B00; " + MONO + "; font-size: 11px; padding: 1px 0"
BLUE, AMBER, GREY = "#2F5BEA", "#C2410C", "#8A919E"
d = D(1640, 2680, 'ticket-to-qa'); d.bands = []
D.body0 = D.body
def body(self):
    self.arrows = self.bands + self.arrows
    return D.body0(self)
D.body = body

def card(x, y, w, h, title, sub, style=AG, gate=None, kind='agent'):
    icon = {'agent': '<svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="#2F5BEA" stroke-width="2" aria-hidden="true"><path d="M12 2l9 5v10l-9 5-9-5V7z"></path><path d="M12 22V12M21 7l-9 5-9-5"></path></svg>',
            'runtime': '<svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="#5B6270" stroke-width="2" aria-hidden="true"><circle cx="12" cy="12" r="3"></circle><path d="M12 2v3M12 19v3M2 12h3M19 12h3M4.9 4.9l2.1 2.1M17 17l2.1 2.1M4.9 19.1L7 17M17 7l2.1-2.1"></path></svg>',
            'human': '<svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="#5B2DA8" stroke-width="2" aria-hidden="true"><circle cx="12" cy="8" r="4"></circle><path d="M4 21v-1a6 6 0 0 1 6-6h4a6 6 0 0 1 6 6v1"></path></svg>',
            'end': '<svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="#15803D" stroke-width="2" aria-hidden="true"><circle cx="12" cy="12" r="9"></circle><path d="M8 12l3 3 5-6"></path></svg>'}[kind]
    g = (f'<br><span style="display: inline-flex; align-items: center; gap: 6px; margin-top: 8px; padding: 2px 10px; {AMP.replace("; padding: 1px 0","")}"><span style="width: 7px; height: 7px; border-radius: 50%; background: {AMBER}"></span>Gate · {gate}</span>') if gate else ''
    d.cards.append(f'<div style="position: absolute; left: {x}px; top: {y}px; width: {w}px; height: {h}px; box-sizing: border-box; {style}"><span style="display: block; width: 100%"><span style="display: inline-flex; align-items: center; gap: 8px; font-family: \'Space Grotesk\', sans-serif; font-weight: 600; font-size: 16px">{icon}{title}</span><br><span style="{MONO}; font-size: 12px; color: #5B6270">{sub}</span>{g}</span></div>')
def lab(x, y, w, t, st): d.label(x, y, w, t, st)

# titre + légende
d.labels.append(f'<div style="position: absolute; left: 64px; top: 36px; width: 900px"><span style="font-family: \'Space Grotesk\', sans-serif; font-size: 24px; font-weight: 600">Blueprint · ticket-to-qa</span><br><span style="font-size: 13px; color: #5B6270">Ton pipeline actuel, avec le coordinateur entre les étapes · données fictives</span></div>')
d.cards.append(f'<div style="position: absolute; left: 1000px; top: 132px; width: 560px; height: 128px; box-sizing: border-box; background: #FFFFFF; border: 1px solid #DDE1E7; border-radius: 12px; padding: 12px 16px; font-size: 12px; line-height: 24px; color: #3D4350"><span><b>Légende</b><br><span style="{IFP}; padding: 1px 8px">if: …</span> règle évaluée par le code &nbsp; <span style="{WHP}; padding: 1px 8px">quand …</span> jugement du coordinateur<br><span style="{AMP}; padding: 1px 8px">Gate</span> validation humaine &nbsp; <span style="background: #EEF0F3; border: 1px dashed #8A919E; border-radius: 6px; padding: 1px 8px">étape runtime</span> sans agent &nbsp; <span style="background: #F3EEFC; border: 1px solid #C9B6EF; border-radius: 6px; padding: 1px 8px">humain</span></span></div>')

L, W = 220, 340; cx = L + W // 2  # 390
N = [  # key, top, h, title, sub, style, gate, kind
 ('analyse', 140, 96, 'Analyse du ticket', 'agent · analyste', AG, None, 'agent'),
 ('maturite', 292, 96, 'Maturité de la spec', 'contrôle code + jugement', AG, None, 'agent'),
 ('provision', 444, 96, "Provisionnement de l'env", 'runtime · step/provision-env', RT, None, 'runtime'),
 ('repro', 596, 96, 'Reproduction', 'agent · verifier (vidéo du symptôme)', AG, None, 'agent'),
 ('plan', 748, 128, 'Plan', 'repro, objets, lien « lancer l\'app »', AG, 'plan-review (toi)', 'agent'),
 ('impl', 932, 96, 'Implémentation', 'agent · tdd-implementer', AG, None, 'agent'),
 ('gates', 1084, 96, 'Gates techniques', 'runtime · encodage, couverture, perf', RT, None, 'runtime'),
 ('adv', 1236, 96, 'Revue adversariale', 'agent · reviewer (autre harness)', AG, None, 'agent'),
 ('draft', 1388, 96, 'Création de la PR draft', 'connecteur ADO · branche, description, lien work item', AG, None, 'agent'),
 ('preuves', 1540, 96, 'Preuves dans la PR', 'runtime · vidéo avant / après, couverture, perf, constats', RT, None, 'runtime'),
 ('relecture', 1692, 128, 'Relecture du draft', 'toi · PR + preuves + env lançable', HU, 'draft-review (toi)', 'human'),
 ('pub', 1876, 96, 'Publication de la PR', 'runtime · ready, relecteurs, tag usine', RT, None, 'runtime'),
 ('bot', 2028, 96, 'Revue automatique', 'agent · pr-reviewer', AG, None, 'agent'),
 ('qa', 2180, 96, 'QA', 'humain · recette', HU, None, 'human'),
 ('fin', 2332, 72, 'Fin', 'PR prête à fusionner', END, None, 'end'),
]
for k, top, h, t, s, st, g, kind in N: card(L, top, W, h, t, s, st, g, kind)
card(680, 292, 280, 96, 'Question au PO', 'gate · réponse attendue', HU, None, 'human')

def bottom(k): n = [x for x in N if x[0] == k][0]; return n[1] + n[2]
def top(k): return [x for x in N if x[0] == k][0][1]
seq = ['analyse','maturite','provision','repro','plan','impl','gates','adv','draft','preuves','relecture','pub','bot','qa','fin']
labels = {('maturite','provision'): ('quand spec mûre', WHP, 128), ('repro','plan'): ('quand reproduit', WHP, 128),
          ('plan','impl'): ('if: approved', IFP, 104), ('gates','adv'): ('if: aucun échec', IFP, 120),
          ('adv','draft'): ('quand rien de bloquant', WHP, 176), ('preuves','relecture'): ('if: preuves complètes', IFP, 160), ('relecture','pub'): ('if: ok', IFP, 64),
          ('bot','qa'): ('quand aucun retour', WHP, 152), ('qa','fin'): ('if: QA validée', IFP, 112)}
for a, b in zip(seq, seq[1:]):
    y1, y2 = bottom(a), top(b)
    d.seg(cx, y1, cx, y2 - 1, head=True, aria=f'De {a} à {b}')
    if (a, b) in labels:
        t, st, w = labels[(a, b)]; lab(cx + 12, (y1 + y2) // 2 - 8, w, t, st)

# maturité → question PO, réponse → analyse
d.seg(560, 340, 679, 340, head=True, aria='De la maturité à la question au PO, si la spec est immature'); lab(580, 312, 80, 'immature', WHP)
d.path([(820, 292), (820, 188), (561, 188)], 'De la question au PO retour vers l analyse, après réponse'); lab(832, 232, 64, 'réponse', WHP)
# boucles gauche
d.path([(L, 840), (172, 840), (172, 780), (L - 1, 780)], 'Du plan vers le plan, en cas de révision', color=AMBER, dashed=True); lab(64, 802, 96, 'revise', AMP)
d.path([(L, 1150), (172, 1150), (172, 980), (L - 1, 980)], 'Des gates techniques retour vers l implémentation, en cas d échec', color=BLUE, dashed=True); lab(64, 1057, 96, 'if: échec', IFP)
# revue adversariale → implémentation (droite)
d.path([(560, 1284), (620, 1284), (620, 1000), (561, 1000)], 'De la revue adversariale retour vers l implémentation, en cas de constats', color=AMBER, dashed=True); lab(632, 1134, 96, 'constats', WHP)

# scope correction
d.bands.append('<div style="position: absolute; left: 700px; top: 1640px; width: 880px; height: 928px; background: #F5F8FF; border: 2px dashed #A9BDF5; border-radius: 16px"></div>')
d.labels.append('<div style="position: absolute; left: 1290px; top: 2528px; width: 280px; text-align: right; font-size: 12px; font-weight: 600; color: #1E3FB0">scope imbriqué · correction</div>')
C = 920; CW = 320; ccx = C + CW // 2  # 1080
card(C, 1680, CW, 96, 'Tri des retours', 'coordinateur · regroupe, classe', AG, None, 'agent')
card(C, 1824, CW, 128, 'Plan de correctif', 'agent · planificateur', AG, 'si structurant (toi)', 'agent')
card(C, 2000, CW, 96, 'Implémentation', 'agent · tdd-implementer', AG, None, 'agent')
card(C, 2144, CW, 96, 'Gates techniques', 'runtime · mêmes seuils', RT, None, 'runtime')
card(C, 2288, CW, 96, 'PR draft de correctif', 'cible la PR de dev', AG, None, 'agent')
card(C, 2432, CW, 96, 'Preuves dans la PR de correctif', 'runtime · avant / après, gates', RT, None, 'runtime')
d.seg(ccx, 1776, ccx, 1823, head=True, aria='Du tri au plan de correctif, si structurant'); lab(ccx + 12, 1792, 140, 'quand structurant', WHP)
d.seg(ccx, 1952, ccx, 1999, head=True, aria='Du plan de correctif à l implémentation'); lab(ccx + 12, 1968, 104, 'if: approved', IFP)
d.seg(ccx, 2096, ccx, 2143, head=True, aria='De l implémentation aux gates')
d.seg(ccx, 2240, ccx, 2287, head=True, aria='Des gates à la PR de correctif'); lab(ccx + 12, 2256, 72, 'if: ok', IFP)
d.seg(ccx, 2384, ccx, 2431, head=True, aria='De la PR de correctif à ses preuves')
d.path([(C + CW, 1728), (1300, 1728), (1300, 2048), (C + CW + 1, 2048)], 'Du tri directement à l implémentation, si les retours sont mineurs'); lab(1312, 1880, 72, 'mineur', WHP)
d.path([(C, 1920), (872, 1920), (872, 1860), (C - 1, 1860)], 'Du plan de correctif vers lui-même, en cas de révision', color=AMBER, dashed=True); lab(804, 1882, 56, 'revise', AMP)
d.path([(C, 2192), (872, 2192), (872, 2048), (C - 1, 2048)], 'Des gates du correctif retour vers l implémentation, en cas d échec', color=BLUE, dashed=True); lab(788, 2112, 72, 'if: échec', IFP)
# entrées dans la correction
d.seg(560, 1704, C - 1, 1704, head=True, aria='De ta relecture du draft vers le tri, si tu as des retours'); lab(592, 1676, 104, 'retours (toi)', WHP)
d.path([(560, 2076), (720, 2076), (720, 1728), (C - 1, 1728)], 'De la revue automatique vers le tri, si retours'); lab(592, 2048, 96, 'retours bot', WHP)
d.path([(560, 2228), (740, 2228), (740, 1752), (C - 1, 1752)], 'De la QA vers le tri, si retours'); lab(592, 2200, 96, 'retours QA', WHP)
# sortie : PR de correctif + preuves → ta relecture
d.path([(ccx, 2528), (ccx, 2600), (100, 2600), (100, 1760), (L - 1, 1760)], 'De la PR de correctif retour vers ta relecture du draft', color=BLUE)
lab(112, 2172, 80, 'relecture', WHP)

script = '<script type="text/x-dc" data-dc-script data-props=\'{"$preview":{"width":1640,"height":2680}}\'>\nclass Component extends DCLogic {\n  renderVals() { return {}; }\n}\n</script>'
open(OUT + 'BlueprintTicketQA.dc.html', 'w').write(page('Blueprint · ticket-to-qa', d.body(), script))
print('ok')

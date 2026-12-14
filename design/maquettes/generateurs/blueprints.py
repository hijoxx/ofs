import json, sys
sys.path.insert(0, '.')
from diag import D, page
OUT='/tmp/claude-0/s/978747805175/scratchpad/canvas/project/'
ICON = {
 'start': '<svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="#3D4350" stroke-width="2" aria-hidden="true"><path d="M21 15a2 2 0 0 1-2 2H7l-4 4V5a2 2 0 0 1 2-2h14a2 2 0 0 1 2 2z"></path><path d="M12 7v6M9 10h6"></path></svg>',
 'end': '<svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="#3D4350" stroke-width="2" aria-hidden="true"><circle cx="12" cy="12" r="9"></circle><path d="M8 12l3 3 5-6"></path></svg>',
}
def cube(c): return f'<svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="{c}" stroke-width="2" aria-hidden="true"><path d="M12 2l9 5v10l-9 5-9-5V7z"></path><path d="M12 22V12M21 7l-9 5-9-5"></path></svg>'
MONO="font-family: 'JetBrains Mono', monospace; font-size: 12px"
CARD="background: #FFFFFF; border: 1px solid #C9CED6; border-radius: 10px; padding: 12px 16px; box-shadow: 0 1px 2px rgba(20,22,26,0.06)"
PILL="background: #FFFFFF; border: 1px solid #C9CED6; border-radius: 999px; padding: 0 2px; " + MONO
APILL="background: #FFF4E5; border: 1px solid #F0B37E; border-radius: 999px; color: #8A3B00; " + MONO

def node_inner(k, title, icon, worker=None, gate=None, extra=None, end=False):
    rows = [f'<span style="display: flex; justify-content: space-between; align-items: center; gap: 8px"><span style="display: inline-flex; align-items: center; gap: 8px; font-family: \'Space Grotesk\', sans-serif; font-weight: 600; font-size: 16px">{icon}{title}</span><span style="font-size: 12px; color: #5B6270">{{{{n.{k}.right}}}}</span></span>']
    if not end or True:
        rows.append(f'<span style="display: flex; flex-wrap: wrap; gap: 4px; align-items: center; margin-top: 8px; min-height: 14px"><sc-for list="{{{{n.{k}.sq}}}}" as="q" hint-placeholder-count="2"><span style="width: 12px; height: 12px; border-radius: 3px; background: {{{{q.c}}}}"></span></sc-for><span style="{MONO}; color: #3D4350">{{{{n.{k}.brick}}}}</span></span>')
    if extra: rows.append(f'<span style="display: block; margin-top: 8px; {MONO}; color: #5B6270">{extra}</span>')
    if gate: rows.append(f'<span style="display: inline-flex; align-items: center; gap: 6px; margin-top: 8px; padding: 3px 10px; {APILL}"><span style="width: 7px; height: 7px; border-radius: 50%; background: #C2410C"></span>Gate · {gate}</span>')
    if worker: rows.append(f'<span style="display: block; margin-top: 8px; {MONO}; color: #5B6270">Worker : {worker}</span>')
    return '<span style="display: block; width: 100%">' + ''.join(rows) + '</span>'

def build(fname, title, subtitle, W, H, nodes, edges, src, data, preview_h):
    d = D(W, H, title)
    d.labels.append(f'<div style="position: absolute; left: 64px; top: 36px; width: {W-128}px"><span style="font-family: \'Space Grotesk\', sans-serif; font-size: 22px; font-weight: 600">{title}</span><br><span style="font-size: 13px; color: #5B6270">{subtitle}</span></div>')
    L, CW = 300, 400
    for k, (top, h, t, icon, worker, gate, extra, end) in nodes.items():
        d.card(L, top, CW, h, node_inner(k, t, icon, worker, gate, extra, end), CARD)
    for e in edges: e(d)
    # source pill
    sx, sy, sw, stext = src
    d.card(64, sy-20, sw, 40, f'<span style="display: inline-flex; align-items: center; gap: 8px; {MONO}; color: #3D4350"><svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="#2F5BEA" stroke-width="2" aria-hidden="true"><path d="M4 12h16M12 4v16"></path></svg>{stext}</span>', "background: #FFFFFF; border: 1px solid #C9CED6; border-radius: 999px; display: flex; align-items: center; justify-content: center; padding: 0 12px")
    d.seg(64+sw, sy, L-1, sy, head=True, dashed=True, aria=f"Des sources vers Début")
    script = ('<script type="text/x-dc" data-dc-script data-props=\'{"mode":{"editor":"enum","options":["live","apercu"],"default":"live"},"$preview":{"width":%d,"height":%d}}\'>\n'
              'class Component extends DCLogic {\n  renderVals() {\n    const mode = this.props.mode ?? "live";\n    const D = %s;\n'
              '    const C = { b: "#2F5BEA", a: "#E0A100", g: "#15803D", x: "#C9CED6", p: "#D63384" };\n'
              '    const n = {};\n    for (const k of Object.keys(D)) {\n      const v = D[k];\n'
              '      n[k] = mode === "live"\n        ? { right: v.runs + (v.runs > 1 ? " runs" : " run"), sq: (v.sq || "").split("").map((c) => ({ c: C[c] })), brick: v.more || "" }\n'
              '        : { right: v.cert || "", sq: [], brick: v.brick || "" };\n    }\n    return { n };\n  }\n}\n</script>') % (W, preview_h, json.dumps(data, ensure_ascii=False))
    open(OUT+fname, 'w').write(page(title, d.body(), script))

AM = dict(color="#C2410C", dashed=True)
def v(top_bottom, next_top, aria, x=500): return lambda d: d.seg(x, top_bottom, x, next_top-1, head=True, aria=aria)
def lab(x, y, w, t, amber=False): return lambda d: d.label(x, y, w, t, (APILL if amber else PILL) + "; padding: 1px 0")

# ---------- Formation ----------
fn = {
 'start': (112, 80, 'Début', ICON['start'], 'coordinateur', None, None, False),
 'plan': (248, 96, 'Plan pédagogique', cube('#2F5BEA'), 'ingenieur-pedagogique', None, None, False),
 'scen': (400, 96, 'Scénario de démo', cube('#2F5BEA'), 'scenariste-demo', None, None, False),
 'capt': (552, 96, 'Captation', cube('#7C3AED'), 'captation-playwright', None, None, False),
 'mont': (704, 96, 'Montage', cube('#7C3AED'), 'montage-auto', None, None, False),
 'rel':  (856, 132, 'Relecture', cube('#C2410C'), 'coordinateur', 'Relecture formateur', None, False),
 'pub':  (1044, 132, 'Publication LMS', cube('#15803D'), 'publication-lms', 'Écriture via validation', None, False),
 'end':  (1232, 80, 'Fin', ICON['end'], None, None, None, True),
}
fe = [
 v(192, 248, 'De Début à Plan pédagogique'), v(344, 400, 'De Plan à Scénario'), v(496, 552, 'De Scénario à Captation'),
 v(648, 704, 'De Captation à Montage'), v(800, 856, 'De Montage à Relecture'),
 v(988, 1044, 'De Relecture à Publication, si approuvée'), lab(512, 1008, 88, 'approuvée', True),
 v(1176, 1232, 'De Publication à Fin'),
 lambda d: d.path([(300, 944), (252, 944), (252, 752), (299, 752)], 'De Relecture retour vers Montage, en cas de révision', **AM),
 lab(168, 840, 72, 'révision', True),
 lambda d: d.path([(700, 296), (780, 296), (780, 1272), (701, 1272)], 'De Plan à Fin, si ce n\'est pas une demande de tuto'),
 lab(792, 776, 96, 'pas un tuto'),
]
fdata = {
 'start': {'runs': 4, 'sq': 'bbbb', 'cert': 'source/teams', 'brick': ''},
 'plan': {'runs': 1, 'sq': 'b', 'cert': 'équipe', 'brick': 'worker/ingenieur-pedagogique@1.1'},
 'scen': {'runs': 0, 'sq': '', 'cert': 'équipe', 'brick': 'worker/scenariste-demo@1.0'},
 'capt': {'runs': 1, 'sq': 'p', 'cert': 'certifiée', 'brick': 'step/captation-playwright@1.2'},
 'mont': {'runs': 1, 'sq': 'p', 'cert': 'certifiée', 'brick': 'step/montage-auto@1.3'},
 'rel':  {'runs': 1, 'sq': 'a', 'cert': 'certifiée', 'brick': 'gate/relecture-artefact@1.0'},
 'pub':  {'runs': 0, 'sq': '', 'cert': 'certifiée', 'brick': 'step/publication-lms@1.0'},
 'end':  {'runs': 12, 'sq': 'xxxxxxxg', 'more': '+5', 'cert': '', 'brick': ''},
}
build('BlueprintFormation.dc.html', 'Blueprint · formation-tutos-teams', 'Flux personnel d\'Alice · données fictives', 960, 1376, fn, fe, (64, 152, 160, 'Teams · #formation'), fdata, 1376)

# ---------- Dev ----------
dn = {
 'start': (112, 80, 'Début', ICON['start'], 'coordinateur', None, None, False),
 'tri':   (248, 96, 'Triage', cube('#2F5BEA'), 'triager', None, None, False),
 'spec':  (400, 132, 'Spec', cube('#C2410C'), 'spec-writer', 'Validation schéma', None, False),
 'impl':  (588, 124, 'Implémentation ⟲ Revue', cube('#D63384'), 'tdd-implementer', None, 'scope : implementer ⇄ architecture-reviewer', False),
 'ver':   (768, 96, 'Vérification', cube('#7C3AED'), 'mutation-verifier', None, None, False),
 'liv':   (920, 96, 'Livraison', cube('#3D4350'), 'coordinateur', None, None, False),
 'end':   (1072, 80, 'Fin', ICON['end'], None, None, None, True),
}
de = [
 v(192, 248, 'De Début à Triage'),
 v(344, 400, 'De Triage à Spec, si une spec est nécessaire'), lab(512, 363, 120, 'spec nécessaire'),
 v(532, 588, 'De Spec à Implémentation, si la spec est approuvée'), lab(512, 551, 120, 'spec approuvée', True),
 v(712, 768, 'D\'Implémentation à Vérification'),
 v(864, 920, 'De Vérification à Livraison, si le pipeline est vert'), lab(512, 883, 104, 'pipeline vert'),
 v(1016, 1072, 'De Livraison à Fin'),
 lambda d: d.path([(300, 488), (252, 488), (252, 444), (299, 444)], 'De Spec vers Spec, en cas de révision', **AM),
 lab(168, 458, 72, 'révision', True),
 lambda d: d.path([(300, 816), (252, 816), (252, 671), (299, 671)], 'De Vérification retour vers Implémentation, si le pipeline est rouge', **AM),
 lab(128, 735, 112, 'pipeline rouge', True),
 lambda d: d.path([(700, 312), (760, 312), (760, 627), (701, 627)], 'De Triage à Implémentation, si le changement est bien défini'),
 lab(772, 461, 88, 'bien défini'),
 lambda d: d.path([(700, 280), (880, 280), (880, 968), (701, 968)], 'De Triage à Livraison, pour une simple question'),
 lab(892, 616, 72, 'question'),
]
ddata = {
 'start': {'runs': 6, 'sq': 'bbbbbb', 'cert': 'source/azure-devops', 'brick': ''},
 'tri':   {'runs': 2, 'sq': 'bb', 'cert': 'certifiée', 'brick': 'worker/triager@2.0'},
 'spec':  {'runs': 1, 'sq': 'a', 'cert': 'certifiée', 'brick': 'worker/spec-writer@1.4'},
 'impl':  {'runs': 5, 'sq': 'pppap', 'cert': 'certifiée', 'brick': 'step/tdd-review-loop@2.1'},
 'ver':   {'runs': 2, 'sq': 'bb', 'cert': 'certifiée', 'brick': 'step/verify-pipeline@1.3'},
 'liv':   {'runs': 2, 'sq': 'bg', 'cert': 'certifiée', 'brick': 'worker/coordinateur@1.0'},
 'end':   {'runs': 48, 'sq': 'xxxxxxxxg', 'more': '+39', 'cert': '', 'brick': ''},
}
build('BlueprintDev.dc.html', 'Blueprint · bug-to-pr', 'Flux d\'équipe Dev Plateforme · données fictives', 1040, 1216, dn, de, (64, 152, 180, 'ADO · Datadog · Teams'), ddata, 1216)
print('ok')

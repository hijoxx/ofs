import sys, re
sys.path.insert(0, '.')
from diag import D
P='/tmp/claude-0/s/978747805175/scratchpad/canvas/project/Atelier.dc.html'
MONO="font-family: 'JetBrains Mono', monospace; font-size: 12px"
APILL="background: #FFF4E5; border: 1px solid #F0B37E; border-radius: 999px; color: #8A3B00; " + MONO
PILL="background: #FFFFFF; border: 1px solid #C9CED6; border-radius: 999px; " + MONO
d = D(1040, 1376, 'atelier')
def node(k, x, y, w, h, slot, extra=''):
    d.cards.append(
      f'<button type="button" onClick="{{{{g.{k}.pick}}}}" style="position: absolute; left: {x}px; top: {y}px; width: {w}px; height: {h}px; box-sizing: border-box; text-align: left; font: inherit; color: #14161A; cursor: pointer; padding: 12px 16px; border-radius: 10px; border: {{{{g.{k}.border}}}}; background: {{{{g.{k}.bg}}}}; box-shadow: 0 1px 2px rgba(20,22,26,0.06)">'
      f'<span style="display: block"><span style="display: flex; justify-content: space-between; gap: 8px; align-items: center"><b style="font-family: \'Space Grotesk\', sans-serif; font-size: 16px">{slot}</b><span style="font-size: 12px; color: #5B6270">{{{{g.{k}.cert}}}}</span></span>'
      f'<span style="display: block; margin-top: 6px; {MONO}; color: {{{{g.{k}.nameColor}}}}">{{{{g.{k}.brick}}}}</span>{extra}'
      f'<span style="display: block; margin-top: 6px; {MONO}; font-size: 11px; color: #5B6270">{{{{g.{k}.io}}}}</span></span></button>')
L, W = 260, 380
node('s0', L, 112, W, 96, 'Début · déclencheur')
node('s1', L, 264, W, 96, 'Plan')
node('s2', L, 416, W, 96, 'Scénario')
node('s3', L, 568, W, 96, 'Captation')
node('s4', L, 720, W, 96, 'Montage')
node('s5', L, 872, W, 128, 'Relecture', f'<span style="display: inline-flex; align-items: center; gap: 6px; margin-top: 6px; padding: 2px 10px; {APILL}"><span style="width: 7px; height: 7px; border-radius: 50%; background: #C2410C"></span>Gate · relecture formateur</span>')
node('s8', L, 1056, W, 128, 'Publication LMS', f'<span style="display: inline-flex; align-items: center; gap: 6px; margin-top: 6px; padding: 2px 10px; {APILL}"><span style="width: 7px; height: 7px; border-radius: 50%; background: #C2410C"></span>Gate · écriture via validation</span>')
node('s7', 720, 416, 216, 96, 'Quiz')
node('s6', 720, 976, 216, 96, 'Finition')
d.cards.append(f'<div style="position: absolute; left: {L}px; top: 1240px; width: {W}px; height: 72px; box-sizing: border-box; padding: 12px 16px; border-radius: 10px; border: 1px solid #C9CED6; background: #FFFFFF; display: flex; align-items: center"><span><b style="font-family: \'Space Grotesk\', sans-serif; font-size: 16px">Fin</b><br><span style="{MONO}; color: #5B6270">réponse dans le fil Teams</span></span></div>')
d.cards.append(f'<div style="position: absolute; left: 48px; top: 140px; width: 168px; height: 40px; box-sizing: border-box; border-radius: 999px; border: 1px dashed #2F5BEA; background: #F5F8FF; display: flex; align-items: center; justify-content: center; {MONO}; color: #1E3FB0">+ source</div>')
cx = L + W//2  # 450
seq = [(208, 264), (360, 416), (512, 568), (664, 720), (816, 872), (1000, 1056), (1184, 1240)]
for a, b in seq: d.seg(cx, a, cx, b-1, head=True, aria='Transition vers l étape suivante')
d.label(462, 1020, 88, 'approuvée', APILL + '; padding: 1px 0')
d.seg(216, 160, L-1, 160, head=True, dashed=True, color="#2F5BEA", aria='Ajouter une source au début')
d.path([(L, 960), (212, 960), (212, 768), (L-1, 768)], 'De Relecture retour vers Montage, en cas de révision', color="#C2410C", dashed=True)
d.label(128, 856, 72, 'révision', APILL + '; padding: 1px 0')
d.path([(L+W, 312), (828, 312), (828, 415)], 'De Plan vers Quiz, en parallèle')
d.label(690, 284, 96, 'en parallèle', PILL + '; padding: 1px 0')
d.path([(936, 464), (968, 464), (968, 1160), (L+W+1, 1160)], 'De Quiz vers Publication')
d.path([(L+W, 976), (680, 976), (680, 1024), (719, 1024)], 'De Relecture vers Finition, si une finition est souhaitée')
d.path([(828, 1072), (828, 1110), (L+W+1, 1110)], 'De Finition vers Publication')
graph = d.body()
block = ('<sc-if value="{{isCanvas}}" hint-placeholder-val="{{ true }}">\n'
 '<div class="card" style="padding: 0; overflow: hidden; position: relative">\n'
 '<div style="position: absolute; right: 12px; top: 12px; z-index: 2; display: flex; gap: 4px; align-items: center; background: #fff; border: 1px solid #DDE1E7; border-radius: 8px; padding: 4px 8px; font-size: 12px; color: #3D4350"><span aria-hidden="true">−</span><span>59 %</span><span aria-hidden="true">+</span></div>\n'
 '<div style="width: 614px; height: 812px; overflow: hidden">\n<div style="width: 1040px; transform: scale(0.59); transform-origin: 0 0">\n'
 + graph + '\n</div>\n</div>\n</div>\n</sc-if>')
s = open(P).read()
a = s.index('<sc-if value="{{isCanvas}}"'); b = s.index('<sc-if value="{{isYaml}}"')
s = s[:a] + block + '\n' + s[b:]
# renderVals: expose g
s = s.replace("    const cur = S[this.state.sel];",
"""    const g = {};
    S.forEach((x, i) => {
      const on = i === this.state.sel;
      g['s' + i] = {
        brick: x.brick, io: x.in + '  →  ' + x.out, cert: x.empty ? 'slot vide' : (x.sub || ''),
        border: on ? '2px solid #2F5BEA' : (x.empty ? '2px dashed #B42318' : '1px solid #C9CED6'),
        bg: on ? '#F5F8FF' : (x.empty ? '#FFF5F4' : '#FFFFFF'),
        nameColor: x.empty ? '#B42318' : '#3D4350',
        pick: () => this.setState({ sel: i }),
      };
    });
    const cur = S[this.state.sel];""")
s = s.replace("      cats, bricks, slots, modes, yaml,", "      cats, bricks, slots, modes, yaml, g,")
open(P, 'w').write(s)
print('ok')

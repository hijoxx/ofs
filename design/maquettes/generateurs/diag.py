# Générateur de diagrammes pour le canvas : cartes placées + flèches svg (format "diagrams.md")
import html
class D:
    def __init__(s, w, h, title):
        s.w, s.h, s.title = w, h, title
        s.arrows, s.cards, s.labels, s.mid = [], [], [], 0
    def seg(s, x1, y1, x2, y2, head=False, color="#8A919E", dashed=False, sw=2, aria=None):
        hh = 2*sw if head else 0
        dash = "; stroke-dasharray: 6 6" if dashed else ""
        defs = mend = ""
        if head:
            s.mid += 1; mid = f"dc-arrow-head-filled-{s.mid}"
            defs = (f'<defs><marker id="{mid}" orient="auto" markerWidth="5" markerHeight="5" refX="2" refY="2" overflow="visible">'
                    f'<path d="M0 0 L4 2 L0 4 Z" fill="{color}" stroke="none" style="stroke: none; fill: {color}; fill: context-stroke"/></marker></defs>')
            mend = f' marker-end="url(#{mid})"'
        a11y = f'role="img" aria-label="{html.escape(aria)}"' if (aria and head) else 'aria-hidden="true"'
        if y1 == y2:
            n = abs(x2-x1); left = min(x1, x2); top = y1-4
            d = f"M 0 4 L {n-hh} 4" if x2 > x1 else f"M {n} 4 L {hh} 4"
            W, H = n, 8
        else:
            n = abs(y2-y1); left = x1-4; top = min(y1, y2)
            d = f"M 4 0 L 4 {n-hh}" if y2 > y1 else f"M 4 {n} L 4 {hh}"
            W, H = 8, n
        s.arrows.append(f'<svg {a11y} width="{W}" height="{H}" viewBox="0 0 {W} {H}" preserveAspectRatio="none" style="position: absolute; left: {left}px; top: {top}px; width: {W}px; height: {H}px; overflow: visible; fill: none; stroke: {color}; stroke-width: {sw}; stroke-linecap: round; stroke-linejoin: round{dash}">{defs}<path d="{d}"{mend}></path></svg>')
    def path(s, pts, aria, **kw):
        for i in range(len(pts)-1):
            last = i == len(pts)-2
            s.seg(*pts[i], *pts[i+1], head=last, aria=aria if last else None, **kw)
    def card(s, x, y, w, h, inner, style=""):
        s.cards.append(f'<div style="position: absolute; left: {x}px; top: {y}px; width: {w}px; height: {h}px; box-sizing: border-box; {style}">{inner}</div>')
    def label(s, x, y, w, text, style=""):
        s.labels.append(f'<div style="position: absolute; left: {x}px; top: {y}px; width: {w}px; text-align: center; font-size: 12px; line-height: 16px; {style}">{text}</div>')
    def body(s, bg="background-color: #F1F2F4; background-image: radial-gradient(#D3D6DC 1px, transparent 1px); background-size: 16px 16px;"):
        return (f'<div style="position: relative; width: {s.w}px; height: {s.h}px; {bg} font-family: Inter, system-ui, sans-serif; color: #14161A; overflow: hidden">\n'
                + "\n".join(s.arrows) + "\n" + "\n".join(s.cards) + "\n" + "\n".join(s.labels) + "\n</div>")

HEAD = '''<!doctype html>
<html lang="fr">
<head>
<meta charset="utf-8">
<title>{title}</title>
<script src="./support.js"></script>
</head>
<body>
<x-dc>
<helmet>
<link rel="preconnect" href="https://fonts.googleapis.com">
<link href="https://fonts.googleapis.com/css2?family=Inter:wght@400;500;600&family=Space+Grotesk:wght@500;600&family=JetBrains+Mono:wght@400;500&display=swap" rel="stylesheet">
<style>
body{{margin:0}}
a{{color:#2F5BEA}}a:hover{{color:#1E3FB0}}
</style>
</helmet>
'''
def page(title, body, script):
    return HEAD.format(title=title) + body + "\n</x-dc>\n" + script + "\n</body>\n</html>\n"

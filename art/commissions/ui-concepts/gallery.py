"""Build the offline review page and check the lossless exports."""

from pathlib import Path
from PIL import Image

out = Path(__file__).resolve().parent
dirs = sorted(out.glob("0*-*"))


def screens(d):
    return sorted(d.glob("*.png"))


assert [len(screens(d)) for d in dirs] == [35] + [3] * 8
leaves = out / "08-Marginalia" / "Loose Leaves"
extra = sorted(leaves.glob("0*.png"))
assert len(extra) == 8
extra.insert(3, extra.pop())
torn = leaves.parent / "Torn Paper"
art = sorted(torn.glob("0*.png"))
assert len(art) == 8
for folder in dirs + [leaves, torn]:
    for f in extra if folder == leaves else art if folder == torn else screens(folder):
        with Image.open(f) as im, Image.open(folder / "layers" / f.name) as ui:
            assert (
                im.size == ui.size == (1920, 1080)
                and im.mode == "RGB"
                and ui.mode == "RGBA"
            )
            im.load()
            ui.load()
            lo, hi = ui.getchannel("A").getextrema()
            modal = 22 <= int(f.name[:2]) <= 26 or (
                folder == leaves and f in extra[-2:]
            )
            modal = modal or (folder == torn and f in art[-2:])
            assert hi == 255 and (0 < lo < 150 if modal else lo == 0), f
sections = [("Compare the same moment", sorted(out.glob("compare-*.png")))]
sections.extend([(d.name[3:], screens(d)[:3]) for d in dirs])
items = screens(dirs[0])
sections.extend(
    [
        ("Rainbell · Daily life", items[3:17] + items[33:]),
        ("Watching the island", items[17:21]),
        ("Menus & local saves", items[21:26]),
        ("Future · Furnishing", items[26:30]),
        ("Future · Town life", items[30:33]),
        ("Studio studies", sorted((out / "studies").glob("0*.png"))),
    ]
)
sections.insert(0, ("Marginalia · Loose Leaves", [leaves / "options.png"] + extra))
sections.insert(0, ("Marginalia · Torn Paper", [torn / "details.png"] + art))
html = """<!doctype html><html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1"><title>Engawa • Interface studies</title>
<style>body{background:#141929;color:#fff3d4;font:17px Segoe UI,sans-serif;margin:4vw}main{max-width:1840px;margin:auto}h1,h2{font:normal 2em Constantia,serif}h1{font-size:clamp(40px,5vw,90px);margin:.22em 0}h2{margin:2em 0 .65em;border-bottom:1px solid #647496;padding-bottom:.5em}header img{float:right;width:17%;image-rendering:pixelated}a,small{color:#9ee2ce}small{letter-spacing:.2em}section{display:grid;grid-template-columns:repeat(auto-fit,minmax(min(100%,380px),1fr));gap:24px}article img{width:100%;display:block;aspect-ratio:16/9;object-fit:contain;background:#101321;margin-bottom:.65em}article a:last-child{float:right}button{cursor:pointer;padding:0;background:none;border:0;width:100%;color:inherit;font:inherit}button:hover img,button:focus-visible img{outline:3px solid #9ee2ce}dialog{background:#141929;border:none;width:96vw;max-width:96vw;color:#fff3d4;padding:1vw}dialog::backdrop{background:#080b13ed}dialog img{display:block;max-width:100%;max-height:84vh;margin:auto}dialog button{width:auto;padding:10px}footer{display:flex;justify-content:space-around;align-items:center;gap:10px}nav{line-height:2}nav a{margin-right:1em}</style>
<main><header><img src="studies/rainbell.png" alt=""><small>PROJECT ENGAWA &nbsp; / &nbsp; ART DIRECTION</small><h1>Hydrangeas at Dusk</h1><p>Open a frame, then use ← and → to browse. Escape returns to the sheet. <a href="README.md">Design notes</a></p></header><nav>"""
for i, (label, _) in enumerate(sections):
    html += f'<a href="#s{i}">{label}</a>'
html += "</nav>"
for i, (label, files) in enumerate(sections):
    html += f'<h2 id="s{i}">{label}</h2><section>'
    for f in files:
        path = f.relative_to(out).as_posix()
        title = f.stem.replace("-", " ").title()
        layer = f.parent / "layers" / f.name
        if f.name.startswith("compare-"):
            n = int(f.stem[-1]) - 1
            title = ["Walking", "Kitchen table", "Conversation"][n % 3] + (
                [" · Original four", " · Second trio", " · Marginalia & Breakwater"][
                    n // 3
                ]
            )
        html += f'<article><button><img loading="lazy" src="{path}" alt="{label} / {title}"></button>{title}'
        if layer.exists():
            html += f'<a href="{layer.relative_to(out).as_posix()}">UI layer</a>'
        html += "</article>"
    html += "</section>"
html += """</main><dialog><img id="view" alt=""><footer><button onclick="step(-1)">← Previous</button><a id="full" target="_blank">Original</a><button onclick="step(1)">Next →</button><button onclick="box.close()">Close</button></footer></dialog><script>
const box=document.querySelector('dialog'),thumbs=[...document.querySelectorAll('article img')],view=document.querySelector('#view'),full=document.querySelector('#full');let pos=0;
function step(n){pos=(pos+n+thumbs.length)%thumbs.length;let img=thumbs[pos];view.src=full.href=img.src;view.alt=full.textContent=img.alt+' · PNG';}
thumbs.forEach((img,i)=>img.parentNode.onclick=()=>{pos=i;step(0);box.showModal()});document.onkeydown=e=>{if(box.open&&['ArrowLeft','ArrowRight'].includes(e.key))step(e.key==='ArrowRight'?1:-1)};</script></html>"""
(out / "index.html").write_text(html, encoding="utf8")
print(
    f"Verified {sum(len(screens(d)) for d in dirs) + len(extra) + len(art)} screen/layer pairs. Gallery:",
    sum(len(x) for _, x in sections),
    "frames.",
)

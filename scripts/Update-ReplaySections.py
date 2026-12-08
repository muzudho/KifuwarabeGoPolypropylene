"""各記事の再生操作をReplaySections.jsonから同じHTMLに揃える。通信なし。"""
from pathlib import Path
import json
import re
from BoardHtml import render_replay_controls, render_board_usage

ROOT = Path(__file__).resolve().parents[1]
sections = json.loads((ROOT / "scripts/ReplaySections.json").read_text(encoding="utf-8"))
count = 0
for slug, figures in sections.items():
    path = ROOT / "docs/ref/game-analysis/2026/11" / slug / "index.html"
    text = path.read_text(encoding="utf-8")
    def replace(match):
        global count
        if 'data-replay-source="' in match[0]:
            return match[0]
        ply = int(re.search(r'data-origin="(\d+)"', match[0])[1])
        start, end, marks = figures[str(ply)]
        count += 1
        return render_replay_controls(ply, start, end, marks)
    text = re.sub(r'<div class="go-replay".*?<span class="go-keyframe-status".*?</span></div></div>', replace, text, flags=re.S)
    text = re.sub(r'<details class="go-usage">.*?</details>', render_board_usage(True), text, flags=re.S)
    path.write_bytes(text.replace("\r\n", "\n").replace("\n", "\r\n").encode("utf-8"))
print(f"Updated {count} replay controls")

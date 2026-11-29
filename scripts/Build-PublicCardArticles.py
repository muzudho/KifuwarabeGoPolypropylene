"""公開カード記事を、編集用データから再生成する。外部通信・依存ライブラリなし。"""
from pathlib import Path
import html
import json
from BoardHtml import render_board

ROOT = Path(__file__).resolve().parents[1] / "docs" / "ref"
DATA = json.loads((ROOT / "cards.json").read_text(encoding="utf-8"))
LABELS = {"lessons": "戦訓", "tactics": "戦術"}
LEGEND = '<ul><li>黒い丸は黒石、白い丸は白石です。</li><li>中央の印は、その図で示す着手です。黒石には中を塗らない太い黄色の円、白石には赤い印を付けます（テキスト盤図の X・O）。</li><li>線の交点だけの場所は空点です（テキスト盤図の .）。</li><li><code>?</code> は空点・黒石・白石のいずれでもよい交点です（テキスト盤図の空白）。</li><li><code>A</code>・<code>B</code>・<code>C</code> は比較する着手候補。数字は応手や連絡点です。</li><li>９路盤以上の列名は <code>I</code> を飛ばします（A B C D E F G H J …）。段は下から数えます。</li><li>テキスト盤図では x・o が黒石・白石、X・O が着手を表します。</li></ul>'

def save(path, text):
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_bytes((text.rstrip() + "\n").replace("\r\n", "\n").replace("\n", "\r\n").encode("utf-8"))

def page(title, body, prefix):
    return f'''<!doctype html>
<html lang="ja">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>{html.escape(title)} | きふわらべの囲碁研究</title>
<link rel="stylesheet" href="{prefix}articles.css">
<script src="{prefix}boards.js" defer></script>
</head>
<body><header><a href="{prefix}index.html">きふわらべの囲碁研究</a></header>
<main>{body}</main>
<footer>更新：{DATA["updated"]} ／ きふわらべポリプロピレンの研究記録</footer></body>
</html>'''

def link(card, prefix=""):
    label = f'{LABELS[card["kind"]]}#{card["number"]}　{card["title"]}'
    return f'<a href="{prefix}{card["number"]}/index.html">{html.escape(label)}</a>'

cards = DATA["cards"]
intro = "戦訓は失敗を繰り返さないための記録、戦術は有望な形や応手を再現するための記録です。実戦で負けた相手の応手も、改善の手掛かりとして調べています。"
body = f'<p class="eyebrow">公開カード集</p><h1>きふわらべの囲碁研究</h1><p class="lead">{intro}</p>'
body += '<p>対象は主に９路盤と19路盤。各記事は、狙い・使い方・例外・検証の範囲をまとめています。番号は各系統で独立しており、後から記事を育てても番号を変えません。</p>'
body += '<nav class="collections" aria-label="記事の種類">' + ''.join(f'<a href="{kind}/index.html">{label}カード</a>' for kind, label in LABELS.items()) + '<a href="game-analysis/index.html">実践の棋譜分析</a></nav>'
body += '<h2>図の読み方</h2>' + LEGEND
body += '<h2>このカード集の使い方</h2><p>形は手掛かりであり、絶対的な着手命令ではありません。取り、救出、連絡、コウなどの事情で例外が生じます。二眼を確認できないことは死石の証明ではなく、一眼や呼吸点の多さだけで生存も保証できません。</p><p>「採用」「実装」は記載日の研究ソースでの状況を指します。配布版や、対局中に選択されているエンジンへの反映とは別です。短い読み・自己対局・固定局面の検証だけで、棋力向上や正式な勝敗を証明したとは扱いません。</p>'
save(ROOT / "index.html", page("公開カード集", body, ""))
related = {1:[8,11,23],2:[3,13,46],3:[7,29],4:[25,31],5:[15,42,47],6:[1,23],7:[3,32],8:[1,11],9:[42,45],10:[36,46],11:[1,8],12:[13,24],13:[12,14,24],14:[13,37],15:[5,36],16:[20,27],17:[19,38,44],18:[16,19,44],19:[17,18],20:[16,34,43],21:[9,35],22:[1,31,39],23:[1,28],24:[12,13],25:[26,41],26:[25,41],27:[16,42],28:[1,23],29:[3,22],30:[22,23],31:[22,39],32:[17,44],33:[9,44],34:[20,40],35:[18,21],36:[5,10,15],37:[14,22],38:[17,44],39:[22,31],40:[34,42],41:[25,26],42:[9,45],43:[18,20,27],44:[17,18,38],45:[5,42,47],46:[2,34],47:[5,45],48:[5,42,47]}
lesson_related={1:[4],2:[2,46],3:[15,36],4:[25,47],5:[1,22,31],6:[42,45,47],7:[2,3,29]}
for kind, label in LABELS.items():
    subset = [c for c in cards if c["kind"] == kind]
    desc = "実戦の失敗や既存の回避策から、次に見直す点を整理します。" if kind == "lessons" else "狙いだけでなく、相手の応手と成立しない条件も整理します。"
    listing = f'<p class="eyebrow">{label}カード</p><h1>{label}一覧</h1><p class="lead">{desc}</p><ol class="card-list">'
    for c in subset:
        listing += f'<li>{link(c)}<p>{html.escape(c["lead"])}</p></li>'
    listing += '</ol><p><a href="../index.html">公開カード集へ戻る</a></p>'
    save(ROOT / kind / "index.html", page(f"{label}一覧", listing, "../"))
    for c in subset:
        n = c["number"]
        title = f'{label}#{n}：{c["title"]}'
        body = f'<nav aria-label="パンくず"><a href="../../index.html">カード集</a> / <a href="../index.html">{label}一覧</a></nav><p class="eyebrow">{label}#{n}</p><h1>{html.escape(c["title"])}</h1><p class="lead">{html.escape(c["lead"])}</p>'
        figures = c.get("diagrams", []) or ([{"diagram": c["diagram"], "caption": c["caption"]}] if "diagram" in c else [])
        for figure in figures:
            body += f'<figure>{render_board(figure["diagram"])}<figcaption>{html.escape(figure["caption"])}</figcaption></figure>'
        if figures:
            body += '<details><summary>盤面図の記号</summary>' + LEGEND + '</details>'
        body += f'<h2>考え方と使い方</h2><p>{html.escape(c["procedure"])}</p><h2>例外と注意点</h2><p>{html.escape(c["exception"])}</p><aside><h2>検証・実装の状況</h2><p>{html.escape(c["status"])}</p><p class="small">{DATA["updated"]}時点の研究記録です。実装の適用範囲と、実際の配布版への反映は区別してください。</p></aside>'
        nums = lesson_related[n] if kind == "lessons" else related.get(n, [])
        body += '<h2>関連する戦術</h2><ul>'
        for rn in nums:
            rc = next(x for x in cards if x["kind"] == "tactics" and x["number"] == rn)
            body += f'<li>{link(rc, "../../tactics/")}</li>'
        body += '</ul><nav class="pager" aria-label="記事移動">'
        if n > 1: body += f'<a rel="prev" href="../{n-1}/index.html">← {label}#{n-1}</a>'
        body += '<a href="../index.html">一覧</a>'
        if n < len(subset): body += f'<a rel="next" href="../{n+1}/index.html">{label}#{n+1} →</a>'
        body += '</nav>'
        save(ROOT / kind / str(n) / "index.html", page(title, body, "../../"))
print(f"Generated {len(cards)} articles and 3 indexes.")

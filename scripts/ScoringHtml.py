"""記事ごとに採点仕様を静的HTMLで明示する。過去の勝敗記録は再採点しない。"""
from pathlib import Path
import re
from ArticleNotes import collapse_notes

RULE_NAME = "きふわらべの手抜き日本ルール2026年12月2日版"

def render_scoring_notice():
    return collapse_notes(
        '<aside class="scoring-notice" aria-label="得点計算のルール">'
        f'<h2>得点計算のルール</h2><p>地・取り石・コミによる暫定採点：［{RULE_NAME}］。'
        '正式な日本ルールは未実装です。盤上の石の数は得点に含めません。</p>'
        '<p>上下左右につながる空点を一つの領域として数えます。自分の石だけ（盤端の壁を含む）に'
        '囲まれた空点は自分の地、相手の石だけ（壁を含む）に囲まれた空点は相手の地です。'
        '両者の石に接する空点は壁の有無によらず駄目（だめ）で、どちらの地にも数えません。'
        '石に接せず壁だけに囲まれた空点も駄目です。</p>'
        '<p>得点は「自分の地 − 自分の取られた石」、白にはコミを加えます。'
        '死に石の判定・除去とセキの正式な処理は未実装のため、正しい日本ルールの確定得点ではありません。</p>'
        '<p>本文の「石数」採点は盤上石数だけ、「面積」採点は盤上石数＋囲まれた空点を数える別方式です。'
        '棋譜・対局先の勝敗は当時の記録として引用し、ルールを確認できない記録はルール未確認として扱います。'
        'これらを上記の暫定採点による勝敗とは扱いません。本文に得点比較がない記事では採点していません。</p></aside>'
    )

def update_articles(root):
    count = 0
    for path in sorted(root.rglob("index.html")):
        relative = path.relative_to(root).parts
        is_card = relative[0] in ("tactics", "lessons") and len(relative) == 3
        is_analysis = relative[0] == "game-analysis" and len(relative) >= 5
        is_development = relative[0] == "development" and len(relative) == 3
        if not (is_card or is_analysis or is_development):
            continue
        original = path.read_text(encoding="utf-8")
        text = re.sub(r'<(?:aside|details)\b[^>]*class="[^"]*scoring-notice[^"]*"[^>]*>.*?</(?:aside|details)>', '', original, flags=re.S)
        text, inserted = re.subn(r'(</h1>)', lambda m: m[0] + render_scoring_notice(), text, count=1)
        if inserted and text != original:
            path.write_bytes(text.replace('\r\n', '\n').replace('\n', '\r\n').encode('utf-8'))
        count += inserted
    return count

if __name__ == "__main__":
    root = Path(__file__).resolve().parents[1] / "docs" / "ref"
    print(f"Scoring notices: {update_articles(root)} articles")

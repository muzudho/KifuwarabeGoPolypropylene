"""ASCII盤図を、外部依存なしのHTML囲碁盤へ変換する。"""
import html
import re

def render_board(diagram):
    lines = diagram.splitlines()
    labels = lines[-1].split()
    rows = []
    for line in lines:
        match = re.match(r"\s*(\d+)\s*\|([^|]*)\|", line)
        if not match:
            continue
        content = match[2]
        if len(content) == 2 * len(labels) + 1:
            cells = [content[1 + 2*i] for i in range(len(labels))]
        else:
            cells = content.split()
        if len(cells) != len(labels):
            raise ValueError("盤図の列数が一致しません")
        rows.append((match[1], cells))
    if not rows:
        raise ValueError("盤図がありません")
    parts = [f'<div class="go-scroll"><div class="go-board" role="img" aria-label="囲碁の局面図。詳細は下のテキスト盤図を参照" style="--columns:{len(labels)}">']
    for number, cells in rows:
        parts.append(f'<span class="go-coordinate">{number}</span>')
        for symbol in cells:
            if symbol in "xoXO":
                color = "black" if symbol in "xX" else "white"
                recent = " go-last" if symbol in "XO" else ""
                stone = f'<span class="go-stone go-{color}{recent}"></span>'
            elif symbol == ".":
                stone = ""
            elif symbol == " ":
                stone = '<span class="go-unspecified">?</span>'
            else:
                stone = '<span class="go-candidate">' + html.escape(symbol) + '</span>'
            parts.append('<span class="go-point">' + stone + '</span>')
    parts.append('<span class="go-coordinate"></span>')
    parts.extend('<span class="go-coordinate">'+html.escape(label)+'</span>' for label in labels)
    parts.append('</div></div>')
    parts.append('<div class="go-tools"><button type="button" class="go-copy">クリップボードにマークダウン形式で盤図をコピーする</button><span class="go-copy-status" role="status" aria-live="polite"></span></div>')
    parts.append('<details class="go-text"><summary>テキスト盤図</summary><pre><code class="language-plaintext">'+html.escape(diagram)+'</code></pre></details>')
    return ''.join(parts)

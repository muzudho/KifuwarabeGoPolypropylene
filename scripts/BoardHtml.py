"""ASCII盤図を、外部依存なしのHTML囲碁盤へ変換する。"""
import html
import re

def render_board(diagram, board_size=None):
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
    coordinates = "ABCDEFGHJKLMNOPQRST"
    if board_size is None:
        extent = max(max(int(n) for n, _ in rows), max(coordinates.index(c) + 1 for c in labels))
        board_size = 19 if extent > 13 else 13 if extent > 9 else 9 if extent > 6 else extent
    parts = [f'<div class="go-scroll"><div class="go-board" role="img" aria-label="囲碁の局面図。詳細は下のテキスト盤図を参照" style="--columns:{len(labels)}">']
    for number, cells in rows:
        parts.append(f'<span class="go-coordinate">{number}</span>')
        for column, symbol in zip(labels, cells):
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
            edges = []
            if column == "A": edges.append("go-edge-left")
            if coordinates.index(column) == board_size - 1: edges.append("go-edge-right")
            if int(number) == board_size: edges.append("go-edge-top")
            if int(number) == 1: edges.append("go-edge-bottom")
            parts.append('<span class="go-point ' + ' '.join(edges) + '">' + stone + '</span>')
    parts.append('<span class="go-coordinate"></span>')
    parts.extend('<span class="go-coordinate">'+html.escape(label)+'</span>' for label in labels)
    parts.append('</div></div>')
    parts.append('<div class="go-tools"><button type="button" class="go-copy">クリップボードにマークダウン形式で盤図をコピーする</button><span class="go-copy-status" role="status" aria-live="polite"></span></div>')
    parts.append('<details class="go-text"><summary>テキスト盤図</summary><pre><code class="language-plaintext">'+html.escape(diagram)+'</code></pre></details>')
    return ''.join(parts)

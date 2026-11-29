"""ASCII盤図を、外部依存なしのHTML囲碁盤へ変換する。"""
import html
import json
import re

def render_board(diagram, board_size=None, replay_ply=None, show_legend=False, last_move_point=None):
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
    # 実戦図は棋譜の着手座標から印を付け、文字図とHTMLの表示を揃える。
    if last_move_point is not None:
        marked = []
        for line in lines:
            match = re.match(r"(\s*\d+\s*\|)([^|]*)(\|.*)", line)
            if match:
                content = list(match[2])
                number = int(re.match(r"\s*(\d+)", line)[1])
                for i, label in enumerate(labels):
                    if (number - 1) * board_size + coordinates.index(label) == last_move_point:
                        offset = 1 + 2 * i
                        if content[offset] in "xo": content[offset] = content[offset].upper()
                line = match[1] + ''.join(content) + match[3]
            marked.append(line)
        return render_board('\n'.join(marked), board_size, replay_ply, show_legend)

    if board_size is None:
        extent = max(max(int(n) for n, _ in rows), max(coordinates.index(c) + 1 for c in labels))
        board_size = 19 if extent > 13 else 13 if extent > 9 else 9 if extent > 6 else extent
    parts = [f'<div class="go-scroll"><div class="go-board" role="img" aria-label="囲碁の局面図。マークダウン形式でコピーできます" style="--columns:{len(labels)}">']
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
    if show_legend:
        parts.append(render_board_usage(replay=replay_ply is not None))
    if replay_ply is not None:
        parts.append(render_replay_controls(replay_ply))
    parts.append('<div class="go-tools"><button type="button" class="go-copy">クリップボードにマークダウン形式で盤図をコピーする</button><span class="go-copy-status" role="status" aria-live="polite"></span></div>')
    if show_legend:
        parts.append(render_legend())
    parts.append('<div class="go-text" hidden><pre><code class="language-plaintext">'+html.escape(diagram)+'</code></pre></div>')
    return ''.join(parts)


def render_replay_controls(ply):
    """実戦図の初期手数から、全記事共通の操作部品を生成する。"""
    if not isinstance(ply, int) or ply < 0:
        raise ValueError("初期手数は0以上の整数で指定してください")
    return (f'<div class="go-replay" data-origin="{ply}" data-ply="{ply}">'
            '<button type="button" class="go-step" data-step="-1" aria-label="１手戻る">◀</button>'
            '<button type="button" class="go-step" data-step="1" aria-label="１手進む">▶</button>'
            f'<span class="go-replay-status" role="status" aria-live="polite">{ply}手目（解説の局面）</span>'
            '<button type="button" class="go-reset">解説の局面へ</button></div>')


def render_replay_data(data):
    """外部通信せず再生できるよう、検証済み盤面データを記事に埋め込む。"""
    if len(data["frames"]) != len(data["moves"]) + 1:
        raise ValueError("盤面数は着手数+1である必要があります")
    text = json.dumps(data, ensure_ascii=False, separators=(",", ":")).replace("<", "\\u003c")
    return '<script type="application/json" id="go-replay-data">' + text + '</script>'


LEGEND = '<ul><li>黒い丸は黒石、白い丸は白石です。</li><li>中央の印は、その図で示す着手です。黒石には中を塗らない太い黄色の円、白石には赤い印を付けます（テキスト盤図の X・O）。</li><li>線の交点だけの場所は空点です（テキスト盤図の .）。</li><li><code>?</code> は空点・黒石・白石のいずれでもよい交点です（テキスト盤図の空白）。</li><li><code>A</code>・<code>B</code>・<code>C</code> は比較する着手候補。数字は応手や連絡点です。</li><li>９路盤以上の列名は <code>I</code> を飛ばします（A B C D E F G H J …）。段は下から数えます。</li><li>テキスト盤図では x・o が黒石・白石、X・O が着手を表します。</li></ul>'

def render_legend():
    """最初のコピーボタン直下に置く、全記事共通の折り畳み凡例。"""
    return '<details class="go-legend"><summary>マークダウン盤面図の凡例</summary>' + LEGEND + '</details>'


def render_board_usage(replay=False):
    """操作説明は各記事の最初の盤図だけに、折り畳みで表示する。"""
    items = '<li>［盤図をコピーする］で、マークダウンのコードブロック形式のテキスト盤図をコピーできます。</li>'
    if replay:
        items += '<li>［◀］で１手戻り、［▶］で１手進みます。二つのボタンは左側に並び、手数表示の長さで位置が変わりません。</li><li>［解説の局面へ］で、その図の最初の局面に戻ります。</li><li>切り抜き範囲は固定です。前後操作では範囲外の着手を飛ばし、その操作で飛ばしたときだけ「図の範囲外の手はスキップしました」と表示します。パスは表示します。</li><li>候補記号は解説の局面だけに表示します。本文と図の説明は元の解説局面を指します。コピーする盤図は現在表示している手数のものです。</li>'
    return '<details class="go-usage"><summary>盤図の使い方</summary><ul>' + items + '</ul></details>'

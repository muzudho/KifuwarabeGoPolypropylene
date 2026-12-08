"""ASCII盤図を、外部依存なしのHTML囲碁盤へ変換する。"""
import html
import json
import re

def render_board(diagram, board_size=None, replay_ply=None, show_legend=False, last_move_point=None, replay_start=None, replay_end=None, replay_marks=None, dead_stones=None, *, relative=False):
    lines = diagram.splitlines()
    labels = lines[-1].split()
    row_pattern = r"\s*([+-]?\d+)\s*\|([^|]*)\|" if relative else r"\s*(\d+)\s*\|([^|]*)\|"
    if relative:
        if any(value is not None for value in (board_size, replay_ply, last_move_point, replay_start, replay_end, replay_marks, dead_stones)):
            raise ValueError("相対座標盤には実戦の盤サイズ・着手履歴・死石番号を指定できません")
        # 「-D-C-B-A Z A B C D」と、各列を空白で区切った書式に対応する。
        footer = "".join(labels)
        if not re.fullmatch(r"(?:-[A-Y])*Z[A-Y]*", footer):
            raise ValueError("相対座標盤の列名が不正です")
        labels = re.findall(r"-?[A-Y]|Z", footer)
    rows = []
    for line in lines:
        match = re.match(row_pattern, line)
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
        return render_board('\n'.join(marked), board_size, replay_ply, show_legend, replay_start=replay_start, replay_end=replay_end, replay_marks=replay_marks, dead_stones=dead_stones)

    if not relative and board_size is None:
        extent = max(max(int(n) for n, _ in rows), max(coordinates.index(c) + 1 for c in labels))
        board_size = 19 if extent > 13 else 13 if extent > 9 else 9 if extent > 6 else extent
    dead_stones = sorted(set(dead_stones or []))
    if any(type(p) is not int or not 0 <= p < board_size * board_size for p in dead_stones):
        raise ValueError("死石の交点番号が盤外です")
    dead_data = html.escape(json.dumps(dead_stones), quote=True)
    board_data = '' if relative else f' data-board-size="{board_size}" data-dead-points="{dead_data}"'
    description = "囲碁の相対座標盤" if relative else "囲碁の局面図"
    parts = [f'<div class="go-scroll"><div class="go-board"{board_data} role="img" aria-label="{description}。マークダウン形式でコピーできます" style="--columns:{len(labels)}">']
    for number, cells in rows:
        parts.append(f'<span class="go-coordinate">{number}</span>')
        for column, symbol in zip(labels, cells):
            if symbol in "xoXO":
                color = "black" if symbol in "xX" else "white"
                recent = " go-last" if symbol in "XO" else ""
                stone = f'<span class="go-stone go-{color}{recent}"></span>'
            elif symbol in PATTERN_SYMBOLS:
                description = PATTERN_SYMBOLS[symbol][1]
                stone = '<span class="go-pattern-symbol" title="'+html.escape(description, quote=True)+'" aria-label="'+html.escape(description, quote=True)+'">'+html.escape(symbol)+'</span>'
            elif symbol == ".":
                stone = ""
            elif symbol == " ":
                stone = '<span class="go-unspecified">?</span>'
            else:
                stone = '<span class="go-candidate">' + html.escape(symbol) + '</span>'
            edges = []
            if not relative:
                if column == "A": edges.append("go-edge-left")
                if coordinates.index(column) == board_size - 1: edges.append("go-edge-right")
                if int(number) == board_size: edges.append("go-edge-top")
                if int(number) == 1: edges.append("go-edge-bottom")
            parts.append('<span class="go-point ' + ' '.join(edges) + '">' + stone + '</span>')
    parts.append('<span class="go-coordinate"></span>')
    parts.extend('<span class="go-coordinate">'+html.escape(label)+'</span>' for label in labels)
    parts.append('</div></div>')
    if replay_ply is not None:
        parts.append(render_replay_controls(replay_ply, replay_start, replay_end, replay_marks))
    if show_legend:
        parts.append(render_board_usage(replay=replay_ply is not None))
    parts.append('<div class="go-tools"><button type="button" class="go-copy">クリップボードにマークダウン形式で盤図をコピーする</button><span class="go-copy-status" role="status" aria-live="polite"></span></div>')
    if show_legend:
        parts.append(render_legend(relative=relative))
    parts.append('<div class="go-text" hidden><pre><code class="language-plaintext">'+html.escape(diagram)+'</code></pre></div>')
    return ''.join(parts)


def render_replay_controls(ply, start=None, end=None, marks=None):
    """解説の範囲と注目手を指定し、操作部品を同じ書式で生成する。"""
    start = ply if start is None else start
    end = ply if end is None else end
    marks = marks or {}
    if not (0 <= start <= ply <= end):
        raise ValueError("開始手 <= 解説手 <= 終了手で指定してください")
    if any(not start <= int(n) <= end for n in marks):
        raise ValueError("注目手は再生範囲内で指定してください")
    points = []
    for n, label in sorted(marks.items(), key=lambda item: int(item[0])):
        position = 100 * (int(n) - start) / max(1, end - start)
        caption = f"{n}手目：{label}"
        points.append(f'<button type="button" class="go-keyframe" data-ply="{n}" style="--position:{position:.3f}%" title="{html.escape(caption, quote=True)}" aria-label="{html.escape(caption, quote=True)}">◆</button>')
    return (f'<div class="go-replay" data-origin="{ply}" data-ply="{ply}" data-start="{start}" data-end="{end}">'
            '<button type="button" class="go-step" data-step="-1" aria-label="前の着手へ">◀</button>'
            '<button type="button" class="go-step" data-step="1" aria-label="次の着手へ">▶</button>'
            f'<span class="go-replay-status" hidden role="status" aria-live="polite">{ply}手目（解説の局面）</span>'
            f'<div class="go-seek"><label><input class="go-seek-input" type="range" min="{start}" max="{end}" value="{ply}" step="1" aria-label="解説範囲の手数"></label>'
            '<div class="go-seek-marks">'+''.join(points)+'</div>'
            '<span class="go-skip-notice" role="status" hidden></span><span class="go-keyframe-status" hidden aria-live="polite"></span></div></div>')


def render_replay_data(data):
    """外部通信せず再生できるよう、検証済み盤面データを記事に埋め込む。"""
    if len(data["frames"]) != len(data["moves"]) + 1:
        raise ValueError("盤面数は着手数+1である必要があります")
    text = json.dumps(data, ensure_ascii=False, separators=(",", ":")).replace("<", "\\u003c")
    return '<script type="application/json" id="go-replay-data">' + text + '</script>'


LEGEND = '<ul><li><code>&lt;</code> - 空点または黒石にマッチング。</li><li><code>)</code> - 空点または白石にマッチング。</li><li><code>@</code> - 黒石または白石にマッチング。</li><li>黒い丸は黒石、白い丸は白石です。</li><li>中央の印は、その図で示す着手です。黒石には中を塗らない太い黄色の円、白石には赤い印を付けます（テキスト盤図の X・O）。</li><li>線の交点だけの場所は空点です（テキスト盤図の .）。</li><li><code>?</code> は空点・黒石・白石のいずれでもよい交点です（テキスト盤図の空白）。</li><li><code>A</code>・<code>B</code>・<code>C</code> は比較する着手候補。数字は応手や連絡点です。</li><li>９路盤以上の列名は <code>I</code> を飛ばします（A B C D E F G H J …）。段は下から数えます。</li><li>テキスト盤図では x・o が黒石・白石、X・O が着手を表します。</li></ul>'

def render_legend(*, relative=False):
    """最初のコピーボタン直下に置く、全記事共通の折り畳み凡例。"""
    legend = LEGEND
    if relative:
        legend = legend.replace(
            '<li>９路盤以上の列名は <code>I</code> を飛ばします（A B C D E F G H J …）。段は下から数えます。</li>',
            '<li>相対座標の原点は <code>Z0</code> です。右と上が正、左と下が負です。</li>',
        )
    return '<details class="go-legend"><summary>マークダウン盤面図の凡例</summary>' + legend + '</details>'


def render_board_usage(replay=False):
    """操作説明は各記事の最初の盤図だけに、折り畳みで表示する。"""
    items = '<li>［盤図をコピーする］で、マークダウンのコードブロック形式のテキスト盤図をコピーできます。</li>'
    if replay:
        items += '<li>［◀］［▶］とシークバーは、この図で解説する手数の範囲だけを再生します。シークバーは手数を直接指定でき、◆は注目手です。◆にマウスを合わせると説明のヒントが出ます。◆を押すとその局面へ移動します。キーボードでも◆を選択できます。</li><li>切り抜き範囲は固定です。前後操作では範囲外の着手を飛ばし、その操作で飛ばしたときだけ「図の範囲外の手はスキップしました」と表示します。パスは表示します。</li><li>候補記号は解説の局面だけに表示します。本文と図の説明は元の解説局面を指します。コピーする盤図は現在表示している手数のものです。</li>'
    return '<details class="go-usage"><summary>盤図の使い方</summary><ul>' + items + '</ul></details>'


# マークダウン盤図の照合用記号。空白は三状態すべてに一致する。
PATTERN_SYMBOLS = {
    '<': ('.x', '空点または黒石にマッチング。'),
    ')': ('.o', '空点または白石にマッチング。'),
    '@': ('xo', '黒石または白石にマッチング。'),
}

def matches_pattern_symbol(symbol, intersection):
    """盤図記号と実際の交点（.・x・o）の一致を調べる。候補文字は照合対象外。"""
    if intersection not in ('.', 'x', 'o'):
        raise ValueError('交点は .・x・o で指定してください')
    if symbol in PATTERN_SYMBOLS:
        return intersection in PATTERN_SYMBOLS[symbol][0]
    if symbol == ' ':
        return True
    return symbol in '.xoXO' and symbol.lower() == intersection

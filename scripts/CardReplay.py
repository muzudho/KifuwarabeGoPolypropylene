"""カードの説明に明記された手順だけを、合法性を確認して再生する。"""
import html
import json
import re
from BoardHtml import render_board, render_replay_data, render_legend

COLS = 'ABCDEFGHJKLMNOPQRST'
# 黒白・座標はカードの本文/図の説明にある例。比較候補を勝手に交互の着手列にしない。
EXAMPLES = {
    ('lessons', 1): [('B','A1')], ('lessons', 2): [('B','A1')],
    ('lessons', 3): [('B','B2'),('W','B3')], ('lessons', 4): [('B','A1'),('W','A2')],
    ('lessons', 5): [('W','A1')],
    ('lessons', 6): [('W','B4'),('B','E4')],
    ('tactics', 2): [('B','A1')], ('tactics', 3): [('B','C4')],
    ('tactics', 5): [('B','E4')], ('tactics', 6): [('B','D1')],
    ('tactics', 7): [('B','C3')], ('tactics', 8): [('B','E2')],
    ('tactics', 9): [('B','B4')], ('tactics', 10): [('B','B1')],
    ('tactics', 13): [('B','C6')], ('tactics', 15): [('B','C5')],
    ('tactics', 17): [('B','E3'),('W','D4')], ('tactics', 21): [('B','D3')],
    ('tactics', 22): [('B','B1')], ('tactics', 23): [('B','D1')],
    ('tactics', 24): [('B','G6')], ('tactics', 25): [('B','D4')],
    ('tactics', 26): [('B','D4')], ('tactics', 27): [('B','B4')],
    ('tactics', 28): [('B','B1')], ('tactics', 29): [('B','B1')],
    ('tactics', 30): [('W','D2'),('B','D1')], ('tactics', 31): [('B','B3')],
    ('tactics', 32): [('W','D4')], ('tactics', 33): [('B','H3'),('W','H4'),('B','G3')],
    ('tactics', 34): [('B','D4')], ('tactics', 35): [('B','E5'),('W','E6'),('B','D6')],
    ('tactics', 36): [('B','E4')], ('tactics', 39): [('W','B3'),('B','C2'),('W','A1')],
    ('tactics', 40): [('B','E4')], ('tactics', 42): [('B','B4')],
    ('tactics', 44): [('B','D3')], ('tactics', 45): [('B','B4')],
    ('tactics', 41): [('B','B4')],
    ('tactics', 47): [('B','A10'),('W','A8'),('B','A11'),('W','B11')],
    ('tactics', 49): [('W','J6'),('B','C6'),('W','H3'),('B','C8'),('W','F4')],
    ('tactics', 50): [('B','J5'),('W','F5'),('B','J3')],
}
# 完成した模式図では、最後の一石を置く前後を比較する。実戦の履歴ではない。
PLACEMENTS = {
    ('lessons',7): ('W','D4'), ('tactics',11): ('B','B1'),
    ('tactics',12): ('B','C4'), ('tactics',16): ('B','D3'),
    ('tactics',18): ('B','D3'), ('tactics',19): ('B','E3'),
    ('tactics',20): ('B','D3'), ('tactics',38): ('W','G6'),
}
REAL = {
    ('tactics',46): ('20261129-ringo-106',344),
    ('tactics',48): ('20261129-maru',339),
    ('lessons',8): ('20261129-maru',221),
}

def parse(diagram):
    labels = diagram.splitlines()[-1].split()
    rows = []
    for line in diagram.splitlines():
        m = re.match(r'\s*(\d+)\s*\|([^|]*)\|', line)
        if m:
            content = m[2]
            cells = [content[1+2*i] for i in range(len(labels))]
            rows.append((int(m[1]), cells))
    extent = max(max(n for n,_ in rows),max(COLS.index(c)+1 for c in labels))
    size = 19 if extent > 13 else 13 if extent > 9 else 9
    board = ['.'] * (size*size)
    for row,cells in rows:
        for col,symbol in zip(labels,cells):
            if symbol in 'xoXO': board[(row-1)*size+COLS.index(col)] = symbol.lower()
    return size, board, rows, labels

def play(board, size, color, vertex):
    point = (int(vertex[1:])-1)*size + COLS.index(vertex[0])
    if not 0 <= point < len(board) or board[point] != '.': raise ValueError('occupied / outside: '+vertex)
    stone = 'x' if color == 'B' else 'o'
    other = 'o' if stone == 'x' else 'x'
    result = board.copy()
    result[point] = stone
    def neighbors(p):
        x,y=p%size,p//size
        return [xx+size*yy for xx,yy in ((x-1,y),(x+1,y),(x,y-1),(x,y+1)) if 0<=xx<size and 0<=yy<size]
    def group(p):
        seen={p}; todo=[p]; libs=set()
        while todo:
            for q in neighbors(todo.pop()):
                if result[q]=='.': libs.add(q)
                elif result[q]==result[p] and q not in seen: seen.add(q);todo.append(q)
        return seen,libs
    for q in neighbors(point):
        if result[q]==other:
            stones,libs=group(q)
            if not libs:
                for s in stones: result[s]='.'
    if not group(point)[1]: raise ValueError('suicide: '+vertex)
    return result, {'color':'黒' if color=='B' else '白','point':point,'vertex':vertex}

def render_card_figures(card, root):
    figures = card.get('diagrams',[]) or [dict(diagram=card['diagram'],caption=card['caption'])]
    key=(card['kind'],card['number'])
    output=[]
    for index,figure in enumerate(figures):
        data=None;origin=0;start=0;end=0;marks={};note=''
        ambiguous = any(c in figure['diagram'] for c in '<)@')
        if index==0 and key in REAL and not ambiguous:
            slug,origin=REAL[key]
            text=(root/'game-analysis/2026/11'/slug/'index.html').read_text(encoding='utf-8')
            data=json.loads(re.search(r'<script type="application/json" id="go-replay-data">(.*?)</script>',text,re.S)[1])
            size,board,rows,labels=parse(figure['diagram'])
            expected=data['frames'][origin]
            for row,cells in rows:
                for col,symbol in zip(labels,cells):
                    actual=expected[(row-1)*size+COLS.index(col)]
                    if (symbol.lower() if symbol in 'xoXO' else '.') != actual:
                        raise ValueError(f'Actual game position mismatch: {key} {col}{row}')
            start=max(0,origin-3);end=min(len(data['moves']),origin+4)
            marks={origin:'本文で解説する局面'}
            note='実戦の着手を再生します。候補記号は解説局面だけに表示します。実戦の続きは最善手を意味しません。'
        elif index==0 and (key in EXAMPLES or key in PLACEMENTS) and not ambiguous:
            size,board,_,_=parse(figure['diagram'])
            sequence=EXAMPLES.get(key)
            if key in PLACEMENTS:
                color,vertex=PLACEMENTS[key]
                point=(int(vertex[1:])-1)*size+COLS.index(vertex[0])
                expected=board.copy()
                assert expected[point]==('x' if color=='B' else 'o')
                board[point]='.'
                sequence=[(color,vertex)]
                origin=1
            frames=[''.join(board)];moves=[]
            for color,vertex in sequence:
                board,move=play(board,size,color,vertex)
                if len(frames)>1 and ''.join(board)==frames[-2]: raise ValueError(f'ko in {key}')
                frames.append(''.join(board));moves.append(move)
            data={'size':size,'frames':frames,'moves':moves,'incomplete':False}
            end=len(moves)
            marks={0:'説明図の開始局面', **{n+1:f'{m["color"]} {m["vertex"]}' for n,m in enumerate(moves)}}
            note='説明図から始める候補手順です。実戦棋譜ではなく、本文にある着手の例を再生します。相手の全応手や長期の生存を保証しません。'
            if key in PLACEMENTS:
                assert board==expected
                note='模式図の一石を置く前後の比較です。実戦の着手履歴ではありません。本文と図の説明は、その石を置いた後の局面を指します。'
            if key==('tactics',2): note+=' 黒A1は眼を埋める注意例で、推奨手ではありません。'
        if data:
            payload=f'card-replay-{index}'
            controls=render_board(figure['diagram'],board_size=data['size'],replay_ply=origin,show_legend=index==0,replay_start=start,replay_end=end,replay_marks=marks)
            controls=controls.replace('class="go-replay"',f'class="go-replay" data-replay-id="{payload}"')
            if key not in REAL:
                controls=controls.replace('aria-label="解説範囲の手数"','aria-label="候補手順の手数"')
            output.append(f'<figure>{controls}<figcaption>{html.escape(figure["caption"])}</figcaption><p class="go-replay-note">{note}</p>'+render_replay_data(data).replace('id="go-replay-data"',f'id="{payload}"')+'</figure>')
        else:
            comparing=len(figures)>1 and key not in EXAMPLES
            output.append(f'<figure>{render_board(figure["diagram"],show_legend=index==0 and not comparing)}<figcaption>{html.escape(figure["caption"])}</figcaption></figure>')
    if len(figures)>1 and key not in EXAMPLES:
        # 別配置を実戦の連続手順と誤認させず、既存の図そのものを比較する。
        content=''.join(output)
        usage='<details class="go-usage"><summary>盤図の使い方</summary><ul><li>［◀］［▶］とシークバーで比較する図を選びます。着手順ではありません。</li><li>本文と各図の説明を対応させてお読みください。</li><li>コピーボタンでは現在表示している図をMarkdown形式でコピーできます。</li></ul></details>'
        return '<div class="go-comparison"><p class="go-replay-note">配置の比較です。石が移動する着手手順ではありません。</p><div class="go-comparison-controls" hidden><button type="button" data-compare-step="-1" aria-label="前の比較図へ">◀</button><button type="button" data-compare-step="1" aria-label="次の比較図へ">▶</button><input type="range" min="0" max="'+str(len(figures)-1)+'" value="0" step="1" aria-label="比較する盤図"><span role="status" aria-live="polite"></span></div>'+usage+render_legend()+content+'</div>'
    return ''.join(output)

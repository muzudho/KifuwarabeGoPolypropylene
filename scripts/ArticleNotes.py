"""記事の注釈を閉じた折り畳みへ統一する。本文・盤図・リンクを保持する。"""
import re

def collapse_notes(text):
    def replace(match):
        attrs, body = match.groups()
        heading = re.search(r'<h[2-6]\b[^>]*>(.*?)</h[2-6]>', body, re.S)
        if 'scoring-notice' in attrs:
            label = '得点計算について'
        elif 'definition-notice' in attrs:
            label = '参照した定義について'
        elif heading:
            label = heading[1]
        else:
            label = '注釈・検証条件'
        if heading:
            body = body[:heading.start()] + body[heading.end():]
        if re.search(r'\bclass="', attrs):
            attrs = re.sub(r'class="', 'class="article-note ', attrs, count=1)
        else:
            attrs += ' class="article-note"'
        return '<details' + attrs + '><summary>' + label + '</summary>' + body + '</details>'
    text = re.sub(r'<aside\b([^>]*)>(.*?)</aside>', replace, text, flags=re.S)
    return re.sub(r'(<p class="small">検証値は.*?</p>)(?!</details>)',
        r'<details class="article-note"><summary>検証値の扱いについて</summary>\1</details>', text, flags=re.S)

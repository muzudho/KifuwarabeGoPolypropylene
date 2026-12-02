"""本文を書き換えず、参照定義の日付と旧版の注釈を共通出力する。"""
from pathlib import Path
import html
import json
from ArticleNotes import collapse_notes
VERSIONS = json.loads(Path(__file__).with_name("DefinitionVersions.json").read_text(encoding="utf-8"))

def render_definition_notice(reference, prefix):
    name, date = reference["name"], reference["date"]
    latest = VERSIONS[name]
    label = date.replace("-", "年", 1).replace("-", "月", 1) + "日"
    old = date != latest["latest"]
    description = f"この記事の{name}は、{label}版" + ("の旧定義です。" if old else "の定義を参照しています。")
    links = '<a href="' + html.escape(prefix + reference["path"], quote=True) + '">参照した定義</a>'
    if old:
        links += ' ／ <a href="' + html.escape(prefix + latest["path"], quote=True) + '">最新版</a>'
    return collapse_notes('<aside class="definition-notice"><p>' + html.escape(description) + ' ' + links + '</p></aside>')

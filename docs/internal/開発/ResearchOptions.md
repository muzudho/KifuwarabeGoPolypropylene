# 外部管理の研究設定

プリプロピレンの研究用オプションは、系統ごとに思考エンジンの実行ファイルと同じフォルダーの `research-options.json` へ保存します。たとえば、２系の時間を 0.125 秒に変更するには、２系の実行ファイルを指定します。

```powershell
& 'D:\Projects\KifuwarabeGoPolypropylene\2系\KifuwarabeGoPolypropylene.ThinkEngine.exe' --set-research-option MaxThinkingTimePerMoveSeconds 0.125
& 'D:\Projects\KifuwarabeGoPolypropylene\2系\KifuwarabeGoPolypropylene.ThinkEngine.exe' --show-research-options
```

変更コマンドは時間を検証し、ファイルを一括で置き換えます。各エンジンプロセスは起動時にそのファイルを読みます。対局中に変更しても、既に動いている対局には反映せず、次にその系統を起動したときに使います。設定ファイルがない場合は従来の 7.5 秒を使い、壊れている場合はエラーで起動を止めます。許容範囲は 0.001〜7.5 秒です。

Game Oasis の［エンジンオプション］では、思考エンジンが報告した実効値を［外部管理］で表示します。GTP の `kfw-get-option` で確認でき、`kfw-set-option` でこの項目を変更しようとするとエラーになります。切替ラッパーの系統選択は従来どおり変更できます。［要求ファイルに従う］での表示は問い合わせ時に起動した系統の値です。次局の切替要求は問い合わせで消費しません。

`scripts/Copy-Release.ps1` は実行に必要な４ファイルだけを更新するため、各系統の `research-options.json` はそのまま使えます。実行ファイルと設定を入れ替える場合は、空いている系統で両方を用意してから切り替えます。

# KifuwarabeGoPolypropylene

公開名「きふわらべ」の C# / .NET 10 製囲碁思考エンジンです。v0.3.0 は大会用リリースです。GUI・対局通信・系統切替ラッパーは別プロジェクト KifuwarabeGo2026 が担当します。

## 起動と検証

.NET 10 ランタイムが必要です。配布物の EXE、DLL、deps.json、runtimeconfig.json の４ファイルを同じフォルダーに置きます。

```powershell
dotnet .\KifuwarabeGoPolypropylene.ThinkEngine.dll
```

標準入力・出力は GTP 2 です。`list_commands` で対応コマンドを確認できます。`boardsize 9`、`komi 6.5`、`genmove b` などを１行ずつ送ります。着手は局面によって変わります。

```powershell
dotnet .\KifuwarabeGoPolypropylene.ThinkEngine.dll --self-test
```

ソースからは `dotnet build .\KifuwarabeGoPolypropylene.ThinkEngine -c Release` でビルドできます。

## 着手方針と範囲

主な研究対象は９路・19路です。空き角への展開、必要な救出や捕獲、眼の保護と、不要な空き三角・団子・割かれ形の回避を局所判定で組み合わせます。形の一致だけで全局面の良し悪しや死活を確定するものではありません。

本版の19路改善候補は、団子の回避、斜めの連絡点を敵が占めた形の回避、大連の二呼吸点救出です。大連救出は7～32石・深さ３手・512ノードに限定し、読み切れなければ救出優先にしません。９路の既存の小連救出範囲を維持します。

「純碁ホットケーキルール」という研究方針に従い、保護された自分の地や眼を埋めず、適切な候補がなければパスします。`final_score` は地＋アゲハマ＋コミの暫定集計です。死石除去・セキの合意を含む完全な日本式審判ではありません。連続２パスまたは合計400手で打ち切ります。終了前の `final_score` は拒否します。

`cgos-genmove_analyze` の評価情報は盤上石数に基づく代理値です。表示上の割合は校正済み勝率ではありません。

## 思考時間の設定

既定は１手7.5秒の協調打切りです。OSの停止や起動時処理も含む厳密な応答時間の保証ではありません。途中までに検証済み候補があればそれを使い、候補準備前に打ち切るとパスする場合があります。

設定は各エンジンの配置先にある `research-options.json` へ保存します。

```powershell
dotnet .\KifuwarabeGoPolypropylene.ThinkEngine.dll --show-research-options
dotnet .\KifuwarabeGoPolypropylene.ThinkEngine.dll --set-research-option MaxThinkingTimePerMoveSeconds 7.5
```

指定範囲は0.001～7.5秒です。GTP経由の変更は受け付けず、設定反映にはエンジンの再起動が必要です。

## 系統への配置

配布先の「１系」等にはエンジン４ファイルを配置します。どの系統を次局から使うかは KifuwarabeGo2026 の切替ラッパーが管理します。思考エンジン自体が系統切替を実行するものではありません。設定・要求ファイルの契約は配布先のラッパー説明書を参照してください。

## 研究記録

戦訓・戦術の説明は `docs/開発/カード台帳.md`、再開位置は `docs/続きはここから.md` を参照してください。研究用の400手打切りや死石未判定の点差を、そのまま大会での棋力や正式な勝率とは扱いません。

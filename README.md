# KifuwarabeGoPolypropylene

公開名「きふわらべ」の C# / .NET 10 製囲碁思考エンジンです。v0.3.0 は大会用リリースです。GUI・対局通信・系統切替ラッパーは別プロジェクト KifuwarabeGo2026 が担当します。

[公開記事](docs/ref/index.html) · [コマンドラインの使い方](docs/ref/command-line/index.html) · [内部ドキュメント](docs-internal/README.md) · [続きはここから](docs-internal/続きはここから.md)

## 起動と検証

.NET 10 ランタイムが必要です。配布物の EXE、DLL、deps.json、runtimeconfig.json の４ファイルを同じフォルダーに置きます。

```powershell
dotnet .\KifuwarabeGoPolypropylene.dll
```

標準入力・出力は GTP 2 です。`list_commands` で対応コマンドを確認できます。`boardsize 9`、`komi 6.5`、`genmove b` などを１行ずつ送ります。着手は局面によって変わります。

```powershell
dotnet .\KifuwarabeGoPolypropylene.dll --self-test
```

ソースからは `dotnet build .\KifuwarabeGoPolypropylene -c Release` でビルドできます。

## 作戦#51を系統ごとに切り替える

エンジンオプションの「作戦#51 餡子詰めするよりパスをしよう」は既定でオンです。比較用の系統だけ、そのインストール先にある実行ファイルへ `--set-research-option AvoidFutileEndgameExtensions off` を渡すと、インストール先の `research-options.json` に保存されます。対局前のGTP設定でも切り替えられます。

死活レビューの `StoneStatus` は「生き石」「死に石」「どちらでもない石」「判定を中断した石」の４種類です。`Status` には有限捕獲などの読みの証拠が残ります。

## SGF の指定局面を死活レビューする

```powershell
dotnet run --project KifuwarabeGoPolypropylene -c Release -- --adjudicate-sgf game.sgf 42 japanese --timeout 2.5
```

指定手直後の局面を再生し、JSON の `Locations` に連ごとの色・SGF 座標・判定・理由を、`Review` に検証の詳細を出します。`0` は着手前、`last` は主変化の最後の着手です。パスは１手と数え、採点時に最後の着手より後のノードに書かれた除去は適用しません。判定ルールは `japanese`（既定）または `chinese` を指定できます。`--timeout` は死活の探索時間を 0〜30 秒の範囲で指定します。小数も指定でき、既定値は 1 秒です。時間切れまでに得られた結果は JSON に残り、`TimedOut` は `true` になります。

途中の判定を比べるには、経過秒を小さい順にカンマで並べます。PowerShell では秒数のリストを引用符で囲みます。

```powershell
dotnet .\KifuwarabeGoPolypropylene.dll --adjudicate-sgf game.sgf 42 japanese --timeout '3.0,10.0,30.0' --output-dir ./review-42
```

探索は一度だけ行い、3秒、10秒、30秒時点で得られた判定を `checkpoint-3s.json`、`checkpoint-10s.json`、`checkpoint-30s.json` に保存します。棋譜の読み込みとファイル出力にかかる時間は探索時間に加わります。`--output-dir` を省略すると、作業ディレクトリーに `game-adjudication-42` のようなフォルダーを使います。既存のファイルは上書きしません。標準出力の `Files` に保存先が並びます。

各ファイルの `CheckpointSeconds` は比較時点、`Review.ElapsedMilliseconds` は収録された判定の経過時間です。探索途中のファイルでは `SearchCompleted` は `false` で、未処理の連を判定保留で記録します。探索が早く終われば、以後のファイルには待たずに最終結果を保存します。最後の上限まで探索した場合、最終ファイルの `TimedOut` は `true` になります。単一の秒数を指定する従来の形式では、従来どおり標準出力に判定結果を出します。

囲碁の SGF（UTF-8・ISO-8859-1、先頭の対局・最初の変化）を読み込みます。SGF の `SZ` に従って縦横それぞれ1〜52路に対応し、`AB`・`AW`・`AE` の配置と範囲指定も再現します。着手の再生にはエンジンの単純コウ・自殺手禁止の処理を使います。`CapturableUnderSimpleKo` は捕獲の根拠、`Unknown` は保留です。棋譜の結果や日本囲碁規約による正式な死石認定は出力しません。

## 着手方針と範囲

主な研究対象は９路・19路です。空き角への展開、必要な救出や捕獲、眼の保護と、不要な空き三角・団子・割かれ形の回避を局所判定で組み合わせます。形の一致だけで全局面の良し悪しや死活を確定するものではありません。

本版の19路改善候補は、団子の回避、斜めの連絡点を敵が占めた形の回避、大連の二呼吸点救出です。大連救出は7～32石・深さ３手・512ノードに限定し、読み切れなければ救出優先にしません。９路の既存の小連救出範囲を維持します。

「純碁ホットケーキルール」という研究方針に従い、保護された自分の地や眼を埋めず、適切な候補がなければパスします。`final_score` は地＋アゲハマ＋コミの暫定集計です。死石除去・セキの合意を含む完全な日本式審判ではありません。連続２パスまたは合計400手で打ち切ります。終了前の `final_score` は拒否します。

`cgos-genmove_analyze` の評価情報は盤上石数に基づく代理値です。表示上の割合は校正済み勝率ではありません。

## 得点ルールの切替

エンジンオプション「得点ルール」（ID: `ScoringRule`）で次を選べます。既定の設定名は互換性のため「きふわらべ流日本ルール」のままですが、採点仕様名は［きふわらべの手抜き日本ルール2026年12月2日版］です。正式な日本ルールは未実装です。

- きふわらべ流純碁ルール：盤上の自石１個を１点とし、地・アゲハマ・コミを数えません。
- きふわらべ流日本ルール：自分の地から自分の取られた石を１個につき１目引き、白にコミを加えます。取った側への加点との二重計上はしません。

最終得点と対局中の評価値へ反映します。着手方針は共通です。死石除去・セキの完全な判定はありません。winrateは両ルールとも盤上石数の割合で、得点や勝つ確率とは別の代理値です。

手抜き日本ルールでは、盤上の石数は得点に含めません。上下左右につながる空点の領域を調べ、自分の石だけ（盤端の壁を含む）で囲まれていれば自分の地、相手の石だけなら相手の地、両色に接していれば駄目（だめ）です。壁だけで石に接しない領域も駄目です。死に石を自動除去しないため、確定した日本ルールの得点にはなりません。

公開記事には使用する採点仕様と、石数・面積・対局先の記録との区別を明記します。カードの生成は `scripts/Build-PublicCardArticles.py`、既存記事への共通表記の更新は `python scripts/ScoringHtml.py` です。版の日付は実行日で自動更新せず、仕様改定時に更新します。

GUIの選択はその起動で使い、対局開始前だけ変更できます。`clear_board` 後は変更可能です。配置先の既定値を保存するには、エンジン停止中に次を実行します（次回起動から反映）。既存の時間設定だけのファイルも、日本ルールを既定として読み込めます。

```powershell
dotnet .\KifuwarabeGoPolypropylene.dll --set-research-option ScoringRule "きふわらべ流日本ルール"
```

## 思考時間の設定

既定は１手7.5秒の協調打切りです。OSの停止や起動時処理も含む厳密な応答時間の保証ではありません。途中までに検証済み候補があればそれを使い、候補準備前に打ち切るとパスする場合があります。

設定は各エンジンの配置先にある `research-options.json` へ保存します。

```powershell
dotnet .\KifuwarabeGoPolypropylene.dll --show-research-options
dotnet .\KifuwarabeGoPolypropylene.dll --set-research-option MaxThinkingTimePerMoveSeconds 7.5
```

指定範囲は0.001～7.5秒です。GTP経由の変更は受け付けず、設定反映にはエンジンの再起動が必要です。

## 系統への配置

配布先の「１系」等にはエンジン４ファイルを配置します。どの系統を次局から使うかは KifuwarabeGo2026 の切替ラッパーが管理します。思考エンジン自体が系統切替を実行するものではありません。設定・要求ファイルの契約は配布先のラッパー説明書を参照してください。

## 研究記録

戦訓・戦術の説明は `docs-internal/開発/カード台帳.md`、再開位置は `docs-internal/続きはここから.md` を参照してください。研究用の400手打切りや死石未判定の点差を、そのまま大会での棋力や正式な勝率とは扱いません。

得点計算のソースは `src/Domain/ScoreCalculations` に集約しています。`StoneScore` は純碁、`TerritoryScore` は日本ルール、`AreaScore` は面積、`ScoringRules` は選択肢、`Board.ScoreCalculations` は盤面からの集計を担当します。

自作テストは `src/Tests` に集約しています。`SelfTest.cs` が実行入口、`LocalPatterns` が局所パターン、`Rescues` が救出の実戦回帰です。実行方法は従来と同じ `--self-test` です。

戦術の判断処理は `src/Domain/Tactics` に集約しています。`Board.Opening`（布石）、`Board.LifeAndDeath`（眼）、`Board.Rescues`（救出）、`Board.Captures`（捕獲）、`Board.Shapes`（形）、`Board.MoveSelection`（順位と着手）の各ファイルを参照してください。カードの説明・実戦根拠は `docs-internal/開発/カード台帳.md`、小さな形の照合は `src/Domain/LocalPatterns` にあります。

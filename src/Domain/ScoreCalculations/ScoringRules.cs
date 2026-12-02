namespace KifuwarabeGoPolypropylene.ThinkEngine;

/// <summary>
///     <pre>
///         きふわらべ流の得点計算。既定は手抜き日本ルール（正式な日本ルールは未実装）。
///         
///             - 純碁は盤上の石数、手抜き日本ルールは地から自分の取られた石を引き、白にコミを加える。
///             - 死石除去・セキを含む正式な日本ルールの審判ではない。
///     </pre>
/// </summary>
public static class ScoringRules
{
    public const string OptionId = "ScoringRule";
    public const string PureGo = "きふわらべ流純碁ルール";
    public const string Japanese = "きふわらべ流日本ルール";
    // Japanese は保存済み設定との互換用ID。記事で使う採点仕様名は日付付きで固定する。
    public const string JapaneseVersion = "きふわらべの手抜き日本ルール2026年12月2日版";
    public static bool IsValid(string value) => value is PureGo or Japanese;
}

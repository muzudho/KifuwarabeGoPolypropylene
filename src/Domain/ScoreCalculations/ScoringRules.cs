namespace KifuwarabeGoPolypropylene.ThinkEngine;

/// <summary>
///     <pre>
///         きふわらべ流の得点計算。既定は日本ルール。
///         
///             - 純碁は盤上の石数、日本ルールは地から自分のアゲハマを引き、白にコミを加える。
///             - 死石除去・セキを含む正式な日本ルールの審判ではない。
///     </pre>
/// </summary>
public static class ScoringRules
{
    public const string OptionId = "ScoringRule";
    public const string PureGo = "きふわらべ流純碁ルール";
    public const string Japanese = "きふわらべ流日本ルール";
    public static bool IsValid(string value) => value is PureGo or Japanese;
}

namespace KifuwarabeGoPolypropylene.ThinkEngine;

/// <summary>
///     <pre>
///         終局後の検討結果。捕獲証拠と正式な日本ルールの死石認定を区別する。
///             - Capturable は単純コウ下の有限手順の証拠であり、公式死石認定ではない。
///             - 未解決・セキ・コウを勝敗に丸めず、OfficialResult は常に null。
///     </pre>
/// </summary>
public sealed record AdjudicationGroup(int Color, int[] Stones, string Status,
    string Reason, int Nodes, int[][]? VitalRegions = null);

public enum AdjudicationRules { Japanese, Chinese }

public sealed record AdjudicationReport(string Rules, string Model, AdjudicationGroup[] Groups,
    bool BudgetExhausted, int Nodes, double ElapsedMilliseconds)
{
    public string? OfficialResult => null;
    public bool RuleSpecificLifeAndSekiComplete => false;
    public bool RequiresAgreement => true;
}

/// <summary>
///     <pre>
///         死活検討を伴う勝敗レビュー。仮想対局の捕獲数を原対局へ加算しない。
///         未認定石を除去しない暫定値と、公式結果未確定を明示する。
///     </pre>
/// </summary>
public sealed record FinalScoreReview(AdjudicationReport LifeAndDeath, double ProvisionalBlackDifference,
    string ProvisionalResult, int ConfirmedDeadStones = 0)
{
    public string? OfficialResult => null;
    public bool DeadStonesRemoved => false;
}

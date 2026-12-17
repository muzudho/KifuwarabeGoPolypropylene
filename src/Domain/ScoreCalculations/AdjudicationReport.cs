namespace KifuwarabeGoPolypropylene.ThinkEngine;

/// <summary>
///     <pre>
///         終局後の検討結果。捕獲証拠と正式な日本ルールの死石認定を区別する。
///             - Capturable は単純コウ下の有限手順の証拠であり、公式死石認定ではない。
///             - 未解決・セキ・コウを勝敗に丸めず、OfficialResult は常に null。
///     </pre>
/// </summary>
public sealed record AdjudicationGroup(int Color, int[] Stones, string Status,
    string Reason, int Nodes, int[][]? VitalRegions = null)
{
    public const string AliveStone = "生き石";
    public const string DeadStone = "死に石";
    public const string UndeterminedStone = "どちらでもない石";
    public const string InterruptedStone = "判定を中断した石";

    public string StoneStatus { get; init; } = UndeterminedStone;
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public string? StoneStatusReason { get; init; }
    [System.Text.Json.Serialization.JsonIgnore]
    internal int[]? ClosedDeadRegion { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public ImmediateReplacementEvidence? ImmediateReplacement { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public ReplacementAfterOfferEvidence? ReplacementAfterOffer { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public OneAttackCaptureEvidence? OneAttackCapture { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public ConnectionDefenseEvidence? ConnectionDefense { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public ShortCaptureUnderSimpleKoEvidence? ShortCaptureUnderSimpleKo { get; init; }
}

// 両手番で、攻め手の最初の一着手までに取れることを浅い読みで確認した証拠。
public sealed record OneAttackCaptureEvidence(int AttackFirstPoint)
{
    public int DefenderFirstMaxPlies => 2;

    // コウを作る捕獲では、単純コウの取り返し点を記録する。終局後の取り返し許可は含まない。
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public int? AttackFirstKoRecapturePoint { get; init; }

    // 攻め側が先に打つ場合と捕獲点またはコウの有無が異なる応手を記録する。
    public int DefenderFirstLegalMoves { get; init; }
    public OneAttackCaptureReply[] DefenderFirstExceptions { get; init; } = [];
}

public sealed record OneAttackCaptureReply(int? DefenderMove, int AttackerReply)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public int? KoRecapturePoint { get; init; }
}

// 取り返しの手順を示す。VitalRegions がなければ新しい石の無条件生存は未確認。
public sealed record ImmediateReplacementEvidence(int OpponentCapture, int ReplacementMove,
    int[] RecapturedOpponents, int[] ReplacementLiberties, int[][]? VitalRegions)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public ReplacementAtariDefense[]? CertifiedDirectAtariDefenses { get; init; }
}

public sealed record ReplacementAtariDefense(int OpponentAtari, int Response, int[][] VitalRegions);

public sealed record ReplacementOfferReply(int? OpponentReply, int Response, int[] RecapturedOpponents);
public sealed record ReplacementAfterOfferEvidence(int OpponentCapture, int OfferedStone, int LegalOpponentReplies,
    ReplacementOfferReply IfOfferIsCaptured, ReplacementOfferReply IfOpponentPasses);

public enum AdjudicationRules { Japanese, Chinese }

public sealed record CurrentKoPair(int OccupiedPoint, int EmptyPoint);

/// <summary>終局盤のコウ形。形から取り返しを許す色や指定放棄の履歴を推定しない。</summary>
public sealed record JapaneseRootKoObservation(CurrentKoPair[] Pairs)
{
    public bool RecapturePermissionsKnown => false;
}

public sealed record MutualCaptureReply(int FirstColor, int FirstPoint, int ReplyPoint);
public sealed record ClosedMutualCaptureEvidence(int BlackEye, int WhiteEye, int SharedLiberty,
    MutualCaptureReply[] Replies);

// 局所の四つの応手だけの観測。セキの確定や採点指定は行わない。
public sealed record LocalMutualCaptureObservation(int BlackAnchor, int WhiteAnchor,
    int BlackEye, int WhiteEye, int SharedLiberty, MutualCaptureReply[] Replies);

public sealed record ClosedSharedLibertiesCaptureEvidence(int[] SharedLiberties, MutualCaptureReply[] Replies);

// 双方の石をセキと見なした場合だけの点。暫定得点と公式結果は元のまま。
public sealed record MutualLifeScoreHypothesis(double BlackPoints, double WhitePoints,
    int BlackEyePoints, int WhiteEyePoints, double SharedPointsEach)
{
    public double BlackDifference => BlackPoints - WhitePoints;
}

public sealed record AdjudicationReport(string Rules, string Model, AdjudicationGroup[] Groups,
    bool BudgetExhausted, int Nodes, double ElapsedMilliseconds)
{
    public string? OfficialResult => null;
    public bool RuleSpecificLifeAndSekiComplete => false;
    public bool RequiresAgreement => true;
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public ClosedMutualCaptureEvidence? ClosedMutualCapture { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public ClosedSharedLibertiesCaptureEvidence? ClosedSharedLibertiesCapture { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public LocalMutualCaptureObservation[]? LocalMutualCaptures { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public JapaneseRootKoObservation? JapaneseRootKo { get; init; }
}

/// <summary>
///     <pre>
///         死活検討を伴う勝敗レビュー。仮想対局の捕獲数を原対局へ加算しない。
///         未認定石を除去しない暫定値と、公式結果未確定を明示する。
///     </pre>
/// </summary>
public sealed record BoundedOutsideFirstCaptureEvidence(int Color, int[] Stones,
    int AttackerFirstPoint, int AttackerFirstPlies, int DefenderFirstPlies, int AttackerFirstNodes, int DefenderFirstNodes)
{
    public string Model => "bounded-capture-outside-liberties-no-ko";
}

public sealed record FinalScoreReview(AdjudicationReport LifeAndDeath, double ProvisionalBlackDifference,
    string ProvisionalResult, int ConfirmedDeadStones = 0)
{
    public string? OfficialResult => null;
    public bool DeadStonesRemoved => false;
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public MutualLifeScoreHypothesis? ScoreIfBothGroupsAreInMutualLife { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public BoundedConnectionCaptureEvidence[]? BoundedConnectionCaptures { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public BoundedCountercaptureEvidence[]? BoundedCountercaptures { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public BoundedOutsideFirstCaptureEvidence[]? BoundedOutsideFirstCaptures { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public ConnectionRaceEvidence[]? BoundedConnectionRaces { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public EnclosureScoreHypothesis? ScoreIfEnclosedStonesAreRemoved { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public EnclosureScoreHypothesis? ScoreIfJointlyCapturableStonesAreRemoved { get; init; }
}

namespace KifuwarabeGoPolypropylene.ThinkEngine;

/// <summary>
///     <pre>
///         実際に選ばれた手への戦術適用記録。
///         
///             - 仮候補の一致や、戦術が成功したという証明とは区別する。
///     </pre>
/// </summary>
public sealed record TacticApplication(string Id, int MoveNumber, int Color, int Point);

/// <summary>
/// 強化の種類。新しい強化を足すときは、ここと UpgradeTable に追加する。
/// </summary>
public enum UpgradeId
{
    /// <summary>道具（こする効率）</summary>
    Tool,

    /// <summary>シンクの広さ</summary>
    Sink,

    /// <summary>皿の量</summary>
    DishCount,

    /// <summary>洗剤の量（スポンジに1回つけると洗える枚数）</summary>
    Detergent,
}

/// <summary>
/// 強化の定義データ。当面は ScriptableObject ではなく、コード内のテーブルで持つ。
/// 画面の強化ボタンは、この All の順番に並ぶ。
/// </summary>
public static class UpgradeTable
{
    public static readonly UpgradeDefinition[] All =
    {
        new UpgradeDefinition(UpgradeId.Tool, "道具", "こすると速く落ちる",
            2, GameBalance.ToolBaseCost, GameBalance.ToolCostGrowth,
            new[] { "スポンジ", "厚手スポンジ", "ブラシ" }),

        new UpgradeDefinition(UpgradeId.Sink, "シンク", "一度にたくさん浸けられる",
            2, GameBalance.SinkBaseCost, GameBalance.SinkCostGrowth,
            new[] { "小", "中", "大" }),

        new UpgradeDefinition(UpgradeId.DishCount, "皿の量", "出てくる皿が増える",
            GameBalance.DishCountMaxLevel, GameBalance.DishCountBaseCost, GameBalance.DishCountCostGrowth,
            MakeDishCountNames()),

        new UpgradeDefinition(UpgradeId.Detergent, "洗剤の量", "1回つけると洗える枚数が増える",
            GameBalance.SpongeCapacity.Length - 1, GameBalance.DetergentBaseCost, GameBalance.DetergentCostGrowth,
            MakeDetergentNames()),
    };

    /// <summary>id に対応する定義を返す</summary>
    public static UpgradeDefinition Get(UpgradeId id)
    {
        foreach (UpgradeDefinition definition in All)
        {
            if (definition.Id == id) return definition;
        }
        throw new System.ArgumentException("UpgradeTable に定義がない強化です: " + id);
    }

    // 「5枚分」「8枚分」…という呼び名を、GameBalance の値から作る
    private static string[] MakeDetergentNames()
    {
        string[] names = new string[GameBalance.SpongeCapacity.Length];
        for (int level = 0; level < names.Length; level++)
        {
            names[level] = GameBalance.SpongeCapacity[level] + "枚分";
        }
        return names;
    }

    // 「10枚」「14枚」…という呼び名を、GameBalance の値から作る
    private static string[] MakeDishCountNames()
    {
        string[] names = new string[GameBalance.DishCountMaxLevel + 1];
        for (int level = 0; level < names.Length; level++)
        {
            names[level] = (GameBalance.DishCountBase + level * GameBalance.DishesPerLevel) + "枚";
        }
        return names;
    }
}

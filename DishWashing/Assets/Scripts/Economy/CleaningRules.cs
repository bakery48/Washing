/// <summary>
/// 汚れの種類と強化の組み合わせで、「どれだけ落ちやすいか」「洗剤をどれだけ使うか」「いくらで売れるか」を決める（数値層）。
/// 汚れを「体力が多いだけの色違い」にしないため、種類ごとの落とし方の違いはここにまとめる。
/// </summary>
public static class CleaningRules
{
    /// <summary>
    /// 汚れの種類ごとの、こすったときの落ちやすさの倍率。
    /// </summary>
    public static float ScrubDirtMultiplier(DirtType type)
    {
        switch (type)
        {
            case DirtType.Oil:
                return GameBalance.OilScrubMultiplier;
            default:
                return 1f;
        }
    }

    /// <summary>
    /// この汚れの皿を洗い始めるときに使う洗剤の量（枚数ぶん）。
    /// </summary>
    public static int DetergentUse(DirtType type)
    {
        switch (type)
        {
            case DirtType.Oil:
                return GameBalance.OilDetergentUse;
            default:
                return GameBalance.NormalDetergentUse;
        }
    }

    /// <summary>
    /// 道具による「こする」効率の倍率。
    /// </summary>
    public static float ScrubMultiplier(Upgrades upgrades)
    {
        return Pick(GameBalance.ToolScrubMultiplier, upgrades.GetLevel(UpgradeId.Tool));
    }

    /// <summary>
    /// スポンジに1回洗剤をつけたときに洗える枚数。
    /// </summary>
    public static int SpongeCapacity(Upgrades upgrades)
    {
        return Pick(GameBalance.SpongeCapacity, upgrades.GetLevel(UpgradeId.Detergent));
    }

    /// <summary>
    /// きれいにした皿1枚の報酬。
    /// </summary>
    public static double Reward(DirtType type)
    {
        switch (type)
        {
            case DirtType.Oil:
                return GameBalance.DishReward * GameBalance.OilRewardMultiplier;
            default:
                return GameBalance.DishReward;
        }
    }

    /// <summary>
    /// 新しく出てくる皿の汚れの種類を決める。
    /// random01 には 0〜1 の乱数を渡す（Unity の乱数に依存しないよう、外から受け取る）。
    /// </summary>
    public static DirtType RollDirtType(float random01)
    {
        return random01 < GameBalance.OilChance ? DirtType.Oil : DirtType.Normal;
    }

    // レベルに対応する値を表から取り出す。表より大きいレベルなら最後の値
    private static T Pick<T>(T[] table, int level)
    {
        if (level < 0) level = 0;
        if (level >= table.Length) level = table.Length - 1;
        return table[level];
    }
}

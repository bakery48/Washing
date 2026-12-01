/// <summary>
/// 汚れの種類と強化の組み合わせで、「どれだけ落ちやすいか」「いくらで売れるか」を決める（数値層）。
/// 汚れを「体力が多いだけの色違い」にしないため、種類ごとの落とし方の違いはここにまとめる。
/// </summary>
public static class CleaningRules
{
    /// <summary>
    /// 汚れの種類ごとの落ちやすさの倍率（浸け置き・こする の両方に掛かる）。
    /// </summary>
    public static float DirtMultiplier(DirtType type, Upgrades upgrades)
    {
        switch (type)
        {
            case DirtType.Oil:
                // 油汚れ：洗剤がないとほぼ落ちない
                bool hasDetergent = upgrades.GetLevel(UpgradeId.Detergent) > 0;
                return hasDetergent ? GameBalance.OilCleanWithDetergent : GameBalance.OilCleanWithoutDetergent;

            default:
                return 1f;
        }
    }

    /// <summary>
    /// 道具による「こする」効率の倍率。浸け置きには効かない。
    /// </summary>
    public static float ScrubMultiplier(Upgrades upgrades)
    {
        int level = upgrades.GetLevel(UpgradeId.Tool);
        float[] table = GameBalance.ToolScrubMultiplier;
        return table[System.Math.Min(level, table.Length - 1)];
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
}

/// <summary>
/// 強化1種類ぶんの定義（名前、最大レベル、価格の式、レベルごとの呼び名）。
/// 実際のデータは UpgradeTable にコードで書いてある。
/// </summary>
public class UpgradeDefinition
{
    public readonly UpgradeId Id;

    /// <summary>画面に出す名前（例：道具）</summary>
    public readonly string Name;

    /// <summary>何ができるようになるかの短い説明</summary>
    public readonly string Description;

    /// <summary>最大レベル</summary>
    public readonly int MaxLevel;

    /// <summary>レベル0から1に上げるときの価格</summary>
    public readonly double BaseCost;

    /// <summary>レベルが1上がるごとに価格が何倍になるか</summary>
    public readonly double CostGrowth;

    /// <summary>レベルごとの呼び名（[0] = 未強化）。例：素手、スポンジ、ブラシ</summary>
    public readonly string[] LevelNames;

    public UpgradeDefinition(UpgradeId id, string name, string description, int maxLevel,
        double baseCost, double costGrowth, string[] levelNames)
    {
        Id = id;
        Name = name;
        Description = description;
        MaxLevel = maxLevel;
        BaseCost = baseCost;
        CostGrowth = costGrowth;
        LevelNames = levelNames;
    }

    /// <summary>今のレベルから次のレベルに上げる価格。指数式：基本価格 × 上昇率 ^ レベル</summary>
    public double GetCost(int currentLevel)
    {
        return BaseCost * System.Math.Pow(CostGrowth, currentLevel);
    }

    /// <summary>レベルの呼び名。用意がなければ「Lv数字」</summary>
    public string GetLevelName(int level)
    {
        if (LevelNames != null && level >= 0 && level < LevelNames.Length)
        {
            return LevelNames[level];
        }
        return "Lv" + level;
    }
}

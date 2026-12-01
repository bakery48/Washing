using System;
using System.Collections.Generic;

/// <summary>
/// 強化のレベルを持ち、購入を処理する（数値層。Unity に依存しない素の C#）。
/// レベルが上がったら Changed で知らせるので、シンクや皿の山はそれを聞いて自分を変える。
/// </summary>
public class Upgrades
{
    private readonly Dictionary<UpgradeId, int> levels = new Dictionary<UpgradeId, int>();

    /// <summary>どれかの強化のレベルが変わったときに呼ばれる。引数は変わった強化</summary>
    public event Action<UpgradeId> Changed;

    /// <summary>今のレベル（買っていなければ 0）</summary>
    public int GetLevel(UpgradeId id)
    {
        return levels.TryGetValue(id, out int level) ? level : 0;
    }

    /// <summary>最大レベルに達しているか</summary>
    public bool IsMaxed(UpgradeId id)
    {
        return GetLevel(id) >= UpgradeTable.Get(id).MaxLevel;
    }

    /// <summary>次のレベルに上げる価格</summary>
    public double GetCost(UpgradeId id)
    {
        return UpgradeTable.Get(id).GetCost(GetLevel(id));
    }

    /// <summary>今のお金で買えるか</summary>
    public bool CanBuy(UpgradeId id, Wallet wallet)
    {
        return !IsMaxed(id) && wallet.Money >= GetCost(id);
    }

    /// <summary>買う。買えたら true</summary>
    public bool TryBuy(UpgradeId id, Wallet wallet)
    {
        if (IsMaxed(id)) return false;
        if (!wallet.TrySpend(GetCost(id))) return false;

        levels[id] = GetLevel(id) + 1;
        Changed?.Invoke(id);
        return true;
    }
}

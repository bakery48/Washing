using System;

/// <summary>
/// 所持金を持つ。数値層なので MonoBehaviour にはしていない（Unity なしでも動く素の C#）。
/// お金が変わったら MoneyChanged で知らせるので、画面表示などはそれを聞いて更新する。
/// </summary>
public class Wallet
{
    /// <summary>所持金。膨らんでいく値なので double で持つ</summary>
    public double Money { get; private set; }

    /// <summary>所持金が変わったときに呼ばれる。引数は変わった後の所持金</summary>
    public event Action<double> MoneyChanged;

    public Wallet(double startMoney = 0.0)
    {
        Money = startMoney;
    }

    /// <summary>お金を増やす</summary>
    public void Add(double amount)
    {
        if (amount <= 0.0) return;
        Money += amount;
        MoneyChanged?.Invoke(Money);
    }

    /// <summary>お金を使う。足りなければ何もせず false を返す（M4 の強化購入で使う予定）</summary>
    public bool TrySpend(double amount)
    {
        if (amount < 0.0 || Money < amount) return false;
        Money -= amount;
        MoneyChanged?.Invoke(Money);
        return true;
    }
}

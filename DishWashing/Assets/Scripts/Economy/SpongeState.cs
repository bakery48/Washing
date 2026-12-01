using System;

/// <summary>
/// スポンジに残っている洗剤の量（あと何枚洗えるか）。数値層なので Unity に依存しない。
/// 洗剤ボトルに近づけると満タンになり、皿を洗い始めるたびに減る。
/// </summary>
public class SpongeState
{
    /// <summary>あと何枚ぶん洗えるか</summary>
    public int Charges { get; private set; }

    /// <summary>満タンのときの量（「洗剤の量」の強化で増える）</summary>
    public int Capacity { get; private set; }

    /// <summary>量が変わったときに呼ばれる</summary>
    public event Action Changed;

    public SpongeState(int capacity)
    {
        Capacity = capacity;
        Charges = capacity; // 最初は満タンで始める
    }

    /// <summary>満タンかどうか</summary>
    public bool IsFull => Charges >= Capacity;

    /// <summary>洗剤を amount ぶん使う。足りなければ使わずに false</summary>
    public bool TryUse(int amount)
    {
        if (Charges < amount) return false;
        Charges -= amount;
        Changed?.Invoke();
        return true;
    }

    /// <summary>洗剤をつけて満タンにする</summary>
    public void Refill()
    {
        if (IsFull) return;
        Charges = Capacity;
        Changed?.Invoke();
    }

    /// <summary>満タンの量を変える（強化を買ったとき）。今の量はそのまま</summary>
    public void SetCapacity(int capacity)
    {
        Capacity = capacity;
        Changed?.Invoke();
    }
}

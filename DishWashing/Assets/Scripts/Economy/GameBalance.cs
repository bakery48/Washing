/// <summary>
/// ゲームバランスの数値をまとめた場所。調整したい数値はここに集め、コード中に散らさない。
///
/// ※ここにある値はすべて仮の値。手触りを見ながら調整する。
/// Unity に依存しない（using UnityEngine がない）素の C# にしてある。
/// </summary>
public static class GameBalance
{
    // ---- お金 ----

    /// <summary>きれいな皿を1枚ラックに置いたときにもらえるお金（仮）</summary>
    public const double DishReward = 10.0;

    // ---- 汚れの落ち方 ----
    // 汚れは 1（真っ汚れ）〜 0（きれい）で表す。

    /// <summary>シンクの水に浸けているだけで、1秒あたりに落ちる汚れ（仮：浸けるだけなら約10秒）</summary>
    public const float SoakCleanPerSecond = 0.1f;

    /// <summary>シンクの上で皿を持って動かしたとき、動かした距離1mあたりに落ちる汚れ（仮：約2.5m分こすると落ちる）</summary>
    public const float ScrubCleanPerMeter = 0.4f;

    /// <summary>こすりとして数える速さの上限(m/s)。投げ込んだ勢いだけで一瞬で落ちないようにする</summary>
    public const float ScrubMaxSpeed = 3f;

    // ---- ラック ----

    /// <summary>きれいな皿がラックの中で手から離れてから、お金になるまでの時間（秒）</summary>
    public const float RackSettleSeconds = 0.3f;
}

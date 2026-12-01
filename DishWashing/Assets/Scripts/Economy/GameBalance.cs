/// <summary>
/// ゲームバランスの数値をまとめた場所。調整したい数値はここに集め、コード中に散らさない。
///
/// ※ここにある値はすべて仮の値。手触りを見ながら調整する。
/// Unity に依存しない（using UnityEngine がない）素の C# にしてある。
/// </summary>
public static class GameBalance
{
    // ---- お金 ----

    /// <summary>普通の汚れの皿を1枚ラックに置いたときにもらえるお金（仮）</summary>
    public const double DishReward = 10.0;

    /// <summary>油汚れの皿の報酬倍率（仮）。落としにくい分、高く売れる</summary>
    public const double OilRewardMultiplier = 3.0;

    // ---- 汚れの落ち方 ----
    // 汚れは 1（真っ汚れ）〜 0（きれい）で表す。

    /// <summary>シンクの水に浸けているだけで、1秒あたりに落ちる汚れ（仮：浸けるだけなら約10秒）</summary>
    public const float SoakCleanPerSecond = 0.1f;

    /// <summary>シンクの上で皿を持って動かしたとき、動かした距離1mあたりに落ちる汚れ（仮：素手なら約2.5m分こすると落ちる）</summary>
    public const float ScrubCleanPerMeter = 0.4f;

    /// <summary>こすりとして数える速さの上限(m/s)。投げ込んだ勢いだけで一瞬で落ちないようにする</summary>
    public const float ScrubMaxSpeed = 3f;

    // ---- 汚れの種類 ----

    /// <summary>新しく出てくる皿が油汚れである確率（仮）</summary>
    public const float OilChance = 0.25f;

    /// <summary>洗剤なしのとき、油汚れの落ちやすさの倍率（仮）。「ほぼ落ちない」</summary>
    public const float OilCleanWithoutDetergent = 0.05f;

    /// <summary>洗剤ありのとき、油汚れの落ちやすさの倍率（仮）</summary>
    public const float OilCleanWithDetergent = 1f;

    // ---- ラック ----

    /// <summary>きれいな皿がラックの中で手から離れてから、お金になるまでの時間（秒）</summary>
    public const float RackSettleSeconds = 0.3f;

    // ---- 強化の効果 ----
    // 配列の番号 = 強化レベル。[0] は未強化の状態

    /// <summary>道具のレベルごとの「こする」効率の倍率（仮）。素手 → スポンジ → ブラシ</summary>
    public static readonly float[] ToolScrubMultiplier = { 1f, 2f, 3.5f };

    /// <summary>シンクのレベルごとの内側の幅(m)（仮）</summary>
    public static readonly float[] SinkWidth = { 0.6f, 0.72f, 0.85f };

    /// <summary>シンクのレベルごとの内側の奥行き(m)（仮）</summary>
    public static readonly float[] SinkDepth = { 0.45f, 0.55f, 0.65f };

    /// <summary>最初の皿の枚数</summary>
    public const int DishCountBase = 10;

    /// <summary>「皿の量」1レベルごとに増える皿の枚数（仮）</summary>
    public const int DishesPerLevel = 4;

    /// <summary>「皿の量」の最大レベル（仮）。物理で動かす皿が増えすぎないように上限を設ける</summary>
    public const int DishCountMaxLevel = 5;

    // ---- 強化の価格（仮） ----
    // 価格 = 基本価格 × 上昇率 ^ 今のレベル

    public const double ToolBaseCost = 50.0;
    public const double ToolCostGrowth = 4.0;

    public const double SinkBaseCost = 80.0;
    public const double SinkCostGrowth = 4.0;

    public const double DishCountBaseCost = 30.0;
    public const double DishCountCostGrowth = 1.6;

    public const double DetergentCost = 100.0;
}

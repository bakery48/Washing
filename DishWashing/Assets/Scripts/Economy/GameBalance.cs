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

    // ---- 洗う手順 ----
    // 浸け置き（汚れがゆるむ）→ 洗剤つきスポンジでこする（泡が立つ）→ 蛇口の水ですすぐ（泡が消える）→ きれい
    // 汚れ・泡はどちらも 0〜1 で表す。汚れ 1 = 真っ汚れ。

    /// <summary>シンクの水に浸けているとき、1秒あたりに落ちる汚れ（仮）</summary>
    public const float SoakCleanPerSecond = 0.06f;

    /// <summary>浸け置きだけで落とせるのはここまで（仮）。残りはスポンジでこする必要がある</summary>
    public const float SoakDirtFloor = 0.4f;

    /// <summary>スポンジを皿の上で 1m 動かしたときに落ちる汚れ（仮：普通の汚れなら 1.25m 分こすると落ちる）</summary>
    public const float ScrubCleanPerMeter = 0.8f;

    /// <summary>こすりとして数えるスポンジの速さの上限(m/s)。カーソルを一瞬で大きく動かしても落ちすぎないように</summary>
    public const float ScrubMaxSpeed = 3f;

    /// <summary>落とした汚れに対して立つ泡の量の倍率（仮）。1.5 なら、汚れを 0.4 落とすと泡が 0.6 立つ</summary>
    public const float FoamPerClean = 1.5f;

    /// <summary>蛇口の水の下で、1秒あたりに流れる泡（仮：泡いっぱいでも約1.5秒）</summary>
    public const float RinsePerSecond = 0.7f;

    // ---- 洗剤とスポンジ ----

    /// <summary>「洗剤の量」のレベルごとの、1回つけると洗える枚数（仮）</summary>
    public static readonly int[] SpongeCapacity = { 5, 8, 12 };

    /// <summary>普通の汚れの皿1枚で使う洗剤（枚数ぶん）</summary>
    public const int NormalDetergentUse = 1;

    // ---- 汚れの種類 ----

    /// <summary>新しく出てくる皿が油汚れである確率（仮）</summary>
    public const float OilChance = 0.25f;

    /// <summary>油汚れの皿1枚で使う洗剤（枚数ぶん）（仮）。油は洗剤をたくさん使う</summary>
    public const int OilDetergentUse = 2;

    /// <summary>油汚れの、こすったときの落ちやすさの倍率（仮）</summary>
    public const float OilScrubMultiplier = 0.5f;

    // ---- ラック ----

    /// <summary>きれいな皿がラックの中で手から離れてから、お金になるまでの時間（秒）</summary>
    public const float RackSettleSeconds = 0.3f;

    // ---- 強化の効果 ----
    // 配列の番号 = 強化レベル。[0] は未強化の状態

    /// <summary>道具のレベルごとの「こする」効率の倍率（仮）。スポンジ → 厚手スポンジ → ブラシ</summary>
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

    public const double DetergentBaseCost = 60.0;
    public const double DetergentCostGrowth = 3.0;
}

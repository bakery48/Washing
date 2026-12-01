/// <summary>
/// 汚れの種類。落とし方の違いは CleaningRules に書く。
/// 今後、焦げ（浸け置きが必要）やこびりつき（硬い道具が必要）を足す予定。
/// </summary>
public enum DirtType
{
    /// <summary>普通の汚れ</summary>
    Normal,

    /// <summary>油汚れ。洗剤をたくさん使い、こすっても落ちにくい。そのぶん高く売れる</summary>
    Oil,
}

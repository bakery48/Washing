/// <summary>
/// 汚れの種類。落とし方の違いは CleaningRules に書く。
/// 今後、焦げ（浸け置きが必要）やこびりつき（硬い道具が必要）を足す予定。
/// </summary>
public enum DirtType
{
    /// <summary>普通の汚れ。浸けてもこすっても落ちる</summary>
    Normal,

    /// <summary>油汚れ。洗剤がないとほぼ落ちない</summary>
    Oil,
}

/// <summary>
/// AI 阵营枚举。
/// 用于表达不同 AI 角色与可感知对象之间的敌对 / 中立 / 友好关系，
/// 是目标选择、感知过滤和敌我判断的基础依据。
/// 公共 AI 层只依赖阵营语义，不关心具体角色类型（狗、房间主人、鸡、AI 猫等）。
/// </summary>
public enum AIFaction
{
    /// <summary>玩家方</summary>
    Player,

    /// <summary>敌方 AI</summary>
    Enemy,

    /// <summary>中立 AI</summary>
    Neutral,
}

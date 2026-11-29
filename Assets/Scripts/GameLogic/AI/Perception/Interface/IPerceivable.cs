using UnityEngine;

/// <summary>
/// 可被 AI 感知 / 选为目标的对象契约。
/// 任何可能被狗、房间主人、鸡等 AI 看到、听到或选为目标的角色或实体都应实现此接口。
/// AI 公共层只依赖此接口，从而解耦具体角色类型（玩家猫、NPC、道具等），
/// 使感知、目标选择与行为树节点无需感知具体类。
/// </summary>
public interface IPerceivable
{
    /// <summary>该可感知对象自身的 Transform，用于在行为树中反查 GameObject 与读取坐标。</summary>
    Transform Self { get; }

    /// <summary>目标当前世界坐标，用于视线、距离和声源位置计算。</summary>
    Vector3 Position { get; }

    /// <summary>判断该目标对指定阵营是否敌对，供目标选择器与感知过滤使用。</summary>
    bool IsHostileTo(AIFaction faction);
}

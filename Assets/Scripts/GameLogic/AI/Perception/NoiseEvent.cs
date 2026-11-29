using UnityEngine;

/// <summary>
/// 噪声事件数据结构。
/// 由玩家 / 角色动作（跑步、摔落、交互、丢道具等）在服务端产生，
/// 经 NoiseSystem 广播给附近 AI 的听觉组件。
/// 本身不持有网络身份，仅作为一次性数据在服务端内部传递。
/// </summary>
public struct NoiseEvent
{
    /// <summary>声源世界坐标。</summary>
    public Vector3 Position;

    /// <summary>噪声强度（未经过距离衰减的原始响度）。</summary>
    public float Loudness;

    /// <summary>产生时间，供 AI 判断噪声是否已过期。</summary>
    public float Timestamp;
}

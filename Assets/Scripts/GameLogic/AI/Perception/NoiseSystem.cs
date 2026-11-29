using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 服务端噪声广播系统（GamePlaySystem 的子系统）。
/// 职责：收集所有局内 AI 的听觉组件，接收玩家 / 角色动作上报的噪声，
/// 并把噪声事件分发给所有注册的听觉组件，由听觉自行判断是否听见。
/// 噪声的产生与强度只在服务端判定，客户端不参与；听觉组件也应是服务端拥有的组件。
///
/// 接线说明：本系统需在 GamePlaySystem.OnInit 中实例化并加入 SubSystems，
/// 例如：NoiseSystem = new NoiseSystem(this); SubSystems.Add(NoiseSystem);
/// 后续可通过 GameRoot.Instance.GamePlay.NoiseSystem 访问（待 GamePlaySystem 补齐后接入）。
/// </summary>
public class NoiseSystem : SubSystem
{
    // 注册的局内听觉组件列表（仅服务端有意义）
    private readonly List<IAIHearing> m_Hearings = new();

    public NoiseSystem(ISystem mainSystem) : base(mainSystem)
    {
    }

    /// <summary>注册一个 AI 听觉组件（AI 生成时调用，销毁时调用 UnregisterHearing）。</summary>
    public void RegisterHearing(IAIHearing hearing)
    {
        if (hearing == null || m_Hearings.Contains(hearing))
        {
            return;
        }
        m_Hearings.Add(hearing);
    }

    /// <summary>注销一个 AI 听觉组件，避免持有已销毁对象。</summary>
    public void UnregisterHearing(IAIHearing hearing)
    {
        m_Hearings.Remove(hearing);
    }

    /// <summary>
    /// 服务端上报噪声。玩家跑步、摔落、交互、丢道具等动作在服务端调用此方法。
    /// 系统生成 NoiseEvent 并分发给所有注册的听觉组件，由听觉自行判断是否听见。
    /// 注意：本方法只应在服务端调用，调用方需保证自身处于服务端权威上下文。
    /// </summary>
    public void TriggerNoise(Vector3 position, float loudness = 1f)
    {
        var noise = new NoiseEvent
        {
            Position = position,
            Loudness = loudness,
            Timestamp = Time.time,
        };

        foreach (var hearing in m_Hearings)
        {
            hearing.OnHeardNoise(in noise);
        }
    }
}

using Unity.Netcode;
using UnityEngine;

/// <summary>
/// AI 通用警戒状态机（网络同步）。
/// 职责：持有并同步当前警戒等级，并在等级变化时联动移动速度。
/// 服务端唯一可写；客户端只读 NetworkVariable 播放对应动画 / 音效，
/// 晚加入者可从 NetworkVariable 恢复到正确等级。
/// 具体动物把“等级 → 速度 / 表现”的映射放在各自配置或表现组件中，
/// 本类只负责状态与同步，不硬编码任何具体动物的行为。
/// </summary>
public class AIAwareness : NetworkBehaviour
{
    // 警戒等级网络变量：服务端写，所有端读，晚加入者可恢复
    private readonly NetworkVariable<AIAlertLevel> m_AlertLevel = new();

    // 可选的移动接口，用于等级变化时同步速度档位
    private IAIAgentNavMove m_AgentNavMove;

    /// <summary>当前警戒等级（所有端可读）。</summary>
    public AIAlertLevel AlertLevel => m_AlertLevel.Value;

    private void Awake()
    {
        m_AgentNavMove = GetComponent<IAIAgentNavMove>();
    }

    /// <summary>
    /// 服务端推进警戒等级，并联动移动速度。
    /// 由行为树节点（发现目标 / 丢失目标 / 听到噪声）调用；非服务端调用直接忽略。
    /// </summary>
    /// <param name="level">目标警戒等级。</param>
    /// <param name="moveSpeed">该等级对应的移动速度，由各动物配置决定。</param>
    public void SetAlertLevel(AIAlertLevel level, float moveSpeed)
    {
        if (!IsServer)
        {
            return;
        }
        m_AlertLevel.Value = level;
        m_AgentNavMove?.SetMoveSpeed(moveSpeed);
    }
}

using System;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// 基于 NavMeshAgent 的 AI 移动实现，是 IAIAgent 的默认实现。
/// 挂在 AI 角色身上，供行为树节点统一调用，避免每个节点各自写一套 NavMesh 逻辑。
/// 服务端驱动导航；客户端应禁用 NavMeshAgent 并消费同步状态（由各自角色处理）。
/// </summary>
[Title("AI 导航组件",titleAlignment:TitleAlignments.Centered)]
[InfoBox("负责 AI 的寻路、移动、到达判断和停止。")]
public class AIAgentMove : MonoBehaviour, IAIAgentNavMove
{
    [SerializeField] private NavMeshAgent m_Agent;

    private void Awake()
    {
        if (m_Agent == null)
        {
            m_Agent = GetComponent<NavMeshAgent>();
        }
    }

    /// <summary>是否可用（存在且位于导航网格上）。</summary>
    public bool IsReady => m_Agent != null && m_Agent.isOnNavMesh;

    private void Reset()
    {
        m_Agent = GetComponent<NavMeshAgent>();
    }

    public bool SetDestination(Vector3 position, float stoppingDistance)
    {
        if (!IsReady)
        {
            return false;
        }
        m_Agent.stoppingDistance = stoppingDistance;
        return m_Agent.SetDestination(position);
    }

    public bool TrySetDestinationOnNavMesh(Vector3 position, float sampleRadius, float stoppingDistance, int areaMask)
    {
        if (!IsReady)
        {
            return false;
        }
        if (!NavMesh.SamplePosition(position, out NavMeshHit hit, sampleRadius, areaMask))
        {
            return false;
        }
        return SetDestination(hit.position, stoppingDistance);
    }

    public bool HasArrived(float distance)
    {
        if (!IsReady)
        {
            return false;
        }
        return m_Agent.remainingDistance <= distance && m_Agent.velocity.sqrMagnitude < 0.05f;
    }

    public void SetMoveSpeed(float speed)
    {
        if (m_Agent != null)
        {
            m_Agent.speed = speed;
        }
    }

    public void Stop()
    {
        if (IsReady)
        {
            m_Agent.ResetPath();
        }
    }
}

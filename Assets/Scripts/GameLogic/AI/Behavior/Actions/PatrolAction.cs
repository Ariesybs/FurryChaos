using BehaviorDesigner.Runtime;
using BehaviorDesigner.Runtime.Tasks;
using UnityEngine;
using UnityEngine.AI;
using Tooltip = BehaviorDesigner.Runtime.Tasks.TooltipAttribute;

/// <summary>
/// 通用“巡逻”行为节点。
/// 逻辑：在巡逻中心点半径内随机采样可达点，走到后短暂停留，再采下一个点，
/// 如此循环直到被更高优先级条件（发现目标 / 听到噪声）打断。
/// 依赖 IAIAgent 而非具体 NavMeshAgent，可复用于所有走导航网格的 AI。
/// </summary>
[TaskCategory("AI/Movement")]
[TaskDescription("在巡逻半径内随机游走并短暂停留。")]
public class PatrolAction : Action
{
    [Tooltip("巡逻中心点（未配置时使用出生位置）")]
    public SharedVector3 PatrolCenter;

    [Tooltip("巡逻半径")]
    public SharedFloat PatrolRadius = 8f;

    [Tooltip("到达判定距离")]
    public SharedFloat ArrivalDistance = 0.3f;

    [Tooltip("到达后停留时长")]
    public SharedFloat WaitDuration = 1.5f;

    private IAIAgentNavMove m_AgentNavMove;
    private bool m_HasDestination;
    private bool m_IsWaiting;
    private float m_WaitTimer;

    public override void OnAwake()
    {
        m_AgentNavMove = gameObject.GetComponent<IAIAgentNavMove>();
        if (PatrolCenter == null || PatrolCenter.Value == default)
        {
            PatrolCenter.Value = transform.position;
        }
    }

    public override void OnStart()
    {
        m_IsWaiting = false;
        m_WaitTimer = 0f;
        m_HasDestination = TrySetNextDestination();
    }

    public override TaskStatus OnUpdate()
    {
        if (m_AgentNavMove == null)
        {
            return TaskStatus.Failure;
        }

        if (!m_HasDestination)
        {
            m_HasDestination = TrySetNextDestination();
            return m_HasDestination ? TaskStatus.Running : TaskStatus.Failure;
        }

        // 已到达 → 停留等待
        if (m_AgentNavMove.HasArrived(ArrivalDistance.Value))
        {
            if (!m_IsWaiting)
            {
                m_IsWaiting = true;
                m_WaitTimer = 0f;
                m_AgentNavMove.Stop();
            }
            m_WaitTimer += Time.deltaTime;
            if (m_WaitTimer >= WaitDuration.Value)
            {
                m_IsWaiting = false;
                m_HasDestination = TrySetNextDestination();
            }
        }

        // 巡逻节点持续运行，直到被更高优先级条件打断
        return TaskStatus.Running;
    }

    private bool TrySetNextDestination()
    {
        // 在巡逻中心附近随机采样 NavMesh 点
        Vector2 circle = Random.insideUnitCircle * PatrolRadius.Value;
        Vector3 point = PatrolCenter.Value + new Vector3(circle.x, 0f, circle.y);
        return m_AgentNavMove.TrySetDestinationOnNavMesh(point, 2f, ArrivalDistance.Value, NavMesh.AllAreas);
    }

    public override void OnEnd()
    {
        m_AgentNavMove?.Stop();
        m_HasDestination = false;
        m_IsWaiting = false;
    }

    public override void OnReset()
    {
        PatrolRadius = 8f;
        ArrivalDistance = 0.3f;
        WaitDuration = 1.5f;
    }
}

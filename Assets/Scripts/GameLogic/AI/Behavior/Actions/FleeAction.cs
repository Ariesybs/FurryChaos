using BehaviorDesigner.Runtime;
using BehaviorDesigner.Runtime.Tasks;
using UnityEngine;
using UnityEngine.AI;
using Tooltip = BehaviorDesigner.Runtime.Tasks.TooltipAttribute;

/// <summary>
/// 通用“逃跑”行为节点。
/// 逻辑：沿远离威胁目标的方向找可达点并逃窜，用于鸡等受惊角色；
/// 到达安全点或目标消失后返回成功。
/// 依赖 IAIAgent，可复用于所有会逃跑的 AI。
/// </summary>
[TaskCategory("AI/Movement")]
[TaskDescription("朝远离威胁目标的方向逃跑。")]
public class FleeAction : Action
{
    [Tooltip("威胁目标")]
    public SharedGameObject Threat;

    [Tooltip("单次逃跑距离")]
    public SharedFloat FleeDistance = 6f;

    private IAIAgentNavMove m_AgentNavMove;
    private bool m_HasDestination;

    public override void OnAwake()
    {
        m_AgentNavMove = gameObject.GetComponent<IAIAgentNavMove>();
    }

    public override void OnStart()
    {
        m_HasDestination = TryFlee();
    }

    public override TaskStatus OnUpdate()
    {
        if (m_AgentNavMove == null)
        {
            return TaskStatus.Failure;
        }

        if (!m_HasDestination)
        {
            m_HasDestination = TryFlee();
        }

        return m_AgentNavMove.HasArrived(1f) ? TaskStatus.Success : TaskStatus.Running;
    }

    private bool TryFlee()
    {
        if (Threat.Value == null)
        {
            return false;
        }
        Vector3 away = transform.position - Threat.Value.transform.position;
        away.y = 0f;
        if (away.sqrMagnitude < 0.01f)
        {
            // 威胁几乎重叠时随机方向
            away = Random.insideUnitSphere;
            away.y = 0f;
        }
        Vector3 target = transform.position + away.normalized * FleeDistance.Value;
        return m_AgentNavMove.TrySetDestinationOnNavMesh(target, 3f, 0.5f, NavMesh.AllAreas);
    }

    public override void OnEnd()
    {
        m_AgentNavMove?.Stop();
    }
}

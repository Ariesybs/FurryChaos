using BehaviorDesigner.Runtime;
using BehaviorDesigner.Runtime.Tasks;
using UnityEngine;
using UnityEngine.AI;
using Tooltip = BehaviorDesigner.Runtime.Tasks.TooltipAttribute;

/// <summary>
/// 通用“调查声源”行为节点。
/// 逻辑：从听觉组件取出最近一次噪声位置，走到声源处，短暂张望后返回成功，
/// 让外层切回巡逻或搜索。走到声源前若发现目标，会由更高优先级条件打断。
/// 依赖 IAIHearing 与 IAIAgent，可复用于所有具备听觉的 AI。
/// </summary>
[TaskCategory("AI/Perception")]
[TaskDescription("走向最近听到的噪声位置并短暂张望。")]
public class SearchSoundAction : Action
{
    [Tooltip("到达声源的判定距离")]
    public SharedFloat ArrivalDistance = 1.5f;

    [Tooltip("到达后张望时长")]
    public SharedFloat LookDuration = 1.2f;

    private IAIHearing m_Hearing;
    private IAIAgentNavMove m_AgentNavMove;
    private Vector3 m_NoisePosition;
    private bool m_HasNoise;
    private float m_LookTimer;

    public override void OnAwake()
    {
        m_Hearing = gameObject.GetComponent<IAIHearing>();
        m_AgentNavMove = gameObject.GetComponent<IAIAgentNavMove>();
    }

    public override void OnStart()
    {
        // 消费一次噪声位置，避免与条件节点重复消费
        m_HasNoise = m_Hearing != null && m_Hearing.TryConsumeNoise(out m_NoisePosition);
        if (m_HasNoise)
        {
            m_AgentNavMove.TrySetDestinationOnNavMesh(m_NoisePosition, 3f, ArrivalDistance.Value, NavMesh.AllAreas);
        }
        m_LookTimer = 0f;
    }

    public override TaskStatus OnUpdate()
    {
        if (!m_HasNoise || m_AgentNavMove == null)
        {
            return TaskStatus.Failure;
        }

        if (!m_AgentNavMove.HasArrived(ArrivalDistance.Value))
        {
            return TaskStatus.Running;
        }

        // 到达后短暂张望，给玩家制造声东击西的窗口
        m_LookTimer += Time.deltaTime;
        return m_LookTimer >= LookDuration.Value ? TaskStatus.Success : TaskStatus.Running;
    }

    public override void OnEnd()
    {
        m_AgentNavMove?.Stop();
    }
}

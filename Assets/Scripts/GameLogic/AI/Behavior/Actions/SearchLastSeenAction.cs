using BehaviorDesigner.Runtime;
using BehaviorDesigner.Runtime.Tasks;
using UnityEngine;
using UnityEngine.AI;
using Tooltip = BehaviorDesigner.Runtime.Tasks.TooltipAttribute;

/// <summary>
/// 通用“搜索最后位置”行为节点。
/// 逻辑：冲向目标最后可见位置，在其附近周期性重采样做“嗅探绕圈”，
/// 超过搜索时长仍未发现则返回成功（回到巡逻）；期间发现目标由更高优先级条件接管。
/// 用于衔接“追击丢失目标”与“回巡逻”之间的半知情状态，是狗显得更灵动的关键一环。
/// </summary>
[TaskCategory("AI/Perception")]
[TaskDescription("在目标最后可见位置附近搜索一段时间。")]
public class SearchLastSeenAction : Action
{
    [Tooltip("目标最后可见位置")]
    public SharedVector3 LastSeenPosition;

    [Tooltip("搜索总时长")]
    public SharedFloat SearchDuration = 6f;

    [Tooltip("嗅探绕圈半径")]
    public SharedFloat SearchRadius = 6f;

    [Tooltip("重采样间隔")]
    public SharedFloat ReSampleInterval = 2f;

    private IAIAgentNavMove m_AgentNavMove;
    private float m_Elapsed;
    private float m_ReSampleTimer;

    public override void OnAwake()
    {
        m_AgentNavMove = gameObject.GetComponent<IAIAgentNavMove>();
    }

    public override void OnStart()
    {
        m_Elapsed = 0f;
        m_ReSampleTimer = 0f;
        m_AgentNavMove.TrySetDestinationOnNavMesh(LastSeenPosition.Value, 3f, 0.5f, NavMesh.AllAreas);
    }

    public override TaskStatus OnUpdate()
    {
        if (m_AgentNavMove == null)
        {
            return TaskStatus.Failure;
        }

        m_Elapsed += Time.deltaTime;
        m_ReSampleTimer += Time.deltaTime;

        // 周期性在最后位置附近重采样，模拟“嗅探绕圈”
        if (m_ReSampleTimer >= ReSampleInterval.Value)
        {
            m_ReSampleTimer = 0f;
            Vector3 jitter = LastSeenPosition.Value + Random.insideUnitSphere * SearchRadius.Value;
            m_AgentNavMove.TrySetDestinationOnNavMesh(jitter, 3f, 0.5f, NavMesh.AllAreas);
        }

        return m_Elapsed >= SearchDuration.Value ? TaskStatus.Success : TaskStatus.Running;
    }

    public override void OnEnd()
    {
        m_AgentNavMove?.Stop();
    }
}

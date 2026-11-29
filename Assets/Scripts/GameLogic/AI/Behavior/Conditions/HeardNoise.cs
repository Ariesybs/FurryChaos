using BehaviorDesigner.Runtime;
using BehaviorDesigner.Runtime.Tasks;

/// <summary>
/// 条件节点：是否听到噪声。
/// 只做只读探测（HasNoise），不消费噪声缓存；
/// 真正的位置由后续 InvestigateSound 节点通过 TryConsumeNoise 取出。
/// 依赖 IAIHearing，可复用于所有具备听觉的 AI。
/// </summary>
[TaskCategory("AI/Perception")]
[TaskDescription("判断是否听到了噪声。")]
public class HeardNoise : Conditional
{
    private IAIHearing m_Hearing;

    public override void OnAwake()
    {
        m_Hearing = gameObject.GetComponent<IAIHearing>();
    }

    public override TaskStatus OnUpdate()
    {
        return m_Hearing != null && m_Hearing.HasNoise ? TaskStatus.Success : TaskStatus.Failure;
    }
}

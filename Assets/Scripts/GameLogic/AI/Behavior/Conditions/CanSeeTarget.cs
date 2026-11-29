using BehaviorDesigner.Runtime;
using BehaviorDesigner.Runtime.Tasks;
using UnityEngine;

/// <summary>
/// 条件节点：当前是否能看见目标。
/// 优先维持当前目标（目标粘性），否则从视觉组件挑选新目标写入 Target。
/// 依赖 IAIVision 与 IPerceivable，可复用于所有具备视觉的 AI。
/// </summary>
[TaskCategory("AI/Perception")]
[TaskDescription("寻找当前可见目标并写入 Target。")]
public class CanSeeTarget : Conditional
{
    [SharedRequired]
    public SharedGameObject Target;

    private IAIVision m_Vision;

    public override void OnAwake()
    {
        m_Vision = gameObject.GetComponent<IAIVision>();
    }

    public override TaskStatus OnUpdate()
    {
        if (m_Vision == null)
        {
            return TaskStatus.Failure;
        }

        // 优先保持当前目标，避免在多目标间频繁跳动
        if (Target.Value != null && m_Vision.CanSee(ResolvePerceivable(Target.Value)))
        {
            return TaskStatus.Success;
        }

        if (m_Vision.TryFindVisibleTarget(out IPerceivable target))
        {
            Target.Value = ResolveGameObject(target);
            return TaskStatus.Success;
        }

        return TaskStatus.Failure;
    }

    // 从 GameObject 反查可感知接口（各角色在自身组件上实现 IPerceivable）
    private IPerceivable ResolvePerceivable(GameObject go)
    {
        return go != null ? go.GetComponent<IPerceivable>() : null;
    }

    // 从可感知接口反查 GameObject（IPerceivable 由 MonoBehaviour 实现，通过 Self 取对象）
    private GameObject ResolveGameObject(IPerceivable perceivable)
    {
        return perceivable != null && perceivable.Self != null ? perceivable.Self.gameObject : null;
    }
}

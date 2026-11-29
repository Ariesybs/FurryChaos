using BehaviorDesigner.Runtime;
using BehaviorDesigner.Runtime.Tasks;
using UnityEngine;

/// <summary>
/// 条件节点：是否持有追击目标。
/// 用于行为树在选择器里判断应走“攻击 / 追击”还是“巡逻 / 调查”分支。
/// </summary>
[TaskCategory("AI/Perception")]
[TaskDescription("判断当前是否持有有效追击目标。")]
public class HasTarget : Conditional
{
    [SharedRequired]
    public SharedGameObject Target;

    public override TaskStatus OnUpdate()
    {
        return Target.Value != null ? TaskStatus.Success : TaskStatus.Failure;
    }
}

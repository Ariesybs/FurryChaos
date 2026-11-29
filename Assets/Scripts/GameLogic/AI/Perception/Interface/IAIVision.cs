/// <summary>
/// AI 视觉感知契约。
/// 视觉组件只负责回答“能否看见某个目标”，不参与决策、移动或攻击。
/// 具体实现（狗的前向视锥、鸡的 360° 视野、房间主人的室内视野等）放在各自动物目录下，
/// 公共行为树节点只依赖此接口。
/// 视觉采样只在服务端执行；客户端消费同步后的状态播放表现。
/// </summary>
public interface IAIVision
{
    /// <summary>判断是否能看见指定目标（综合距离、视锥角度与遮挡）。</summary>
    bool CanSee(IPerceivable target);

    /// <summary>在当前可见目标中挑选一个（通常选最近或威胁最高者），返回是否找到。</summary>
    bool TryFindVisibleTarget(out IPerceivable target);
}

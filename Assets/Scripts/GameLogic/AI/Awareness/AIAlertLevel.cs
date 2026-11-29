/// <summary>
/// AI 警戒等级枚举。
/// 表示 AI 对周围环境的察觉程度，由服务端推进、客户端只读用于表现。
/// 是“可读规则”的关键：玩家远看狗的等级就能读懂它当前处于什么状态。
/// </summary>
public enum AIAlertLevel
{
    /// <summary>平静：正常巡逻。</summary>
    Calm,

    /// <summary>可疑：听到噪声或刚丢失目标，开始调查 / 搜索。</summary>
    Suspicious,

    /// <summary>警戒：发现目标，进入追击。</summary>
    Alert,

    /// <summary>战斗：进入攻击 / 交互距离。</summary>
    Combat,
}

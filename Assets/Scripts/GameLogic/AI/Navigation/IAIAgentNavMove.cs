using UnityEngine;

/// <summary>
/// AI 移动能力契约。
/// 行为树节点只依赖此接口下达移动意图，不直接操作 NavMeshAgent 或 KCC，
/// 使同一套巡逻 / 调查 / 搜索 / 逃跑节点能复用于狗（NavMeshAgent）、鸡（NavMeshAgent），
/// 以及未来可能的 AI 猫（KCC 移动）。
/// 导航只在服务端驱动，客户端消费同步状态播放表现。
/// </summary>
public interface IAIAgentNavMove
{
    /// <summary>朝目标位置移动并设置停止距离；返回是否成功下达目的地。</summary>
    bool SetDestination(Vector3 position, float stoppingDistance);

    /// <summary>在目标附近 NavMesh 采样后移动，用于声源 / 最后位置等不在网格上的点。</summary>
    bool TrySetDestinationOnNavMesh(Vector3 position, float sampleRadius, float stoppingDistance, int areaMask);

    /// <summary>判断是否已到达指定距离内。</summary>
    bool HasArrived(float distance);

    /// <summary>设置移动速度（不同警戒等级对应不同速度档位）。</summary>
    void SetMoveSpeed(float speed);

    /// <summary>停止移动并清空当前路径。</summary>
    void Stop();
}

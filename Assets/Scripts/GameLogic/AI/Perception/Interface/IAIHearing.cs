using UnityEngine;

/// <summary>
/// AI 听觉感知契约。
/// 听觉组件只负责接收并缓存“最近听到的噪声”，不负责移动。
/// 由 NoiseSystem 在服务端广播噪声时调用 OnHeardNoise；
/// 狗、鸡等各自实现听力范围与灵敏度衰减。
/// HasNoise 用于行为树条件探测（只读），TryConsumeNoise 用于真正消费声源位置，
/// 二者分离以避免“条件节点探测时就把噪声消费掉，导致后续调查节点拿不到位置”的问题。
/// </summary>
public interface IAIHearing
{
    /// <summary>当前是否有尚未处理的噪声缓存。</summary>
    bool HasNoise { get; }
    /// <summary>
    /// 听力有效范围
    /// </summary>
    public float HearingDistance { get; }

    /// <summary>收到一个噪声事件，由实现自行判断是否在听力范围内并缓存。</summary>
    void OnHeardNoise(in NoiseEvent noise);

    /// <summary>消费并返回最近一次有效噪声位置；消费后清空，避免重复调查同一噪声。</summary>
    bool TryConsumeNoise(out Vector3 position);
}

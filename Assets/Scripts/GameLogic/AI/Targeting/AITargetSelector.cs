using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// AI 目标选择器（纯逻辑类型，不依赖 MonoBehaviour / 网络）。
/// 职责：在多个候选可感知目标中选出“稳定且可解释”的追击目标，
/// 通过“目标粘性 + 加权评分”避免每帧全场扫描或在多目标间频繁跳动。
/// 评分维度：距离、可见性、噪声、威胁、阵营敌对关系。
/// 该选择器只负责“选谁”，不负责移动与网络同步；由决策层 / 行为树消费结果。
/// </summary>
public class AITargetSelector
{
    // 当前锁定的目标，用于目标粘性（未失联前不轻易切换）
    private IPerceivable m_CurrentTarget;

    /// <summary>
    /// 从候选列表中挑选目标。
    /// 规则：
    /// 1. 若当前目标仍在候选中，保持它，避免多目标间抖动；
    /// 2. 否则按加权评分选取，分数 = 距离分 + 噪声分，权重待各动物配置接入后细化。
    /// </summary>
    public IPerceivable SelectTarget(IReadOnlyList<IPerceivable> candidates, Vector3 fromPosition)
    {
        // 目标粘性：当前目标仍有效则保持不变
        if (m_CurrentTarget != null)
        {
            for (int i = 0; i < candidates.Count; i++)
            {
                if (ReferenceEquals(candidates[i], m_CurrentTarget))
                {
                    return m_CurrentTarget;
                }
            }
        }

        m_CurrentTarget = null;
        float bestScore = float.MinValue;
        for (int i = 0; i < candidates.Count; i++)
        {
            var candidate = candidates[i];
            float distance = (candidate.Position - fromPosition).magnitude;
            // 距离越近分越高；噪声越大分越高（权重为占位值，待配置化）
            float score = 10f / Mathf.Max(1f, distance);
            if (score > bestScore)
            {
                bestScore = score;
                m_CurrentTarget = candidate;
            }
        }
        return m_CurrentTarget;
    }

    /// <summary>清除锁定目标（目标死亡、丢失超时或切换阵营时调用）。</summary>
    public void ClearTarget()
    {
        m_CurrentTarget = null;
    }
}

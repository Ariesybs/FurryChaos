using System;
using Sirenix.OdinInspector;
using UnityEngine;

/// <summary>
/// 听觉感知组件
/// </summary>
public class AIHearingSensor :MonoBehaviour, IAIHearing
{
    [SerializeField, Min(0f)]
    private float m_HearingDistance = 10f;

    private Vector3 m_NoisePosition;
    
    [Header("Debug")]
    public bool DrawHearingArea;

    public float HearingDistance => m_HearingDistance;
    public bool HasNoise { get; private set; }

    private void Awake()
    {
        GameRoot.Instance.GamePlay.NoiseSystem.RegisterHearing(this);
    }

    /// <summary>缓存最近一次在听力范围内的声音，由服务端调用。</summary>
    public void OnHeardNoise(in NoiseEvent noise)
    {
        if (!isActiveAndEnabled || Vector3.Distance(noise.Position, transform.position) > HearingDistance)
            return;

        m_NoisePosition = noise.Position;
        HasNoise = true;
        Log.Info("Hear Noise");
    }

    /// <summary>调查节点取出声音后清空标记，条件节点不调用此方法。</summary>
    public bool TryConsumeNoise(out Vector3 position)
    {
        position = Vector3.zero;
        if (!HasNoise) return false;

        position = m_NoisePosition;
        HasNoise = false;
        return true;
    }

    private void OnDestroy()
    {
        GameRoot.Instance.GamePlay?.NoiseSystem?.UnregisterHearing(this);
    }

    private void OnDrawGizmos()
    {
        if (DrawHearingArea)
        {
            Gizmos.color = Color.magenta;
            Gizmos.DrawWireSphere(transform.position,m_HearingDistance);
        }
    }
}
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// 基础视觉感知：判断距离、视角与遮挡，并搜索最近可见目标。
/// 仅由服务端行为树调用，联网权限由调用方控制。
/// </summary>
[Title("AI 视觉组件",titleAlignment:TitleAlignments.Centered)]
public class AIVisionSensor : MonoBehaviour, IAIVision
{
    [FormerlySerializedAs("EyePoint")]
    [SerializeField, Tooltip("为空时使用本组件的位置与朝向。")]
    private Transform m_EyePoint;
    [FormerlySerializedAs("ViewDistance")]
    [SerializeField, Min(0f)]
    private float m_ViewDistance = 10f;
    [SerializeField, Range(0f, 360f), Tooltip("完整视锥角度。")]
    private float m_ViewAngle = 120f;
    [SerializeField]
    private LayerMask m_TargetLayers = Physics.AllLayers;
    [SerializeField, Tooltip("仅包含墙体等障碍，不包含自身和目标的碰撞体层。")]
    private LayerMask m_ObstacleLayers = 1;

    // 固定容量，避免每次搜索分配数组；最多检查 32 个候选碰撞体。
    private readonly Collider[] m_Colliders = new Collider[32];

    public Transform EyePoint { get => m_EyePoint; set => m_EyePoint = value; }
    public float ViewDistance { get => m_ViewDistance; set => m_ViewDistance = value; }

    private IPerceivable m_LookingPerceivable; // 正在追踪的目标

    /// <summary>检查目标是否处于视野内且未被障碍遮挡。</summary>
    public virtual bool CanSee(IPerceivable target)
    {
        if (!isActiveAndEnabled || target == null || (target is Object unityObject && unityObject == null)) return false;
        var self = target.Self;
        if (self == null || !self.gameObject.activeInHierarchy ||
            self.IsChildOf(transform) || transform.IsChildOf(self)) return false;

        var eye = m_EyePoint != null ? m_EyePoint : transform;
        var direction = target.Position - eye.position;
        var distance = direction.magnitude;
        if (m_ViewDistance <= 0f || !(distance <= m_ViewDistance)) return false;
        if (distance == 0f) return true;
        if (!(Vector3.Angle(eye.forward, direction) <= m_ViewAngle * 0.5f)) return false;
        return !Physics.Raycast(eye.position, direction / distance, distance, m_ObstacleLayers, QueryTriggerInteraction.Ignore);
    }

    /// <summary>从目标层的碰撞体中寻找最近可见目标，未找到时返回 null。</summary>
    public virtual bool TryFindVisibleTarget(out IPerceivable target)
    {
        target = null;
        if (!isActiveAndEnabled || !(m_ViewDistance > 0f)) return false;
        var eye = m_EyePoint != null ? m_EyePoint : transform;
        var count = Physics.OverlapSphereNonAlloc(eye.position, m_ViewDistance, m_Colliders, m_TargetLayers, QueryTriggerInteraction.Collide);
        var nearestDistance = float.PositiveInfinity;
        for (var i = 0; i < count; i++)
        {
            var candidate = m_Colliders[i].GetComponentInParent<IPerceivable>();
            if (!CanSee(candidate)) continue;
            var distance = (candidate.Position - eye.position).sqrMagnitude;
            if (distance >= nearestDistance) continue;
            nearestDistance = distance;
            target = candidate;
        }
        return target != null;
    }
    

    /// <summary>选中时绘制理论视野，不执行目标搜索或遮挡检测。</summary>
    protected virtual void OnDrawGizmosSelected()
    {
        if (!(m_ViewDistance > 0f)) return;
        var eye = m_EyePoint != null ? m_EyePoint : transform;
        var previousColor = Gizmos.color;
        Gizmos.color = new Color(0.5f, 0.5f, 0.5f, 0.4f);
        Gizmos.DrawWireSphere(eye.position, m_ViewDistance);
        Gizmos.color = Color.green;
        if (m_ViewAngle >= 360f)
        {
            Gizmos.DrawWireSphere(eye.position, m_ViewDistance);
        }
        else
        {
            // 边界圆位于距离球面上，与 CanSee 使用相同的半角。
            var halfAngle = m_ViewAngle * 0.5f * Mathf.Deg2Rad;
            var center = eye.position + eye.forward * (Mathf.Cos(halfAngle) * m_ViewDistance);
            var radius = Mathf.Sin(halfAngle) * m_ViewDistance;
            var previous = center + eye.right * radius;
            for (var i = 1; i <= 32; i++)
            {
                var angle = i * (2f * Mathf.PI / 32);
                var point = center + (eye.right * Mathf.Cos(angle) + eye.up * Mathf.Sin(angle)) * radius;
                Gizmos.DrawLine(previous, point);
                if (i % 8 == 0) Gizmos.DrawLine(eye.position, point);
                previous = point;
            }
            Gizmos.DrawLine(eye.position, eye.position + eye.forward * m_ViewDistance);
        }
        Gizmos.color = previousColor;
    }
}

using System;
using UnityEngine;

/// <summary>
/// 交互物探测器
/// </summary>
public class InteractionDetector : MonoBehaviour
{
    [SerializeField]
    private float m_Radius = 2f;
    [SerializeField]
    private LayerMask m_DetectorLayer;

    private readonly Collider[] m_Hits = new Collider[8];
    public IInteractable Current { get; private set; }
    private ulong m_LocalPlayerNetId;

    private CatCharacter m_Character;
    private InputSystem m_Input;
    private bool CanProcessLocalInput => m_Character != null && m_Character.IsSpawned && m_Character.IsOwner;
    private void Awake() => m_Character = GetComponentInParent<CatCharacter>();
    private void OnEnable()
    {
        m_Input = GameRoot.Instance?.GameInput;
        if (m_Input != null) m_Input.ActionDown += OnActionDown;
    }
    private void OnDisable()
    {
        if (m_Input != null) m_Input.ActionDown -= OnActionDown;
        m_Input = null;
        if (Current != null)
        {
            if (Current is UnityEngine.Object target && target != null) Current.SetHighLight(false);
            Current = null;
            TipsMgr.HideTip(2);
        }
    }

    private void OnActionDown(GameAction action)
    {
        if (!CanProcessLocalInput || action != GameAction.Interact || Current == null ||
            m_Input == null || !m_Input.GameplayEnabled)
        {
            return;
        }

        m_LocalPlayerNetId = m_Character.OwnerClientId;
        Interact(Current);
    }
    
    // 交互
    private void Interact(IInteractable item)
    {
        if (item.CanInteract(m_LocalPlayerNetId))
        {
            item.OnPressInteract(m_LocalPlayerNetId);
        }        
    }

    private void FixedUpdate()
    {
        if (!CanProcessLocalInput) return;
        m_LocalPlayerNetId = m_Character.OwnerClientId;
        IInteractable now = null;
        var hitCount = Physics.OverlapSphereNonAlloc(transform.position, m_Radius, m_Hits, m_DetectorLayer);
        var bestDistance = float.PositiveInfinity;
        for (var i = 0; i < hitCount; i++)
        {
            var hit = m_Hits[i];
            var interactableObj = hit.GetComponentInParent<IInteractable>();
            if (interactableObj == null || !interactableObj.CanInteract(m_LocalPlayerNetId))
            {
                continue;
            }

            var distance = Vector3.Distance(transform.position, hit.transform.position);
            if (distance < bestDistance)
            {
                now = interactableObj;
                bestDistance = distance;
            }
        }

        if (now != Current)
        {
            if (Current != null)
            {
                Current.SetHighLight(false);
            }
            Current = now;
            if (Current != null)
            {
                TipsMgr.ShowTip(new TipsInfo()
                {
                    TipId = 2,
                    TipsType = ENUM_TIPS_TYPE.TIPS_INTERACTABLE_ITEM,
                    Anchor = new TipAnchor { FixedPoint = Current.GetPos() },
                    KeyHint = "E",
                    Text = Current.GetPrompt()
                });
                Current.SetHighLight(true);
            }
            else
            {
                TipsMgr.HideTip(2);
            }
        }
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position,m_Radius);
    }
}
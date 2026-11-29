using System;
using Animancer;
using Cinemachine;
using KinematicCharacterController;
using Unity.Netcode;
using UnityEngine;

public sealed class CatCharacter : Player , ICharacterController,IPerceivable
{
    public enum CatAnimationState : byte
    {
        Idle,
        Walk,
        Run,
        Crouch,
        Jump,
        Sit,
        Lie
    }
    // 状态机
    public CatFSM catFsm;
    // 动画机
    public CatAnimancer animancer;
    // 运动参数
    public CatMovementProfile moveConfig;
    // 输入
    public CatInput input;
    // 跳跃点扫描（Awake 时自动获取，可为空）
    public LandingSurfaceScanner LandingScanner;
    // 期望移动方向（世界空间水平面），由 CatFsmLocomotion 写入，扫描器读取
    public Vector3 DesiredMoveDirection { get; set; }
    // 相机
    [Header("相机")]
    public Transform camFollowPoint;
    public GameObject followCam;
    [HideInInspector]
    public Camera catCam;
    public KinematicCharacterMotor motor;
    public CatAnimationState CurrentAnimationState { get; set; }
    
    private GameObject m_FollowCameraInstance;
    private CatNetworkEntity m_Entity;
    private uint m_InputSequence;
    
    private readonly NetworkVariable<bool> m_IsRestrained = new();
    /// <summary>是否被限制行动（被关押或已上车）。服务端写入，所有端可读。</summary>
    public bool IsRestrained => m_IsRestrained.Value;
    
    protected override void Awake()
    {
        base.Awake();
        motor.CharacterController = this;
        motor.enabled = false;
        catFsm = new CatFSM(this);
        catFsm.SwitchState(CatFSM.State.None,CatFSM.State.Locomotion);
        input = new CatInput();
        catCam = Camera.main;
        m_Entity = GetComponent<CatNetworkEntity>();
        LandingScanner = GetComponent<LandingSurfaceScanner>();
    }

    private void Update()
    {
        if (!IsSpawned) return;
        if (IsServer && !IsRestrained) catFsm?.OnUpdate();
        if (m_Entity == null || !m_Entity.CanReadLocalInput) return;
        var cmd = IsRestrained ? InputCmd.Empty : input.ReadCmd();
        if (catCam != null) cmd.CameraYaw = catCam.transform.eulerAngles.y;
        cmd.Sequence = ++m_InputSequence;
        cmd.ClientTick = m_Entity.CurrentNetworkTick;
        m_Entity.SubmitLocalInput(cmd);
    }

    public void ApplyNetworkInput(InputCmd command)
    {
        if (!IsSpawned || !IsServer) return;
        catFsm?.OnInput(IsRestrained ? InputCmd.Empty : command);
    }

    public void UpdateRotation(ref Quaternion currentRotation, float deltaTime)
    {
        if (!IsSpawned || !IsServer || IsRestrained) return;
        catFsm.GetCurrentFsm()?.UpdateRotation(ref currentRotation, deltaTime);
    }

    public void UpdateVelocity(ref Vector3 currentVelocity, float deltaTime)
    {
        if (!IsSpawned || !IsServer || IsRestrained)
        {
            currentVelocity = Vector3.zero;
            return;
        }
        catFsm.GetCurrentFsm()?.UpdateVelocity(ref currentVelocity, deltaTime);
    }

    public void BeforeCharacterUpdate(float deltaTime)
    {
        catFsm.GetCurrentFsm()?.BeforeCharacterUpdate(deltaTime);
    }

    public void PostGroundingUpdate(float deltaTime)
    {
        catFsm.GetCurrentFsm()?.PostGroundingUpdate(deltaTime);
    }

    public void AfterCharacterUpdate(float deltaTime)
    {
        catFsm.GetCurrentFsm()?.AfterCharacterUpdate(deltaTime);
    }

    public bool IsColliderValidForCollisions(Collider coll)
    {
       return catFsm.GetCurrentFsm()?.IsColliderValidForCollisions(coll) ?? false;
    }

    public void OnGroundHit(Collider hitCollider, Vector3 hitNormal, Vector3 hitPoint, ref HitStabilityReport hitStabilityReport)
    {
        catFsm.GetCurrentFsm()?.OnGroundHit(hitCollider, hitNormal, hitPoint, ref hitStabilityReport);
    }

    public void OnMovementHit(Collider hitCollider, Vector3 hitNormal, Vector3 hitPoint,
        ref HitStabilityReport hitStabilityReport)
    {
        catFsm.GetCurrentFsm()?.OnMovementHit(hitCollider, hitNormal, hitPoint, ref hitStabilityReport);
    }

    public void ProcessHitStabilityReport(Collider hitCollider, Vector3 hitNormal, Vector3 hitPoint, Vector3 atCharacterPosition,
        Quaternion atCharacterRotation, ref HitStabilityReport hitStabilityReport)
    {
        catFsm.GetCurrentFsm()?.ProcessHitStabilityReport(hitCollider, hitNormal, hitPoint, atCharacterPosition, atCharacterRotation, ref hitStabilityReport);
    }

    public void OnDiscreteCollisionDetected(Collider hitCollider)
    {
        catFsm.GetCurrentFsm()?.OnDiscreteCollisionDetected(hitCollider);
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();
        if (!IsOwner || followCam == null)
        {
            return;
        }

        SpawnCamera();
        input.LockCursor(true);
    }

    public override void OnNetworkDespawn()
    {
        motor.enabled = false;
        ReleaseCamera();
        base.OnNetworkDespawn();
    }

    public override void OnDestroy()
    {
        ReleaseCamera();
        base.OnDestroy();
    }

    private void ReleaseCamera()
    {
        if (m_FollowCameraInstance != null) Destroy(m_FollowCameraInstance);
        m_FollowCameraInstance = null;
    }

    private void SpawnCamera()
    {
        if (m_FollowCameraInstance != null || followCam == null) return;
        m_FollowCameraInstance = Instantiate(followCam);
        catCam = Camera.main;
        if (m_FollowCameraInstance != null)
        {
            var c = m_FollowCameraInstance.GetComponent<CinemachineFreeLook>();
            if (c != null)
            {
                c.Follow = camFollowPoint;
                c.LookAt = camFollowPoint;
                var occlusionCom = c.GetComponent<CameraOcclusionFader>();
                occlusionCom?.SetTarget(this.camFollowPoint);
            }
        }
    }

    public Transform GetCamFollowPoint()
    {
        return camFollowPoint;
    }
    
    /// <summary>服务端：设置限制状态并把猫传送到指定位置（笼子、车座或释放点）。</summary>
    public void ServerSetRestrained(bool isRestrained, Vector3 position, Quaternion rotation)
    {
        if (!IsServer)
        {
            return;
        }
        catFsm.SwitchState(CatFSM.State.None, CatFSM.State.Locomotion);
        m_IsRestrained.Value = isRestrained;
        ApplyNetworkInput(InputCmd.Empty);
        DesiredMoveDirection = Vector3.zero;
        CurrentAnimationState = CatAnimationState.Idle;
        motor.BaseVelocity = Vector3.zero;
        motor.SetPositionAndRotation(position, rotation, true);
    }

    public Transform Self
    {
        get
        {
            return transform;
        }
    }

    public Vector3 Position
    {
        get
        {
            return transform.position;
        }
    }

    public bool IsHostileTo(AIFaction faction)
    {
        switch (faction)
        {
            case AIFaction.Enemy:
                return true;
            default:
                return false;
        }
    }
}

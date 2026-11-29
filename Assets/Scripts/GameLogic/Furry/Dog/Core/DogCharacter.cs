using Animancer;
using BehaviorDesigner.Runtime;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

public class DogCharacter : NetworkBehaviour
{
    private BehaviorTree m_BehaviorTree;
    private NavMeshAgent m_Agent;
    private readonly NetworkVariable<float> m_Speed = new();

    public float SyncedSpeed => m_Speed.Value;

    private void Awake()
    {
        m_BehaviorTree = GetComponent<BehaviorTree>();
        m_Agent = GetComponent<NavMeshAgent>();
        m_BehaviorTree.DisableBehavior();
    }

    public override void OnNetworkSpawn()
    {
        if (IsServer)
        {
            m_BehaviorTree.EnableBehavior();
            return;
        }

        m_Agent.enabled = false;
    }

    private void Update()
    {
        if (!IsSpawned || !IsServer || m_Agent == null)
        {
            return;
        }
        m_Speed.Value = m_Agent.velocity.magnitude;
    }
}
using System;
using System.Collections.Generic;
using Netcode.Transports;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEngine.SceneManagement;

[Serializable]
public class NetworkSystem : LogicSystem
{
    public bool m_StartHostOnAwake = true;
    public enum TransportMode { Unity, Steam }
    protected override string SystemTag => "NetSystem";
    public ulong CurNetId => m_NetMgr != null ? m_NetMgr.LocalClientId : 0;
    public bool IsServer => m_NetMgr != null && m_NetMgr.IsServer;
    public bool IsNetworkRunning => m_NetMgr != null && m_NetMgr.IsListening;
    public bool IsStopping => m_NetMgr != null && m_NetMgr.ShutdownInProgress;
    [SerializeField] private TransportMode m_TransportMode;
    public TransportMode CurTransportMode => m_TransportMode;
    [SerializeField] private SteamNetworkingSocketsTransport m_SteamTransport;
    [SerializeField] private UnityTransport m_UnityTransport;
    private NetworkManager m_NetMgr;
    private NetworkSceneManager m_BoundSceneManager;
    private readonly HashSet<string> m_CompletedScenes = new();
    private bool m_Disposed;

    public event Action<string, float> SceneLoadProgress;
    public event Action<string> SceneLoadStarted;
    public event Action<string, IReadOnlyList<ulong>> LoadCompleted;
    public event Action<string, string> SceneLoadFailed;
    public event Action<ulong> OnClientConnected;
    public event Action<ulong> OnClientDisconnected;
    public event Action OnServerStart;
    public event Action<bool> OnClientStop;
    public event Action OnClientStart;

    public override void OnInit()
    {
        base.OnInit();
        m_NetMgr = NetworkManager.Singleton;
        if (m_NetMgr == null)
            throw new InvalidOperationException("场景中缺少 NetworkManager");
        switch (m_TransportMode)
        {
            case TransportMode.Unity:
                if (m_UnityTransport == null)
                    m_UnityTransport = m_NetMgr.NetworkConfig.NetworkTransport as UnityTransport ?? m_NetMgr.GetComponent<UnityTransport>();
                if (m_UnityTransport == null)
                {
                    var go = new GameObject("UnityTransport", typeof(UnityTransport));
                    go.transform.SetParent(m_NetMgr.transform, false);
                    m_UnityTransport = go.GetComponent<UnityTransport>();
                }
                m_NetMgr.NetworkConfig.NetworkTransport = m_UnityTransport;
                break;
            case TransportMode.Steam:
                if (m_SteamTransport == null)
                    m_SteamTransport = m_NetMgr.NetworkConfig.NetworkTransport as SteamNetworkingSocketsTransport ?? m_NetMgr.GetComponent<SteamNetworkingSocketsTransport>();
                if (m_SteamTransport == null)
                {
                    var go = new GameObject("SteamTransport", typeof(SteamNetworkingSocketsTransport));
                    go.transform.SetParent(m_NetMgr.transform, false);
                    m_SteamTransport = go.GetComponent<SteamNetworkingSocketsTransport>();
                }
                m_NetMgr.NetworkConfig.NetworkTransport = m_SteamTransport;
                break;
            default:
                throw new InvalidOperationException("不支持的传输模式");
        }
        m_NetMgr.OnServerStarted += ForwardServerStarted;
        m_NetMgr.OnClientStarted += ForwardClientStarted;
        m_NetMgr.OnClientStopped += ForwardClientStopped;
        m_NetMgr.OnClientConnectedCallback += ForwardClientConnected;
        m_NetMgr.OnClientDisconnectCallback += ForwardClientDisconnected;
    }

    private void ForwardServerStarted()
    {
        BindSceneEvents();
        OnServerStart?.Invoke();
    }
    private void ForwardClientStarted()
    {
        BindSceneEvents();
        OnClientStart?.Invoke();
    }
    private void ForwardClientConnected(ulong id) => OnClientConnected?.Invoke(id);
    private void ForwardClientDisconnected(ulong id) => OnClientDisconnected?.Invoke(id);
    private void ForwardClientStopped(bool wasHost)
    {
        UnbindSceneEvents();
        m_CompletedScenes.Clear();
        OnClientStop?.Invoke(wasHost);
    }

    private void BindSceneEvents()
    {
        var sceneManager = m_NetMgr.SceneManager;
        if (ReferenceEquals(sceneManager, m_BoundSceneManager)) return;
        UnbindSceneEvents();
        m_BoundSceneManager = sceneManager;
        if (sceneManager == null) return;
        sceneManager.OnLoadEventCompleted += OnLoadEventCompleted;
        sceneManager.OnSceneEvent += OnSceneEvent;
    }
    private void UnbindSceneEvents()
    {
        if (m_BoundSceneManager == null) return;
        m_BoundSceneManager.OnLoadEventCompleted -= OnLoadEventCompleted;
        m_BoundSceneManager.OnSceneEvent -= OnSceneEvent;
        m_BoundSceneManager = null;
    }

    public bool StartHost()
    {
        if (m_Disposed || m_NetMgr == null || IsNetworkRunning || IsStopping) return false;
        m_CompletedScenes.Clear();
        return m_NetMgr.StartHost();
    }
    public bool StartClient(ulong hostSteamId = 0)
    {
        if (m_Disposed || m_NetMgr == null || IsNetworkRunning || IsStopping) return false;
        m_CompletedScenes.Clear();
        return m_NetMgr.StartClient();
    }
    public void Stop()
    {
        UnbindSceneEvents();
        m_CompletedScenes.Clear();
        if (m_NetMgr != null && !IsStopping) m_NetMgr.Shutdown();
    }
    public List<ulong> GetConnectionIdList()
    {
        return m_NetMgr == null ? new List<ulong>() : new List<ulong>(m_NetMgr.ConnectedClientsIds);
    }
    public bool HasCompletedSceneLoad(string scene) => m_CompletedScenes.Contains(scene);
    public bool LoadScene(string sceneName)
    {
        if (!IsServer || !IsNetworkRunning || IsStopping || m_NetMgr.SceneManager == null)
            return false;
        m_CompletedScenes.Remove(sceneName);
        return m_NetMgr.SceneManager.LoadScene(sceneName, LoadSceneMode.Single) == SceneEventProgressStatus.Started;
    }
    private void OnSceneEvent(SceneEvent sceneEvent)
    {
        switch (sceneEvent.SceneEventType)
        {
            case SceneEventType.Load:
                m_CompletedScenes.Remove(sceneEvent.SceneName);
                SceneLoadStarted?.Invoke(sceneEvent.SceneName);
                SceneLoadProgress?.Invoke(sceneEvent.SceneName, 0.1f);
                break;
            case SceneEventType.LoadComplete:
                SceneLoadProgress?.Invoke(sceneEvent.SceneName, 0.7f);
                break;
        }
    }
    private void OnLoadEventCompleted(string scene, LoadSceneMode mode, List<ulong> completed, List<ulong> timedOut)
    {
        if (timedOut != null && timedOut.Count > 0)
        {
            SceneLoadFailed?.Invoke(scene, $"有 {timedOut.Count} 个客户端加载超时");
            return;
        }
        m_CompletedScenes.Add(scene);
        SceneLoadProgress?.Invoke(scene, 1f);
        LoadCompleted?.Invoke(scene, completed);
    }
    public override void OnDispose()
    {
        if (m_Disposed) return;
        m_Disposed = true;
        UnbindSceneEvents();
        if (m_NetMgr != null)
        {
            m_NetMgr.OnServerStarted -= ForwardServerStarted;
            m_NetMgr.OnClientStarted -= ForwardClientStarted;
            m_NetMgr.OnClientStopped -= ForwardClientStopped;
            m_NetMgr.OnClientConnectedCallback -= ForwardClientConnected;
            m_NetMgr.OnClientDisconnectCallback -= ForwardClientDisconnected;
            if (!IsStopping) m_NetMgr.Shutdown();
        }
        m_CompletedScenes.Clear();
        base.OnDispose();
    }
}

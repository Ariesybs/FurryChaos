using System;
using System.Collections.Generic;
using UnityEngine;

public class GameRoot : MonoBehaviour
{
    public static GameRoot Instance { get; private set; }

    #region 游戏系统

    public LogSystem GameLog; // 日志系统
    public SdkSystem GameSkd; // SDK系统
    public GameFlowSystem GameFlow; // 流程系统
    public MsgSystem GameMsg; // 事件系统
    public TimeSystem GameTimer; // 计时系统
    [Header("网络系统")]
    public NetworkSystem GameNet; // 网络系统
    public LoadSystem GameLoader; // 载入系统
    public UISystem GameUI; // UI系统
    public GamePlaySystem GamePlay; // 核心玩法系统
    public DataSystem GameData;
    public InputSystem GameInput; // 输入系统
    public SaveSystem GameSave; // 存档系统
    #endregion
    
    private readonly Dictionary<Type, ISystem> m_GameSystems = new();
    private readonly List<ISystem> m_SystemOrder = new();
    private readonly List<ISystem> m_StartedSystems = new();
    private bool m_Initialized;
    private bool m_Disposed;

    private void Awake()
    {
        Application.runInBackground = true;
#if UNITY_SERVER
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 60;
#endif
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        RegisterSystems();
    }

    private void Start()
    {
        InitializeSystems();
    }

    private void RegisterSystems()
    {
#if UNITY_SERVER
        GameLog = RegisterSystem(new LogSystem(GameLogLevel.Info, true));
#else
        GameLog = RegisterSystem(new LogSystem());
#endif
        GameSkd = RegisterSystem(new SdkSystem());
        GameMsg = RegisterSystem(new MsgSystem());
        GameTimer = RegisterSystem(new TimeSystem());
        GameLoader = RegisterSystem(new LoadSystem());
        GameData = RegisterSystem(new DataSystem());
        GameInput = RegisterSystem(new InputSystem());
        GameSave = RegisterSystem(new SaveSystem());
        GameUI = RegisterSystem(new UISystem());
        GameNet = RegisterSystem(GameNet);
        GamePlay = RegisterSystem(new GamePlaySystem());
        GameFlow = RegisterSystem(new GameFlowSystem());
    }
    private void InitializeSystems()
    {
        if (m_Initialized || m_Disposed) return;
        try
        {
            foreach (var system in m_SystemOrder)
            {
                m_StartedSystems.Add(system);
                system.OnInit();
            }
            foreach (var system in m_SystemOrder)
                system.OnAfterAllSystemInit();
            m_Initialized = true;
        }
        catch (Exception exception)
        {
            Debug.LogException(exception, this);
            DisposeAllSystems();
            enabled = false;
        }
    }

    private void Update()
    {
        if (!m_Initialized || m_Disposed) return;
        foreach (var system in m_SystemOrder)
        {
            system.OnUpdate(Time.deltaTime);
        }
    }

    private void FixedUpdate()
    {
        if (!m_Initialized || m_Disposed) return;
        foreach (var system in m_SystemOrder)
        {
            system.OnFixedUpdate(Time.fixedDeltaTime);
        }
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        if (!m_Initialized || m_Disposed) return;
        foreach (var system in m_SystemOrder)
        {
            if (pauseStatus)
            {
                system.OnPause();
            }
            else
            {
                system.OnResume();
            }
        }
    }

    private void OnDestroy()
    {
        if (Instance != this) return;
        DisposeAllSystems();
        Instance = null;
    }

    private void OnApplicationQuit()
    {
        if (Instance != this) return;
        GameIme.Restore();
        DisposeAllSystems();
    }

    private T RegisterSystem<T>(T system)  where T : class, ISystem
    {
        if (system == null) throw new InvalidOperationException($"系统未配置：{typeof(T).Name}");
        if (m_GameSystems.ContainsKey(typeof(T)))
            throw new InvalidOperationException($"重复注册系统：{typeof(T).Name}");
        m_GameSystems.Add(typeof(T), system);
        m_SystemOrder.Add(system);
        return system;
    }

    public T GetSystem<T>()
    {
        m_GameSystems.TryGetValue(typeof(T), out var system);
        return (T)system;
    }

    private void DisposeAllSystems()
    {
        if (m_Disposed) return;
        m_Disposed = true;
        m_Initialized = false;
        for (var i = m_StartedSystems.Count - 1; i >= 0; i--)
        {
            try { m_StartedSystems[i].OnDispose(); }
            catch (Exception exception) { Debug.LogException(exception, this); }
        }
        m_StartedSystems.Clear();
        m_SystemOrder.Clear();
        m_GameSystems.Clear();
    }

    /// <summary>
    /// 返回主菜单
    /// </summary>
    public void ReturnMain()
    {
        
    }

    /// <summary>
    /// 退出游戏
    /// </summary>
    /// <param name="exitCode"></param>
    public void QuitGame(int exitCode = 0)
    {
        Application.Quit(exitCode);
    }
}
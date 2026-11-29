using System.Collections.Generic;

public class GameFlowSystem : LogicSystem
{
    private NetworkSystem m_Network;
    private readonly Queue<IGameFlowState> m_PendingStates = new();
    private bool m_ChangingState;
    private bool m_Disposed;
    public LoginSystem LoginSystem;
    public LobbySystem LobbySystem;
    public InGameSystem InGameSystem;
    public ResultSystem ResultSystem;
    
    private IGameFlowState m_CurrentState;
    public IGameFlowState CurrentState => m_CurrentState;

    public override void OnInit()
    {
        
        this.LoginSystem = new LoginSystem(this);
        this.LobbySystem = LobbySystem.Get(this);
        this.InGameSystem = new InGameSystem(this);
        this.ResultSystem = new ResultSystem(this);
        if (LobbySystem == null)
            throw new System.InvalidOperationException("没有可用的大厅实现");
        SubSystems.Add(LoginSystem);
        SubSystems.Add(LobbySystem);
        SubSystems.Add(InGameSystem);
        SubSystems.Add(ResultSystem);
        base.OnInit();
    }

    public override void OnAfterAllSystemInit()
    {
        base.OnAfterAllSystemInit();
        m_Network = GameRoot.Instance.GameNet;
        m_Network.OnClientStop += OnClientStopped;
        ChangeState(new BootState(this));
    }
    
    public override void OnUpdate(float deltaTime)
    {
        base.OnUpdate(deltaTime);
        m_CurrentState?.OnUpdate(deltaTime);
    }
    
    public void ChangeState(IGameFlowState nextState)
    {
        if (m_Disposed || nextState == null || ReferenceEquals(nextState, CurrentState)) return;
        m_PendingStates.Enqueue(nextState);
        if (m_ChangingState) return;
        m_ChangingState = true;
        try
        {
            while (!m_Disposed && m_PendingStates.Count > 0)
            {
                var next = m_PendingStates.Dequeue();
                if (ReferenceEquals(next, CurrentState)) continue;
                m_CurrentState?.OnExit();
                GameRoot.Instance?.GameUI?.CloseAll();
                m_CurrentState = next;
                Log.Info("GameFlowSystem", $"Enter {next.GetType().Name}");
                next.OnEnter();
            }
        }
        catch
        {
            m_PendingStates.Clear();
            throw;
        }
        finally { m_ChangingState = false; }
    }

    private void OnClientStopped(bool wasHost)
    {
        if (!m_Disposed && m_CurrentState is not MainMenuState && m_CurrentState is not BootState)
            ChangeState(new MainMenuState(this));
    }

    public override void OnDispose()
    {
        if (m_Disposed) return;
        m_Disposed = true;
        m_PendingStates.Clear();
        if (m_Network != null) m_Network.OnClientStop -= OnClientStopped;
        try { m_CurrentState?.OnExit(); }
        finally
        {
            m_CurrentState = null;
            base.OnDispose();
        }
    }
    
    
    public bool IsState<T>() where T : IGameFlowState
    {
        return m_CurrentState is T;
    }
    
}
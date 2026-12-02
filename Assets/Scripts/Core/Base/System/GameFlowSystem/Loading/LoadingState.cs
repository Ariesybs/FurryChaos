using System;
using System.Threading;
using Cysharp.Threading.Tasks;

public class LoadingState : GameFlowState
{
    private UILoadingCtrl m_LoadingUI;
    private CancellationTokenSource m_ExitCts;
    private NetworkSystem m_Network;
    public LoadingState(GameFlowSystem flow) : base(flow) { }

    public override void OnEnter()
    {
        m_Network = GameRoot.Instance.GameNet;
        m_Network.OnClientDisconnected += OnClientDisconnected;
        m_ExitCts = new CancellationTokenSource();
        m_LoadingUI = UIMgr.Open<UILoadingCtrl>();
        m_LoadingUI?.SetProgress(0f);
        RunAsync(m_ExitCts.Token).Forget();
    }

    private async UniTask RunAsync(CancellationToken exitToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(exitToken);
        using var timeoutTimer = timeout.CancelAfterSlim(
            TimeSpan.FromSeconds(90),
            DelayType.UnscaledDeltaTime);
        try
        {
            var bus = new LoadingBus();
            bus.Add(new SetupInGameSessionTask());
            bus.Add(new NetworkSceneLoadTask(SceneDefine.GameScene));
            bus.Add(new SpawnActorTask());
            await bus.Run(p =>
            {
                if (!exitToken.IsCancellationRequested) m_LoadingUI?.SetProgress(p);
            }, timeout.Token);
            exitToken.ThrowIfCancellationRequested();
            if (ReferenceEquals(Flow.CurrentState, this))
                Flow.ChangeState(new InGameState(Flow));
        }
        catch (OperationCanceledException) when (exitToken.IsCancellationRequested) { }
        catch (Exception exception)
        {
            Log.Error("加载失败或超时", exception);
            Fail();
        }
    }
    private void OnClientDisconnected(ulong id)
    {
        if (m_Network.IsServer) Fail();
    }
    private void Fail()
    {
        if (!ReferenceEquals(Flow.CurrentState, this)) return;
        Flow.ChangeState(new MainMenuState(Flow));
        m_Network.Stop();
    }
    public override void OnExit()
    {
        if (m_Network != null) m_Network.OnClientDisconnected -= OnClientDisconnected;
        m_ExitCts?.Cancel();
        m_ExitCts?.Dispose();
        m_ExitCts = null;
        m_LoadingUI = null;
    }
}

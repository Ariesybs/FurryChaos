using System;
using System.Threading;
using Cysharp.Threading.Tasks;

public class BootState : GameFlowState
{
    private CancellationTokenSource m_ExitCts;
    public BootState(GameFlowSystem flow) : base(flow) { }

    public override void OnEnter()
    {
        m_ExitCts = new CancellationTokenSource();
        StartAsync(m_ExitCts.Token).Forget();
    }

    private async UniTask StartAsync(CancellationToken exitToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(exitToken);
        using var timeoutTimer = timeout.CancelAfterSlim(
            TimeSpan.FromSeconds(30),
            DelayType.UnscaledDeltaTime);
        try
        {
            await GameRoot.Instance.GameData.WaitReadyAsync(timeout.Token);
            exitToken.ThrowIfCancellationRequested();
            if (!ReferenceEquals(Flow.CurrentState, this)) return;
            var network = GameRoot.Instance.GameNet;
            Flow.ChangeState(new MainMenuState(Flow));
            if (network.m_StartHostOnAwake && !network.StartHost())
                Log.Error("BootState", "自动启动 Host 失败");
        }
        catch (OperationCanceledException) when (exitToken.IsCancellationRequested) { }
        catch (Exception exception)
        {
            Log.Error("启动失败，必要配置未就绪", exception);
        }
    }

    public override void OnExit()
    {
        m_ExitCts?.Cancel();
        m_ExitCts?.Dispose();
        m_ExitCts = null;
    }
}

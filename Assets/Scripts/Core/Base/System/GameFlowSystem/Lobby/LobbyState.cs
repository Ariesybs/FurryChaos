using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Unity.Netcode;
using UnityEngine;

public sealed class LobbyState : GameFlowState
{
    private CancellationTokenSource m_ExitCts;
    private GameObject m_Stage;
    public LobbyState(GameFlowSystem flow) : base(flow) { }

    public override void OnEnter()
    {
        m_ExitCts = new CancellationTokenSource();
        UIMgr.Open<UILobbyCtrl>();
        LoadAsync(m_ExitCts.Token).Forget();
    }
    private async UniTask LoadAsync(CancellationToken exitToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(exitToken);
        using var timeoutTimer = timeout.CancelAfterSlim(
            TimeSpan.FromSeconds(30),
            DelayType.UnscaledDeltaTime);
        try
        {
            var root = GameRoot.Instance;
            var loader = root.GameLoader.AssetLoader;
            m_Stage = await loader.InstantiatePrefabAsync("LobbyStage", timeout.Token);
            timeout.Token.ThrowIfCancellationRequested();
            if (root.GameNet.IsServer && root.GameFlow.LobbySystem.LobbySession == null)
            {
                var sessionGo = await loader.InstantiatePrefabAsync("LobbySession", timeout.Token);
                var netObj = sessionGo.GetComponent<NetworkObject>();
                try
                {
                    timeout.Token.ThrowIfCancellationRequested();
                    if (netObj == null) throw new InvalidOperationException("大厅缺少 NetworkObject");
                    netObj.Spawn();
                }
                catch
                {
                    if (netObj != null && netObj.IsSpawned) netObj.Despawn(true);
                    else UnityEngine.Object.Destroy(sessionGo);
                    throw;
                }
            }
        }
        catch (OperationCanceledException) when (exitToken.IsCancellationRequested) { }
        catch (Exception exception)
        {
            if (!ReferenceEquals(Flow.CurrentState, this)) return;
            Log.Error("大厅加载失败", exception);
            var network = GameRoot.Instance.GameNet;
            Flow.ChangeState(new MainMenuState(Flow));
            network.Stop();
        }
    }
    public override void OnExit()
    {
        m_ExitCts?.Cancel();
        m_ExitCts?.Dispose();
        m_ExitCts = null;
        if (m_Stage != null) UnityEngine.Object.Destroy(m_Stage);
        m_Stage = null;
    }
}

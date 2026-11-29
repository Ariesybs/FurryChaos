using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;

public class NetworkSceneLoadTask : ILoadingTask
{
    public string Name => "NetworkSceneLoadTask";
    private readonly NetworkSystem m_Network;
    private readonly string m_SceneName;
    public NetworkSceneLoadTask(string sceneName) : this(GameRoot.Instance.GameNet, sceneName) { }
    public NetworkSceneLoadTask(NetworkSystem network, string sceneName)
    {
        m_Network = network ?? throw new ArgumentNullException(nameof(network));
        m_SceneName = sceneName;
    }
    public async UniTask Run(IProgress<float> progress, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var done = new UniTaskCompletionSource();
        void OnCompleted(string scene, IReadOnlyList<ulong> clients)
        {
            if (scene == m_SceneName) done.TrySetResult();
        }
        void OnProgress(string scene, float value)
        {
            if (scene == m_SceneName && !ct.IsCancellationRequested) progress?.Report(value);
        }
        void OnFailed(string scene, string reason)
        {
            if (scene == m_SceneName) done.TrySetException(new InvalidOperationException(reason));
        }
        void OnStopped(bool wasHost) => done.TrySetException(new InvalidOperationException("网络会话已停止"));
        m_Network.LoadCompleted += OnCompleted;
        m_Network.SceneLoadProgress += OnProgress;
        m_Network.SceneLoadFailed += OnFailed;
        m_Network.OnClientStop += OnStopped;
        try
        {
            if (!m_Network.IsNetworkRunning || m_Network.IsStopping)
                throw new InvalidOperationException("网络会话未运行");
            if (m_Network.IsServer)
            {
                if (!m_Network.LoadScene(m_SceneName))
                    throw new InvalidOperationException($"场景加载请求被拒绝：{m_SceneName}");
            }
            else if (m_Network.HasCompletedSceneLoad(m_SceneName)) done.TrySetResult();
            await done.Task.AttachExternalCancellation(ct);
            await UniTask.Yield(PlayerLoopTiming.Update, ct);
            progress?.Report(1f);
        }
        finally
        {
            m_Network.LoadCompleted -= OnCompleted;
            m_Network.SceneLoadProgress -= OnProgress;
            m_Network.SceneLoadFailed -= OnFailed;
            m_Network.OnClientStop -= OnStopped;
        }
    }
}

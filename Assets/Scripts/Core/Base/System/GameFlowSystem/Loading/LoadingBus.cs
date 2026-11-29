using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;

public class LoadingBus
{
    private readonly List<ILoadingTask> m_Tasks = new();

    public void Add(ILoadingTask task)
    {
        if (task == null) throw new ArgumentNullException(nameof(task));
        m_Tasks.Add(task);
    }

    public async UniTask Run(Action<float> onProgress, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if (m_Tasks.Count == 0)
        {
            // 无任务
            onProgress?.Invoke(1f);
            return;
        }
        var step = 1f / m_Tasks.Count;
        for (var i = 0; i < m_Tasks.Count; i++)
        {
            ct.ThrowIfCancellationRequested();
            var task = m_Tasks[i];
            var idx = i;
            await task.Run(Cysharp.Threading.Tasks.Progress.Create<float>(p =>
            {
                if (!ct.IsCancellationRequested)
                    onProgress?.Invoke(idx * step + UnityEngine.Mathf.Clamp01(p) * step);
            }), ct);
        }
        ct.ThrowIfCancellationRequested();
        onProgress?.Invoke(1f);
    }
    
}
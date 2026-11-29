using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

public class LoadSystem : LogicSystem
{
    public SceneLoader GameSceneLoader;
    public AssetLoader AssetLoader;
    public ConfigLoader ConfigLoader;
    
    private sealed class AssetEntry
    {
        public AsyncOperationHandle Handle;
        public int RefCount;
    }
    
    private readonly Dictionary<string, AssetEntry> m_Assets = new();
    private bool m_Disposed;
    
    // 异步（主路径）
    public async UniTask<T> LoadAsync<T>(string key, CancellationToken ct = default) where T : UnityEngine.Object
    {
        ct.ThrowIfCancellationRequested();
        if (m_Disposed) throw new ObjectDisposedException(nameof(LoadSystem));
        if (string.IsNullOrWhiteSpace(key)) throw new ArgumentException("资源 key 不能为空", nameof(key));
        if (!m_Assets.TryGetValue(key, out var entry))
        {
            entry = new AssetEntry { Handle = Addressables.LoadAssetAsync<T>(key) };
            m_Assets.Add(key, entry);
        }
        entry.RefCount++;
        try
        {
            await UniTask.WaitUntil(() => m_Disposed || entry.Handle.IsDone, cancellationToken: ct);
            ct.ThrowIfCancellationRequested();
            if (m_Disposed) throw new ObjectDisposedException(nameof(LoadSystem));
            if (entry.Handle.Status != AsyncOperationStatus.Succeeded)
                throw entry.Handle.OperationException ?? new InvalidOperationException($"资源加载失败：{key}");
            if (entry.Handle.Result is not T asset)
                throw new InvalidOperationException($"资源类型不匹配：{key}");
            return asset;
        }
        catch
        {
            if (m_Assets.TryGetValue(key, out var current) && ReferenceEquals(current, entry)) Release(key);
            throw;
        }
    }
    
    public void Release(string key)
    {
        if (string.IsNullOrEmpty(key) || !m_Assets.TryGetValue(key, out var entry))
        {
            return;
        }
        entry.RefCount--;
        if (entry.RefCount > 0)
        {
            return;
        }
        if (entry.Handle.IsValid())
        {
            Addressables.Release(entry.Handle);
        }
        m_Assets.Remove(key);
    }


    public override void OnInit()
    {
        GameSceneLoader = new SceneLoader();
        AssetLoader = new AssetLoader(this);
        ConfigLoader = new ConfigLoader(this);
        SubSystems.Add(AssetLoader);
        SubSystems.Add(ConfigLoader);
        base.OnInit();
        GameSceneLoader.OnInit();
    }

    public override void OnAfterAllSystemInit()
    {
        base.OnAfterAllSystemInit();
        GameSceneLoader.OnAfterAllSystemInit();
    }

    public override void OnUpdate(float deltaTime)
    {
        base.OnUpdate(deltaTime);
        GameSceneLoader.OnUpdate(deltaTime);
    }

    public override void OnDispose()
    {
        if (m_Disposed) return;
        m_Disposed = true;
        try { GameSceneLoader?.OnDispose(); }
        finally
        {
            foreach (var entry in m_Assets.Values)
                if (entry.Handle.IsValid()) Addressables.Release(entry.Handle);
            m_Assets.Clear();
            base.OnDispose();
        }
    }
}
using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class DataSystem : LogicSystem
{
    private readonly Dictionary<Type, ScriptableObject> m_DataDict = new();
    private readonly List<string> m_LoadedKeys = new();
    private CancellationTokenSource m_Cts;
    private LoadSystem m_Loader;
    private UniTask m_LoadTask;
    public bool IsReady { get; private set; }

    public override void OnInit()
    {
        base.OnInit();
        m_Loader = GameRoot.Instance.GameLoader;
        m_Cts = new CancellationTokenSource();
        m_LoadTask = LoadRequiredAsync(m_Cts.Token).Preserve();
    }

    public UniTask WaitReadyAsync(CancellationToken ct)
    {
        return m_LoadTask.AttachExternalCancellation(ct);
    }

    private async UniTask LoadRequiredAsync(CancellationToken ct)
    {
        await LoadDBAsync<ItemDB>("cfg/ItemDB", ct);
        await LoadDBAsync<TaskDB>("cfg/TaskDB", ct);
        ct.ThrowIfCancellationRequested();
        IsReady = true;
    }

    private async UniTask LoadDBAsync<T>(string key, CancellationToken ct) where T : ScriptableObject
    {
        var db = await m_Loader.LoadAsync<T>(key, ct);
        if (db == null)
        {
            m_Loader.Release(key);
            throw new InvalidOperationException($"配置为空：{key}");
        }
        m_LoadedKeys.Add(key);
        m_DataDict.Add(typeof(T), db);
    }

    public T GetDataDB<T>() where T : ScriptableObject
    {
        m_DataDict.TryGetValue(typeof(T), out var db);
        return db as T;
    }

    public override void OnDispose()
    {
        IsReady = false;
        m_Cts?.Cancel();
        m_Cts?.Dispose();
        m_Cts = null;
        foreach (var key in m_LoadedKeys)
            m_Loader?.Release(key);
        m_LoadedKeys.Clear();
        m_DataDict.Clear();
        base.OnDispose();
    }
}

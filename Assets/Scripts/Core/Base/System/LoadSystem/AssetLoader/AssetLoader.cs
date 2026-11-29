using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Video;

public class AssetLoader : SubSystem
{
    private readonly LoadSystem m_MainLoader;
    private const string PrefabPrefix = "prefab/";
    private const string ImagePrefix = "img/";
    private const string AudioPrefix = "audio/";
    private const string VideoPrefix = "video/";

    public AssetLoader(ISystem mainSystem) : base(mainSystem)
    {
        m_MainLoader = (LoadSystem)mainSystem;
    }

    public UniTask<GameObject> LoadPrefab(string key, CancellationToken ct = default)
    {
        return m_MainLoader.LoadAsync<GameObject>(PrefabPrefix + key, ct);
    }

    public UniTask<GameObject> InstantiatePrefabAsync(string key, CancellationToken ct = default)
    {
        return InstantiatePrefabAsync(key, Vector3.zero, Quaternion.identity, ct);
    }

    public async UniTask<GameObject> InstantiatePrefabAsync(string key, Vector3 position, Quaternion rotation, CancellationToken ct = default)
    {
        var prefab = await LoadPrefab(key, ct);
        GameObject instance = null;
        LoadedPrefabLease lease = null;
        try
        {
            ct.ThrowIfCancellationRequested();
            instance = Object.Instantiate(prefab, position, rotation);
            lease = instance.AddComponent<LoadedPrefabLease>();
            lease.Initialize(m_MainLoader, PrefabPrefix + key);
            return instance;
        }
        catch
        {
            if (lease != null) lease.Release();
            else m_MainLoader.Release(PrefabPrefix + key);
            if (instance != null) Object.Destroy(instance);
            throw;
        }
    }
    
    public void ReleasePrefab(string key,GameObject go = null)
    {
        if (go != null)
        {
            Object.Destroy(go);
        }
        m_MainLoader.Release(PrefabPrefix + key);
    }

    public async UniTask<Sprite> LoadSprite(string key)
    {
        return await m_MainLoader.LoadAsync<Sprite>(ImagePrefix + key);
    }

    public async UniTask<AudioClip> LoadAudio(string key)
    {
        return await m_MainLoader.LoadAsync<AudioClip>(AudioPrefix + key);
    }

    public async UniTask<VideoClip> LoadVideo(string key)
    {
        return await m_MainLoader.LoadAsync<VideoClip>(VideoPrefix + key);
    }
}
using System;
using System.Text;
using UnityEngine;

/// <summary>
/// 存档门面：持有两份文档，按归属路由落盘。
/// Profile（CloudSaveData）跟账号走，Prefs（LocalSaveData）跟设备走。
/// 不做影子副本：Steam 不可用时 Profile 只活在本次会话内存里。
/// </summary>
public class SaveSystem : LogicSystem
{
    private const string Tag = "SaveSystem";
    private const string PrefsKey = "prefs";
    private const string ProfileKey = "profile";
    private const float AutoFlushInterval = 30f;

    private ISaveStore m_Local;
    private ISaveStore m_Cloud;
    private bool m_PrefsDirty;
    private bool m_ProfileDirty;
    private float m_DirtyElapsed;

    public CloudSaveData Profile { get; private set; }
    public LocalSaveData Prefs { get; private set; }

    public SaveSystem() { }

    public SaveSystem(ISaveStore local, ISaveStore cloud)
    {
        m_Local = local ?? throw new ArgumentNullException(nameof(local));
        m_Cloud = cloud ?? throw new ArgumentNullException(nameof(cloud));
    }

    public override void OnInit()
    {
        base.OnInit();
        m_Local ??= new LocalSaveStore();
        m_Cloud ??= new CloudSaveStore();

        Prefs = LoadOrDefault(m_Local, PrefsKey, () => new LocalSaveData());
        Profile = m_Cloud.IsAvailable
            ? LoadOrDefault(m_Cloud, ProfileKey, () => new CloudSaveData())
            : new CloudSaveData();

        ApplyKeyOverrides();
        Log.Info(Tag, $"存档已加载 Coins={Profile.Coins} Volume={Prefs.MasterVolume}");
    }

    // ======================== 云文档业务 API ========================

    public void AddCoins(int amount)
    {
        Profile.Coins += amount;
        MarkProfileDirty();
    }

    /// <summary>结算入账。同一局只入账一次；重要变更立即落盘。</summary>
    public bool TryCreditMatch(string matchId, int share)
    {
        if (string.IsNullOrEmpty(matchId) || Profile.LastCreditedMatchId == matchId)
        {
            return false;
        }

        Profile.LastCreditedMatchId = matchId;
        Profile.Coins += Mathf.Max(0, share);
        MarkProfileDirty();
        FlushProfile();
        return true;
    }

    public bool UnlockAchievement(string id)
    {
        if (string.IsNullOrEmpty(id) || Profile.Achievements.Contains(id))
        {
            return false;
        }

        Profile.Achievements.Add(id);
        MarkProfileDirty();
        return true;
    }

    public void SetAppearancePreset(string json)
    {
        Profile.AppearancePresetJson = json;
        MarkProfileDirty();
    }

    public bool OwnItem(uint itemId)
    {
        if (Profile.OwnedItemIds.Contains(itemId))
        {
            return false;
        }

        Profile.OwnedItemIds.Add(itemId);
        MarkProfileDirty();
        return true;
    }

    // ======================== 本地文档业务 API ========================

    public void SetMasterVolume(float volume)
    {
        Prefs.MasterVolume = Mathf.Clamp01(volume);
        MarkPrefsDirty();
    }

    public void SetQualityLevel(int level)
    {
        Prefs.QualityLevel = level;
        MarkPrefsDirty();
    }

    public void SetKeyOverride(GameAction action, KeyCode key)
    {
        for (var i = 0; i < Prefs.KeyOverrides.Count; i++)
        {
            if (Prefs.KeyOverrides[i].Action != action)
            {
                continue;
            }

            Prefs.KeyOverrides[i].Key = key;
            MarkPrefsDirty();
            ApplyKeyOverrides();
            return;
        }

        Prefs.KeyOverrides.Add(new LocalSaveData.KeyOverrideEntry { Action = action, Key = key });
        MarkPrefsDirty();
        ApplyKeyOverrides();
    }

    // ======================== 落盘 ========================

    public void FlushPrefs()
    {
        if (!m_PrefsDirty || Prefs == null) return;
        if (TrySave(m_Local, PrefsKey, Prefs)) m_PrefsDirty = false;
    }

    public void FlushProfile()
    {
        if (!m_ProfileDirty || Profile == null || m_Cloud == null || !m_Cloud.IsAvailable) return;
        var previousRevision = Profile.Revision;
        Profile.Revision = previousRevision + 1;
        if (TrySave(m_Cloud, ProfileKey, Profile)) m_ProfileDirty = false;
        else Profile.Revision = previousRevision;
    }

    public void FlushAll()
    {
        FlushPrefs();
        FlushProfile();
    }

    public override void OnUpdate(float deltaTime)
    {
        if (!m_PrefsDirty && !m_ProfileDirty)
        {
            return;
        }

        m_DirtyElapsed += Time.unscaledDeltaTime;
        if (m_DirtyElapsed < AutoFlushInterval)
        {
            return;
        }

        m_DirtyElapsed = 0f;
        FlushAll();
    }

    public override void OnPause()
    {
        FlushAll();
        base.OnPause();
    }

    public override void OnDispose()
    {
        FlushAll();
        base.OnDispose();
    }

    // ======================== 内部 ========================

    private void MarkPrefsDirty()
    {
        if (!m_PrefsDirty && !m_ProfileDirty) m_DirtyElapsed = 0f;
        m_PrefsDirty = true;
    }

    private void MarkProfileDirty()
    {
        if (!m_PrefsDirty && !m_ProfileDirty) m_DirtyElapsed = 0f;
        m_ProfileDirty = true;
    }

    private void ApplyKeyOverrides()
    {
        var input = GameRoot.Instance?.GameInput;
        if (input == null || Prefs.KeyOverrides == null)
        {
            return;
        }

        foreach (var entry in Prefs.KeyOverrides)
        {
            input.OverrideBinding(entry.Action, new System.Collections.Generic.List<KeyCode> { entry.Key });
        }
    }

    private static T LoadOrDefault<T>(ISaveStore store, string key, Func<T> createDefault) where T : class
    {
        if (!store.TryLoad(key, out var bytes) || bytes == null || bytes.Length == 0)
        {
            return createDefault();
        }

        try
        {
            var json = Encoding.UTF8.GetString(bytes);
            var data = JsonUtility.FromJson<T>(json);
            return data ?? createDefault();
        }
        catch (Exception e)
        {
            Log.Error(Tag, $"反序列化失败 key={key}\n{e}");
            return createDefault();
        }
    }

    private static bool TrySave<T>(ISaveStore store, string key, T data)
    {
        if (store == null || !store.IsAvailable || data == null) return false;
        try
        {
            var json = JsonUtility.ToJson(data, true);
            return store.TrySave(key, Encoding.UTF8.GetBytes(json));
        }
        catch (Exception e)
        {
            Log.Error(Tag, $"保存失败 key={key}\n{e}");
            return false;
        }
    }
}

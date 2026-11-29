using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 跟设备走的本地存档：音量、画质、改键覆盖等"这台机器的手感"。
/// </summary>
[Serializable]
public class LocalSaveData
{
    /// <summary>结构变更时 +1，加载时做迁移。</summary>
    public int Version = 1;

    public float MasterVolume = 1f;
    public int QualityLevel;

    /// <summary>改键覆盖：GameAction → KeyCode。JsonUtility 不支持字典，用条目列表。</summary>
    public List<KeyOverrideEntry> KeyOverrides = new();

    [Serializable]
    public class KeyOverrideEntry
    {
        public GameAction Action;
        public KeyCode Key;
    }
}

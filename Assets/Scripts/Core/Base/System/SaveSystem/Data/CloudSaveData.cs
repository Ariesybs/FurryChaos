using System;
using System.Collections.Generic;

/// <summary>
/// 跟账号走的云存档：成就、局外经济、已购物品、装扮预设。
/// Steam 不可用时这份数据只活在本次会话的内存里，退出即丢（开发期可接受）。
/// </summary>
[Serializable]
public class CloudSaveData
{
    /// <summary>结构变更时 +1，加载时做迁移。</summary>
    public int Version = 1;
    /// <summary>每次落盘 +1，将来做跨设备对账时大者胜。</summary>
    public int Revision;

    public int Coins;
    public List<uint> OwnedItemIds = new();
    public List<string> Achievements = new();
    public string AppearancePresetJson;
    /// <summary>最后入账的对局 Id，保证同一局结算只入账一次。</summary>
    public string LastCreditedMatchId;
}

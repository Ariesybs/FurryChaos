using Steamworks;

/// <summary>
/// Steam 云存储（RemoteStorage）。Steam 未初始化时整体静默，
/// 云文档只活在内存里——不做本地影子，等上线前再补对账。
/// </summary>
public class CloudSaveStore : ISaveStore
{
    public bool IsAvailable
    {
        get
        {
            var steam = GameRoot.Instance != null ? GameRoot.Instance.GameSkd?.SteamSdk : null;
            return steam != null && steam.IsReady;
        }
    }

    public bool TryLoad(string key, out byte[] bytes)
    {
        bytes = null;
        if (!IsAvailable || !SteamRemoteStorage.FileExists(key))
        {
            return false;
        }

        var size = SteamRemoteStorage.GetFileSize(key);
        if (size <= 0)
        {
            return false;
        }

        var buffer = new byte[size];
        var read = SteamRemoteStorage.FileRead(key, buffer, size);
        if (read != size)
        {
            Log.Error("CloudSaveStore", $"云存档读取失败: {key}");
            return false;
        }

        bytes = buffer;
        return true;
    }

    public bool TrySave(string key, byte[] bytes)
    {
        if (!IsAvailable || bytes == null) return false;
        var success = SteamRemoteStorage.FileWrite(key, bytes, bytes.Length);
        if (!success) Log.Error("CloudSaveStore", $"云存档写入失败: {key}");
        return success;
    }
}

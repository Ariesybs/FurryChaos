using System;
using System.IO;
using UnityEngine;

/// <summary>
/// 本地文件存储：persistentDataPath/save/{key}.json。
/// 写入走"临时文件 + 替换"，写一半断电不会损坏旧档。
/// </summary>
public class LocalSaveStore : ISaveStore
{
    private readonly string m_Dir;

    public LocalSaveStore(string directory = null)
    {
        m_Dir = directory ?? Path.Combine(Application.persistentDataPath, "save");
    }

#if UNITY_SERVER
    public bool IsAvailable => false; // 专用服务器上没有玩家存档
#else
    public bool IsAvailable => true;
#endif

    public bool TryLoad(string key, out byte[] bytes)
    {
        bytes = null;
        if (!IsAvailable)
        {
            return false;
        }

        var path = GetPath(key);
        if (!File.Exists(path))
        {
            return false;
        }

        try
        {
            bytes = File.ReadAllBytes(path);
            return true;
        }
        catch (Exception e)
        {
            Log.Error("LocalSaveStore", $"读取存档失败: {path}\n{e}");
            return false;
        }
    }

    public bool TrySave(string key, byte[] bytes)
    {
        if (!IsAvailable || bytes == null) return false;
        var path = GetPath(key);
        var tempPath = path + ".tmp";
        try
        {
            Directory.CreateDirectory(m_Dir);
            using (var stream = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                stream.Write(bytes, 0, bytes.Length);
                stream.Flush(true);
            }
            if (File.Exists(path)) File.Replace(tempPath, path, path + ".bak");
            else File.Move(tempPath, path);
            return true;
        }
        catch (Exception e)
        {
            Log.Error("LocalSaveStore", $"写入存档失败: {path}\n{e}");
            return false;
        }
    }

    private string GetPath(string key) => Path.Combine(m_Dir, key + ".json");
}

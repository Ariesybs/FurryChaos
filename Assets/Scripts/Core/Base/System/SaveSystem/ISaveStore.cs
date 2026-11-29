/// <summary>
/// 存储后端接口。Local 和 Cloud 对上层完全等价，都只是字节仓库。
/// </summary>
public interface ISaveStore
{
    /// <summary>后端是否可用（如 Steam 未启动时 Cloud 为 false），不可用时读写静默跳过。</summary>
    bool IsAvailable { get; }

    bool TryLoad(string key, out byte[] bytes);

    bool TrySave(string key, byte[] bytes);
}

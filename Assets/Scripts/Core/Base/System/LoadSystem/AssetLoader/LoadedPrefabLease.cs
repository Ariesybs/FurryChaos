using UnityEngine;

public sealed class LoadedPrefabLease : MonoBehaviour
{
    private LoadSystem m_Loader;
    private string m_Key;

    public void Initialize(LoadSystem loader, string key)
    {
        m_Loader = loader;
        m_Key = key;
    }
    public void Release()
    {
        if (m_Loader == null) return;
        m_Loader.Release(m_Key);
        m_Loader = null;
        m_Key = null;
    }
    private void OnDestroy() => Release();
}

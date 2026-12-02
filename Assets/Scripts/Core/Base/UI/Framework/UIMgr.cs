using Cysharp.Threading.Tasks;

public static class UIMgr
{
    private static UISystem Sys => GameRoot.Instance?.GameUI;

    public static void Register<T>(T prefab) where T : UIPanel
    {
        Sys?.UIRegister?.Register(prefab);
    }

    public static T Open<T>(object args = null) where T : UIPanel
    {
        return Sys?.Open<T>(args);
    }

    public static async UniTask<T> OpenAsync<T>(object args = null, bool blur = false) where T : UIPanel
    {
        var sys = Sys;
        if (sys == null)
        {
            return null;
        }

        return await sys.OpenAsync<T>(args, blur);
    }

    public static void CloseTop()
    {
        Sys?.CloseTop();
    }

    public static void Close(UIPanel panel)
    {
        Sys?.Close(panel);
    }

    public static void Close<T>() where T : UIPanel
    {
        Sys?.Close<T>();
    }

    public static void CloseTo<T>() where T : UIPanel
    {
        Sys?.CloseTo<T>();
    }

    public static void CloseAll()
    {
        Sys?.CloseAll();
    }

    public static bool IsOpen<T>() where T : UIPanel
    {
        return Sys != null && Sys.IsOpen<T>();
    }

    public static T Get<T>() where T : UIPanel
    {
        return Sys?.Get<T>();
    }
}

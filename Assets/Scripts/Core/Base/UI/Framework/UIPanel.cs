using UnityEngine;

public abstract class UIPanel : MonoBehaviour
{
    [SerializeField] private bool m_CloseOnClickMask = true;
    [SerializeField] private bool m_EnableShowCursor = true;
    [SerializeField, Tooltip("打开期间屏蔽游戏性输入（移动/交互等），HUD 类面板保持关闭")]
    private bool m_BlocksGameplayInput;

    public abstract UIDisplayMode DisplayMode { get; }

    /// <summary>打开期间是否屏蔽游戏性输入，由 UISystem 每帧同步到 InputSystem。</summary>
    public virtual bool BlocksGameplayInput => m_BlocksGameplayInput;

    public virtual bool CloseOnClickMask =>
        DisplayMode == UIDisplayMode.Popup && m_CloseOnClickMask;

    public virtual bool AllowEscapeClose => DisplayMode == UIDisplayMode.Popup;

    public bool IsPaused { get; private set; }

    private CanvasGroup m_CanvasGroup;

    internal void HandleOpen(object args, RenderTexture backgroundRT = null)
    {
        if (backgroundRT != null)
        {
            try
            {
                var blur = GetComponent<UIBackgroundBlur>();
                if (blur == null)
                {
                    blur = gameObject.AddComponent<UIBackgroundBlur>();
                }

                var root = GameUIRoot.Instance;
                blur.SetTexture(backgroundRT, root != null ? root.MaskTransform : null);
                backgroundRT = null;
            }
            finally
            {
                UIBlurCapture.Release(backgroundRT);
            }
        }

        gameObject.SetActive(true);
        IsPaused = false;
        OnOpen(args);
    }

    internal void HandlePause(bool hide)
    {
        IsPaused = true;
        OnPause();
        if (hide)
        {
            gameObject.SetActive(false);
        }
    }

    internal void HandleResume()
    {
        gameObject.SetActive(true);
        IsPaused = false;
        OnResume();
    }

    internal void HandleClose()
    {
        var blur = GetComponent<UIBackgroundBlur>();
        if (blur != null)
        {
            blur.Clear();
        }

        OnClose();
    }

    protected virtual void OnOpen(object args)
    {
        OnOpen();
        if (m_EnableShowCursor)
        {
            GameCursor.Unlock();
        }
        else
        {
            GameCursor.Lock();
        }
    }

    protected virtual void OnOpen()
    {
    }

    protected virtual void OnPause()
    {
    }

    protected virtual void OnResume()
    {
        if (m_EnableShowCursor)
        {
            GameCursor.Unlock();
        }
        else
        {
            GameCursor.Lock();
        }
    }

    protected virtual void OnClose()
    {
        
    }

    protected void CloseSelf()
    {
        UIMgr.Close(this);
    }
}

public abstract class UIPanel<TArgs> : UIPanel where TArgs : IUIArgs
{
    protected TArgs Args { get; private set; }

    protected sealed override void OnOpen(object args)
    {
        if (args is not TArgs typed)
        {
            Log.Error($"界面 {GetType().Name} 入参类型错误，期望 {typeof(TArgs).Name}，实际 {args?.GetType().Name ?? "null"}");
            return;
        }

        Args = typed;
        OnOpen(typed);
    }

    protected abstract void OnOpen(TArgs args);
}

using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Object = UnityEngine.Object;

public class UISystem : LogicSystem
{
    private struct StackItem
    {
        public UIPanel Panel;
        public object Args;
    }

    private readonly List<StackItem> m_Stack = new();
    private GameUIRoot m_Root;
    private bool m_OpeningBlur;

    public UIRegister UIRegister { get; } = new();
    public int StackCount => m_Stack.Count;
    public UIPanel Top => m_Stack.Count > 0 ? m_Stack[m_Stack.Count - 1].Panel : null;

    public override void OnInit()
    {
        base.OnInit();
        BindRoot(GameUIRoot.EnsureInstance());
    }

    public void BindRoot(GameUIRoot root)
    {
        m_Root = root;
        if (m_Root == null)
        {
            Log.Error("UISystem 绑定 GameUIRoot 失败");
            return;
        }

        m_Root.BindMaskClick(OnMaskClicked);
        m_Root.RegisterPrefabs(UIRegister);
        m_Root.HideMask();
    }

    public override void OnAfterAllSystemInit()
    {
        base.OnAfterAllSystemInit();

    }

    public T Open<T>(object args = null) where T : UIPanel
    {
        var prefab = UIRegister.GetPrefab<T>();
        if (prefab == null)
        {
            Log.Error($"UIRegister 中未注册 {typeof(T).Name}");
            return null;
        }

        return Open(prefab, args) as T;
    }

    public async UniTask<T> OpenAsync<T>(object args = null, bool blur = false) where T : UIPanel
    {
        if (!blur)
        {
            return Open<T>(args);
        }

        if (m_Root == null)
        {
            Log.Error("UISystem 尚未绑定 GameUIRoot");
            return null;
        }

        var prefab = UIRegister.GetPrefab<T>();
        if (prefab == null)
        {
            Log.Error($"UIRegister 中未注册 {typeof(T).Name}");
            return null;
        }

        if (Get(prefab.GetType()) != null)
        {
            return Open(prefab, args) as T;
        }

        if (m_OpeningBlur)
        {
            throw new InvalidOperationException("正在打开模糊 UI，请勿重复调用。");
        }

        var root = m_Root;
        RenderTexture backgroundRT = null;
        m_OpeningBlur = true;

        try
        {
            backgroundRT = await UIBlurCapture.CaptureAsync(root, root.UIBlurMaterial);

            if (m_Root != root || root == null)
            {
                return null;
            }

            var textureForPanel = backgroundRT;
            backgroundRT = null;
            return Open(prefab, args, textureForPanel) as T;
        }
        finally
        {
            UIBlurCapture.Release(backgroundRT);
            m_OpeningBlur = false;
        }
    }

    public UIPanel Open(UIPanel prefab, object args = null, RenderTexture backgroundRT = null)
    {
        UIPanel panel = null;
        bool pausedPrevious = false;

        try
        {
            if (m_Root == null)
            {
                Log.Error("UISystem 尚未绑定 GameUIRoot");
                return null;
            }

            if (prefab == null)
            {
                Log.Error("打开界面失败：预制体为空");
                return null;
            }

            var type = prefab.GetType();
            if (Top != null && type.IsInstanceOfType(Top))
            {
                Top.HandleOpen(args);
                return Top;
            }

            var existing = Get(type);
            if (existing != null)
            {
                Log.Warning($"界面 {type.Name} 已在栈中，忽略重复打开");
                return existing;
            }

            // UIRegister.Register(prefab);

            if (m_Stack.Count > 0)
            {
                pausedPrevious = true;
                if (prefab.DisplayMode == UIDisplayMode.FullScreen)
                {
                    for (int i = 0; i < m_Stack.Count; i++)
                    {
                        m_Stack[i].Panel.HandlePause(true);
                    }
                }
                else
                {
                    Top.HandlePause(false);
                }
            }

            var parent = prefab.DisplayMode == UIDisplayMode.FullScreen
                ? m_Root.FullScreenRoot
                : m_Root.PopupRoot;

            panel = Object.Instantiate(prefab, parent, false);
            panel.transform.SetAsLastSibling();
            m_Stack.Add(new StackItem
            {
                Panel = panel,
                Args = args
            });
            RefreshMask();

            var textureForPanel = backgroundRT;
            backgroundRT = null;
            panel.HandleOpen(args ?? UIEmptyArgs.Default, textureForPanel);
            return panel;
        }
        catch
        {
            if (panel != null)
            {
                m_Stack.RemoveAll(item => item.Panel == panel);
                var background = panel.GetComponent<UIBackgroundBlur>();
                if (background != null)
                {
                    background.Clear();
                }

                panel.gameObject.SetActive(false);
                Object.Destroy(panel.gameObject);
            }

            RefreshMask();
            if (pausedPrevious && Top != null)
            {
                Top.HandleResume();
            }

            throw;
        }
        finally
        {
            UIBlurCapture.Release(backgroundRT);
        }
    }

    public void CloseTop()
    {
        CloseInternal(Top);
    }

    public void Close(UIPanel panel)
    {
        CloseInternal(panel);
    }

    public void Close<T>() where T : UIPanel
    {
        if (Top is T)
        {
            CloseTop();
        }
    }

    public void CloseTo<T>() where T : UIPanel
    {
        if (!IsOpen<T>())
        {
            return;
        }

        while (m_Stack.Count > 0 && Top is not T)
        {
            CloseTop();
        }
    }

    public void CloseAll()
    {
        while (m_Stack.Count > 0)
        {
            CloseTop();
        }
    }

    public bool IsOpen<T>() where T : UIPanel
    {
        for (int i = 0; i < m_Stack.Count; i++)
        {
            if (m_Stack[i].Panel is T)
            {
                return true;
            }
        }

        return false;
    }

    public T Get<T>() where T : UIPanel
    {
        return Get(typeof(T)) as T;
    }

    private UIPanel Get(Type type)
    {
        if (type == null)
        {
            return null;
        }

        for (int i = m_Stack.Count - 1; i >= 0; i--)
        {
            if (type.IsInstanceOfType(m_Stack[i].Panel))
            {
                return m_Stack[i].Panel;
            }
        }

        return null;
    }

    public override void OnUpdate(float deltaTime)
    {
        var input = GameRoot.Instance.GameInput;
        if (input == null)
        {
            return;
        }

        // 栈顶面板拦截输入时，游戏性输入整体静默
        input.GameplayEnabled = Top == null || !Top.BlocksGameplayInput;

        if (Top != null && Top.AllowEscapeClose && input.GetDown(GameAction.Pause))
        {
            CloseTop();
        }
    }

    public override void OnDispose()
    {
        CloseAll();
        UIRegister.Clear();
        m_Root = null;
        base.OnDispose();
    }

    private void CloseInternal(UIPanel panel)
    {
        if (panel == null || m_Stack.Count == 0)
        {
            return;
        }

        if (Top != panel)
        {
            Log.Warning($"只能关闭栈顶界面，当前栈顶是 {Top.GetType().Name}");
            return;
        }

        m_Stack.RemoveAt(m_Stack.Count - 1);
        panel.HandleClose();
        Object.Destroy(panel.gameObject);
        RefreshMask();

        if (m_Stack.Count > 0)
        {
            Top.HandleResume();
        }
    }

    private void RefreshMask()
    {
        if (m_Root == null)
        {
            return;
        }

        if (Top != null && Top.DisplayMode == UIDisplayMode.Popup)
        {
            m_Root.ShowMask(Top.CloseOnClickMask);
            Top.transform.SetAsLastSibling();
            return;
        }

        m_Root.HideMask();
    }

    private void OnMaskClicked()
    {
        if (Top != null && Top.CloseOnClickMask)
        {
            CloseTop();
        }
    }
}

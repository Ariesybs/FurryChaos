using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class UIBackgroundBlur : MonoBehaviour
{
    [SerializeField, Tooltip("截图上下颠倒时启用；不同图形 API 下方向正常则关闭")]
    private bool m_FlipY = true;

    private RawImage m_Image;
    private RenderTexture m_Texture;
    private Transform m_MaskTransform;

    public void SetTexture(RenderTexture texture, Transform maskTransform = null)
    {
        if (texture == m_Texture)
        {
            return;
        }

        Clear();

        if (texture == null)
        {
            return;
        }

        m_MaskTransform = maskTransform;

        var go = new GameObject(
            "UIBlurBackground",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(RawImage));

        var rect = (RectTransform)go.transform;
        rect.SetParent(transform.parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.localScale = Vector3.one;

        m_Image = go.GetComponent<RawImage>();
        m_Image.texture = texture;
        m_Image.uvRect = m_FlipY
            ? new Rect(0f, 1f, 1f, -1f)
            : new Rect(0f, 0f, 1f, 1f);
        m_Image.color = Color.white;
        m_Image.raycastTarget = false;

        PlaceBackground();
        go.SetActive(gameObject.activeInHierarchy);

        m_Texture = texture;
    }

    public void Clear()
    {
        if (m_Image != null)
        {
            m_Image.texture = null;
            m_Image.gameObject.SetActive(false);
            Destroy(m_Image.gameObject);
            m_Image = null;
        }

        UIBlurCapture.Release(m_Texture);
        m_Texture = null;
        m_MaskTransform = null;
    }

    private void PlaceBackground()
    {
        if (m_Image == null)
        {
            return;
        }

        var imageTransform = m_Image.transform;

        if (imageTransform.parent != transform.parent)
        {
            imageTransform.SetParent(transform.parent, false);
        }

        Transform anchor = transform;

        if (m_MaskTransform != null &&
            m_MaskTransform.gameObject.activeInHierarchy &&
            m_MaskTransform.parent == transform.parent)
        {
            anchor = m_MaskTransform;
        }

        imageTransform.SetAsLastSibling();
        imageTransform.SetSiblingIndex(anchor.GetSiblingIndex());
    }

    private void OnEnable()
    {
        if (m_Image == null)
        {
            return;
        }

        PlaceBackground();
        m_Image.gameObject.SetActive(true);
    }

    private void OnDisable()
    {
        if (m_Image != null)
        {
            m_Image.gameObject.SetActive(false);
        }
    }

    private void OnDestroy()
    {
        Clear();
    }
}

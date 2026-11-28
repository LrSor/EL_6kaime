using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Sprites;
using UnityEngine.UI;

// 画像上のカーソル位置から色を読み取り、カーソルの上に色見本を表示する。
[DisallowMultipleComponent]
[RequireComponent(typeof(Image))]
public class ColorHover : MonoBehaviour, IPointerEnterHandler, IPointerMoveHandler, IPointerExitHandler
{
    [Header("表示先")]
    [SerializeField] private RectTransform m_order;
    [SerializeField] private Image m_orderColor;
    [Header("表示位置")]
    [Tooltip("カーソルから色見本の下端までの距離。画面のピクセル単位")]
    [SerializeField] private Vector2 m_pointerOffset = new Vector2(0f, 24f);
    [SerializeField] private bool m_keepOnScreen = true;
    [Min(0f)] [SerializeField] private float m_screenMargin = 4f;
    [Header("色の取得")]
    [Range(0f, 1f)] [SerializeField] private float m_alphaThreshold = 0.01f;

    private Image m_sourceImage;
    private Graphic[] m_orderGraphics;
    private Vector2 m_pointerPosition;
    private bool m_hovering;
    private Texture2D m_warnedTexture;
    private readonly Vector3[] m_corners = new Vector3[4];

    private void Awake()
    {
        m_sourceImage = GetComponent<Image>();
        if (m_order == null || m_orderColor == null || m_order == transform || transform.IsChildOf(m_order))
        {
            Debug.LogError("色見本のＯｒｄｅｒとＯｒｄｅｒＣｏｌｏｒを設定してください。Ｏｒｄｅｒは取得元の親にはできません。", this);
            enabled = false;
            return;
        }

        m_orderGraphics = m_order.GetComponentsInChildren<Graphic>(true);
        CanvasGroup group = m_order.GetComponent<CanvasGroup>();
        if (group == null) group = m_order.gameObject.AddComponent<CanvasGroup>();
        // 表示した見本で元画像のカーソル判定を遮らないようにする。
        group.blocksRaycasts = false;
        group.interactable = false;
        HideOrder();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!isActiveAndEnabled) return;
        m_pointerPosition = eventData.position;
        m_hovering = true;
    }

    public void OnPointerMove(PointerEventData eventData)
    {
        if (!isActiveAndEnabled) return;
        m_pointerPosition = eventData.position;
        m_hovering = true;
    }

    public void OnPointerExit(PointerEventData eventData) => HideOrder();

    private void LateUpdate()
    {
        if (!m_hovering) return;
        if (!TryGetColor(m_pointerPosition, out Color color))
        {
            m_order.gameObject.SetActive(false);
            return;
        }

        m_orderColor.color = color;
        if (!m_order.gameObject.activeSelf)
        {
            m_order.gameObject.SetActive(true);
            Canvas.ForceUpdateCanvases();
        }
        m_order.SetAsLastSibling();
        UpdateOrderPosition(m_pointerPosition);
    }

    // 外部の処理からも、画面座標を指定して元画像の色を取得できる。
    public bool TryGetColor(Vector2 screenPosition, out Color color)
    {
        color = Color.clear;
        if (m_sourceImage == null) m_sourceImage = GetComponent<Image>();
        if (!m_sourceImage.isActiveAndEnabled || m_sourceImage.type != Image.Type.Simple) return false;
        RectTransform sourceRect = m_sourceImage.rectTransform;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(sourceRect, screenPosition,
            GetCanvasCamera(sourceRect), out Vector2 localPoint)) return false;

        Sprite sprite = m_sourceImage.overrideSprite;
        if (sprite == null) sprite = m_sourceImage.sprite;
        Rect drawingRect = m_sourceImage.GetPixelAdjustedRect();
        if (sprite != null && m_sourceImage.preserveAspect && drawingRect.width > 0f && drawingRect.height > 0f)
        {
            // アスペクト比を維持した場合の余白を、色取得の範囲から除外する。
            float aspect = sprite.rect.width / sprite.rect.height;
            Vector2 pivot = sourceRect.pivot;
            if (aspect > drawingRect.width / drawingRect.height)
            {
                float height = drawingRect.width / aspect;
                drawingRect.y += (drawingRect.height - height) * pivot.y;
                drawingRect.height = height;
            }
            else
            {
                float width = drawingRect.height * aspect;
                drawingRect.x += (drawingRect.width - width) * pivot.x;
                drawingRect.width = width;
            }
        }
        if (drawingRect.width <= 0f || drawingRect.height <= 0f || !drawingRect.Contains(localPoint)) return false;

        if (sprite == null)
        {
            color = m_sourceImage.color;
            return color.a > m_alphaThreshold;
        }

        Texture2D texture = sprite.texture;
        if (!texture.isReadable)
        {
            if (m_warnedTexture != texture)
            {
                m_warnedTexture = texture;
                Debug.LogWarning("色を取得する画像のＲｅａｄ／Ｗｒｉｔｅを有効にしてください。", this);
            }
            return false;
        }

        Vector4 uv = DataUtility.GetOuterUV(sprite);
        float x = Mathf.InverseLerp(drawingRect.xMin, drawingRect.xMax, localPoint.x);
        float y = Mathf.InverseLerp(drawingRect.yMin, drawingRect.yMax, localPoint.y);
        color = texture.GetPixelBilinear(Mathf.Lerp(uv.x, uv.z, x), Mathf.Lerp(uv.y, uv.w, y)) * m_sourceImage.color;
        return color.a > m_alphaThreshold;
    }

    private void UpdateOrderPosition(Vector2 pointerPosition)
    {
        Camera camera = GetCanvasCamera(m_order);
        Rect bounds = GetOrderScreenBounds(camera);
        Vector2 shift = new Vector2(pointerPosition.x + m_pointerOffset.x - bounds.center.x,
            pointerPosition.y + m_pointerOffset.y - bounds.yMin);
        if (m_keepOnScreen)
        {
            Rect moved = new Rect(bounds.position + shift, bounds.size);
            if (moved.xMin < m_screenMargin) shift.x += m_screenMargin - moved.xMin;
            else if (moved.xMax > Screen.width - m_screenMargin) shift.x -= moved.xMax - Screen.width + m_screenMargin;
            if (moved.yMin < m_screenMargin) shift.y += m_screenMargin - moved.yMin;
            else if (moved.yMax > Screen.height - m_screenMargin) shift.y -= moved.yMax - Screen.height + m_screenMargin;
        }
        RectTransform parent = m_order.parent as RectTransform;
        Vector2 pivotScreen = RectTransformUtility.WorldToScreenPoint(camera, m_order.position);
        if (parent != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(parent,
            pivotScreen + shift, camera, out Vector2 localPosition))
            m_order.position = parent.TransformPoint(localPosition);
    }

    private Rect GetOrderScreenBounds(Camera camera)
    {
        Vector2 minimum = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
        Vector2 maximum = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
        foreach (Graphic graphic in m_orderGraphics)
        {
            if (graphic == null || !graphic.isActiveAndEnabled) continue;
            graphic.rectTransform.GetWorldCorners(m_corners);
            foreach (Vector3 corner in m_corners)
            {
                Vector2 point = RectTransformUtility.WorldToScreenPoint(camera, corner);
                minimum = Vector2.Min(minimum, point);
                maximum = Vector2.Max(maximum, point);
            }
        }
        if (float.IsPositiveInfinity(minimum.x))
        {
            Vector2 point = RectTransformUtility.WorldToScreenPoint(camera, m_order.position);
            return new Rect(point, Vector2.zero);
        }
        return Rect.MinMaxRect(minimum.x, minimum.y, maximum.x, maximum.y);
    }

    private Camera GetCanvasCamera(RectTransform target)
    {
        Canvas canvas = target.GetComponentInParent<Canvas>();
        if (canvas == null || canvas.rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay) return null;
        return canvas.rootCanvas.worldCamera;
    }

    public void HideOrder()
    {
        m_hovering = false;
        if (m_order != null) m_order.gameObject.SetActive(false);
    }

    private void OnDisable() => HideOrder();
}

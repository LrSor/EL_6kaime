using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// 再生要求ごとに液だれを追加し、それぞれ独立して下へ流す。
[DisallowMultipleComponent]
public class LiquidEffect : MonoBehaviour
{
    [SerializeField] private RectTransform m_effectRoot;
    [Header("液体の表示")]
    [SerializeField] private Color m_liquidColor = Color.red;
    [Tooltip("他のキャンバスより大きい値で手前に表示します。")]
    [SerializeField] private int m_sortingOrder = 100;
    private RectTransform m_overlayRoot;
    private Canvas m_overlayCanvas;
    [Header("テスト操作")]
    [SerializeField] private bool m_enableTestKey = true;
    [Header("発生位置")]
    [Tooltip("画面左０から右１までの、発生する横位置の範囲")]
    [SerializeField] private Vector2 m_horizontalRange = new Vector2(0.05f, 0.95f);
    [Min(0f)] [SerializeField] private float m_topRange = 60f;
    [Min(0f)] [SerializeField] private float m_sidePadding = 24f;
    [Header("液体の動き")]
    [Min(1)] [SerializeField] private int m_dropsPerPlay = 1;
    [SerializeField] private Vector2 m_widthRange = new Vector2(18f, 34f);
    [SerializeField] private Vector2 m_speedRange = new Vector2(240f, 400f);
    [Min(1f)] [SerializeField] private float m_trailLength = 180f;
    [Min(0f)] [SerializeField] private float m_fadeDuration = 0.5f;
    [SerializeField] private bool m_useUnscaledTime = true;

    private class Drop
    {
        public RectTransform m_rect;
        public LiquidDropGraphic m_graphic;
        public Color m_color;
        public float m_startY;
        public float m_width;
        public float m_speed;
        public float m_distance;
        public float m_fadeDistance;
    }

    private readonly List<Drop> m_drops = new List<Drop>();

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (m_enableTestKey && keyboard != null && gameObject.scene == SceneManager.GetActiveScene() &&
            (keyboard.digit0Key.wasPressedThisFrame || keyboard.numpad0Key.wasPressedThisFrame))
            Play();

        float deltaTime = m_useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
        for (int index = m_drops.Count - 1; index >= 0; index--)
        {
            Drop drop = m_drops[index];
            if (drop.m_rect == null)
            {
                m_drops.RemoveAt(index);
                continue;
            }
            drop.m_distance += drop.m_speed * deltaTime;
            float length = Mathf.Min(drop.m_width + drop.m_distance, Mathf.Max(drop.m_width, m_trailLength));
            drop.m_rect.sizeDelta = new Vector2(drop.m_width, length);
            Vector2 position = drop.m_rect.anchoredPosition;
            position.y = drop.m_startY - drop.m_distance + length - drop.m_width;
            drop.m_rect.anchoredPosition = position;

            float fadeTime = Mathf.Max(0f, (drop.m_distance - drop.m_fadeDistance) / drop.m_speed);
            float alpha = drop.m_distance < drop.m_fadeDistance ? 1f :
                (m_fadeDuration <= 0f ? 0f : 1f - Mathf.Clamp01(fadeTime / m_fadeDuration));
            Color color = drop.m_color;
            color.a *= alpha;
            drop.m_graphic.color = color;
            if (alpha <= 0f)
            {
                Destroy(drop.m_rect.gameObject);
                m_drops.RemoveAt(index);
            }
        }
    }

    // キー操作と引数なしの再生には、指定された液体色を使用する。
    public void SetColor(Color color) => m_liquidColor = color;
    public void Play() => Play(m_liquidColor);
    public void PlayRed() => Play(Color.red);

    // 連続で呼ばれても既存の液体は止めず、新しい液体を追加する。
    public void Play(Color color)
    {
        if (!isActiveAndEnabled || m_effectRoot == null) return;
        EnsureOverlay();
        Canvas.ForceUpdateCanvases();
        float width = m_effectRoot.rect.width;
        float height = m_effectRoot.rect.height;
        if (width <= 0f || height <= 0f) return;

        for (int index = 0; index < Mathf.Max(1, m_dropsPerPlay); index++)
        {
            float dropWidth = RandomPositive(m_widthRange);
            float speed = RandomPositive(m_speedRange);
            float left = Mathf.Max(m_sidePadding + dropWidth * 0.5f,
                width * Mathf.Clamp01(Mathf.Min(m_horizontalRange.x, m_horizontalRange.y)));
            float right = Mathf.Min(width - m_sidePadding - dropWidth * 0.5f,
                width * Mathf.Clamp01(Mathf.Max(m_horizontalRange.x, m_horizontalRange.y)));
            float x = right >= left ? Random.Range(left, right) : width * 0.5f;
            float y = -Random.Range(0f, Mathf.Min(Mathf.Max(0f, m_topRange), Mathf.Max(0f, height - dropWidth)));

            GameObject liquid = new GameObject("LiquidDrop", typeof(RectTransform), typeof(LiquidDropGraphic));
            liquid.layer = m_effectRoot.gameObject.layer;
            RectTransform rect = (RectTransform)liquid.transform;
            rect.SetParent(m_overlayRoot, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(dropWidth, dropWidth);
            LiquidDropGraphic graphic = liquid.GetComponent<LiquidDropGraphic>();
            graphic.raycastTarget = false;
            graphic.color = color;
            m_drops.Add(new Drop { m_rect = rect, m_graphic = graphic, m_color = color,
                m_startY = y, m_width = dropWidth, m_speed = speed, m_fadeDistance = Mathf.Max(0f, height + y) });
        }
    }

    private void EnsureOverlay()
    {
        if (m_overlayRoot == null)
        {
            // 液体だけを独立した描画順にし、他のキャンバスの手前へ表示する。
            GameObject overlay = new GameObject("LiquidCanvas", typeof(RectTransform), typeof(Canvas));
            overlay.layer = m_effectRoot.gameObject.layer;
            m_overlayRoot = (RectTransform)overlay.transform;
            m_overlayRoot.SetParent(m_effectRoot, false);
            m_overlayRoot.anchorMin = Vector2.zero;
            m_overlayRoot.anchorMax = Vector2.one;
            m_overlayRoot.sizeDelta = Vector2.zero;
            m_overlayRoot.anchoredPosition = Vector2.zero;
            m_overlayCanvas = overlay.GetComponent<Canvas>();
        }
        Canvas sourceCanvas = m_effectRoot.GetComponentInParent<Canvas>();
        if (sourceCanvas != null) m_overlayCanvas.sortingLayerID = sourceCanvas.rootCanvas.sortingLayerID;
        m_overlayCanvas.overrideSorting = true;
        m_overlayCanvas.sortingOrder = m_sortingOrder;
    }

    private void OnDestroy()
    {
        if (m_overlayRoot != null) Destroy(m_overlayRoot.gameObject);
    }

    private float RandomPositive(Vector2 range) =>
        Random.Range(Mathf.Max(1f, Mathf.Min(range.x, range.y)), Mathf.Max(1f, Mathf.Max(range.x, range.y)));

    private void OnDisable()
    {
        foreach (Drop drop in m_drops)
            if (drop.m_rect != null) Destroy(drop.m_rect.gameObject);
        m_drops.Clear();
    }
}

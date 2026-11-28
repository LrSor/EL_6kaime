using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 画像の余白や縦横比に関係なく、見えている部分（透明でない部分）の大きさがそろうようにする。
/// Image に付けると、エディターでも自動で大きさが変わる。
/// Sprite の Mesh Type が Tight（初期設定）であることが前提。
/// </summary>
[ExecuteAlways]
[RequireComponent(typeof(Image))]
public class SpriteVisibleSize : MonoBehaviour
{
    [Tooltip("見えている部分がだいたいこのくらいの大きさになる")]
    [SerializeField] private float size = 120f;

    private Image image;
    private Sprite lastSprite;
    private float lastSize;

    private bool dirty = true;

    private void OnEnable() => dirty = true;

    // OnValidate の中で RectTransform を変えると Unity が警告を出すので、
    // ここでは印を付けるだけにして、実際の変更は Update で行う
    private void OnValidate() => dirty = true;

    private void Update()
    {
        if (image == null) image = GetComponent<Image>();
        if (image == null) return;
        if (dirty || image.sprite != lastSprite || !Mathf.Approximately(size, lastSize))
        {
            dirty = false;
            Apply();
        }
    }

    private void Apply()
    {
        if (image == null) image = GetComponent<Image>();
        if (image == null || image.sprite == null) return;
        lastSprite = image.sprite;
        lastSize = size;
        if (!image.preserveAspect) image.preserveAspect = true;
        Vector2 target = Vector2.one * GetFrameSize(image.sprite, size);
        var rt = (RectTransform)transform;
        if (rt.sizeDelta != target) rt.sizeDelta = target;   // 変わるときだけ書き込む
    }

    // ───────── 計算（PaintMixAnimator からも使う） ─────────

    private static readonly Dictionary<Sprite, float> visibleRatioCache = new Dictionary<Sprite, float>();

    /// <summary>
    /// 見えている部分の面積が「size の正方形の約半分」になる、正方形の枠の大きさを返す
    /// </summary>
    public static float GetFrameSize(Sprite sprite, float size)
    {
        if (sprite == null) return size;
        if (!visibleRatioCache.TryGetValue(sprite, out float ratio))
        {
            ratio = VisibleAreaRatio(sprite);
            visibleRatioCache[sprite] = ratio;
        }
        if (ratio <= 0f) return size;
        float frame = size * Mathf.Sqrt(0.45f / ratio);
        return Mathf.Clamp(frame, size * 0.6f, size * 2.2f);
    }

    /// <summary>見えている部分の面積 ÷（長い辺の正方形の面積）</summary>
    private static float VisibleAreaRatio(Sprite sprite)
    {
        Vector2[] v = sprite.vertices;
        ushort[] tri = sprite.triangles;
        float area = 0f;
        for (int i = 0; i + 2 < tri.Length; i += 3)
        {
            Vector2 a = v[tri[i]], b = v[tri[i + 1]], c = v[tri[i + 2]];
            area += Mathf.Abs((b.x - a.x) * (c.y - a.y) - (c.x - a.x) * (b.y - a.y)) * 0.5f;
        }
        float ppu = sprite.pixelsPerUnit;
        float maxSide = Mathf.Max(sprite.rect.width, sprite.rect.height);
        return area * ppu * ppu / (maxSide * maxSide);
    }
}

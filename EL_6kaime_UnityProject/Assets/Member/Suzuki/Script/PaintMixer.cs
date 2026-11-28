using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// 5色（黒・シアン・マゼンタ・イエロー・白）の量を持ち、
/// その割合から絵の具らしい混色（Kubelka-Munk の簡易版）で最終色を計算する。
/// 外部パッケージは不要。
/// 完成した色は RGB としてリストに登録できる。
/// </summary>
public class PaintMixer : MonoBehaviour
{
    public enum Paint { Black = 0, Cyan = 1, Magenta = 2, Yellow = 3, White = 4 }
    public const int PaintCount = 5;

    [Header("原色（インスペクターで微調整可）")]
    [SerializeField] private Color[] paintColors = new Color[PaintCount]
    {
        new Color32( 20,  20,  20, 255), // Black（真っ黒より少し浮かせると混ぜやすい）
        new Color32(  0, 170, 230, 255), // Cyan
        new Color32(220,   0, 120, 255), // Magenta
        new Color32(255, 225,   0, 255), // Yellow
        new Color32(255, 255, 255, 255), // White
    };

    [Header("色の強さ（大きいほど少量で色が付く）")]
    [Tooltip("黒・C・M・Y・白の順。白を大きめにすると白で薄めやすくなる")]
    [SerializeField] private float[] paintStrength = new float[PaintCount] { 1f, 1f, 1f, 1f, 8f };

    [Header("混色計算の調整")]
    [Tooltip("反射率の下限。小さいほど混ぜた色が濃く・暗くなる")]
    [SerializeField, Range(0.001f, 0.1f)] private float minReflectance = 0.01f;

    [Header("まだ何も入っていないときの表示色")]
    [SerializeField] private Color emptyColor = new Color(1f, 1f, 1f, 0f);

    [Header("登録先（Oyama さんの ResultColorData）")]
    [Tooltip("ScriptableObjects/ResultColorData.asset をセット。空ならリストにだけ登録する")]
    [SerializeField] private ResultColorData resultColorData;

    [Header("イベント")]
    public UnityEvent<Color> onMixChanged = new UnityEvent<Color>();              // プレビュー更新用
    public UnityEvent<MixedColorEntry> onColorRegistered = new UnityEvent<MixedColorEntry>(); // パレットUI更新用

    // 各色の量（長押し時間に比例して増える）
    private readonly float[] amounts = new float[PaintCount];

    // 登録済みの色リスト
    private readonly List<MixedColorEntry> registeredColors = new List<MixedColorEntry>();
    public IReadOnlyList<MixedColorEntry> RegisteredColors => registeredColors;

    // 各原色の K/S 値（RGBチャンネルごと）を毎回計算しなくていいようにキャッシュ
    private Vector3[] paintKS;

    public Color CurrentColor { get; private set; }
    public float TotalAmount
    {
        get { float t = 0f; foreach (var a in amounts) t += a; return t; }
    }
    public bool IsEmpty => TotalAmount <= 0f;

    private void Awake()
    {
        CacheKS();
        CurrentColor = emptyColor;
    }

    private void OnValidate()
    {
        // インスペクターで原色を変えたら反映
        if (paintColors == null || paintColors.Length != PaintCount) return;
        if (paintStrength == null || paintStrength.Length != PaintCount) return;
        CacheKS();

        // 子にある色ボタンの見た目も原色に合わせる
        foreach (var button in GetComponentsInChildren<PaintHoldButton>(true))
            button.RefreshColor();
    }

    private void CacheKS()
    {
        paintKS = new Vector3[PaintCount];
        for (int i = 0; i < PaintCount; i++)
        {
            Color c = paintColors[i];
            paintKS[i] = new Vector3(
                ToKS(Mathf.GammaToLinearSpace(c.r)),
                ToKS(Mathf.GammaToLinearSpace(c.g)),
                ToKS(Mathf.GammaToLinearSpace(c.b)));
        }
    }

    // 反射率 R → 吸収/散乱比 K/S
    private float ToKS(float r)
    {
        r = Mathf.Clamp(r, minReflectance, 0.999f);
        return (1f - r) * (1f - r) / (2f * r);
    }

    // K/S → 反射率 R
    private static float FromKS(float ks)
    {
        return 1f + ks - Mathf.Sqrt(ks * ks + 2f * ks);
    }

    /// <summary>指定した色を amount だけ加える（長押し中に毎フレーム呼ぶ）</summary>
    public void AddPaint(Paint paint, float amount)
    {
        if (amount <= 0f) return;
        amounts[(int)paint] += amount;
        Recalculate();
    }

    /// <summary>5色の割合から最終色を計算する</summary>
    private void Recalculate()
    {
        float total = TotalAmount;
        if (total <= 0f)
        {
            CurrentColor = emptyColor;
        }
        else
        {
            // 割合 × 強さ で吸収(K)と散乱(S)を足し合わせる＝絵の具らしい混色
            Vector3 k = Vector3.zero;
            float s = 0f;
            for (int i = 0; i < PaintCount; i++)
            {
                float w = amounts[i] / total * paintStrength[i];
                if (w <= 0f) continue;
                k += w * paintKS[i];
                s += w;
            }
            if (s > 0f) k /= s;

            CurrentColor = new Color(
                Mathf.LinearToGammaSpace(FromKS(k.x)),
                Mathf.LinearToGammaSpace(FromKS(k.y)),
                Mathf.LinearToGammaSpace(FromKS(k.z)),
                1f);
        }
        onMixChanged?.Invoke(CurrentColor);
    }

    /// <summary>登録先の ResultColorData をコードから設定する</summary>
    public void SetResultColorData(ResultColorData data) => resultColorData = data;

    /// <summary>原色の色（ボタンの見た目などに使う）</summary>
    public Color GetPaintColor(Paint paint) => paintColors[(int)paint];

    /// <summary>各色の割合（0〜1）。UIで「シアン 40%」などと表示する用</summary>
    public float GetRatio(Paint paint)
    {
        float total = TotalAmount;
        return total <= 0f ? 0f : amounts[(int)paint] / total;
    }

    /// <summary>今の色を RGB でリストに登録し、パレットを空にする</summary>
    public MixedColorEntry RegisterCurrentColor()
    {
        if (IsEmpty) return null;

        var ratios = new float[PaintCount];
        float total = TotalAmount;
        for (int i = 0; i < PaintCount; i++)
            ratios[i] = amounts[i] / total;    // レシピも一緒に保存

        return Register(CurrentColor, ratios);
    }

    /// <summary>
    /// 混ぜた色ではなく、指定した色をそのまま登録する（何も入れずに時間切れになったとき用）。
    /// レシピの割合はすべて 0 になる。
    /// </summary>
    public MixedColorEntry RegisterColor(Color color) => Register(color, new float[PaintCount]);

    private MixedColorEntry Register(Color color, float[] ratios)
    {
        color.a = 1f;
        var entry = new MixedColorEntry
        {
            rgb = color,          // Color32 に変換して 0〜255 で保持
            ratios = ratios,
        };
        registeredColors.Add(entry);

        // ResultColorData に登録
        if (resultColorData != null)
            resultColorData.AddMaterialColor(color);
        else
            Debug.LogWarning("[PaintMixer] ResultColorData が未設定なので、PaintMixer 内のリストにだけ登録しました");
        onColorRegistered?.Invoke(entry);

        ResetMix();
        return entry;
    }

    /// <summary>パレットを空にする（混ぜ直し）</summary>
    public void ResetMix()
    {
        Array.Clear(amounts, 0, amounts.Length);
        Recalculate();
    }

    public void RemoveRegistered(int index)
    {
        if (index >= 0 && index < registeredColors.Count)
            registeredColors.RemoveAt(index);
    }
}

/// <summary>登録された1色分のデータ</summary>
[Serializable]
public class MixedColorEntry
{
    public Color32 rgb;      // 最終色（R,G,B 各0〜255）
    public float[] ratios;   // 黒・C・M・Y・白 の割合（合計1）。手数ボーナスやヒント用

    public override string ToString() => $"RGB({rgb.r}, {rgb.g}, {rgb.b})";
}

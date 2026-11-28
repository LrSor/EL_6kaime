using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using Scrtwpns.Mixbox; // Package Manager で git://github.com/scrtwpns/mixbox.git#upm を追加

/// <summary>
/// 5色（黒・シアン・マゼンタ・イエロー・白）の量を持ち、
/// その割合から Mixbox で最終色を計算する。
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

    [Header("まだ何も入っていないときの表示色")]
    [SerializeField] private Color emptyColor = new Color(1f, 1f, 1f, 0f);

    [Header("イベント")]
    public UnityEvent<Color> onMixChanged;              // プレビュー更新用
    public UnityEvent<MixedColorEntry> onColorRegistered; // パレットUI更新用

    // 各色の量（長押し時間に比例して増える）
    private readonly float[] amounts = new float[PaintCount];

    // 登録済みの色リスト
    private readonly List<MixedColorEntry> registeredColors = new List<MixedColorEntry>();
    public IReadOnlyList<MixedColorEntry> RegisteredColors => registeredColors;

    // Mixbox の latent は毎回計算しなくていいようにキャッシュ
    private MixboxLatent[] paintLatents;

    public Color CurrentColor { get; private set; }
    public float TotalAmount
    {
        get { float t = 0f; foreach (var a in amounts) t += a; return t; }
    }
    public bool IsEmpty => TotalAmount <= 0f;

    private void Awake()
    {
        CacheLatents();
        CurrentColor = emptyColor;
    }

    private void OnValidate()
    {
        // インスペクターで原色を変えたら反映
        if (paintColors == null || paintColors.Length != PaintCount) return;
        CacheLatents();
    }

    private void CacheLatents()
    {
        paintLatents = new MixboxLatent[PaintCount];
        for (int i = 0; i < PaintCount; i++)
            paintLatents[i] = Mixbox.RGBToLatent(paintColors[i]);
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
            // 割合で latent を足し合わせる＝絵の具らしい混色
            MixboxLatent mix = new MixboxLatent();
            for (int i = 0; i < PaintCount; i++)
            {
                float ratio = amounts[i] / total;
                if (ratio > 0f) mix += ratio * paintLatents[i];
            }
            Color c = Mixbox.LatentToRGB(mix);
            c.a = 1f;
            CurrentColor = c;
        }
        onMixChanged?.Invoke(CurrentColor);
    }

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

        var entry = new MixedColorEntry
        {
            rgb = CurrentColor,                       // Color32 に変換して 0〜255 で保持
            ratios = new float[PaintCount],
        };
        float total = TotalAmount;
        for (int i = 0; i < PaintCount; i++)
            entry.ratios[i] = amounts[i] / total;    // レシピも一緒に保存

        registeredColors.Add(entry);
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

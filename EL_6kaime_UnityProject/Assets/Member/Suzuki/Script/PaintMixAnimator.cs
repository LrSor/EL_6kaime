using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// すり鉢の演出。
/// ・しずくを長押ししている間、その色の素材（石炭・花など）がすり鉢に投げ込まれる
/// ・離すと、こん棒で混ぜる演出のあと、混ざった色が表示される
/// </summary>
public class PaintMixAnimator : MonoBehaviour
{
    [SerializeField] private PaintMixer mixer;
    [Tooltip("色ボタン。空なら子から自動で集める")]
    [SerializeField] private PaintHoldButton[] buttons;

    [Header("素材（黒・C・M・Y・白の順）")]
    [SerializeField] private Sprite[] materialSprites = new Sprite[PaintMixer.PaintCount];
    [Tooltip("投げ込まれた素材を置く場所（すり鉢の子）")]
    [SerializeField] private RectTransform materialContainer;
    [Tooltip("素材の大きさ（見えている部分がだいたいこのくらいの大きさになる）")]
    [SerializeField] private float materialSize = 120f;
    [Tooltip("画像の余白や縦横比に関係なく、見えている部分の面積がそろうように大きさを調整する")]
    [SerializeField] private bool normalizeMaterialSize = true;
    [Tooltip("長押し中、何秒ごとに素材を1つ投げ込むか")]
    [SerializeField] private float spawnInterval = 0.12f;
    [SerializeField] private float flightTime = 0.35f;
    [SerializeField] private int maxMaterials = 40;

    [Header("すり鉢の中")]
    [SerializeField] private RectTransform mixedPaint;
    [SerializeField] private Image mixedPaintImage;
    [Tooltip("すり鉢の内側の半径（materialContainer の座標で）")]
    [SerializeField] private float innerRadius = 380f;
    [Tooltip("この量まで入るとすり鉢がいっぱいに見える")]
    [SerializeField] private float fullAmount = 4f;
    [Tooltip("混ぜ終わったあとの絵の具の回転（度/秒）。0で止まる")]
    [SerializeField] private float idleRotateSpeed = -15f;

    [Header("こん棒")]
    [SerializeField] private RectTransform pestle;
    [SerializeField] private float stirDuration = 1.6f;
    [SerializeField] private float stirLoops = 2f;
    [Tooltip("こん棒の先が回る円の半径")]
    [SerializeField] private float stirRadius = 170f;

    /// <summary>混ぜている最中か（この間は色ボタン・登録を受け付けない）</summary>
    public bool IsStirring { get; private set; }

    /// <summary>false にすると色ボタンを押せなくなる（押している最中なら離した扱い）</summary>
    public bool InputEnabled
    {
        get => inputEnabled;
        set { inputEnabled = value; SetButtonsInteractable(!IsStirring); }
    }
    private bool inputEnabled = true;

    private class FlyingMaterial
    {
        public RectTransform rt;
        public Image img;
        public Vector2 from, to;
        public float t, spin, baseScale;
        public bool landed;
        // 混ぜるとき用
        public float swirlAngle, swirlRadius, delay;
    }

    private readonly List<FlyingMaterial> materials = new List<FlyingMaterial>();
    private readonly float[] spawnTimers = new float[PaintMixer.PaintCount];
    private bool anyHoldingLastFrame;
    private bool addedSinceStir;

    private Color shownColor;
    private float shownScale;
    private Color stirFromColor;
    private float stirFromScale;
    private float stirTime;

    private Vector2 pestleRestPos;
    private Quaternion pestleRestRot;
    private Vector2 pestleCenter; // こん棒の親座標での、すり鉢の中心

    private void Start()
    {
        if (mixer == null) mixer = GetComponentInParent<PaintMixer>();
        if (buttons == null || buttons.Length == 0) buttons = GetComponentsInChildren<PaintHoldButton>(true);
        SetButtonsInteractable(true);   // Start より前に InputEnabled が変えられていても反映する

        if (pestle != null)
        {
            pestleRestPos = pestle.anchoredPosition;
            pestleRestRot = pestle.localRotation;
            pestleCenter = ToLocal(materialContainer, pestle.parent as RectTransform, Vector2.zero);
        }

        // エディターでは見本として絵の具が入った状態で置いてあるので、再生時はからっぽから
        shownScale = 0f;
        ApplyPool();

        mixer.onMixChanged.AddListener(OnMixChanged);
    }

    private void OnDestroy()
    {
        if (mixer != null) mixer.onMixChanged.RemoveListener(OnMixChanged);
    }

    // 「捨てる」「登録」でからっぽになったら、すり鉢の中も片づける
    private void OnMixChanged(Color _)
    {
        if (!mixer.IsEmpty) return;
        ClearMaterials();
        IsStirring = false;
        addedSinceStir = false;
        SetButtonsInteractable(true);
        if (pestle != null)
        {
            pestle.anchoredPosition = pestleRestPos;
            pestle.localRotation = pestleRestRot;
        }
    }

    private void Update()
    {
        float dt = Time.deltaTime;

        if (IsStirring) UpdateStir(dt);
        else UpdateThrowing(dt);

        UpdateFlights(dt);

        if (!IsStirring && mixedPaint != null)
        {
            mixedPaint.Rotate(0f, 0f, idleRotateSpeed * dt);
            ApplyPool();
        }
    }

    // ───────── 投げ込み ─────────

    private void UpdateThrowing(float dt)
    {
        bool anyHolding = false;
        foreach (var b in buttons)
        {
            if (b == null || !b.IsHolding) continue;
            anyHolding = true;
            int i = (int)b.PaintType;
            spawnTimers[i] -= dt;
            if (spawnTimers[i] <= 0f)
            {
                spawnTimers[i] += spawnInterval;
                Spawn(b);
            }
        }

        // 長押しを離した瞬間 → 混ぜ始める
        if (anyHoldingLastFrame && !anyHolding && addedSinceStir) BeginStir();
        if (!anyHolding)
            for (int i = 0; i < spawnTimers.Length; i++) spawnTimers[i] = 0f;
        anyHoldingLastFrame = anyHolding;
    }

    private void Spawn(PaintHoldButton button)
    {
        int i = (int)button.PaintType;
        Sprite sprite = i < materialSprites.Length ? materialSprites[i] : null;
        if (sprite == null || materialContainer == null) return;

        // 多すぎたら古いものから消す
        if (materials.Count >= maxMaterials)
        {
            Destroy(materials[0].rt.gameObject);
            materials.RemoveAt(0);
        }

        var go = new GameObject("Material_" + button.PaintType, typeof(RectTransform), typeof(Image));
        var rt = (RectTransform)go.transform;
        rt.SetParent(materialContainer, false);
        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.preserveAspect = true;
        img.raycastTarget = false;
        rt.sizeDelta = Vector2.one * GetSpawnSize(sprite);

        var m = new FlyingMaterial
        {
            rt = rt,
            img = img,
            from = ToLocal((RectTransform)button.transform, materialContainer, Vector2.zero),
            to = Random.insideUnitCircle * innerRadius * 0.7f,
            spin = Random.Range(-360f, 360f),
            baseScale = Random.Range(0.8f, 1.15f),
            t = 0f,
        };
        rt.anchoredPosition = m.from;
        rt.localRotation = Quaternion.Euler(0, 0, Random.Range(0f, 360f));
        materials.Add(m);
        addedSinceStir = true;
    }

    private void UpdateFlights(float dt)
    {
        if (IsStirring) return;
        foreach (var m in materials)
        {
            if (m.landed) continue;
            m.t = Mathf.Min(1f, m.t + dt / flightTime);
            float e = 1f - (1f - m.t) * (1f - m.t);                     // だんだん減速
            Vector2 p = Vector2.Lerp(m.from, m.to, e);
            p.y += Mathf.Sin(m.t * Mathf.PI) * 120f;                     // 放物線っぽく
            m.rt.anchoredPosition = p;
            m.rt.Rotate(0, 0, m.spin * dt);
            float s = Mathf.Lerp(1.3f, 1f, e) * m.baseScale;             // 手前から落ちてくる感じ
            m.rt.localScale = Vector3.one * s;
            if (m.t >= 1f) m.landed = true;
        }
    }

    // ───────── 混ぜる ─────────

    private void BeginStir()
    {
        IsStirring = true;
        addedSinceStir = false;
        stirTime = 0f;
        stirFromColor = shownScale > 0.01f ? shownColor : mixer.CurrentColor;
        stirFromScale = shownScale;
        SetButtonsInteractable(false);

        foreach (var m in materials)
        {
            m.landed = true;
            Vector2 p = m.rt.anchoredPosition;
            m.swirlAngle = Mathf.Atan2(p.y, p.x);
            m.swirlRadius = p.magnitude;
            m.delay = Random.Range(0f, 0.25f);
        }
    }

    private void UpdateStir(float dt)
    {
        stirTime += dt;
        float t = Mathf.Clamp01(stirTime / stirDuration);

        // こん棒：休む位置 → 円を描いて混ぜる → 戻る
        if (pestle != null)
        {
            const float inEnd = 0.15f, outStart = 0.85f;
            float loopT = Mathf.InverseLerp(inEnd, outStart, t);
            float ang = Mathf.PI * 0.75f - loopT * stirLoops * Mathf.PI * 2f;  // 左上から時計回り
            Vector2 onCircle = pestleCenter + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * stirRadius;
            Vector2 pos;
            if (t < inEnd) pos = Vector2.Lerp(pestleRestPos, onCircle, Smooth(t / inEnd));
            else if (t > outStart) pos = Vector2.Lerp(onCircle, pestleRestPos, Smooth((t - outStart) / (1f - outStart)));
            else pos = onCircle;
            pestle.anchoredPosition = pos;
            // 回す向きに少し傾ける
            float tilt = (t > inEnd && t < outStart) ? Mathf.Sin(ang) * 8f : 0f;
            pestle.localRotation = pestleRestRot * Quaternion.Euler(0, 0, tilt);
        }

        // 素材：渦を巻きながら中心へ沈んで消える
        foreach (var m in materials)
        {
            float mt = Mathf.Clamp01((t - m.delay) / 0.7f);
            float ang = m.swirlAngle - mt * Mathf.PI * 3f;
            float r = m.swirlRadius * (1f - mt);
            m.rt.anchoredPosition = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * r;
            m.rt.Rotate(0, 0, -400f * dt);
            m.rt.localScale = Vector3.one * m.baseScale * (1f - mt);
            var c = m.img.color; c.a = 1f - mt; m.img.color = c;
        }

        // 絵の具：前の色 → 新しい色へ
        float ct = Smooth(Mathf.InverseLerp(0.2f, 0.9f, t));
        shownColor = Color.Lerp(stirFromColor, mixer.CurrentColor, ct);
        shownScale = Mathf.Lerp(stirFromScale, TargetScale(), ct);
        if (mixedPaint != null) mixedPaint.Rotate(0f, 0f, -200f * dt * (1f - t));
        ApplyPool();

        if (t >= 1f)
        {
            ClearMaterials();
            IsStirring = false;
            SetButtonsInteractable(true);
            anyHoldingLastFrame = false;
        }
    }

    // ───────── 外から呼ぶ用 ─────────

    /// <summary>
    /// 投入中・混ぜている途中でも、演出を飛ばしてすぐに「混ぜ終わった」状態にする（時間切れ用）。
    /// 押されているボタンは離した扱いになる。
    /// </summary>
    public void FinishImmediately()
    {
        // 押されているボタンを離す
        SetButtonsInteractable(false);

        bool hasNewMaterials = IsStirring || addedSinceStir;
        IsStirring = false;
        addedSinceStir = false;
        anyHoldingLastFrame = false;
        for (int i = 0; i < spawnTimers.Length; i++) spawnTimers[i] = 0f;

        foreach (var m in materials)
            if (m.rt != null) Destroy(m.rt.gameObject);
        materials.Clear();

        if (hasNewMaterials && !mixer.IsEmpty)
        {
            shownColor = mixer.CurrentColor;
            shownScale = TargetScale();
        }
        ApplyPool();

        if (pestle != null)
        {
            pestle.anchoredPosition = pestleRestPos;
            pestle.localRotation = pestleRestRot;
        }
        SetButtonsInteractable(true);
    }

    // ───────── 共通 ─────────

    private float GetSpawnSize(Sprite sprite) =>
        normalizeMaterialSize ? SpriteVisibleSize.GetFrameSize(sprite, materialSize) : materialSize;

    private float TargetScale() =>
        mixer.IsEmpty ? 0f : Mathf.Lerp(0.35f, 1f, Mathf.Sqrt(Mathf.Clamp01(mixer.TotalAmount / fullAmount)));

    private void ApplyPool()
    {
        if (mixedPaint == null) return;
        mixedPaint.localScale = Vector3.one * shownScale;
        if (mixedPaintImage != null && shownScale > 0.001f) mixedPaintImage.color = shownColor;
    }

    private void ClearMaterials()
    {
        foreach (var m in materials)
            if (m.rt != null) Destroy(m.rt.gameObject);
        materials.Clear();
        if (mixer.IsEmpty) shownScale = 0f;
        ApplyPool();
    }

    private void SetButtonsInteractable(bool value)
    {
        if (buttons == null) return;
        foreach (var b in buttons)
            if (b != null) b.Interactable = value && inputEnabled;
    }

    private static float Smooth(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }

    /// <summary>from の座標 p を、to の anchoredPosition の座標に変換する</summary>
    private static Vector2 ToLocal(RectTransform from, RectTransform to, Vector2 p)
    {
        if (from == null || to == null) return p;
        Vector3 world = from.TransformPoint(p);
        Vector2 local = to.InverseTransformPoint(world);
        // anchoredPosition はアンカー（中央）基準なので、中央アンカー前提でそのまま使える
        return local;
    }
}

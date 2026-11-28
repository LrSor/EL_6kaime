using System.Text;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>
/// 混色UIのボタン・登録一覧・調整用表示を担当する（PaintMixerUI.prefab のルートに付いている）。
/// すり鉢の中の演出は PaintMixAnimator が担当。
/// UIそのものは Canvas に置いてあるので、Scene ビューでもそのまま見える・動かせる。
///
/// 【タイマー・進行担当の人へ】このコンポーネントが窓口です。
///   ForceRegister()        … 時間切れのときに呼ぶ。今の色を登録して、すり鉢を空にする
///   TryForceRegister()     … 同じ。登録されたかどうかを bool で返す
///   SetInputEnabled(bool)  … ラウンドの合間など、操作させたくない間は false
///   onRegistered           … 色が登録されたら呼ばれる（引数は登録された色）
///   IsBusy                 … 混ぜる演出の途中なら true
/// </summary>
public class PaintMixerView : MonoBehaviour
{
    [SerializeField] private PaintMixer mixer;

    [Tooltip("すり鉢の演出。混ぜている間は登録できないようにする")]
    [SerializeField] private PaintMixAnimator mixAnimator;

    [Header("ボタン")]
    [SerializeField] private Button registerButton;
    [SerializeField] private Button resetButton;

    [Header("登録した色の一覧（いらなければ空でOK）")]
    [SerializeField] private Transform swatchContainer;
    [Tooltip("一覧に並べるすり鉢の画像")]
    [SerializeField] private Sprite swatchBowlSprite;
    [Tooltip("すり鉢の中の絵の具の画像")]
    [SerializeField] private Sprite swatchPaintSprite;
    [SerializeField] private float swatchSize = 80f;
    [Tooltip("すり鉢の大きさに対する、中の絵の具の大きさ")]
    [SerializeField] private float swatchPaintScale = 0.78f;
    [Tooltip("中の絵の具の位置のずれ（すり鉢の大きさに対する割合）")]
    [SerializeField] private Vector2 swatchPaintOffset = new Vector2(0.016f, -0.005f);

    public enum WhenEmpty
    {
        [InspectorName("指定した色を登録する")] RegisterEmptyColor,
        [InspectorName("登録しない")] DoNothing,
    }

    [Header("時間切れ（ForceRegister）")]
    [Tooltip("何も入れずに時間切れになったときの扱い")]
    [SerializeField] private WhenEmpty whenEmpty = WhenEmpty.RegisterEmptyColor;
    [Tooltip("何も入れずに時間切れになったときに登録する色")]
    [SerializeField] private Color emptyColor = Color.white;

    [Header("イベント")]
    [Tooltip("色が登録されたら呼ばれる（「登録」ボタン・時間切れのどちらでも）")]
    public UnityEvent<Color> onRegistered = new UnityEvent<Color>();

    [Header("調整用表示（いらなければ空でOK）")]
    [SerializeField] private Text debugText;

    private static readonly string[] PaintNames = { "ブラック", "シアン", "マゼンタ", "イエロー", "ホワイト" };

    private bool inputEnabled = true;

    /// <summary>操作できる状態か</summary>
    public bool InputEnabled => inputEnabled;

    /// <summary>混ぜる演出の途中なら true</summary>
    public bool IsBusy => mixAnimator != null && mixAnimator.IsStirring;

    // ───────── 外から呼ぶ用 ─────────

    /// <summary>
    /// 時間切れのときに呼ぶ。投入中・混ぜている途中でもすぐに打ち切って、今の色を登録する。
    /// 登録後、すり鉢は空になる。
    /// 戻り値なしなので、インスペクターのイベント欄（UnityEvent / ボタンの OnClick）からも選べる。
    /// </summary>
    public void ForceRegister() => TryForceRegister();

    /// <summary>
    /// ForceRegister と同じ。登録されたら true（何も入っておらず「登録しない」設定なら false）。
    /// </summary>
    public bool TryForceRegister()
    {
        if (!ResolveMixer()) return false;
        if (mixAnimator != null) mixAnimator.FinishImmediately();

        if (!mixer.IsEmpty)
        {
            mixer.RegisterCurrentColor();
            return true;
        }
        if (whenEmpty == WhenEmpty.RegisterEmptyColor)
        {
            mixer.RegisterColor(emptyColor);
            return true;
        }
        return false;
    }

    /// <summary>操作できるかどうかを切り替える（ラウンドの合間や結果表示中は false）</summary>
    public void SetInputEnabled(bool enabled)
    {
        inputEnabled = enabled;
        if (mixAnimator != null) mixAnimator.InputEnabled = enabled;
        UpdateButtons();
    }

    /// <summary>すり鉢を空にする（登録はしない）</summary>
    public void ResetMix()
    {
        if (!ResolveMixer()) return;
        if (mixAnimator != null) mixAnimator.FinishImmediately();
        mixer.ResetMix();
    }

    private bool ResolveMixer()
    {
        if (mixer == null) mixer = GetComponent<PaintMixer>();
        return mixer != null;
    }

    private void Start()
    {
        if (!ResolveMixer())
        {
            Debug.LogError("[PaintMixerView] PaintMixer が見つかりません。PaintMixerUI.prefab を使ってください", this);
            enabled = false;
            return;
        }
        EnsureEventSystem();
        FixMissingFonts();

        mixer.onMixChanged.AddListener(OnMixChanged);
        mixer.onColorRegistered.AddListener(AddSwatch);
        mixer.onColorRegistered.AddListener(NotifyRegistered);
        if (registerButton != null) registerButton.onClick.AddListener(() => mixer.RegisterCurrentColor());
        if (resetButton != null) resetButton.onClick.AddListener(ResetMix);

        OnMixChanged(mixer.CurrentColor);
    }

    private void OnDestroy()
    {
        if (mixer == null) return;
        mixer.onMixChanged.RemoveListener(OnMixChanged);
        mixer.onColorRegistered.RemoveListener(AddSwatch);
        mixer.onColorRegistered.RemoveListener(NotifyRegistered);
    }

    private void NotifyRegistered(MixedColorEntry entry) => onRegistered.Invoke(entry.rgb);

    private void Update() => UpdateButtons();

    private void UpdateButtons()
    {
        if (mixer == null) return;
        bool canUse = inputEnabled && !IsBusy;
        if (registerButton != null) registerButton.interactable = canUse && !mixer.IsEmpty;
        if (resetButton != null) resetButton.interactable = canUse;
    }

    private void OnMixChanged(Color color)
    {
        if (debugText == null) return;
        var sb = new StringBuilder();
        if (mixer.IsEmpty)
        {
            sb.AppendLine("（からっぽ）");
        }
        else
        {
            Color32 c = color;
            sb.AppendLine($"RGB({c.r}, {c.g}, {c.b})");
        }
        for (int i = 0; i < PaintMixer.PaintCount; i++)
            sb.AppendLine($"{PaintNames[i]}：{mixer.GetRatio((PaintMixer.Paint)i) * 100f:0.0}%");
        sb.Append($"合計量：{mixer.TotalAmount:0.00}");
        debugText.text = sb.ToString();
    }

    private void AddSwatch(MixedColorEntry entry)
    {
        Debug.Log($"[PaintMixer] 登録 {entry}");
        if (swatchContainer == null) return;

        // 小さいすり鉢（土台）
        var go = new GameObject($"Swatch_{mixer.RegisteredColors.Count}", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        go.transform.SetParent(swatchContainer, false);
        var bowl = go.GetComponent<Image>();
        bowl.sprite = swatchBowlSprite;
        bowl.preserveAspect = true;
        bowl.raycastTarget = false;
        var le = go.GetComponent<LayoutElement>();
        le.preferredWidth = swatchSize;
        le.preferredHeight = swatchSize;

        // 中に入っている絵の具
        var paintGO = new GameObject("Paint", typeof(RectTransform), typeof(Image));
        var prt = (RectTransform)paintGO.transform;
        prt.SetParent(go.transform, false);
        prt.sizeDelta = Vector2.one * swatchSize * swatchPaintScale;
        prt.anchoredPosition = swatchPaintOffset * swatchSize;
        var paint = paintGO.GetComponent<Image>();
        paint.sprite = swatchPaintSprite;
        paint.color = entry.rgb;
        paint.raycastTarget = false;
    }

    private static void EnsureEventSystem()
    {
        if (FindAnyObjectByType<EventSystem>() != null) return;
        // このプロジェクトは新しい Input System のみなので InputSystemUIInputModule を使う
        var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        es.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
    }

    private void FixMissingFonts()
    {
        Font font = null;
        foreach (var t in GetComponentsInChildren<Text>(true))
        {
            if (t.font != null) continue;
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.font = font;
        }
    }
}

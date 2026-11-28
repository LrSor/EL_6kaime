using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// しずく（色ボタン）に付ける。押している間だけ、指定した色を加え続ける。
/// 素材を投げ込む演出は PaintMixAnimator が担当。
/// シーンに EventSystem が必要。
/// </summary>
public class PaintHoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    [SerializeField] private PaintMixer mixer;
    [SerializeField] private PaintMixer.Paint paint;

    [Tooltip("1秒あたりに加わる量")]
    [SerializeField] private float baseRate = 1f;

    [Tooltip("長押しが続くほど速く出る（1なら一定速度）")]
    [SerializeField] private float accelerationPerSecond = 1.5f;

    [Tooltip("押している間の大きさ（押した感じを出す）")]
    [SerializeField] private float pressedScale = 0.92f;

    [Header("見た目")]
    [Tooltip("原色で塗る部分（ひし形など）。PaintMixer の原色に自動で合わせる")]
    [SerializeField] private Graphic[] colorTargets;

    [Tooltip("しずくの形の Image。透明な部分を押しても反応しないようにする")]
    [SerializeField] private Image hitShape;

    private bool isHolding;
    private float holdTime;
    private Vector3 defaultScale = Vector3.one;

    public bool IsHolding => isHolding;

    /// <summary>false の間は押しても反応しない（混ぜている最中など）</summary>
    public bool Interactable
    {
        get => interactable;
        set { interactable = value; if (!value && isHolding) SetHolding(false); }
    }
    private bool interactable = true;
    public PaintMixer.Paint PaintType => paint;

    /// <summary>コードから設定する用（インスペクターで設定するなら不要）</summary>
    public void Setup(PaintMixer mixer, PaintMixer.Paint paint, float baseRate = 1f, float accelerationPerSecond = 1.5f)
    {
        this.mixer = mixer;
        this.paint = paint;
        this.baseRate = baseRate;
        this.accelerationPerSecond = accelerationPerSecond;
        RefreshColor();
    }

    private void Awake()
    {
        defaultScale = transform.localScale;
        if (hitShape != null) hitShape.alphaHitTestMinimumThreshold = 0.5f;
        RefreshColor();
    }

    private void OnValidate() => RefreshColor();

    /// <summary>ひし形などを PaintMixer の原色に合わせる（エディターでも反映される）</summary>
    public void RefreshColor()
    {
        if (mixer == null || colorTargets == null) return;
        Color c = mixer.GetPaintColor(paint);
        foreach (var g in colorTargets)
            if (g != null) g.color = c;
    }

    private void SetHolding(bool value)
    {
        isHolding = value;
        holdTime = 0f;
        transform.localScale = value ? defaultScale * pressedScale : defaultScale;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left || !interactable) return;
        SetHolding(true);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (isHolding) SetHolding(false);
    }

    // 押したままボタンの外に出たら止める（好みで消してOK）
    public void OnPointerExit(PointerEventData eventData)
    {
        if (isHolding) SetHolding(false);
    }

    private void OnDisable()
    {
        if (isHolding) SetHolding(false);
    }

    private void Update()
    {
        if (!isHolding || mixer == null) return;

        holdTime += Time.deltaTime;
        float rate = baseRate * Mathf.Pow(accelerationPerSecond, holdTime);
        mixer.AddPaint(paint, rate * Time.deltaTime);
    }
}

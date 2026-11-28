using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// UIボタン（Image など）に付ける。押している間だけ、指定した色を加え続ける。
/// シーンに EventSystem が必要。
/// </summary>
public class PaintHoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    [SerializeField] private PaintMixer mixer;
    [SerializeField] private PaintMixer.Paint paint;

    [Tooltip("1秒あたりに加わる量")]
    [SerializeField] private float baseRate = 1f;

    [Tooltip("長押しが続くほど速く出る（1なら一定速度）")]
    [SerializeField] private float accelerationPerSecond = 1f;

    private bool isHolding;
    private float holdTime;

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;
        isHolding = true;
        holdTime = 0f;
    }

    public void OnPointerUp(PointerEventData eventData) => isHolding = false;

    // 押したままボタンの外に出たら止める（好みで消してOK）
    public void OnPointerExit(PointerEventData eventData) => isHolding = false;

    private void Update()
    {
        if (!isHolding || mixer == null) return;

        holdTime += Time.deltaTime;
        float rate = baseRate * Mathf.Pow(accelerationPerSecond, holdTime);
        mixer.AddPaint(paint, rate * Time.deltaTime);
    }
}

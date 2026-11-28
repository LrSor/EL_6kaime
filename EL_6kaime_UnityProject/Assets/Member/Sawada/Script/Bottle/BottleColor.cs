using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// ボトルの表示色を、色を計算する外部の処理へ渡す。
[DisallowMultipleComponent]
[RequireComponent(typeof(Button), typeof(Image))]
public class BottleColor : MonoBehaviour
{
    [Tooltip("送信する色は、この画像のＣｏｌｏｒで設定します。")]
    [SerializeField] private Image m_bottleImage;
    [Tooltip("外部の色処理を登録します。結果はＳａｕｃｅｒＣｏｌｏｒのＳｅｔＣｏｌｏｒへ返してください。")]
    [SerializeField] private UnityEvent<Color> m_onColorSelected = new UnityEvent<Color>();

    // 外部スクリプトからも、色を受け取る関数を登録できる。
    public UnityEvent<Color> OnColorSelected => m_onColorSelected;

    private void Reset() => m_bottleImage = GetComponent<Image>();

    private void Awake()
    {
        if (m_bottleImage == null) m_bottleImage = GetComponent<Image>();
    }

    public Color GetColor()
    {
        if (m_bottleImage == null) m_bottleImage = GetComponent<Image>();
        return m_bottleImage.color;
    }

    // ボタンのクリックから呼び出し、計算前の色だけを送る。
    public void SendColor()
    {
        if (!isActiveAndEnabled) return;
        m_onColorSelected.Invoke(GetColor());
    }
}

using UnityEngine;
using UnityEngine.UI;

// 外部の処理で計算された色を受け取り、皿の表示へ反映する。
[DisallowMultipleComponent]
[RequireComponent(typeof(Image))]
public class SaucerColor : MonoBehaviour
{
    [SerializeField] private Image m_saucerImage;

    private void Reset() => m_saucerImage = GetComponent<Image>();

    private void Awake()
    {
        if (m_saucerImage == null) m_saucerImage = GetComponent<Image>();
    }

    // 外部スクリプトは、計算結果の色をこの関数へ渡す。
    public void SetColor(Color color)
    {
        if (m_saucerImage == null) m_saucerImage = GetComponent<Image>();
        m_saucerImage.color = color;
    }
}

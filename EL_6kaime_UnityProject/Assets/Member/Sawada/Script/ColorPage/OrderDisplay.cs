using UnityEngine;
using UnityEngine.UI;

// 外部から指定された色を、注文の色見本へ反映する。
[DisallowMultipleComponent]
public class OrderDisplay : MonoBehaviour
{
    [SerializeField] private Image m_orderColor;

    public void SetColor(Color color)
    {
        if (m_orderColor == null)
        {
            Debug.LogWarning("色を表示するＯｒｄｅｒＣｏｌｏｒを設定してください。", this);
            return;
        }
        m_orderColor.color = color;
    }
}

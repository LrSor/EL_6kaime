using UnityEngine;
using UnityEngine.UI;

// 外部から指定された色を、注文の色見本へ反映する。
[DisallowMultipleComponent]
public class OrderDisplay : MonoBehaviour
{
    [SerializeField] private GameDisplay _gameDisplay;
    [SerializeField] private PaintMixer _paintMixer;

    [SerializeField] private Image m_orderColor;

    [SerializeField] private Color[] _colors;

    public void SetColor(Color color)
    {
        if (m_orderColor == null)
        {
            Debug.LogWarning("色を表示するＯｒｄｅｒＣｏｌｏｒを設定してください。", this);
            return;
        }
        m_orderColor.color = color;
    }

    public void SetColor(int index)
    {
        // 
        m_orderColor.color = _colors[index];
    }

    private void Update()
    {
        Color currentColor = _paintMixer.CurrentColor;
        Color seikaiColor = m_orderColor.color;

        float per = SingleColorAccuracyCalculator.CalculateAccuracy(seikaiColor, currentColor);

        _gameDisplay.SetSaido(per);
    }


}

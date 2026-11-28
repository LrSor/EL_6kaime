using System;
using System.Globalization;
using TMPro;
using UnityEngine;

// 外部から受け取った数値を文字へ変換して表示する。値の計算は行わない。
[DisallowMultipleComponent]
public class GameDisplay : MonoBehaviour
{
    [Header("時間の表示")]
    [SerializeField] private TMP_Text m_timeText;
    [Tooltip("数値の表示形式。例：００．００で小数２桁、Ｇで受け取った数値を表示")]
    [SerializeField] private string m_timeFormat = "00.00";
    [SerializeField] private string m_timeSuffix = "s";
    [Header("彩度の表示")]
    [SerializeField] private TMP_Text m_saidoText;
    [SerializeField] private string m_saidoFormat = "0.##";
    [SerializeField] private string m_saidoSuffix = "%";

    // 小数の数値を受け取る。自動計測や自動更新は行わない。
    public void SetTime(float value)
    {
        if (!IsValidNumber(value)) return;
        SetNumber(m_timeText, value, m_timeFormat, m_timeSuffix);
    }

    // 整数のイベントからも直接呼び出せるようにする。
    public void SetTime(int value) => SetNumber(m_timeText, value, m_timeFormat, m_timeSuffix);

    public void SetSaido(float value)
    {
        if (!IsValidNumber(value)) return;
        SetNumber(m_saidoText, value, m_saidoFormat, m_saidoSuffix);
    }

    public void SetSaido(int value) => SetNumber(m_saidoText, value, m_saidoFormat, m_saidoSuffix);

    private bool IsValidNumber(float value)
    {
        if (!float.IsNaN(value) && !float.IsInfinity(value)) return true;
        Debug.LogWarning("表示する値には有限の数値を指定してください。", this);
        return false;
    }

    private void SetNumber(TMP_Text text, IFormattable value, string format, string suffix)
    {
        if (text == null)
        {
            Debug.LogWarning("数値を表示するテキストを設定してください。", this);
            return;
        }
        try
        {
            text.text = value.ToString(format, CultureInfo.InvariantCulture) + suffix;
        }
        catch (FormatException)
        {
            Debug.LogWarning("数値の表示形式を確認してください。受け取った数値をそのまま表示します。", this);
            text.text = value.ToString(null, CultureInfo.InvariantCulture) + suffix;
        }
    }
}

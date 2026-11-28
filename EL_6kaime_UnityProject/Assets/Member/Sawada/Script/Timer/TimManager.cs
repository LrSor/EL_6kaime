using System;
using System.Globalization;
using TMPro;
using UnityEngine;

// ゲームの経過時間を計測し、タイマーの文字表示を更新する。
[DisallowMultipleComponent]
public class TimManager : MonoBehaviour
{
    [Header("時間表示")]
    [SerializeField] private TMP_Text m_timerText;
    [Min(0f)] [SerializeField] private float m_initialTime;
    [Tooltip("有効にすると、ゲームを一時停止している間も時間を進めます。")]
    [SerializeField] private bool m_useUnscaledTime;

    private double m_elapsedTime;
    private bool m_isRunning;
    private double m_lastDisplayedTime = -1d;
    public float ElapsedTime => (float)m_elapsedTime;
    public bool IsRunning => m_isRunning;

    private void Awake()
    {
        ResetTimer();
        if (m_timerText == null)
            Debug.LogError("タイマーに表示するテキストを設定してください。", this);
    }

    private void Update()
    {
        if (!m_isRunning) return;
        m_elapsedTime += m_useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
        UpdateDisplay();
    }

    // ゲーム開始時に呼び出す。一時停止後は現在の時間から再開する。
    public void StartTimer()
    {
        m_isRunning = true;
        UpdateDisplay();
    }

    public void PauseTimer() => m_isRunning = false;

    // 初期時間へ戻し、再び開始されるまで停止する。
    public void ResetTimer()
    {
        m_isRunning = false;
        SetTime(m_initialTime);
    }

    public void RestartTimer()
    {
        ResetTimer();
        StartTimer();
    }

    public void SetTime(float seconds)
    {
        if (float.IsNaN(seconds) || float.IsInfinity(seconds))
        {
            Debug.LogWarning("タイマーの時間には有限の秒数を指定してください。", this);
            return;
        }
        m_elapsedTime = Math.Max(0d, seconds);
        m_lastDisplayedTime = -1d;
        UpdateDisplay();
    }

    private void UpdateDisplay()
    {
        if (m_timerText == null) return;
        // 表示する百分の一秒が変わったときだけ、文字列を更新する。
        double displayedTime = Math.Floor(m_elapsedTime * 100d);
        if (displayedTime == m_lastDisplayedTime) return;
        m_lastDisplayedTime = displayedTime;
        m_timerText.text = (displayedTime / 100d).ToString("00.00", CultureInfo.InvariantCulture) + "s";
    }

    private void OnDisable() => PauseTimer();
}

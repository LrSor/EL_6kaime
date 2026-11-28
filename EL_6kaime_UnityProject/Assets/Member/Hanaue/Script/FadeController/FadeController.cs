using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class FadeController : MonoBehaviour
{
    [SerializeField] private Image _fadeImage;

    [Header("Settings")]
    [SerializeField, Min(0.0f)] private float _fadeInDuration = 1.0f;
    [SerializeField, Min(0.0f)] private float _fadeOutDuration = 1.0f;

    private Coroutine _fadeCoroutine;
    private bool _isFading;

    [SerializeField] private string _nextSceneName;


    public bool IsFading => _isFading;

    // ==================================================
    // ----- 初期化 -----
    // ==================================================
    private void Awake()
    {
        SetAlpha(1.0f);
    }

    // ==================================================
    // ----- フェード開始 -----
    // ==================================================
    public void FadeIn()
    {
        StartFade(0.0f, _fadeInDuration);
    }

    public void FadeOut()
    {
        StartFade(1.0f, _fadeOutDuration);
    }

    private void StartFade(float targetAlpha, float duration)
    {
        if (_fadeCoroutine != null)
        {
            StopCoroutine(_fadeCoroutine);
            _fadeCoroutine = null;
        }

        if (duration <= 0.0f)
        {
            SetAlpha(targetAlpha);
            _isFading = false;
            return;
        }

        _isFading = true;
        _fadeCoroutine = StartCoroutine(FadeRoutine(targetAlpha, duration));
    }

    // ==================================================
    // ----- フェード処理 -----
    // ==================================================
    private IEnumerator FadeRoutine(float targetAlpha, float duration)
    {
        float startAlpha = _fadeImage.color.a;
        float elapsedTime = 0.0f;

        while (elapsedTime < duration)
        {
            elapsedTime += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(elapsedTime / duration);
            float alpha = Mathf.Lerp(startAlpha, targetAlpha, t);

            SetAlpha(alpha);

            yield return null;
        }

        SetAlpha(targetAlpha);

        _isFading = false;
        _fadeCoroutine = null;
    }

    // ==================================================
    // ----- アルファ値設定 -----
    // ==================================================
    public void SetAlpha(float alpha)
    {
        Color color = _fadeImage.color;
        color.a = Mathf.Clamp01(alpha);

        _fadeImage.color = color;
        _fadeImage.raycastTarget = color.a > 0.0f;
    }

    public void FadeOutWithChangeScene()
    {
        StartFade(1.0f, _fadeOutDuration, true);
    }
    private void StartFade(float targetAlpha, float duration, bool changeScene = false)
    {
        if (_fadeCoroutine != null)
        {
            StopCoroutine(_fadeCoroutine);
            _fadeCoroutine = null;
        }

        if (duration <= 0.0f)
        {
            SetAlpha(targetAlpha);
            _isFading = false;

            if (changeScene)
            {
                SceneManager.LoadScene(_nextSceneName);
            }

            return;
        }

        _isFading = true;
        _fadeCoroutine = StartCoroutine(FadeRoutine(targetAlpha, duration, changeScene));
    }
    private IEnumerator FadeRoutine(float targetAlpha, float duration, bool changeScene)
    {
        float startAlpha = _fadeImage.color.a;
        float elapsedTime = 0.0f;

        while (elapsedTime < duration)
        {
            elapsedTime += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(elapsedTime / duration);
            float alpha = Mathf.Lerp(startAlpha, targetAlpha, t);

            SetAlpha(alpha);

            yield return null;
        }

        SetAlpha(targetAlpha);

        _isFading = false;
        _fadeCoroutine = null;

        if (changeScene)
        {
            SceneManager.LoadScene(_nextSceneName);
        }
    }
}
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public class Image_Slide : MonoBehaviour
{
    [Header("Slide Settings")]
    [SerializeField] private float _slideInDistance = 2000.0f;
    [SerializeField] private float _slideOutDistance = 2000.0f;

    [SerializeField, Min(0.0f)] private float _slideInDuration = 0.3f;
    [SerializeField, Min(0.0f)] private float _stayDuration = 0.6f;
    [SerializeField, Min(0.0f)] private float _slideOutDuration = 0.3f;

    [Header("Animation Curves")]
    [SerializeField] private AnimationCurve _slideInCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
    [SerializeField] private AnimationCurve _slideOutCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);

    private RectTransform _rectTransform;
    private Image _image;

    private Vector2 _basePosition;
    private Coroutine _slideCoroutine;

    private bool _isPlaying;

    public bool IsPlaying => _isPlaying;
    public float TotalDuration => _slideInDuration + _stayDuration + _slideOutDuration;

    // ==================================================
    // ----- 初期化 -----
    // ==================================================
    private void Awake()
    {
        _rectTransform = GetComponent<RectTransform>();
        _image = GetComponent<Image>();

        _basePosition = _rectTransform.anchoredPosition;

        _image.enabled = false;
        _image.raycastTarget = false;
    }

    // ==================================================
    // ----- 再生・停止 -----
    // ==================================================
    public void Play()
    {
        Stop();

        _rectTransform.anchoredPosition = _basePosition + Vector2.right * _slideInDistance;
        _image.enabled = true;

        _isPlaying = true;
        _slideCoroutine = StartCoroutine(SlideRoutine());
    }

    public void Stop()
    {
        if (_slideCoroutine != null)
        {
            StopCoroutine(_slideCoroutine);
            _slideCoroutine = null;
        }

        _isPlaying = false;

        _rectTransform.anchoredPosition = _basePosition;
        _image.enabled = false;
    }

    // ==================================================
    // ----- スライド演出 -----
    // ==================================================
    private IEnumerator SlideRoutine()
    {
        Vector2 startPosition = _basePosition + Vector2.right * _slideInDistance;
        Vector2 endPosition = _basePosition + Vector2.left * _slideOutDistance;

        // スライドイン
        yield return MoveRoutine(startPosition, _basePosition, _slideInDuration, _slideInCurve);

        // 待機
        if (_stayDuration > 0.0f)
        {
            yield return new WaitForSecondsRealtime(_stayDuration);
        }

        // スライドアウト
        yield return MoveRoutine(_basePosition, endPosition, _slideOutDuration, _slideOutCurve);

        // 終了処理
        _image.enabled = false;
        _rectTransform.anchoredPosition = _basePosition;

        _isPlaying = false;
        _slideCoroutine = null;
    }

    // ==================================================
    // ----- 移動処理 -----
    // ==================================================
    private IEnumerator MoveRoutine(Vector2 startPosition, Vector2 endPosition, float duration, AnimationCurve curve)
    {
        float elapsedTime = 0.0f;

        while (elapsedTime < duration)
        {
            elapsedTime += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(elapsedTime / duration);
            float rate = curve.Evaluate(t);

            _rectTransform.anchoredPosition = Vector2.LerpUnclamped(startPosition, endPosition, rate);

            yield return null;
        }

        _rectTransform.anchoredPosition = endPosition;
    }

    // ==================================================
    // ----- スプライト変更 -----
    // ==================================================
    public void SetSprite(Sprite sprite)
    {
        _image.sprite = sprite;
    }

    private void OnDisable()
    {
        Stop();
    }
}
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class Explaination_Controller : MonoBehaviour
{
    [Header("FadeController")]
    [SerializeField] private FadeController _fadeController;

    // 説明群
    [Header("説明群（手動参照）")]
    [SerializeField] private Image _imageExplainer;
    [SerializeField] private Image _imageExplainerText;
    [SerializeField] private Image _imageMural;
    [SerializeField] private Image _imageMuralText;

    private int _clickCount = 0;
     
    private void Start()
    {
        _fadeController.FadeIn();

        _clickCount = 0;

        // 最初は隠す
        _imageExplainer.gameObject.SetActive(true);
        _imageExplainerText.gameObject.SetActive(true);
        _imageMural.gameObject.SetActive(false);
        _imageMuralText.gameObject.SetActive(false);
    }

    private void Update()
    {
        // 右クリック検出
        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            _clickCount++;

            if (_clickCount == 1) // First Click
            {
                // 隠す
                _imageExplainer.gameObject.SetActive(false);
                _imageExplainerText.gameObject.SetActive(false);

                // 映す
                _imageMural.gameObject.SetActive(true);
                _imageMuralText.gameObject.SetActive(true);
            }
            else if (_clickCount == 2) // Second Click
            {
                _fadeController.FadeOut();
            }
        }

        // シーン遷移
        if (_clickCount > 1 && !_fadeController.IsFading)
        {
            // シーン遷移
            Debug.Log("[Debug] Go LevelScene!");
            _fadeController.FadeOutWithChangeScene();
        }
    }



}

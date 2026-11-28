using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Ashikaga.Title
{
    /// <summary>
    /// タイトルの Start / Exit ボタンの処理。
    /// Start 先のシーンは Inspector の「Start Scene」にシーンアセットをドラッグして設定する。
    /// ※ 遷移先シーンは File > Build Profiles（Build Settings）のシーンリストにも登録すること。
    /// </summary>
    public class TitleMenu : MonoBehaviour
    {
#if UNITY_EDITOR
        [Tooltip("Start を押したときに読み込むシーン。ここにシーンアセットをドラッグしてください。")]
        [SerializeField] private SceneAsset startScene;
#endif

        [Tooltip("実際に読み込むシーン名。Start Scene を設定すると自動で入る（直接入力も可）。")]
        [SerializeField] private string startSceneName = "";

        [SerializeField] private Button startButton;
        [SerializeField] private Button exitButton;

        private bool _isTransitioning;

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (startScene != null)
            {
                startSceneName = startScene.name;
            }
        }
#endif

        private void Awake()
        {
            if (startButton != null) startButton.onClick.AddListener(OnClickStart);
            if (exitButton != null) exitButton.onClick.AddListener(OnClickExit);
        }

        private void OnDestroy()
        {
            if (startButton != null) startButton.onClick.RemoveListener(OnClickStart);
            if (exitButton != null) exitButton.onClick.RemoveListener(OnClickExit);
        }

        public void OnClickStart()
        {
            if (_isTransitioning) return;

            if (string.IsNullOrEmpty(startSceneName))
            {
                Debug.LogWarning($"[{nameof(TitleMenu)}] Start 先のシーンが設定されていません。Inspector の Start Scene を設定してください。", this);
                return;
            }

            if (!Application.CanStreamedLevelBeLoaded(startSceneName))
            {
                Debug.LogError($"[{nameof(TitleMenu)}] シーン「{startSceneName}」を読み込めません。Build Profiles（Build Settings）のシーンリストに追加してください。", this);
                return;
            }

            _isTransitioning = true;
            SetButtonsInteractable(false);
            SceneManager.LoadScene(startSceneName);
        }

        public void OnClickExit()
        {
            if (_isTransitioning) return;
            _isTransitioning = true;
            SetButtonsInteractable(false);

#if UNITY_EDITOR
            EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void SetButtonsInteractable(bool interactable)
        {
            if (startButton != null) startButton.interactable = interactable;
            if (exitButton != null) exitButton.interactable = interactable;
        }
    }
}

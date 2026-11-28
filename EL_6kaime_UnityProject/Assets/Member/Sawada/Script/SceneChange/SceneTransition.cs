using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

// タイトルの背景とＵＩを画像の右端まで隠し、背後のゲームを見せる。
[DisallowMultipleComponent]
[RequireComponent(typeof(StateMachine))]
public class SceneTransition : MonoBehaviour
{
    [Header("遷移先")]
    [SerializeField] private string m_gameScenePath = "Assets/Member/Sawada/Scene/Game_Sawada.unity";
    [Header("表示")]
    [SerializeField] private RectTransform m_image;
    [SerializeField] private Camera m_titleCamera;
    [SerializeField] private Button m_startButton;
    [Header("移動速度")]
    [Tooltip("１秒あたりに左へ動く距離。加速・減速なしの等速移動です。")]
    [Min(1f)] [SerializeField] private float m_moveSpeed = 900f;

    private static bool m_isPreloading;
    public static bool IsPreloading => m_isPreloading;
    private StateMachine m_stateMachine;
    private RectTransform m_canvasRect;
    private RectTransform m_maskRect;
    private RectMask2D m_titleMask;
    private RectTransform m_contentRect;
    private Scene m_titleScene;
    private Scene m_gameScene;
    private float m_imageX;
    private bool m_ready;
    private readonly List<Behaviour> m_titleBehaviours = new();
    private readonly List<EventSystem> m_gameEventSystems = new();

    private void Awake()
    {
        m_stateMachine = GetComponent<StateMachine>();
        m_titleScene = gameObject.scene;
        if (m_image == null || m_titleCamera == null || m_image.parent != transform)
        {
            Debug.LogError("同じキャンバス直下の画像と、タイトルのカメラを指定してください。", this);
            m_stateMachine.enabled = false;
            enabled = false;
            return;
        }

        m_canvasRect = (RectTransform)transform;
        GetComponent<Canvas>().sortingOrder = 100;
        // Ａｗａｋｅではキャンバスの実寸が未確定のため、表示の初期化は行わない。
        if (m_startButton != null) m_startButton.interactable = false;
    }

    private void CreateTitleMask()
    {
        List<Transform> titleChildren = new();
        foreach (Transform child in transform)
            if (child != m_image) titleChildren.Add(child);

        GameObject mask = new GameObject("TitleMask", typeof(RectTransform), typeof(RectMask2D));
        m_maskRect = (RectTransform)mask.transform;
        m_titleMask = mask.GetComponent<RectMask2D>();
        // 開始前は切り取らず、タイトル全体とボタンを必ず表示する。
        m_titleMask.enabled = false;
        m_maskRect.SetParent(transform, false);
        m_maskRect.anchorMin = new Vector2(0f, 0f);
        m_maskRect.anchorMax = new Vector2(0f, 1f);
        m_maskRect.pivot = new Vector2(0f, 0.5f);
        m_maskRect.anchoredPosition = Vector2.zero;
        m_maskRect.sizeDelta = new Vector2(m_canvasRect.rect.width, 0f);

        GameObject content = new GameObject("TitleContent", typeof(RectTransform));
        m_contentRect = (RectTransform)content.transform;
        m_contentRect.SetParent(m_maskRect, false);
        m_contentRect.anchorMin = new Vector2(0f, 0f);
        m_contentRect.anchorMax = new Vector2(0f, 1f);
        m_contentRect.pivot = new Vector2(0f, 0.5f);
        m_contentRect.anchoredPosition = Vector2.zero;
        m_contentRect.sizeDelta = new Vector2(m_canvasRect.rect.width, 0f);

        // 現在のタイトルは単色背景のため、同じ色のＵＩで覆う。
        GameObject background = new GameObject("TitleBackground", typeof(RectTransform), typeof(Image));
        background.transform.SetParent(m_contentRect, false);
        RectTransform backgroundRect = (RectTransform)background.transform;
        backgroundRect.anchorMin = Vector2.zero;
        backgroundRect.anchorMax = Vector2.one;
        backgroundRect.sizeDelta = Vector2.zero;
        backgroundRect.anchoredPosition = Vector2.zero;
        Image backgroundImage = background.GetComponent<Image>();
        Color color = m_titleCamera.backgroundColor;
        color.a = 1f;
        backgroundImage.color = color;
        backgroundImage.raycastTarget = false;

        // 幅が変わるマスクと、幅を保つコンテンツを分けてＵＩの伸縮を防ぐ。
        foreach (Transform child in titleChildren)
        {
            RectTransform childRect = child as RectTransform;
            Vector2 anchoredPosition = childRect != null ? childRect.anchoredPosition : Vector2.zero;
            child.SetParent(m_contentRect, false);
            if (childRect != null) childRect.anchoredPosition = anchoredPosition;
        }
        m_image.SetAsLastSibling();
        m_image.GetComponent<Image>().raycastTarget = false;
    }

    public IEnumerator LoadGame()
    {
        // ＣａｎｖａｓＳｃａｌｅｒなどの初期化と最初のレイアウト更新を待つ。
        yield return null;
        Canvas.ForceUpdateCanvases();
        while (m_canvasRect.rect.width <= 0f || m_canvasRect.rect.height <= 0f)
        {
            yield return null;
            Canvas.ForceUpdateCanvases();
        }

        // 開始前はタイトルの親やマスクを変更せず、画像だけを画面の右外へ置く。
        m_image.anchorMin = m_image.anchorMax = new Vector2(1f, 0.5f);
        Vector2 imagePosition = m_image.anchoredPosition;
        imagePosition.x = -m_image.rect.xMin;
        m_image.anchoredPosition = imagePosition;

        if (SceneManager.GetSceneByPath(m_gameScenePath).isLoaded)
        {
            Debug.LogError("遷移先はすでに開いています。タイトルだけを開いて再生してください。", this);
            ReturnToTitle();
            yield break;
        }

        m_isPreloading = true;
        AsyncOperation loading = BeginLoad();
        if (loading == null)
        {
            ReturnToTitle();
            yield break;
        }

        // 音声リスナーと照明の重複を防ぐ。タイトルのボタン操作は継続する。
        foreach (GameObject root in m_titleScene.GetRootGameObjects())
        {
            foreach (AudioListener listener in root.GetComponentsInChildren<AudioListener>(true))
                SuspendTitleBehaviour(listener);
            foreach (Light light in root.GetComponentsInChildren<Light>(true))
                SuspendTitleBehaviour(light);
        }

        yield return loading;
        m_gameScene = SceneManager.GetSceneByPath(m_gameScenePath);
        if (!m_gameScene.IsValid() || !m_gameScene.isLoaded)
        {
            ReturnToTitle();
            Debug.LogError("ゲームシーンを読み込めませんでした。", this);
            yield break;
        }

        foreach (GameObject root in m_gameScene.GetRootGameObjects())
        {
            foreach (EventSystem system in root.GetComponentsInChildren<EventSystem>(true))
            {
                if (!system.enabled) continue;
                m_gameEventSystems.Add(system);
                system.enabled = false;
            }
        }

        // 読み込み先の初期化が済んでから、自動で等速移動を開始する。
        yield return null;
        m_ready = true;
        BeginTransition();
    }

    // 読み込みに失敗してもタイトルのまま再操作できるようにする。
    private void ReturnToTitle()
    {
        m_isPreloading = false;
        foreach (Behaviour behaviour in m_titleBehaviours)
            if (behaviour != null) behaviour.enabled = true;
        m_titleBehaviours.Clear();
        m_stateMachine.ChangeState<TitleState>();
    }

    private AsyncOperation BeginLoad()
    {
        try
        {
#if UNITY_EDITOR
            // 共有のビルド設定を変更せず、エディターで再生できるようにする。
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(m_gameScenePath) == null)
                throw new InvalidOperationException("遷移先のシーンが見つかりません。");
            return EditorSceneManager.LoadSceneAsyncInPlayMode(m_gameScenePath,
                new LoadSceneParameters(LoadSceneMode.Additive));
#else
            if (!Application.CanStreamedLevelBeLoaded(m_gameScenePath))
                throw new InvalidOperationException("遷移先をビルドのシーン一覧に登録してください。");
            return SceneManager.LoadSceneAsync(m_gameScenePath, LoadSceneMode.Additive);
#endif
        }
        catch (Exception exception)
        {
            Debug.LogError($"ゲームの先読みに失敗しました。{exception.Message}", this);
            return null;
        }
    }

    private void SuspendTitleBehaviour(Behaviour behaviour)
    {
        if (behaviour == null || !behaviour.enabled) return;
        m_titleBehaviours.Add(behaviour);
        behaviour.enabled = false;
    }

    public void PrepareTitle()
    {
        m_ready = false;
        if (m_startButton != null) m_startButton.interactable = true;
    }

    // 待機中の開始操作でだけ読み込む。読み込み中の連打は受け付けない。
    public void StartGame()
    {
        if (!enabled || !m_stateMachine.enabled || !m_stateMachine.IsInState<TitleState>()) return;
        if (m_startButton != null) m_startButton.interactable = false;
        m_stateMachine.ChangeState<LoadState>();
    }

    private void BeginTransition()
    {
        Canvas.ForceUpdateCanvases();
        // 読み込み完了後にマスクを作り、タイトルをその中へ移す。
        CreateTitleMask();
        m_image.anchorMin = m_image.anchorMax = new Vector2(m_canvasRect.pivot.x, 0.5f);
        // 待機中に画面サイズが変わった場合も、現在の右端から始める。
        ResetImagePosition();
        Canvas.ForceUpdateCanvases();
        m_titleMask.enabled = true;

        // 背景を覆った後で描画を切り替え、先読み中の画面の切り替わりを防ぐ。
        foreach (GameObject root in m_gameScene.GetRootGameObjects())
            foreach (GameStartGate gate in root.GetComponentsInChildren<GameStartGate>(true))
                gate.ShowPreview();
        SuspendTitleBehaviour(m_titleCamera);
        if (m_startButton != null) m_startButton.interactable = false;
        m_stateMachine.ChangeState<ImageMoveState>();
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        // エディター本体は閉じず、再生だけを終了する。
        EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    public void MoveImage()
    {
        if (!m_ready) return;
        float leftLimit = m_canvasRect.rect.xMin - m_image.rect.xMax;

        // 毎フレーム「速度×経過時間」だけ進め、到達時にだけ止める。
        m_imageX = Mathf.MoveTowards(m_imageX, leftLimit,
            Mathf.Max(1f, m_moveSpeed) * Time.unscaledDeltaTime);
        UpdateDisplay();

        // 画像の右端まで画面の左側へ抜けてから、ゲームへの切り替えを確定する。
        if (m_imageX <= leftLimit)
        {
            m_ready = false;
            m_stateMachine.ChangeState<SceneChangeState>();
        }
    }

    private void ResetImagePosition()
    {
        m_imageX = m_canvasRect.rect.xMax - m_image.rect.xMin;
        UpdateDisplay();
    }

    private void UpdateDisplay()
    {
        Vector2 position = m_image.anchoredPosition;
        position.x = m_imageX;
        m_image.anchoredPosition = position;
        m_contentRect.sizeDelta = new Vector2(m_canvasRect.rect.width, 0f);
        float boundary = m_imageX + m_image.rect.xMax - m_canvasRect.rect.xMin;
        m_maskRect.sizeDelta = new Vector2(Mathf.Clamp(boundary, 0f, m_canvasRect.rect.width), 0f);
    }

    public IEnumerator CompleteTransition()
    {
        if (!SceneManager.SetActiveScene(m_gameScene))
        {
            Debug.LogError("ゲームシーンをアクティブにできませんでした。", this);
            yield break;
        }

        // ゲーム側の入力を有効にする直前に、タイトル側の入力を止める。
        foreach (GameObject root in m_titleScene.GetRootGameObjects())
            foreach (EventSystem system in root.GetComponentsInChildren<EventSystem>(true))
                system.enabled = false;

        m_isPreloading = false;
        foreach (EventSystem system in m_gameEventSystems)
            if (system != null) system.enabled = true;
        foreach (GameObject root in m_gameScene.GetRootGameObjects())
            foreach (GameStartGate gate in root.GetComponentsInChildren<GameStartGate>(true))
                gate.BeginGame();

        // タイトル側のカメラや画像も、シーンと一緒に破棄する。
        AsyncOperation unloading = SceneManager.UnloadSceneAsync(m_titleScene);
        if (unloading != null) yield return unloading;
    }

    private void OnDestroy() => m_isPreloading = false;
}

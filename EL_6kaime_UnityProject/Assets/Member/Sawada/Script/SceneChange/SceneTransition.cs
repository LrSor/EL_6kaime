using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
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
    [Header("操作")]
    [Tooltip("キャンバス座標での１秒あたりの移動量")]
    [Min(1f)] [SerializeField] private float m_moveSpeed = 900f;

    private static bool m_isPreloading;
    public static bool IsPreloading => m_isPreloading;
    private StateMachine m_stateMachine;
    private RectTransform m_canvasRect;
    private RectTransform m_maskRect;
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
        Canvas.ForceUpdateCanvases();
        CreateTitleMask();

        // 初期配置だけ右端へ合わせ、移動自体はキー入力で行う。
        m_image.anchorMin = m_image.anchorMax = new Vector2(0.5f, 0.5f);
        m_imageX = m_canvasRect.rect.xMax - m_image.rect.xMin;
        UpdateDisplay();
    }

    private void CreateTitleMask()
    {
        List<Transform> titleChildren = new();
        foreach (Transform child in transform)
            if (child != m_image) titleChildren.Add(child);

        GameObject mask = new GameObject("TitleMask", typeof(RectTransform), typeof(RectMask2D));
        m_maskRect = (RectTransform)mask.transform;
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
        if (SceneManager.GetSceneByPath(m_gameScenePath).isLoaded)
        {
            Debug.LogError("遷移先はすでに開いています。タイトルだけを開いて再生してください。", this);
            yield break;
        }

        m_isPreloading = true;
        AsyncOperation loading = BeginLoad();
        if (loading == null)
        {
            m_isPreloading = false;
            yield break;
        }

        // 読み込み先とイベントシステムや音声リスナーが重複しないようにする。
        foreach (GameObject root in m_titleScene.GetRootGameObjects())
        {
            foreach (EventSystem system in root.GetComponentsInChildren<EventSystem>(true))
                SuspendTitleBehaviour(system);
            foreach (AudioListener listener in root.GetComponentsInChildren<AudioListener>(true))
                SuspendTitleBehaviour(listener);
            foreach (Light light in root.GetComponentsInChildren<Light>(true))
                SuspendTitleBehaviour(light);
        }

        yield return loading;
        m_gameScene = SceneManager.GetSceneByPath(m_gameScenePath);
        if (!m_gameScene.IsValid() || !m_gameScene.isLoaded)
        {
            m_isPreloading = false;
            foreach (Behaviour behaviour in m_titleBehaviours)
                if (behaviour != null) behaviour.enabled = true;
            Debug.LogError("ゲームシーンを読み込めませんでした。", this);
            yield break;
        }

        SuspendTitleBehaviour(m_titleCamera);
        foreach (GameObject root in m_gameScene.GetRootGameObjects())
        {
            foreach (EventSystem system in root.GetComponentsInChildren<EventSystem>(true))
            {
                if (!system.enabled) continue;
                m_gameEventSystems.Add(system);
                system.enabled = false;
            }
        }

        // ゲーム側の最初の描画を待ってから操作を受け付ける。
        yield return null;
        m_ready = true;
        m_stateMachine.ChangeState<ImageMoveState>();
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

    public void MoveImage()
    {
        if (!m_ready) return;
        Keyboard keyboard = Keyboard.current;
        float direction = keyboard == null ? 0f :
            (keyboard.rightArrowKey.isPressed ? 1f : 0f) -
            (keyboard.leftArrowKey.isPressed ? 1f : 0f);

        float leftLimit = m_canvasRect.rect.xMin - m_image.rect.xMax;
        float rightLimit = m_canvasRect.rect.xMax - m_image.rect.xMin;
        m_imageX = Mathf.Clamp(m_imageX + direction * m_moveSpeed * Time.unscaledDeltaTime,
            leftLimit, rightLimit);
        UpdateDisplay();

        // 画像の右端まで左側へ抜けたときだけ確定する。右側の画面外では確定しない。
        if (direction < 0f && m_imageX <= leftLimit)
        {
            m_ready = false;
            m_stateMachine.ChangeState<SceneChangeState>();
        }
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

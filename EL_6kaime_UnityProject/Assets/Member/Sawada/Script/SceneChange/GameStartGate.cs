using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;

// 先読み中は指定したゲーム処理を止め、画面の切り替え完了時に開始する。
[DefaultExecutionOrder(-10000)]
[DisallowMultipleComponent]
public class GameStartGate : MonoBehaviour
{
    [Tooltip("先読み中に止めるゲーム処理のルート。カメラやこのオブジェクトは含めないでください。")]
    [SerializeField] private GameObject[] m_gameplayRoots = new GameObject[0];
    [SerializeField] private UnityEvent m_onStarted = new UnityEvent();
    private bool[] m_rootWasActive;
    private bool m_started;
    private readonly List<EventSystem> m_waitingEventSystems = new();
    private readonly List<Camera> m_waitingCameras = new();

    private void Awake()
    {
        m_rootWasActive = new bool[m_gameplayRoots.Length];
        if (!SceneTransition.IsPreloading) return;

        // タイトルのボタンに入力を届けるため、ゲーム側の入力だけを待機させる。
        foreach (GameObject sceneRoot in gameObject.scene.GetRootGameObjects())
        {
            // タイトルの開始操作までは、先読みしたゲームのカメラで上書きしない。
            foreach (Camera camera in sceneRoot.GetComponentsInChildren<Camera>(true))
            {
                if (!camera.enabled) continue;
                m_waitingCameras.Add(camera);
                camera.enabled = false;
            }
            foreach (EventSystem system in sceneRoot.GetComponentsInChildren<EventSystem>(true))
            {
                if (!system.enabled) continue;
                m_waitingEventSystems.Add(system);
                system.enabled = false;
            }
        }

        for (int index = 0; index < m_gameplayRoots.Length; index++)
        {
            GameObject root = m_gameplayRoots[index];
            if (root == null) continue;
            if (transform.IsChildOf(root.transform) || root.GetComponentInChildren<Camera>(true) != null)
            {
                Debug.LogError("開始待機の対象に、このオブジェクトやカメラを含めないでください。", this);
                continue;
            }
            m_rootWasActive[index] = root.activeSelf;
            root.SetActive(false);
        }
    }

    private void Start()
    {
        // ゲームシーン単体で再生した場合は待機しない。
        if (!SceneTransition.IsPreloading) BeginGame();
    }

    // 描画だけを開始し、操作やゲーム処理は切り替え完了まで待つ。
    public void ShowPreview()
    {
        foreach (Camera camera in m_waitingCameras)
            if (camera != null) camera.enabled = true;
    }

    public void BeginGame()
    {
        if (m_started) return;
        m_started = true;
        ShowPreview();
        foreach (EventSystem system in m_waitingEventSystems)
            if (system != null) system.enabled = true;
        for (int index = 0; index < m_gameplayRoots.Length; index++)
        {
            if (m_gameplayRoots[index] != null && m_rootWasActive[index])
                m_gameplayRoots[index].SetActive(true);
        }
        m_onStarted.Invoke();
    }
}

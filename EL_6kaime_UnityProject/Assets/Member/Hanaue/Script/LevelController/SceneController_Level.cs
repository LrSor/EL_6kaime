/*
    SceneController_Level
    20261128  hanaue sho
    レベルシーンを制御するスクリプト
    やること
    ・ステート制御
    ・BGM再生
    
    ステート制御について
    ステートはカウントダウン、色作り、終了
*/
using UnityEngine;
using UnityEngine.Events;

public class SceneController_Level : MonoBehaviour
{
    [Header("Components")]
    [SerializeField] private LevelScene_StateMachine _stateMachine;
    [SerializeField] private LevelScene_TurnController _turnController;

    [Header("Settings")]
    [SerializeField, Min(0.0f)] private float _countdownDuration = 3.0f;
    [SerializeField, Min(0.0f)] private float _finishDuration = 2.0f;

    [Header("Explanation Events")]
    [SerializeField] private UnityEvent _onExplanationStart = new UnityEvent();
    [SerializeField] private UnityEvent _onExplanationEnd = new UnityEvent();

    [Header("Countdown Events")]
    [SerializeField] private UnityEvent _onCountdownStart = new UnityEvent();
    [SerializeField] private UnityEvent<float> _onCountdownTimeChanged = new UnityEvent<float>();
    [SerializeField] private UnityEvent _onCountdownEnd = new UnityEvent();

    [Header("Finish Events")]
    [SerializeField] private UnityEvent _onFinishStart = new UnityEvent();
    [SerializeField] private UnityEvent _onFinishEnd = new UnityEvent();

    [Header("Transition Events")]
    [SerializeField] private UnityEvent _onTransitionStart = new UnityEvent();

    // FadeController
    [Header("FadeController")]
    [SerializeField] private FadeController _fadeController;
    public FadeController FadeController => _fadeController;

    [SerializeField] private ResultColorData _resultColorData;

    // ----- Components -----
    public LevelScene_StateMachine StateMachine => _stateMachine;
    public LevelScene_TurnController TurnController => _turnController;

    // ----- Settings -----
    public float CountdownDuration => _countdownDuration;
    public float FinishDuration => _finishDuration;

    // ----- Events -----
    public UnityEvent OnExplanationStart => _onExplanationStart;
    public UnityEvent OnExplanationEnd => _onExplanationEnd;

    public UnityEvent OnCountdownStart => _onCountdownStart;
    public UnityEvent<float> OnCountdownTimeChanged => _onCountdownTimeChanged;
    public UnityEvent OnCountdownEnd => _onCountdownEnd;

    public UnityEvent OnFinishStart => _onFinishStart;
    public UnityEvent OnFinishEnd => _onFinishEnd;

    public UnityEvent OnTransitionStart => _onTransitionStart;


    // ==================================================
    // ----- 初期化 -----
    // ==================================================
    private void Start()
    {
        _stateMachine = GetComponent<LevelScene_StateMachine>();
        _turnController = GetComponent<LevelScene_TurnController>();

        _stateMachine.Initialize(this);
        _resultColorData.ResetMaterialColors();

        _stateMachine.ChangeState(new LevelScene_State_FadeIn(this));
    }

    // ==================================================
    // ----- 説明画面クリック ----
    // ==================================================
    public void OnClick_Explanation()
    {
        if (_stateMachine.CurrentState is LevelScene_State_Explanation state)
        {
            state.Complete();
        }
    }
}
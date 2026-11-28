/*
    LevelScene_TurnController
    20261128  hanaue sho
*/
using UnityEngine;
using UnityEngine.Events;

public class LevelScene_TurnController : MonoBehaviour
{
    public enum TurnPhase
    {
        Idle,
        Preparation,
        Active,
        Interval,
        Completed
    }

    [Header("Turn Settings")]
    [SerializeField, Min(1)] private int _maxTurnCount = 5;
    [SerializeField, Min(0.01f)] private float _turnDuration = 10.0f;
    [SerializeField, Min(0.0f)] private float _intervalDuration = 1.0f;

    [Header("Preparation Settings")]
    [SerializeField, Min(0.0f)] private float _preparationDuration = 1.2f;

    [Header("Preparation Events")]
    [SerializeField] private UnityEvent<int> _onPreparationStart = new UnityEvent<int>();
    [SerializeField] private UnityEvent _onPreparationEnd = new UnityEvent();
    private float _preparationRemainingTime;

    [Header("Turn Events")]
    [SerializeField] private UnityEvent<int> _onTurnStart = new UnityEvent<int>();
    [SerializeField] private UnityEvent<int> _onTurnEnd = new UnityEvent<int>();
    [SerializeField] private UnityEvent<float> _onTimeChanged = new UnityEvent<float>();

    [Header("Interval Events")]
    [SerializeField] private UnityEvent _onIntervalStart = new UnityEvent();
    [SerializeField] private UnityEvent _onIntervalEnd = new UnityEvent();

    [Header("Complete Events")]
    [SerializeField] private UnityEvent _onAllTurnsEnd = new UnityEvent();

    // timer
    [Header("GameDisplay（手動参照）")]
    [SerializeField] private GameDisplay _display;
    [SerializeField] private OrderDisplay _orderDisplay;

    private TurnPhase _currentPhase = TurnPhase.Idle;

    private int _currentTurnCount;
    private float _remainingTime;
    private float _intervalRemainingTime;

    public TurnPhase CurrentPhase => _currentPhase;

    public int MaxTurnCount => _maxTurnCount;
    public int CurrentTurnCount => _currentTurnCount;

    public float TurnDuration => _turnDuration;
    public float RemainingTime => _remainingTime;

    public float IntervalDuration => _intervalDuration;
    public float IntervalRemainingTime => _intervalRemainingTime;

    public bool IsRunning => _currentPhase == TurnPhase.Preparation || _currentPhase == TurnPhase.Active || _currentPhase == TurnPhase.Interval;
    public bool IsCompleted => _currentPhase == TurnPhase.Completed;

    // ==================================================
    // ----- ターン全体の開始 -----
    // ==================================================
    public void StartTurns()
    {
        _currentTurnCount = 0;
        _remainingTime = 0.0f;
        _intervalRemainingTime = 0.0f;
        _preparationRemainingTime = 0.0f;

        StartPreparation();
    }

    // ==================================================
    // ----- 更新 -----
    // ==================================================
    public void UpdateTurns(float dt)
    {
        switch (_currentPhase)
        {
            case TurnPhase.Preparation:
                UpdatePreparation(dt);
                break;

            case TurnPhase.Active:
                UpdateTurn(dt);
                break;

            case TurnPhase.Interval:
                UpdateInterval(dt);
                break;
        }
    }

    // ==================================================
    // ----- 個別ターン -----
    // ==================================================
    private void StartTurn()
    {
        _currentPhase = TurnPhase.Active;
        _remainingTime = _turnDuration;

        _orderDisplay.SetColor(_currentTurnCount -1);

        Debug.Log("[LevelScene] Turn Start : " + _currentTurnCount);

        _onTurnStart.Invoke(_currentTurnCount);
        _onTimeChanged.Invoke(_remainingTime);
    }

    private void UpdateTurn(float dt)
    {
        _remainingTime = Mathf.Max(0.0f, _remainingTime - dt);
        _display.SetTime(_remainingTime); // 時間表示

        _onTimeChanged.Invoke(_remainingTime);

        if (_remainingTime <= 0.0f)
        {
            EndTurn();
        }
    }

    private void EndTurn()
    {
        Debug.Log("[LevelScene] Turn End : " + _currentTurnCount);

        _onTurnEnd.Invoke(_currentTurnCount);

        if (_currentTurnCount >= _maxTurnCount)
        {
            EndTurns();
            return;
        }

        if (_intervalDuration > 0.0f)
        {
            StartInterval();
        }
        else
        {
            StartPreparation();
        }
    }

    // ==================================================
    // ----- ターン開始前演出 -----
    // ==================================================
    private void StartPreparation()
    {
        _currentPhase = TurnPhase.Preparation;

        _currentTurnCount++;
        _preparationRemainingTime = _preparationDuration;

        Debug.Log("[LevelScene] Preparation Start : " + _currentTurnCount);

        _onPreparationStart.Invoke(_currentTurnCount);

        if (_preparationRemainingTime <= 0.0f)
        {
            EndPreparation();
        }
    }
    private void UpdatePreparation(float dt)
    {
        _preparationRemainingTime = Mathf.Max(0.0f, _preparationRemainingTime - dt);

        if (_preparationRemainingTime <= 0.0f)
        {
            EndPreparation();
        }
    }
    private void EndPreparation()
    {
        _onPreparationEnd.Invoke();

        StartTurn();
    }

    // ==================================================
    // ----- ターン間演出 -----
    // ==================================================
    private void StartInterval()
    {
        _currentPhase = TurnPhase.Interval;
        _intervalRemainingTime = _intervalDuration;

        Debug.Log("[LevelScene] Interval Start");

        _onIntervalStart.Invoke();
    }
    private void UpdateInterval(float dt)
    {
        _intervalRemainingTime = Mathf.Max(0.0f, _intervalRemainingTime - dt);

        if (_intervalRemainingTime <= 0.0f)
        {
            EndInterval();
        }
    }
    private void EndInterval()
    {
        Debug.Log("[LevelScene] Interval End");

        _onIntervalEnd.Invoke();

        StartPreparation();
    }

    // ==================================================
    // ----- ターン全体の終了 -----
    // ==================================================
    private void EndTurns()
    {
        _currentPhase = TurnPhase.Completed;

        Debug.Log("[LevelScene] All Turns End");

        _onAllTurnsEnd.Invoke();
    }
}
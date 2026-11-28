using System;
using System.Collections.Generic;
using UnityEngine;

// 同じオブジェクトに付けたステートを登録して切り替える。
[DisallowMultipleComponent]
public class StateMachine : MonoBehaviour
{
    [Header("名前")]
    [SerializeField] private string m_stateMachineName;
    [Header("ステート")]
    [SerializeField] private string m_initialState;
    [SerializeField] private BaseState m_currentState;
    private readonly Dictionary<Type, BaseState> m_stateDictionary = new();

    private void Awake()
    {
        foreach (BaseState state in GetComponents<BaseState>())
        {
            if (!m_stateDictionary.TryAdd(state.GetType(), state))
                Debug.LogError($"{m_stateMachineName}: {state.GetType().Name} が重複しています", this);
        }
    }

    private void Start()
    {
        // 初期ステートが未指定なら、登録された先頭を使用する。
        BaseState firstState = null;
        foreach (BaseState state in m_stateDictionary.Values)
        {
            if (firstState == null) firstState = state;
            if (state.GetType().Name == m_initialState)
            {
                m_currentState = state;
                break;
            }
        }
        if (m_currentState == null) m_currentState = firstState;
        if (m_currentState == null)
        {
            Debug.LogError($"{m_stateMachineName}: ステートが登録されていません", this);
            enabled = false;
            return;
        }
        m_currentState.InitState();
    }

    private void Update() => m_currentState?.UpdateState();
    private void FixedUpdate() => m_currentState?.FixedUpdateState();
    private void OnDestroy() => m_currentState?.UnInitState();

    public bool IsInState<T>() where T : BaseState => m_currentState is T;

    public void ChangeState<T>() where T : BaseState
    {
        if (!m_stateDictionary.TryGetValue(typeof(T), out BaseState nextState))
        {
            Debug.LogError($"{m_stateMachineName}: {typeof(T).Name} が登録されていません", this);
            return;
        }
        if (m_currentState == nextState) return;
        m_currentState?.UnInitState();
        m_currentState = nextState;
        m_currentState.InitState();
    }
}

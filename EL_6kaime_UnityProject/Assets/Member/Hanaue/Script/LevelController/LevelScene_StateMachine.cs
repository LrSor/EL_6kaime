/*
    LevelScene_StateMachine
    20261128  hanaue sho
*/
using UnityEngine;

public class LevelScene_StateMachine : MonoBehaviour
{
    private SceneController_Level _sceneController;
    private LevelScene_State_Base _currentState;

    public LevelScene_State_Base CurrentState => _currentState;

    // ==================================================
    // ----- 初期化 -----
    // ==================================================
    public void Initialize(SceneController_Level sceneController)
    {
        _sceneController = sceneController;
    }

    // ==================================================
    // ----- 更新 -----
    // ==================================================
    private void Update()
    {
        _currentState?.Update(Time.deltaTime);
    }

    // ==================================================
    // ----- ステート遷移 -----
    // ==================================================
    public void ChangeState(LevelScene_State_Base nextState)
    {
        _currentState?.Exit();

        _currentState = nextState;

        if (_currentState != null)
        {
            Debug.Log("[LevelScene] State : " + _currentState.GetType().Name);

            _currentState.Enter();
        }
    }
}
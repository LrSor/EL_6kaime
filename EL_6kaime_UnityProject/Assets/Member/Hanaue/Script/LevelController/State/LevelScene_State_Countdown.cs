public class LevelScene_State_Countdown : LevelScene_State_Base
{
    private float _remainingTime;

    public LevelScene_State_Countdown(SceneController_Level sceneController) : base(sceneController)
    {
    }

    public override void Enter()
    {
        _remainingTime = _sceneController.CountdownDuration;

        _sceneController.OnCountdownStart.Invoke();
        _sceneController.OnCountdownTimeChanged.Invoke(_remainingTime);
    }

    public override void Update(float dt)
    {
        _remainingTime = UnityEngine.Mathf.Max(0.0f, _remainingTime - dt);

        _sceneController.OnCountdownTimeChanged.Invoke(_remainingTime);

        if (_remainingTime <= 0.0f)
        {
            StateMachine.ChangeState(new LevelScene_State_Playing(_sceneController));
        }
    }

    public override void Exit()
    {
        _sceneController.OnCountdownEnd.Invoke();
    }
}
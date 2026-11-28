public class LevelScene_State_Finish : LevelScene_State_Base
{
    private float _remainingTime;

    public LevelScene_State_Finish(SceneController_Level sceneController) : base(sceneController)
    {
    }

    public override void Enter()
    {
        _remainingTime = _sceneController.FinishDuration;

        _sceneController.OnFinishStart.Invoke();
    }

    public override void Update(float dt)
    {
        _remainingTime -= dt;

        if (_remainingTime <= 0.0f)
        {
            StateMachine.ChangeState(new LevelScene_State_Transition(_sceneController));
        }
    }

    public override void Exit()
    {
        _sceneController.OnFinishEnd.Invoke();
    }
}
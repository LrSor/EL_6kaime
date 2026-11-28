public class LevelScene_State_Explanation : LevelScene_State_Base
{
    private bool _isCompleted;

    public LevelScene_State_Explanation(SceneController_Level sceneController) : base(sceneController)
    {
    }

    public override void Enter()
    {
        _isCompleted = false;

        _sceneController.OnExplanationStart.Invoke();
    }

    public override void Update(float dt)
    {
        if (_isCompleted)
        {
            StateMachine.ChangeState(new LevelScene_State_Countdown(_sceneController));
        }
    }

    public override void Exit()
    {
        _sceneController.OnExplanationEnd.Invoke();
    }

    // ==================================================
    // ----- ê‡ñæèIóπí ím -----
    // ==================================================
    public void Complete()
    {
        _isCompleted = true;
    }
}
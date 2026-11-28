public class LevelScene_State_FadeIn : LevelScene_State_Base
{
    public LevelScene_State_FadeIn(SceneController_Level sceneController) : base(sceneController)
    {
    }

    public override void Enter()
    {
        _sceneController.FadeController.FadeIn();
    }

    public override void Update(float dt)
    {
        if (!_sceneController.FadeController.IsFading)
        {
            StateMachine.ChangeState(new LevelScene_State_Countdown(_sceneController));
        }
    }
}
public class LevelScene_State_Playing : LevelScene_State_Base
{
    public LevelScene_State_Playing(SceneController_Level sceneController) : base(sceneController)
    {
    }

    public override void Enter()
    {
        _sceneController.TurnController.StartTurns();
    }

    public override void Update(float dt)
    {
        _sceneController.TurnController.UpdateTurns(dt);

        if (_sceneController.TurnController.IsCompleted)
        {
            StateMachine.ChangeState(new LevelScene_State_Finish(_sceneController));
        }
    }

    public override void Exit()
    {
    }
}
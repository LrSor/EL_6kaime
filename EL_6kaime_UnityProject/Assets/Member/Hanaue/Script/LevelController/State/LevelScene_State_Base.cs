/*
    LevelScene_State_Base
    20261128  hanaue sho
*/

public abstract class LevelScene_State_Base
{
    protected readonly SceneController_Level _sceneController;

    protected LevelScene_StateMachine StateMachine => _sceneController.StateMachine;

    protected LevelScene_State_Base(SceneController_Level sceneController)
    {
        _sceneController = sceneController;
    }

    // ==================================================
    // ----- ライフサイクル -----
    // ==================================================
    public virtual void Enter()
    {
    }

    public virtual void Update(float dt)
    {
    }

    public virtual void Exit()
    {
    }
}
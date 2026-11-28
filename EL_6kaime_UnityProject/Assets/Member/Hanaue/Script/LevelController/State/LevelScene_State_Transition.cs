public class LevelScene_State_Transition : LevelScene_State_Base
{
    private bool _isCompleted;

    public LevelScene_State_Transition(SceneController_Level sceneController) : base(sceneController)
    {
    }

    public override void Enter()
    {
        _isCompleted = false;

        _sceneController.FadeController.FadeOut();
    }

    public override void Update(float dt)
    {
        if (_isCompleted)
        {
            return;
        }

        if (!_sceneController.FadeController.IsFading)
        {
            _isCompleted = true;

            _sceneController.OnTransitionStart.Invoke();
        }
    }
}
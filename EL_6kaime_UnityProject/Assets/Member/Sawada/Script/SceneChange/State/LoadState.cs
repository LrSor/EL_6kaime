// ゲームの読み込みが終わるまでは矢印キーを受け付けない。
public class LoadState : BaseState
{
    public override void InitState()
    {
        SceneTransition transition = GetComponent<SceneTransition>();
        transition.StartCoroutine(transition.LoadGame());
    }
}

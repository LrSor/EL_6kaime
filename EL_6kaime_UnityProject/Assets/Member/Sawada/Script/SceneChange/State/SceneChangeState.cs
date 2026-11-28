// ゲームを開始してタイトルを閉じる。
public class SceneChangeState : BaseState
{
    public override void InitState()
    {
        SceneTransition transition = GetComponent<SceneTransition>();
        transition.StartCoroutine(transition.CompleteTransition());
    }
}

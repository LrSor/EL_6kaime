// ゲームを先読みして、読み込み完了後にタイトルの待機ステートへ進む。
public class LoadState : BaseState
{
    public override void InitState()
    {
        SceneTransition transition = GetComponent<SceneTransition>();
        transition.StartCoroutine(transition.LoadGame());
    }
}

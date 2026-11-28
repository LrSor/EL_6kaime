// 開始ボタンの操作でゲームを読み込み、完了したら画像の移動へ進む。
public class LoadState : BaseState
{
    public override void InitState()
    {
        SceneTransition transition = GetComponent<SceneTransition>();
        transition.StartCoroutine(transition.LoadGame());
    }
}

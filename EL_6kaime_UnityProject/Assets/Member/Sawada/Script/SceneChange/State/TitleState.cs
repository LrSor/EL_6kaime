// タイトルを表示したまま、開始または終了ボタンの操作を待つ。
public class TitleState : BaseState
{
    public override void InitState() => GetComponent<SceneTransition>().PrepareTitle();
}

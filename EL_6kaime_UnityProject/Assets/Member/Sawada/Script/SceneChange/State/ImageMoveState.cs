// 開始ボタンが押された後、画像と表示境界を等速で左へ動かす。
public class ImageMoveState : BaseState
{
    private SceneTransition m_transition;

    public override void InitState() => m_transition = GetComponent<SceneTransition>();
    public override void UpdateState() => m_transition.MoveImage();
}

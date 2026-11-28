// 再生中の対象を更新する。別々の対象は同時に動かせる。
public class UIPlayState : BaseState
{
    private UIAnimation m_animation;
    public override void InitState() => m_animation = GetComponent<UIAnimation>();
    public override void UpdateState() => m_animation.TickAnimations();
}

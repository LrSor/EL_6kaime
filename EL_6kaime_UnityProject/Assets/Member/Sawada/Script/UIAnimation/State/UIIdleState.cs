// 自動再生せず、数字キーまたは外部関数による再生要求を待つ。
public class UIIdleState : BaseState
{
    public override void InitState()
    {
        if (GetComponent<UIAnimation>().IsPlaying)
            GetComponent<StateMachine>().ChangeState<UIPlayState>();
    }
}

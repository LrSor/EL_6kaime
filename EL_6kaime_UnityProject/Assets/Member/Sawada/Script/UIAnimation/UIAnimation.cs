using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public enum UIPositionMode { InitialOffset, ScreenPosition, OutsideRight, OutsideLeft }
public enum UITestKey { None = -1, Digit0, Digit1, Digit2, Digit3, Digit4, Digit5, Digit6, Digit7, Digit8, Digit9 }

[Serializable]
public class UIAnimationPose
{
    [Tooltip("位置を変更する")]
    public bool m_move = true;
    public UIPositionMode m_positionMode;
    [Tooltip("画面位置は左下０・右上１。初期位置からの差分はキャンバス座標")]
    public Vector2 m_position;
    [Min(0f)] public float m_outsideMargin = 32f;
    public bool m_scale = true;
    [Tooltip("シーンに保存されている倍率に対する倍率")]
    public Vector3 m_scaleMultiplier = Vector3.one;
    public bool m_fade;
    [Range(0f, 1f)] public float m_alpha = 1f;
}

[Serializable]
public class UIAnimationStep
{
    [Min(0f)] public float m_delay;
    [Min(0f)] public float m_duration = 0.5f;
    public AnimationCurve m_curve = AnimationCurve.Linear(0f, 0f, 1f, 1f);
    public UIAnimationPose m_pose = new UIAnimationPose();
}

[Serializable]
public class UIAnimationData
{
    public string m_id;
    public RectTransform m_target;
    [Tooltip("初期位置を基準に、この対象と同じ画面上のＸ移動だけを行う対象")]
    public List<RectTransform> m_followXTargets = new List<RectTransform>();
    [Tooltip("画面位置を合わせる対象内の矩形。未指定なら対象自身の中心")]
    public RectTransform m_positionReference;
    public UITestKey m_testKey = UITestKey.None;
    public bool m_resetOnPlay = true;
    public bool m_useStartPose = true;
    public UIAnimationPose m_startPose = new UIAnimationPose();
    public List<UIAnimationStep> m_steps = new List<UIAnimationStep>();
    public UnityEvent m_onCompleted = new UnityEvent();
}

// キーや外部から指定されたアニメーションだけを再生する。自動再生は行わない。
[DisallowMultipleComponent]
[RequireComponent(typeof(StateMachine), typeof(UIIdleState), typeof(UIPlayState))]
public class UIAnimation : MonoBehaviour
{
    [Header("テスト操作")]
    [SerializeField] private bool m_enableTestKeys = true;
    [SerializeField] private UITestKey m_resetKey = UITestKey.Digit0;
    [Header("アニメーション一覧")]
    [SerializeField] private List<UIAnimationData> m_animations = new List<UIAnimationData>();

    private struct Pose
    {
        public Vector2 m_position;
        public Vector3 m_scale;
        public float m_alpha;
    }

    private class Playback
    {
        public UIAnimationData m_data;
        public RectTransform m_target;
        public int m_stepIndex;
        public float m_time;
        public bool m_prepared;
        public Pose m_from;
        public Pose m_to;
    }

    private StateMachine m_stateMachine;
    private readonly Dictionary<RectTransform, Pose> m_initialPoses = new Dictionary<RectTransform, Pose>();
    private readonly Dictionary<RectTransform, Playback> m_playbacks = new Dictionary<RectTransform, Playback>();
    private readonly List<Playback> m_updateList = new List<Playback>();
    private readonly Vector3[] m_corners = new Vector3[4];
    public bool IsPlaying => m_playbacks.Count > 0;

    private void Awake()
    {
        m_stateMachine = GetComponent<StateMachine>();
        // 元の配置を記録するだけで、表示や位置は変更しない。
        foreach (UIAnimationData data in m_animations)
        {
            if (data == null || data.m_target == null) continue;
            RememberInitialPose(data.m_target);
            RememberFollowers(data);
        }
    }

    private void Update()
    {
        if (!m_enableTestKeys || Keyboard.current == null) return;
        if (WasPressed(m_resetKey))
        {
            ResetLayout();
            return;
        }
        foreach (UIAnimationData data in m_animations)
            if (data != null && WasPressed(data.m_testKey)) PlayAnimation(data.m_id);
    }

    private bool WasPressed(UITestKey key)
    {
        int number = (int)key;
        if (number < 0 || number > 9) return false;
        Keyboard keyboard = Keyboard.current;
        // 数字列とテンキーの両方でテストできる。
        Key digit = number == 0 ? Key.Digit0 : (Key)((int)Key.Digit1 + number - 1);
        Key numpad = (Key)((int)Key.Numpad0 + number);
        return keyboard[digit].wasPressedThisFrame || keyboard[numpad].wasPressedThisFrame;
    }

    public void PlayPallet() => PlayAnimation("PalletEnter");
    public void PlayPage() => PlayAnimation("PageIntro");

    public void PlayAnimation(string id)
    {
        if (!isActiveAndEnabled) return;
        if (string.IsNullOrWhiteSpace(id))
        {
            Debug.LogWarning("ＵＩアニメーションのＩＤを指定してください。", this);
            return;
        }
        UIAnimationData data = m_animations.Find(item => item != null && item.m_id == id);
        if (data == null || data.m_target == null || !(data.m_target.parent is RectTransform))
        {
            Debug.LogWarning($"ＵＩアニメーション「{id}」の登録と対象を確認してください。", this);
            return;
        }
        if (m_animations.FindAll(item => item != null && item.m_id == id).Count > 1)
        {
            Debug.LogWarning($"ＵＩアニメーションのＩＤ「{id}」が重複しています。", this);
            return;
        }

        Canvas.ForceUpdateCanvases();
        RememberInitialPose(data.m_target);
        RememberFollowers(data);
        // 同じ対象だけを置き換え、別の対象の再生は継続する。
        m_playbacks.Remove(data.m_target);
        if (data.m_resetOnPlay) RestoreInitialPose(data.m_target);
        if (data.m_useStartPose && data.m_startPose != null)
            ApplyPose(data.m_target, GetDestination(data, data.m_startPose));
        UpdateFollowers(data);
        m_playbacks[data.m_target] = new Playback { m_data = data, m_target = data.m_target };
        m_stateMachine.ChangeState<UIPlayState>();
    }

    public void StopAnimation(string id)
    {
        // 停止時はその場の姿勢を維持する。
        UIAnimationData data = m_animations.Find(item => item != null && item.m_id == id);
        if (data != null && data.m_target != null &&
            m_playbacks.TryGetValue(data.m_target, out Playback playback) && playback.m_data == data)
            m_playbacks.Remove(data.m_target);
        if (!IsPlaying) m_stateMachine.ChangeState<UIIdleState>();
    }

    public void ResetLayout()
    {
        m_playbacks.Clear();
        foreach (RectTransform target in m_initialPoses.Keys)
            if (target != null) RestoreInitialPose(target);
        m_stateMachine.ChangeState<UIIdleState>();
    }

    public void TickAnimations()
    {
        if (!isActiveAndEnabled) return;
        // 完了イベントで新しい再生が始まっても、列挙中の一覧を壊さない。
        m_updateList.Clear();
        m_updateList.AddRange(m_playbacks.Values);
        foreach (Playback playback in m_updateList)
        {
            RectTransform target = playback.m_target;
            if (target == null)
            {
                m_playbacks.Remove(target);
                continue;
            }
            if (!m_playbacks.TryGetValue(target, out Playback current) || current != playback) continue;
            playback.m_time += Time.unscaledDeltaTime;
            Advance(playback);
        }
        if (!IsPlaying) m_stateMachine.ChangeState<UIIdleState>();
    }

    private void Advance(Playback playback)
    {
        UIAnimationData data = playback.m_data;
        while (playback.m_stepIndex < data.m_steps.Count)
        {
            UIAnimationStep step = data.m_steps[playback.m_stepIndex];
            if (step == null || step.m_pose == null)
            {
                playback.m_stepIndex++;
                continue;
            }
            float delay = Mathf.Max(0f, step.m_delay);
            float duration = Mathf.Max(0f, step.m_duration);
            if (playback.m_time < delay) return;
            if (!playback.m_prepared)
            {
                playback.m_from = ReadPose(data.m_target);
                playback.m_to = GetDestination(data, step.m_pose);
                playback.m_prepared = true;
            }
            float progress = duration == 0f ? 1f : Mathf.Clamp01((playback.m_time - delay) / duration);
            float weight = step.m_curve == null ? progress : step.m_curve.Evaluate(progress);
            Pose pose = new Pose
            {
                m_position = Vector2.LerpUnclamped(playback.m_from.m_position, playback.m_to.m_position, weight),
                m_scale = Vector3.LerpUnclamped(playback.m_from.m_scale, playback.m_to.m_scale, weight),
                m_alpha = Mathf.LerpUnclamped(playback.m_from.m_alpha, playback.m_to.m_alpha, weight)
            };
            ApplyPose(data.m_target, progress >= 1f ? playback.m_to : pose);
            UpdateFollowers(data);
            if (progress < 1f) return;
            playback.m_time -= delay + duration;
            playback.m_stepIndex++;
            playback.m_prepared = false;
        }
        m_playbacks.Remove(data.m_target);
        data.m_onCompleted?.Invoke();
    }

    private void RememberFollowers(UIAnimationData data)
    {
        if (data.m_followXTargets == null) return;
        foreach (RectTransform follower in data.m_followXTargets)
            if (follower != null && follower != data.m_target) RememberInitialPose(follower);
    }

    private void UpdateFollowers(UIAnimationData data)
    {
        if (data.m_followXTargets == null || data.m_followXTargets.Count == 0) return;
        RectTransform source = data.m_target;
        Vector2 current = RectTransformUtility.WorldToScreenPoint(GetCanvasCamera(source), source.position);
        Vector2 baseline = GetInitialScreenPosition(source);
        float deltaX = current.x - baseline.x;
        foreach (RectTransform follower in data.m_followXTargets)
        {
            if (follower == null || follower == source || follower.IsChildOf(source)) continue;
            RectTransform parent = follower.parent as RectTransform;
            if (parent == null) continue;
            Vector2 position = GetInitialScreenPosition(follower);
            position.x += deltaX;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, position,
                GetCanvasCamera(follower), out Vector2 localPoint)) continue;
            // Ｙ位置・倍率・透明度は追従先自身の設定を維持する。
            Vector3 localPosition = follower.localPosition;
            localPosition.x = localPoint.x;
            follower.localPosition = localPosition;
        }
    }

    private Vector2 GetInitialScreenPosition(RectTransform target)
    {
        Vector3 local = target.localPosition;
        Vector2 difference = m_initialPoses[target].m_position - target.anchoredPosition;
        local.x += difference.x;
        local.y += difference.y;
        return RectTransformUtility.WorldToScreenPoint(GetCanvasCamera(target), target.parent.TransformPoint(local));
    }

    private Camera GetCanvasCamera(RectTransform target)
    {
        Canvas canvas = target.GetComponentInParent<Canvas>();
        return canvas == null || canvas.rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay
            ? null : canvas.rootCanvas.worldCamera;
    }

    private Pose ReadPose(RectTransform target)
    {
        CanvasGroup group = target.GetComponent<CanvasGroup>();
        return new Pose { m_position = target.anchoredPosition, m_scale = target.localScale,
            m_alpha = group == null ? 1f : group.alpha };
    }

    private void RememberInitialPose(RectTransform target)
    {
        if (!m_initialPoses.ContainsKey(target)) m_initialPoses.Add(target, ReadPose(target));
    }

    private void RestoreInitialPose(RectTransform target) => ApplyPose(target, m_initialPoses[target]);

    private void ApplyPose(RectTransform target, Pose pose)
    {
        target.anchoredPosition = pose.m_position;
        target.localScale = pose.m_scale;
        CanvasGroup group = target.GetComponent<CanvasGroup>();
        if (group == null && !Mathf.Approximately(pose.m_alpha, 1f)) group = target.gameObject.AddComponent<CanvasGroup>();
        if (group != null) group.alpha = Mathf.Clamp01(pose.m_alpha);
    }

    private Pose GetDestination(UIAnimationData data, UIAnimationPose settings)
    {
        RectTransform target = data.m_target;
        RectTransform parent = (RectTransform)target.parent;
        Pose initial = m_initialPoses[target];
        Pose result = ReadPose(target);
        if (settings.m_scale) result.m_scale = Vector3.Scale(initial.m_scale, settings.m_scaleMultiplier);
        if (settings.m_fade) result.m_alpha = Mathf.Clamp01(settings.m_alpha);
        if (!settings.m_move) return result;

        result.m_position = initial.m_position + settings.m_position;
        if (settings.m_positionMode == UIPositionMode.InitialOffset) return result;
        Canvas canvas = target.GetComponentInParent<Canvas>();
        Canvas root = canvas == null ? null : canvas.rootCanvas;
        Camera camera = root == null || root.renderMode == RenderMode.ScreenSpaceOverlay ? null : root.worldCamera;
        Vector2 screenPosition = new Vector2(Screen.width * settings.m_position.x, Screen.height * settings.m_position.y);
        if (settings.m_positionMode == UIPositionMode.OutsideRight) screenPosition = new Vector2(Screen.width, Screen.height * 0.5f);
        if (settings.m_positionMode == UIPositionMode.OutsideLeft) screenPosition = new Vector2(0f, Screen.height * 0.5f);
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screenPosition, camera, out Vector2 point))
            return result;

        Vector2 anchorOffset = target.anchoredPosition - (Vector2)target.localPosition;
        if (settings.m_positionMode == UIPositionMode.ScreenPosition)
        {
            RectTransform reference = data.m_positionReference == null ? target : data.m_positionReference;
            if (!reference.IsChildOf(target)) reference = target;
            Vector3 localCenter = ToTargetLocal(target, reference, reference.rect.center);
            Vector3 offset = target.localRotation * Vector3.Scale(localCenter, result.m_scale);
            result.m_position = point + anchorOffset - (Vector2)offset;
        }
        else
        {
            // 子の画像も含めた端を計算し、全体が画面外へ出る位置を求める。
            GetHorizontalBounds(target, result.m_scale, out float minimum, out float maximum);
            result.m_position.x = point.x + anchorOffset.x +
                (settings.m_positionMode == UIPositionMode.OutsideRight ? settings.m_outsideMargin - minimum : -settings.m_outsideMargin - maximum);
        }
        return result;
    }

    private void GetHorizontalBounds(RectTransform target, Vector3 scale, out float minimum, out float maximum)
    {
        minimum = float.PositiveInfinity;
        maximum = float.NegativeInfinity;
        Graphic[] graphics = target.GetComponentsInChildren<Graphic>();
        foreach (Graphic graphic in graphics)
        {
            if (!graphic.isActiveAndEnabled) continue;
            graphic.rectTransform.GetLocalCorners(m_corners);
            foreach (Vector3 corner in m_corners)
            {
                Vector3 local = ToTargetLocal(target, graphic.transform, corner);
                float x = (target.localRotation * Vector3.Scale(local, scale)).x;
                minimum = Mathf.Min(minimum, x);
                maximum = Mathf.Max(maximum, x);
            }
        }
        if (!float.IsPositiveInfinity(minimum)) return;
        target.GetLocalCorners(m_corners);
        foreach (Vector3 corner in m_corners)
        {
            float x = (target.localRotation * Vector3.Scale(corner, scale)).x;
            minimum = Mathf.Min(minimum, x);
            maximum = Mathf.Max(maximum, x);
        }
    }

    private Vector3 ToTargetLocal(RectTransform target, Transform reference, Vector3 point)
    {
        // 対象自身の倍率を含めず計算し、倍率０からの拡大にも対応する。
        Transform current = reference;
        while (current != target)
        {
            point = current.localPosition + current.localRotation * Vector3.Scale(point, current.localScale);
            current = current.parent;
        }
        return point;
    }

    private void OnDisable() => m_playbacks.Clear();
}

using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Ashikaga.Title
{
    /// <summary>
    /// タイトルの背景をコマ送りで切り替え、指定コマで BGM を再生し、
    /// 最後のコマの表示時間が過ぎたらボタンを表示する。
    /// </summary>
    public class TitleSequence : MonoBehaviour
    {
        [Serializable]
        public struct Frame
        {
            public Sprite sprite;

            [Tooltip("このコマを表示しておく秒数。最後のコマはボタンが出るまでの待ち時間になる。")]
            [Min(0f)] public float duration;
        }

        [Header("表示先")]
        [SerializeField] private Image background;

        [Header("コマ（上から順に表示）")]
        [SerializeField] private Frame[] frames = Array.Empty<Frame>();

        [Header("BGM")]
        [Tooltip("このインデックスのコマが表示された瞬間に BGM を再生する（0 始まり）。-1 で再生しない。")]
        [SerializeField] private int bgmFrameIndex = 4;
        [SerializeField] private AudioSource bgmSource;

        [Tooltip("曲のどこから再生するか（秒）。BGM_Title は頭に約0.8秒の無音があるので飛ばしている。")]
        [Min(0f)] [SerializeField] private float bgmClipStartTime = 0.8f;

        [Tooltip("指定コマに対して BGM を鳴らすタイミングのずれ（秒）。マイナスでコマより早く鳴る。")]
        [SerializeField] private float bgmTimingOffset = 0f;

        [Header("演出終了後に表示するもの")]
        [SerializeField] private GameObject buttonsRoot;

        private void Awake()
        {
            if (buttonsRoot != null) buttonsRoot.SetActive(false);
        }

        private IEnumerator Start()
        {
            if (background == null)
            {
                Debug.LogError($"[{nameof(TitleSequence)}] Background が未設定です。", this);
                yield break;
            }

            if (bgmSource != null && bgmFrameIndex >= 0 && bgmFrameIndex < frames.Length)
            {
                float bgmDelay = bgmTimingOffset;
                for (int i = 0; i < bgmFrameIndex; i++) bgmDelay += frames[i].duration;
                StartCoroutine(PlayBgmAfter(Mathf.Max(0f, bgmDelay)));
            }

            for (int i = 0; i < frames.Length; i++)
            {
                background.sprite = frames[i].sprite;
                yield return new WaitForSeconds(frames[i].duration);
            }

            if (buttonsRoot != null) buttonsRoot.SetActive(true);
        }

        private IEnumerator PlayBgmAfter(float delay)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);

            bgmSource.Play();
            AudioClip clip = bgmSource.clip;
            if (clip != null && bgmClipStartTime > 0f)
            {
                bgmSource.time = Mathf.Min(bgmClipStartTime, clip.length - 0.01f);
            }
        }
    }
}

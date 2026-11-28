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

            for (int i = 0; i < frames.Length; i++)
            {
                background.sprite = frames[i].sprite;

                if (i == bgmFrameIndex && bgmSource != null)
                {
                    bgmSource.Play();
                }

                yield return new WaitForSeconds(frames[i].duration);
            }

            if (buttonsRoot != null) buttonsRoot.SetActive(true);
        }
    }
}

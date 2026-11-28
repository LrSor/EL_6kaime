
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class IllustSet : MonoBehaviour
{
    #region Inspector設定

    [Header("正解カラー")]
    [SerializeField]
    private AnswerColorData answerColorData;

    [Header("描画イメージコンポーネント")]
    [SerializeField]
    [Tooltip("色を適用するImageをセットする")]
    private List<Image> illustImages = new List<Image>();

    #endregion

    #region 公開プロパティ

    public AnswerColorData AnswerColorData => answerColorData;

    #endregion

    #region 初期化

    /// <summary>
    /// 色付きイラストの描画準備
    /// </summary>
    public void BeginReveal()
    {
        if (illustImages.Count == 0)
        {
            Debug.LogWarning("描画対象のImageが設定されていません。");
            return;
        }

        var colors = ResultManager.Instance.ResultColorData.MaterialColors;

        for (int i = 0; i < illustImages.Count; i++)
        {
            if (illustImages[i] == null)
                continue;

            if (i >= colors.Count)
            {
                Debug.LogWarning($"カラーが不足しています。Index:{i}");
                continue;
            }

            Image image = illustImages[i];

            // プレイヤーが作成したカラーを適用
            image.color = colors[i];

            // 下から上への描画設定
            image.type = Image.Type.Filled;
            image.fillMethod = Image.FillMethod.Vertical;
            image.fillOrigin = (int)Image.OriginVertical.Bottom;

            // 描画前は非表示
            image.fillAmount = 0.0f;
        }
    }

    #endregion

    #region 描画進行度

    /// <summary>
    /// イラストの描画進行度を設定する
    /// </summary>
    /// <param name="progress">0～1</param>
    public void SetRevealProgress(float progress)
    {
        progress = Mathf.Clamp01(progress);

        foreach (Image image in illustImages)
        {
            if (image == null)
                continue;

            image.fillAmount = progress;
        }
    }

    #endregion
}


using UnityEngine;

public class ColorAccuracyCalculator : MonoBehaviour
{
    #region Inspector設定

    [Header("カラー精度設定")]

    [SerializeField]
    [Tooltip("この誤差以内なら100%の精度として扱う")]
    [Range(0.0f, 1.0f)]
    private float tolerance = 0.03f;

    [SerializeField]
    [Tooltip("この誤差以上なら0%の精度として扱う")]
    [Range(0.01f, 1.0f)]
    private float maxError = 1.0f;

    #endregion

    #region 公開プロパティ

    public static ColorAccuracyCalculator Instance { get; private set; }

    #endregion

    #region UnityEvent

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }


    #endregion

    #region 精度計算

    /// <summary>
    /// 正解カラーと結果カラーを比較して精度を算出する
    /// </summary>
    /// <returns>精度（0～100%）</returns>
    public float CalculateAccuracy(
        AnswerColorData answerData,
        ResultColorData resultData)
    {
        if (answerData == null || resultData == null)
        {
            Debug.LogWarning("カラー比較用データが設定されていません。");
            return 0.0f;
        }

        var answerColors = answerData.AnswerColors;
        var resultColors = resultData.MaterialColors;

        if (answerColors == null || resultColors == null)
        {
            Debug.LogWarning("カラーリストが取得できません。");
            return 0.0f;
        }

        int count = Mathf.Max(answerColors.Count, resultColors.Count);

        if (count == 0)
        {
            Debug.LogWarning("比較するカラーがありません。");
            return 0.0f;
        }

        float totalAccuracy = 0.0f;

        for (int i = 0; i < count; i++)
        {
            // 対応するカラーが存在しない場合は0点
            if (i >= answerColors.Count || i >= resultColors.Count)
            {
                continue;
            }

            float accuracy = CalculateColorAccuracy(
                answerColors[i],
                resultColors[i]);

            totalAccuracy += accuracy;
        }

        // カラー数で平均化してパーセントに変換
        return (totalAccuracy / count) * 100.0f;
    }

    #endregion

    #region 個別カラー精度計算

    /// <summary>
    /// 1つのカラー同士の精度を算出する
    /// </summary>
    private float CalculateColorAccuracy(Color answer, Color result)
    {
        // RGBそれぞれの誤差
        float errorR = Mathf.Abs(answer.r - result.r);
        float errorG = Mathf.Abs(answer.g - result.g);
        float errorB = Mathf.Abs(answer.b - result.b);

        // 各成分の精度
        float accuracyR = CalculateChannelAccuracy(errorR);
        float accuracyG = CalculateChannelAccuracy(errorG);
        float accuracyB = CalculateChannelAccuracy(errorB);

        // RGBの平均精度
        return (accuracyR + accuracyG + accuracyB) / 3.0f;
    }

    /// <summary>
    /// 1つの色成分の精度を算出する
    /// </summary>
    private float CalculateChannelAccuracy(float error)
    {
        // 許容誤差以内なら満点
        if (error <= tolerance)
        {
            return 1.0f;
        }

        // 最大誤差の設定が不正な場合の対策
        float limit = Mathf.Max(maxError, tolerance + 0.0001f);

        // 許容誤差から最大誤差までを0～1に変換
        float normalizedError = Mathf.InverseLerp(
            tolerance,
            limit,
            error);

        return 1.0f - normalizedError;
    }

    #endregion
}

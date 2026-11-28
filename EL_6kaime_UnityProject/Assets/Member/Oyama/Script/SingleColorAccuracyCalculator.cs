using UnityEngine;

public static class SingleColorAccuracyCalculator
{
    // 許容誤差
    private const float Tolerance = 0.03f;

    // 最大誤差
    private const float MaxError = 1.0f;

    /// <summary>
    /// 2つのカラーの精度を算出する
    /// </summary>
    /// <returns>精度（0～100%）</returns>
    public static float CalculateAccuracy(Color answer, Color result)
    {
        // RGBそれぞれの誤差
        float errorR = Mathf.Abs(answer.r - result.r);
        float errorG = Mathf.Abs(answer.g - result.g);
        float errorB = Mathf.Abs(answer.b - result.b);

        // 各成分の精度
        float accuracyR = CalculateChannelAccuracy(errorR);
        float accuracyG = CalculateChannelAccuracy(errorG);
        float accuracyB = CalculateChannelAccuracy(errorB);

        // RGBの平均精度をパーセントに変換
        return ((accuracyR + accuracyG + accuracyB) / 3.0f) * 100.0f;
    }

    /// <summary>
    /// 色成分1つの精度を算出する
    /// </summary>
    private static float CalculateChannelAccuracy(float error)
    {
        if (error <= Tolerance)
            return 1.0f;

        float normalizedError = Mathf.InverseLerp(
            Tolerance,
            MaxError,
            error
        );

        return 1.0f - normalizedError;
    }
}
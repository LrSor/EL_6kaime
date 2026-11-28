using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "ResultColorData", menuName = "Scriptable Objects/ResultColorData")]
public class ResultColorData : ScriptableObject
{
    #region 選択イラスト番号

    [Header("イラスト番号")]
    [SerializeField]
    [Tooltip("今回のゲームループで塗るイラストの番号")]
    private int illustrationNumber = -1;

    #endregion

    #region マテリアル適用カラー

    [Header("マテリアル適用カラー")]
    [SerializeField]
    [Tooltip("今回のゲームループで作成したマテリアル用カラーを格納するリスト")]
    private List<Color> materialColors = new List<Color>();

    #endregion

    #region 公開プロパティ

    public int IllustrationNumber => illustrationNumber;

    public List<Color> MaterialColors => materialColors;

    /// <summary>
    /// 選択したイラストの番号をセットする
    /// </summary>
    /// <param name="number"></param>
    public  void SetIllustrationNumber(int number)
    {
        illustrationNumber = number;
    }

    /// <summary>
    /// 選択したイラストデータをResetする
    /// </summary>
    public void ResetIllustrationNumber()
    {
        illustrationNumber = -1;
    }

    /// <summary>
    /// 作成したカラーデータを格納する
    /// </summary>
    /// <param name="color"></param>
    public void AddMaterialColor(Color color)
    {
        materialColors.Add(color);
    }

    /// <summary>
    /// 作成したマテリアルカラーのリストをリセットする
    /// </summary>
    public void ResetMaterialColors()
    {
        materialColors.Clear();
    }

    #endregion
}
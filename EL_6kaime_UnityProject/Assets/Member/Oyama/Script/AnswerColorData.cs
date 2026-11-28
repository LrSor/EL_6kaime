using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "AnswerColorData", menuName = "Scriptable Objects/AnswerColorData")]
public class AnswerColorData : ScriptableObject
{
    #region 正解マテリアルカラー

    [Header("正解マテリアルカラー")]
    [SerializeField]
    [Tooltip("正解マテリアルのカラー格納リスト")]
    private List<Color> answerColors = new List<Color>();

    #endregion

    #region 公開プロパティ

    public List<Color> AnswerColors => answerColors;

    #endregion
}

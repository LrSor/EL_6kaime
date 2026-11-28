
using System.Collections.Generic;
using UnityEngine;

public class PaintIllust : MonoBehaviour
{
    #region Inspector設定

    [Header("生成設定")]

    [Tooltip("生成するUIプレハブ")]
    [SerializeField]
    private List<GameObject> uiPrefabs = new List<GameObject>();

    [Tooltip("生成したUIを配置する親オブジェクト")]
    [SerializeField]
    private Transform myIllustRoot;

    #endregion

    #region Runtime変数

    public static PaintIllust Instance { get; private set; }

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

    #region イラストプレハブ生成

    /// <summary>
    /// UIプレハブを生成する
    /// </summary>
    public GameObject Generate(int number)
    {
        if (uiPrefabs == null || myIllustRoot == null)
        {
            Debug.LogWarning("UIプレハブリストまたは親オブジェクトが設定されていません。");
            return null;
        }

        if (number < 0 || number >= uiPrefabs.Count)
        {
            Debug.LogWarning("生成するイラスト番号が不正です。");
            return null;
        }

        if (uiPrefabs[number] == null)
        {
            Debug.LogWarning("指定されたイラストプレハブが設定されていません。");
            return null;
        }

        // 親オブジェクトの子として生成
        GameObject instance = Instantiate(uiPrefabs[number], myIllustRoot);

        RectTransform rectTransform = instance.GetComponent<RectTransform>();

        if (rectTransform != null)
        {
            rectTransform.localScale = Vector3.one;
        }

        return instance;
    }

    #endregion
}

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public enum ResultPhase
{
    None = -1,
    In,
    SetIllust,
    Paint,
    ScoreSet,
    ResultView,
    SceneChange,
}

public class ResultManager : MonoBehaviour
{
    #region Inspector設定

    [Header("リザルトカラーデータ")]
    [SerializeField]
    [Tooltip("ゲーム全体で共通して扱うリザルトカラーデータ")]
    private ResultColorData resultColorData;

    [Header("描画演出設定")]
    [SerializeField]
    [Tooltip("イラスト全体を描画するまでの時間")]
    private float paintDuration = 3.0f;

    [SerializeField]
    private AccuracyNumberDisplay accuracyNumberDisplay;

    [Header("シーンチェンジ設定")]
    [SerializeField]
    private GameObject SceneChangeRoot;

    [SerializeField]
    [Tooltip("リザルト表示後するまでの時間")]
    private float ResultViewElapsedTime = 3.0f;

    [SerializeField]
    private List<GameObject> ResultImages = new List<GameObject>();

    [SerializeField]
    private AudioSource ResultText ;

    [SerializeField] private FadeController _fadeControler;

    #endregion

    #region Runtime変数

    private ResultPhase resultPhase = ResultPhase.None;

    private IllustSet illustSet;

    // 描画経過時間
    private float paintElapsedTime = 0.0f;

    // シーンチェンジまでの経過時間
    private float sceneChangeElapsedTime = 0.0f;

    // 最終精度
    private float finalAccuracy = 0.0f;

    bool isChanged = false;

    #endregion

    #region 公開プロパティ

    public static ResultManager Instance { get; private set; }

    public ResultPhase CurrentPhase => resultPhase;

    public ResultColorData ResultColorData => resultColorData;
    public float FinalAccuracy => finalAccuracy;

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

        isChanged = false;
    }

    private void Start()
    {
        _fadeControler.FadeIn();
        ChangePhase(ResultPhase.In);
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void Update()
    {
        switch (resultPhase)
        {
            case ResultPhase.Paint:
                UpdatePaint();
                break;

            case ResultPhase.ResultView:
                UpdateResultView(); 
                break;

            case ResultPhase.SceneChange:
                UpdateSceneChange();
                break;
        }
    }

    #endregion

    #region フェーズ管理

    /// <summary>
    /// フェーズを変更する
    /// </summary>
    public void ChangePhase(ResultPhase nextPhase)
    {
        resultPhase = nextPhase;

        switch (resultPhase)
        {
            case ResultPhase.In:
                PhaseIn();
                break;

            case ResultPhase.SetIllust:
                PhaseSetIllust();
                break;

            case ResultPhase.Paint:
                PhasePaint();
                break;

            case ResultPhase.ScoreSet:
                PhaseScoreSet();
                break;

            case ResultPhase.ResultView:
                PhaseResultView();
                break;

            case ResultPhase.SceneChange:
                PhaseSceneChange();
                break;
        }
    }

    #endregion

    #region 各フェーズに切り替わる瞬間の処理 OnTime処理

    private void PhaseIn()
    {
        ChangePhase(ResultPhase.SetIllust);
    }

    private void PhaseSetIllust()
    {
        illustSet =
            PaintIllust.Instance.Generate(ResultColorData.IllustrationNumber)
            .GetComponentInChildren<IllustSet>();

        ChangePhase(ResultPhase.Paint);
    }

    private void PhasePaint()
    {
        // 描画時間をリセット
        paintElapsedTime = 0.0f;

        // 描画準備
        illustSet.BeginReveal();
    }

    private void PhaseScoreSet()
    {
        finalAccuracy = ColorAccuracyCalculator.Instance.CalculateAccuracy(
            illustSet.AnswerColorData,
            resultColorData
        );

        ChangePhase(ResultPhase.ResultView);
    }

    private void PhaseResultView()
    {
        int accuracy = Mathf.FloorToInt(finalAccuracy);

        accuracyNumberDisplay.SetNumber(accuracy);

        Debug.Log($"カラー精度：{accuracy}%");

       
    }

    private void PhaseSceneChange()
    {
        // 経過時間をリセット
        sceneChangeElapsedTime = 0.0f;

        // シーンチェンジ案内を表示
        if (SceneChangeRoot != null)
        {
            SceneChangeRoot.SetActive(true);
        }

        ResultText.Play();

        if (finalAccuracy >= 80.0f)
        {
            ResultImages[0].SetActive(true);
        }
        else if(finalAccuracy >= 30.0f)
        {
            ResultImages[1].SetActive(true);
        }
        else if(finalAccuracy < 30.0f)
        {
            ResultImages[2].SetActive(true);
        }
    }

    #endregion

    #region 各フェーズ更新処理

    /// <summary>
    /// イラスト描画処理
    /// </summary>
    private void UpdatePaint()
    {
        paintElapsedTime += Time.deltaTime;

        float progress = paintDuration <= 0.0f
            ? 1.0f
            : paintElapsedTime / paintDuration;

        illustSet.SetRevealProgress(progress);

        if (progress >= 1.0f)
        {
            ChangePhase(ResultPhase.ScoreSet);
        }
    }

    private void UpdateSceneChange()
    {
        sceneChangeElapsedTime += Time.deltaTime;

        // 左クリックされたらシーンチェンジ
        if (Mouse.current != null &&
            Mouse.current.leftButton.wasPressedThisFrame)
        {
            ExecuteSceneChange();
            return;
        }

    }

    /// <summary>
    /// シーンチェンジ待機処理
    /// </summary>
    private void UpdateResultView()
    {
        sceneChangeElapsedTime += Time.deltaTime;


        // 一定時間経過したらシーンチェンジ
        if (sceneChangeElapsedTime >= ResultViewElapsedTime)
        {
            ChangePhase(ResultPhase.SceneChange);
        }
    }

    #endregion

    #region シーンチェンジ処理

    /// <summary>
    /// シーンチェンジを実行する
    /// </summary>
    private void ExecuteSceneChange()
    {
        // 二重実行防止
        if (resultPhase != ResultPhase.SceneChange)
            return;

        if (isChanged) return;

        resultColorData.ResetMaterialColors();
        //resultColorData.ResetIllustrationNumber();

        isChanged = true;

        Debug.Log("シーンチェンジ!");
        _fadeControler.FadeOutWithChangeScene();
    }

    #endregion
}
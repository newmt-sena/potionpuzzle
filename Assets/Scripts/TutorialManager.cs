using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class TutorialManager : MonoBehaviour
{
    public static TutorialManager Instance { get; private set; }

    // チュートリアルの手順（ゲームの実際の操作順に合わせて増減してください）
    public enum TutorialStep
    {
        // --- 調合パート ---
        SelectIngredientA = 0,  // 1つ目の素材を選ぶ
        SelectIngredientB = 1,  // 2つ目の素材を選ぶ
        SetTemperature = 2,     // 温度を設定する
        BrewPotion = 3,         // 調合ボタンを押す
        CheckBrewResult = 4,    // 調合結果（色・香り）を確認する
        TastePotion = 5,        // 試飲ボタンを押す
        CheckTasteResult = 6,   // 試飲結果（味・効果）を確認する

        // --- 推理・手帳パート ---
        OpenNotebook = 7,           // 手帳を開く
        CheckHintMemo = 8,          // 先代の制作メモ（ヒント）を確認する
        SelectIngredientA_Note = 9, // 手帳で素材Aを選ぶ
        SelectIngredientB_Note = 10,// 手帳で素材Bを選ぶ
        SelectColor = 11,           // 手帳で色を選ぶ
        SelectScent = 12,           // 手帳で香りを選ぶ
        SelectEffect = 13,          // 手帳で効果を選ぶ
        ConfirmRecipe = 14,         // 確定（ハンコ）ボタンを押して推理を確定する

        Completed = 99
    }

    [Serializable]
    public struct StepArrow
    {
        public TutorialStep step;
        public Image arrowImage;          // 矢印Image
        public GameObject highlightFrame; // ★ セットで表示する枠（点滅なし）
        public float frameDuration;       // ★ 枠を表示する秒数（例：2.5f。0以下ならデフォルト値を使用）
    }

    [Header("ステップごとの矢印設定")]
    [SerializeField] private StepArrow[] stepArrows;

    [Header("枠演出の設定")]
    [SerializeField] private float defaultFrameDuration = 2.5f; // 2-3秒想定

    [Header("手帳チュートリアルの対象ページ")]
    [SerializeField] private int tutorialRecipePageIndex = 0;

    [Header("デバッグ設定")]
    [SerializeField] private bool forcePlayInEditor = false; // エディタ上で毎回テストしたいとき用

    private Coroutine hideFrameCoroutine;
    private int currentIndex = -1;
    private bool isTutorialActive = false;
    private bool isPausedByPage = false;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        Debug.Log($"[TutorialManager.Start] step={GameFlowManager.Instance?.CurrentTutorialStep}");
        RefreshArrows();
    }

    private void Update()
    {
        if (Time.timeScale == 0f) return;
        // 既存のチュートリアル進行処理
    }

    /// <summary>
    /// 手帳の現在ページに合わせて、推理・手帳パートの矢印表示を切り替える
    /// </summary>
    public void SetNotebookPageIndex(int pageIndex)
    {
        if (GameFlowManager.Instance == null || GameFlowManager.Instance.HasSeenTutorial)
        {
            isPausedByPage = false;
            return;
        }

        TutorialStep step = GameFlowManager.Instance.CurrentTutorialStep;
        if (!IsNotebookStep(step))
        {
            isPausedByPage = false;
            return;
        }

        bool isTargetPage = (pageIndex == tutorialRecipePageIndex);
        isPausedByPage = !isTargetPage;

        if (!isTargetPage)
        {
            HideAllArrows();
        }
        else
        {
            RefreshArrows();
        }
    }

    private bool IsNotebookStep(TutorialStep step)
    {
        return step == TutorialStep.CheckHintMemo ||
           step == TutorialStep.SelectIngredientA_Note ||
           step == TutorialStep.SelectIngredientB_Note ||
           step == TutorialStep.SelectColor ||
           step == TutorialStep.SelectScent ||
           step == TutorialStep.SelectEffect;
    }

    /// <summary>
    /// 現在の進行状況に合わせて、このシーン内の矢印表示を更新する
    /// </summary>
    public void RefreshArrows()
    {
        Debug.Log($"[TutorialManager.RefreshArrows] step={GameFlowManager.Instance?.CurrentTutorialStep}, pausedByPage={isPausedByPage}");
        HideAllArrows();

        if (isPausedByPage)
        {
            return;
        }

        bool isCompleted = GameFlowManager.Instance != null && GameFlowManager.Instance.HasSeenTutorial;
#if UNITY_EDITOR
        if (forcePlayInEditor) isCompleted = false;
#endif

        if (isCompleted || GameFlowManager.Instance == null || stepArrows == null)
        {
            isTutorialActive = false;
            return;
        }

        TutorialStep currentStep = GameFlowManager.Instance.CurrentTutorialStep;
        if (currentStep == TutorialStep.Completed)
        {
            isTutorialActive = false;
            return;
        }

        isTutorialActive = true;
        currentIndex = -1;

        float activeFrameDuration = 0f;
        bool hasMatchedStep = false;

        for (int i = 0; i < stepArrows.Length; i++)
        {
            if (stepArrows[i].step == currentStep)
            {
                if (stepArrows[i].arrowImage != null)
                {
                    stepArrows[i].arrowImage.gameObject.SetActive(true);
                }

                if (stepArrows[i].highlightFrame != null)
                {
                    stepArrows[i].highlightFrame.SetActive(true);
                }

                if (!hasMatchedStep)
                {
                    currentIndex = i;
                    activeFrameDuration = stepArrows[i].frameDuration > 0f
                        ? stepArrows[i].frameDuration
                        : defaultFrameDuration;
                    hasMatchedStep = true;
                }
            }
        }

        if (hasMatchedStep && activeFrameDuration > 0f)
        {
            hideFrameCoroutine = StartCoroutine(HideFramesAfterDelay(currentStep, activeFrameDuration));
        }
    }

    private IEnumerator HideFramesAfterDelay(TutorialStep targetStep, float delay)
    {
        yield return new WaitForSeconds(delay);

        // すでに別のステップに進んでいたら何もしない
        if (GameFlowManager.Instance == null || GameFlowManager.Instance.CurrentTutorialStep != targetStep)
        {
            hideFrameCoroutine = null;
            yield break;
        }

        if (stepArrows != null)
        {
            for (int i = 0; i < stepArrows.Length; i++)
            {
                if (stepArrows[i].step == targetStep && stepArrows[i].highlightFrame != null)
                {
                    stepArrows[i].highlightFrame.SetActive(false);
                }
            }
        }

        hideFrameCoroutine = null;

        // 試飲結果の確認枠が消えたタイミングで、自動的に「手帳を開く」へ移行する
        if (targetStep == TutorialStep.CheckBrewResult)
        {
            CompleteStep(TutorialStep.CheckBrewResult, TutorialStep.TastePotion);
        }
        else if (targetStep == TutorialStep.CheckTasteResult)
        {
            CompleteStep(TutorialStep.CheckTasteResult, TutorialStep.OpenNotebook);
        }
        else if (targetStep == TutorialStep.CheckHintMemo)
        {
            CompleteStep(TutorialStep.CheckHintMemo, TutorialStep.SelectIngredientA_Note);
        }
    }

    /// <summary>
    /// ステップ完了を通知し、次のステップへ進めて現在のシーンの矢印を更新する
    /// </summary>
    public void CompleteStep(TutorialStep completedStep, TutorialStep nextStep)
    {
        if (GameFlowManager.Instance == null) return;

        GameFlowManager.Instance.AdvanceTutorialStep(completedStep, nextStep);
        RefreshArrows();
    }

    public void StartTutorial()
    {
        isPausedByPage = false;
        isTutorialActive = true;
        currentIndex = 0;
        ShowCurrentArrow();
    }

    /// <summary>
    /// 各UIボタンや処理側から「この操作が行われた」と通知するメソッド
    /// </summary>
    public void NotifyStepCompleted(TutorialStep completedStep)
    {
        if (!isTutorialActive) return;
        if (currentIndex < 0 || currentIndex >= stepArrows.Length) return;

        // 今指示しているステップと一致したら次へ進める
        if (stepArrows[currentIndex].step == completedStep)
        {
            SetArrowActive(currentIndex, false);
            currentIndex++;

            TutorialStep nextStep = (currentIndex < stepArrows.Length)
                ? stepArrows[currentIndex].step
                : TutorialStep.Completed;

            if (GameFlowManager.Instance != null)
            {
                GameFlowManager.Instance.AdvanceTutorialStep(completedStep, nextStep);
            }

            if (currentIndex < stepArrows.Length)
            {
                ShowCurrentArrow();
            }
            else
            {
                FinishTutorial();
            }
        }
    }

    /// <summary>
    /// チュートリアルを途中スキップしたい場合用
    /// </summary>
    public void SkipTutorial()
    {
        HideAllArrows();
        FinishTutorial();
    }

    private void ShowCurrentArrow()
    {
        HideAllArrows();
        SetArrowActive(currentIndex, true);
    }

    private void SetArrowActive(int index, bool active)
    {
        if (index < 0 || index >= stepArrows.Length) return;
        if (stepArrows[index].arrowImage != null)
        {
            stepArrows[index].arrowImage.gameObject.SetActive(active);
        }
    }

    private void HideAllArrows()
    {
        if (hideFrameCoroutine != null)
        {
            StopCoroutine(hideFrameCoroutine);
            hideFrameCoroutine = null;
        }

        if (stepArrows == null) return;
        for (int i = 0; i < stepArrows.Length; i++)
        {
            if (stepArrows[i].arrowImage != null)
            {
                stepArrows[i].arrowImage.gameObject.SetActive(false);
            }
            if (stepArrows[i].highlightFrame != null)
            {
                stepArrows[i].highlightFrame.SetActive(false);
            }
        }
    }

    private void FinishTutorial()
    {
        isTutorialActive = false;
        currentIndex = -1;

        if (GameFlowManager.Instance != null)
        {
            GameFlowManager.Instance.HasSeenTutorial = true;
        }
    }
}
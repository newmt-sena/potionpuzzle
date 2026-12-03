using System;
using UnityEngine;
using UnityEngine.UI;

public class TutorialManager : MonoBehaviour
{
    public static TutorialManager Instance { get; private set; }

    // チュートリアルの手順（ゲームの実際の操作順に合わせて増減してください）
    public enum TutorialStep
    {
        SelectIngredient = 0, // 例：素材を選ぶ
        SetTemperature = 1, // 例：温度を設定する
        BrewPotion = 2, // 例：調合（または試飲）ボタンを押す
        TastePotion = 3,
        OpenNotebook = 4, // 例：手帳を開く
        ConfirmRecipe = 5, // 例：推理して確定する
        ingredientA = 6,
        ingredientB = 7,
        Color= 8,
        Scene= 9,
        Effect= 10,
        Completed = 99
    }

    [Serializable]
    public struct StepArrow
    {
        public TutorialStep step;
        public Image arrowImage; // その手順で表示する矢印Image（向きや位置を事前にUI上で配置）
    }

    [Header("ステップごとの矢印設定")]
    [SerializeField] private StepArrow[] stepArrows;

    [Header("デバッグ設定")]
    [SerializeField] private bool forcePlayInEditor = false; // エディタ上で毎回テストしたいとき用

    private int currentIndex = -1;
    private bool isTutorialActive = false;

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

    /// <summary>
    /// 現在の進行状況に合わせて、このシーン内の矢印表示を更新する
    /// </summary>
    public void RefreshArrows()
    {
        Debug.Log($"[TutorialManager.RefreshArrows] step={GameFlowManager.Instance?.CurrentTutorialStep}");
        HideAllArrows();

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

        for (int i = 0; i < stepArrows.Length; i++)
        {
            if (stepArrows[i].step == currentStep && stepArrows[i].arrowImage != null)
            {
                stepArrows[i].arrowImage.gameObject.SetActive(true);
                if (currentIndex == -1)
                {
                    currentIndex = i;
                }
            }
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
        if (stepArrows == null) return;
        for (int i = 0; i < stepArrows.Length; i++)
        {
            if (stepArrows[i].arrowImage != null)
            {
                stepArrows[i].arrowImage.gameObject.SetActive(false);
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
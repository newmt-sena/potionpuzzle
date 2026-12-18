using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameFlowManager : MonoBehaviour
{
    private CommonOptionController currentOptionController;
    public static GameFlowManager Instance { get; private set; }
    private const string FlowSaveKey = "GameFlowManager_State_v1";

    [Serializable]
    private class FlowSaveData
    {
        public bool hasSeenTutorial;
        public int currentTutorialStep;
        public bool hasSeenInterlude;
        public bool hasReachedMainLoop;
    }

    public enum StoryMode
    {
        Opening,
        Ending
    }

    public enum DialogueMode
    {
        Intro,
        Interlude,
        Ending // ★ 追加：エピローグ前のエンディング会話
    }

    [Header("シーン名設定")]
    [SerializeField] private string titleSceneName = "titlescene";
    [SerializeField] private string storySceneName = "storyscene";
    [SerializeField] private string dialogueSceneName = "TalkScene"; // 実際の会話シーン名に合わせる
    [SerializeField] private string mixingSceneName = "MixingScene";     // 実際の調合シーン名に合わせる
    //[SerializeField] private string bonusSceneName = "BonusScene";

    [Header("幕間・エンディング条件")]
    [SerializeField] private int interludeRequiredCount = 1; // 幕間に入るために必要な埋まり数

    //[Header("現在の進行状態")]
    public StoryMode CurrentStoryMode { get; private set; } = StoryMode.Opening;
    public DialogueMode CurrentDialogueMode { get; private set; } = DialogueMode.Intro;
    public TutorialManager.TutorialStep CurrentTutorialStep { get; private set; }
        = TutorialManager.TutorialStep.SelectIngredientA;

    public bool HasReachedMainLoop { get; private set; } = false;

    private bool hasSeenTutorial = false;
    public bool HasSeenTutorial
    {
        get => hasSeenTutorial;
        set
        {
            if (hasSeenTutorial == value) return;
            hasSeenTutorial = value;
            SaveFlowState();
        }
    }

    public bool HasSeenInterlude { get; set; } = false;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        LoadFlowState();
    }

    public void ReturnToTitle()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(titleSceneName);
    }

    //public void OpenBonusScene()
    //{
    //    Time.timeScale = 1f;
    //    SceneManager.LoadScene(bonusSceneName);
    //}

    public void RegisterOptionController(CommonOptionController controller)
    {
        if (controller == null) return;
        currentOptionController = controller;
    }

    public void UnregisterOptionController(CommonOptionController controller)
    {
        if (controller != null && currentOptionController == controller)
        {
            currentOptionController = null;
        }
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            HandleEscapeKey();
        }
    }

    private void HandleEscapeKey()
    {
        if (currentOptionController == null) return;

        if (currentOptionController.IsOptionOpen)
        {
            if (currentOptionController.CanCloseOption())
            {
                currentOptionController.CloseOption();
            }
        }
        else if (currentOptionController.CanOpenOption())
        {
            currentOptionController.OpenOption();
        }
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (currentOptionController == null)
        {
            currentOptionController = FindFirstObjectByType<CommonOptionController>();
        }
    }

    /// <summary>
    /// ニューゲーム開始（タイトル画面から呼ぶ）
    /// </summary>
    public void StartNewGame()
    {
        RecipeDataStore.ResetAll();

        hasSeenTutorial = false;
        CurrentTutorialStep = TutorialManager.TutorialStep.SelectIngredientA;
        HasSeenInterlude = false;
        HasReachedMainLoop = false;
        CurrentStoryMode = StoryMode.Opening;
        CurrentDialogueMode = DialogueMode.Intro;
        Time.timeScale = 1f;

        SaveFlowState();

        SceneManager.LoadScene(storySceneName);
    }

    public bool CanContinueGame()
    {
        return RecipeDataStore.HasSavedProgress() || HasReachedMainLoop;
    }

    public void ContinueGame()
    {
        Debug.Log($"ContinueGame開始 / HasSavedProgress={RecipeDataStore.HasSavedProgress()} / HasSeenInterlude={HasSeenInterlude} / confirmed={GetSavedConfirmedCount()} / mixingSceneName={mixingSceneName}");

        if (!CanContinueGame())
        {
            StartNewGame();
            return;
        }

        Time.timeScale = 1f;

        // もし規定数に到達していて、まだ幕間を見ていない状態なら幕間会話へ
        int confirmedCount = GetSavedConfirmedCount();
        if (!HasSeenInterlude && confirmedCount >= interludeRequiredCount)
        {
            StartInterludeDialogue();
            return;
        }

        // それ以外は調合シーンへ復帰（手帳やログは RecipeDataStore から自動復元される）
        SceneManager.LoadScene(mixingSceneName);
    }

    private int GetSavedConfirmedCount()
    {
        int count = 0;
        foreach (var pair in RecipeDataStore.SavedPages)
        {
            if (pair.Value != null && pair.Value.isConfirmed)
            {
                count++;
            }
        }
        return count;
    }

    /// <summary>
    /// storyscene（紙芝居）が終わったときに呼ぶ
    /// </summary>
    public void OnStoryFinished()
    {
        Time.timeScale = 1f;

        if (CurrentStoryMode == StoryMode.Opening)
        {
            CurrentDialogueMode = DialogueMode.Intro;
            SceneManager.LoadScene(dialogueSceneName);
        }
        else if (CurrentStoryMode == StoryMode.Ending)
        {
            SceneManager.LoadScene(titleSceneName);
        }
    }

    /// <summary>
    /// 会話シーンが終わったときに呼ぶ
    /// </summary>
    public void OnDialogueFinished()
    {
        Time.timeScale = 1f;

        if (CurrentDialogueMode == DialogueMode.Intro)
        {
            HasReachedMainLoop = true;
            SaveFlowState();
            SceneManager.LoadScene(mixingSceneName);
        }
        else if (CurrentDialogueMode == DialogueMode.Interlude)
        {
            SceneManager.LoadScene(mixingSceneName);
        }
        else if (CurrentDialogueMode == DialogueMode.Ending)
        {
            // エンディング会話が終わってからエピローグ紙芝居へ進む
            CurrentStoryMode = StoryMode.Ending;
            SceneManager.LoadScene(storySceneName);
        }
    }

    /// <summary>
    /// 現在の埋まり数を渡して、幕間へ進むべきか判定する
    /// </summary>
    public bool TryStartInterludeByCount(int unlockedCount)
    {
        if (HasSeenInterlude) return false;
        if (unlockedCount < interludeRequiredCount) return false;

        StartInterludeDialogue();
        return true;
    }

    /// <summary>
    /// 幕間会話を開始する（調合／手帳側で一定数到達時に呼ぶ）
    /// </summary>
    public void StartInterludeDialogue()
    {
        if (HasSeenInterlude) return;

        HasSeenInterlude = true;
        CurrentDialogueMode = DialogueMode.Interlude;
        SaveFlowState();
        Time.timeScale = 1f;
        SceneManager.LoadScene(dialogueSceneName);
    }

    /// <summary>
    /// エンディング紙芝居を開始する（手帳コンプリート時に呼ぶ）
    /// </summary>
    public void StartEndingStory()
    {
        CurrentDialogueMode = DialogueMode.Ending;
        Time.timeScale = 1f;
        SceneManager.LoadScene(dialogueSceneName);
    }

    /// <summary>
    /// チュートリアル関連
    /// </summary>
    public void AdvanceTutorialStep(TutorialManager.TutorialStep completedStep, TutorialManager.TutorialStep nextStep)
    {
        if (HasSeenTutorial) return;

        // 期待しているステップが完了したときだけ進める（順序ズレ防止）
        if (CurrentTutorialStep == completedStep)
        {
            CurrentTutorialStep = nextStep;
            if (CurrentTutorialStep == TutorialManager.TutorialStep.Completed)
            {
                hasSeenTutorial = true;
            }
            SaveFlowState();
        }
    }

    public void ResetTutorial()
    {
        hasSeenTutorial = false;
        CurrentTutorialStep = TutorialManager.TutorialStep.SelectIngredientA;
        SaveFlowState();
    }

    public void SaveFlowState()
    {
        var data = new FlowSaveData
        {
            hasSeenTutorial = hasSeenTutorial,
            currentTutorialStep = (int)CurrentTutorialStep,
            hasSeenInterlude = HasSeenInterlude,
            hasReachedMainLoop = HasReachedMainLoop
        };

        string json = JsonUtility.ToJson(data);
        PlayerPrefs.SetString(FlowSaveKey, json);
        PlayerPrefs.Save();
    }

    public void LoadFlowState()
    {
        hasSeenTutorial = false;
        CurrentTutorialStep = TutorialManager.TutorialStep.SelectIngredientA;
        HasSeenInterlude = false;
        HasReachedMainLoop = false;

        if (!PlayerPrefs.HasKey(FlowSaveKey)) return;

        string json = PlayerPrefs.GetString(FlowSaveKey, string.Empty);
        if (string.IsNullOrEmpty(json)) return;

        var data = JsonUtility.FromJson<FlowSaveData>(json);
        if (data == null) return;

        hasSeenTutorial = data.hasSeenTutorial;
        HasSeenInterlude = data.hasSeenInterlude;
        HasReachedMainLoop = data.hasReachedMainLoop;

        var loadedStep = (TutorialManager.TutorialStep)data.currentTutorialStep;
        if (Enum.IsDefined(typeof(TutorialManager.TutorialStep), loadedStep))
        {
            CurrentTutorialStep = loadedStep;
        }
    }

    /// <summary>
    /// ゲームを終了する
    /// </summary>
    public void QuitGame()
    {
        Time.timeScale = 1f;

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
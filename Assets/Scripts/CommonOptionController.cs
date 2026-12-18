using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using UnityEngine.EventSystems;
using System;
using System.Collections.Generic;

public class CommonOptionController : MonoBehaviour
{
    [Serializable]
    public struct ResolutionPreset
    {
        public string label;
        public int width;
        public int height;
    }

    private const string ScreenModeKey = "Option_Fullscreen_v1";
    private const string ResolutionIndexKey = "Option_ResolutionIndex_v1";

    [Header("UI参照")]
    [SerializeField] private GameObject optionPanel;     // 設定ウィンドウ本体（Panel）
    [SerializeField] private Button openButton;          // オプションを開くボタン
    [SerializeField] private Button closeButton;         // 設定ウィンドウを閉じるボタン
    [SerializeField] private Slider bgmSlider;           // BGM音量スライダー
    [SerializeField] private Slider seSlider;            // SE音量スライダー
    [SerializeField] private Button quitOrTitleButton;   // ゲーム終了 または タイトルへ戻るボタン

    [Header("画面表示・解像度UI参照")]
    [SerializeField] private Toggle fullscreenToggle;          // ON: フルスクリーン / OFF: ウィンドウ
    [SerializeField] private TMP_Dropdown resolutionDropdown; // 解像度選択ドロップダウン

    [Header("解像度プリセット（16:9基準）")]
    [SerializeField]
    private List<ResolutionPreset> resolutions = new List<ResolutionPreset>
    {
        new ResolutionPreset { label = "960 x 540", width = 960, height = 540 },
        new ResolutionPreset { label = "1280 x 720", width = 1280, height = 720 },
        new ResolutionPreset { label = "1920 x 1080", width = 1920, height = 1080 }
        
    };
    private const int FullscreenWidth = 1920;
    private const int FullscreenHeight = 1080;


    [Header("遷移設定")]
    [SerializeField] private bool isReturnToTitle = true; // trueならタイトルシーンへ、falseならアプリ終了
    [SerializeField] private string titleSceneName = "TitleScene";

    [Header("PC操作設定")]
    [SerializeField] private bool enableEscapeKey = true;

    [Header("チュートリアル連動（任意）")]
    [SerializeField] private Canvas tutorialArrowTarget;
    private bool wasTutorialArrowActive;
    
    private bool isInitialized = false;
    private bool isApplyingDisplayUI = false;

    private void Awake()
    {
        // ★ 起動した瞬間に確実にボタンのイベント登録を行う（Awakeを使うことで初回クリック漏れを防ぐ）
        if (openButton != null) openButton.onClick.AddListener(OpenOption);
        if (closeButton != null) closeButton.onClick.AddListener(CloseOption);

        if (quitOrTitleButton != null)
        {
            if (isReturnToTitle)
                quitOrTitleButton.onClick.AddListener(ReturnToTitle);
            else
                quitOrTitleButton.onClick.AddListener(QuitGame);
        }

        // スライダーのイベント登録
        if (bgmSlider != null) bgmSlider.onValueChanged.AddListener(OnBgmChanged);
        if (seSlider != null) seSlider.onValueChanged.AddListener(OnSeChanged);

        // 画面表示・解像度のイベント登録
        if (fullscreenToggle != null) fullscreenToggle.onValueChanged.AddListener(OnFullscreenChanged);
        if (resolutionDropdown != null) resolutionDropdown.onValueChanged.AddListener(OnResolutionChanged);
    }

    private void Start()
    {
        // 起動時にオプションパネルを確実に閉じておく
        if (optionPanel != null)
        {
            optionPanel.SetActive(false);
        }

        // 保存されている音量をロードしてスライダーとシステムに反映
        float savedBgm = PlayerPrefs.GetFloat("BGM_Volume", 1f);
        float savedSe = PlayerPrefs.GetFloat("SE_Volume", 1f);

        if (bgmSlider != null) bgmSlider.value = savedBgm;
        if (seSlider != null) seSlider.value = savedSe;

        ApplyVolume(savedBgm, savedSe);

        // 保存されている画面表示・解像度をロードして適用・UI反映
        ApplySavedDisplaySettings();
        SetupDisplayUI();

        if (GameFlowManager.Instance != null)
        {
            GameFlowManager.Instance.RegisterOptionController(this);
        }

        isInitialized = true;
    }


    public bool IsOptionOpen => optionPanel != null && optionPanel.activeSelf;

    public bool CanOpenOption()
    {
        if (!enableEscapeKey || optionPanel == null || optionPanel.activeSelf)
        {
            return false;
        }

        if (openButton != null)
        {
            bool canClickOpen = openButton.gameObject.activeInHierarchy && openButton.interactable;
            Debug.Log($"[CanOpenOption] openButton activeInHierarchy={openButton.gameObject.activeInHierarchy}, interactable={openButton.interactable}");
            return canClickOpen;
        }

        return true;
    }

    public bool CanCloseOption()
    {
        return enableEscapeKey
        && optionPanel != null
        && optionPanel.activeSelf
        && !IsDropdownExpanded();
    }

    private void OnEnable()
    {
        if (GameFlowManager.Instance != null)
        {
            GameFlowManager.Instance.RegisterOptionController(this);
        }
    }

    private void OnDisable()
    {
        if (GameFlowManager.Instance != null && !gameObject.scene.isLoaded)
        {
            GameFlowManager.Instance.UnregisterOptionController(this);
        }
    }

    public void OpenOption()
    {
        if (IsOptionOpen) return;

        if (tutorialArrowTarget != null)
        {
            wasTutorialArrowActive = tutorialArrowTarget.enabled;
            tutorialArrowTarget.enabled = false;
        }

        if (optionPanel != null)
        {
            optionPanel.SetActive(true);
            optionPanel.transform.SetAsLastSibling(); // 手前に表示

            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }
        }

        SetupDisplayUI();

        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.PlaySE(SoundManager.SEType.UI_Option); // または UI_Click
        }

        Time.timeScale = 0f; // ポーズ
    }

    public void CloseOption()
    {
        if (!IsOptionOpen)
        {
            Time.timeScale = 1f;
            return;
        }

        if (tutorialArrowTarget != null)
        {
            tutorialArrowTarget.enabled=wasTutorialArrowActive;
        }

        if (optionPanel != null)
        {
            optionPanel.SetActive(false);
        }

        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }

        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.PlaySE(SoundManager.SEType.UI_Cancel);
        }
        Time.timeScale = 1f; // 再開
    }

    private void OnDestroy()
    {
        
        if (GameFlowManager.Instance != null)
        {
            GameFlowManager.Instance.UnregisterOptionController(this);
        }
    }

    private void ApplySavedDisplaySettings()
    {
        int defaultIndex = GetDefaultResolutionIndex();
        int savedIndex = Mathf.Clamp(PlayerPrefs.GetInt(ResolutionIndexKey, defaultIndex), 0, Mathf.Max(0, resolutions.Count - 1));
        bool isFullscreen = PlayerPrefs.GetInt(ScreenModeKey, 1) == 1;

        ApplyResolutionAndMode(savedIndex, isFullscreen, savePrefs: false);
    }

    private void SetupDisplayUI()
    {
        isApplyingDisplayUI = true;

        int defaultIndex = GetDefaultResolutionIndex();
        int savedIndex = Mathf.Clamp(PlayerPrefs.GetInt(ResolutionIndexKey, defaultIndex), 0, Mathf.Max(0, resolutions.Count - 1));
        bool isFullscreen = PlayerPrefs.GetInt(ScreenModeKey, 1) == 1;

        if (resolutionDropdown != null && resolutions != null && resolutions.Count > 0)
        {
            resolutionDropdown.ClearOptions();
            List<string> options = new List<string>();
            for (int i = 0; i < resolutions.Count; i++)
            {
                options.Add(resolutions[i].label);
            }
            resolutionDropdown.AddOptions(options);
            resolutionDropdown.value = savedIndex;
            resolutionDropdown.RefreshShownValue();
        }

        if (fullscreenToggle != null)
        {
            fullscreenToggle.isOn = isFullscreen;
        }

        UpdateResolutionDropdownVisibility(isFullscreen);

        isApplyingDisplayUI = false;
    }

    private void OnFullscreenChanged(bool isFullscreen)
    {
        UpdateResolutionDropdownVisibility(isFullscreen);

        if (isApplyingDisplayUI) return;

        int defaultIndex = GetDefaultResolutionIndex();
        int fallbackIndex = Mathf.Clamp(PlayerPrefs.GetInt(ResolutionIndexKey, defaultIndex), 0, Mathf.Max(0, resolutions.Count - 1));
        int targetIndex = resolutionDropdown != null ? resolutionDropdown.value : fallbackIndex;

        ApplyResolutionAndMode(targetIndex, isFullscreen, savePrefs: true);

        if (isInitialized && SoundManager.Instance != null)
        {
            SoundManager.Instance.PlaySE(SoundManager.SEType.UI_Click);
        }
    }

    private void UpdateResolutionDropdownVisibility(bool isFullscreen)
    {
        if (resolutionDropdown == null) return;

        if (isFullscreen)
        {
            resolutionDropdown.Hide();
        }

        resolutionDropdown.gameObject.SetActive(!isFullscreen);
    }
    private void OnResolutionChanged(int index)
    {
        if (isApplyingDisplayUI) return;

        bool isFullscreen = fullscreenToggle != null
            ? fullscreenToggle.isOn
            : (PlayerPrefs.GetInt(ScreenModeKey, 1) == 1);

        ApplyResolutionAndMode(index, isFullscreen, savePrefs: true);

        if (isInitialized && SoundManager.Instance != null)
        {
            SoundManager.Instance.PlaySE(SoundManager.SEType.UI_Click);
        }
    }

    private void ApplyResolutionAndMode(int resIndex, bool isFullscreen, bool savePrefs)
    {
        FullScreenMode mode = isFullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;

        int clampedIndex = 0;
        if (resolutions != null && resolutions.Count > 0)
        {
            clampedIndex = Mathf.Clamp(resIndex, 0, resolutions.Count - 1);
        }

        if (isFullscreen)
        {
            // フルスクリーン時は 1920x1080 固定（ウィンドウ用解像度インデックスは上書きしない）
            Screen.SetResolution(FullscreenWidth, FullscreenHeight, mode);

            if (savePrefs)
            {
                PlayerPrefs.SetInt(ScreenModeKey, 1);
                PlayerPrefs.Save();
            }
        }
        else
        {
            if (resolutions != null && resolutions.Count > 0)
            {
                var preset = resolutions[clampedIndex];
                Screen.SetResolution(preset.width, preset.height, mode);
            }
            else
            {
                Screen.fullScreenMode = mode;
            }

            if (savePrefs)
            {
                PlayerPrefs.SetInt(ScreenModeKey, 0);
                PlayerPrefs.SetInt(ResolutionIndexKey, clampedIndex);
                PlayerPrefs.Save();
            }
        }
    }

    private int GetDefaultResolutionIndex()
    {
        if (resolutions == null) return 0;

        for (int i = 0; i < resolutions.Count; i++)
        {
            if (resolutions[i].width == 1920 && resolutions[i].height == 1080)
            {
                return i;
            }
        }
        return 0;
    }

    private void OnBgmChanged(float value)
    {
        PlayerPrefs.SetFloat("BGM_Volume", value);
        PlayerPrefs.Save();
        ApplyVolume(value, seSlider != null ? seSlider.value : 1f);
    }

    private void OnSeChanged(float value)
    {
        PlayerPrefs.SetFloat("SE_Volume", value);
        PlayerPrefs.Save();
        ApplyVolume(bgmSlider != null ? bgmSlider.value : 1f, value);
                
    }

    public bool IsDropdownExpanded()
    {
        if (resolutionDropdown == null) return false;
        return resolutionDropdown.transform.Find("Dropdown List") != null;
    }


    public void PlaySliderSe()
    {
        
        if (isInitialized && SoundManager.Instance != null)
        {
            SoundManager.Instance.PlaySE(SoundManager.SEType.UI_Slider);
        }
    }

    private void ApplyVolume(float bgmVol, float seVol)
    {
        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.SetBGMVolume(bgmVol);
            SoundManager.Instance.SetSEVolume(seVol);
        }
    }

    private void ReturnToTitle()
    {
        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.PlaySE(SoundManager.SEType.UI_Click);
        }
        Time.timeScale = 1f;
        SceneManager.LoadScene(titleSceneName);
    }

    private void QuitGame()
    {
        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.PlaySE(SoundManager.SEType.UI_Click);
        }

        Time.timeScale = 1f;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
using UnityEngine;
using UnityEngine.UI;

public class TitleSceneController : MonoBehaviour
{
    [SerializeField] private Button newGameButton;
    [SerializeField] private Button continueButton;
    [SerializeField] private Button quitButton;

    private void Start()
    {
        SoundManager.Instance.PlayBGM(SoundManager.BGMType.Title);
        

        if (newGameButton != null)
        {
           
            newGameButton.onClick.RemoveAllListeners();
            newGameButton.onClick.AddListener(() =>
            {
                SoundManager.Instance.PlaySE(SoundManager.SEType.UI_Click);
                if (GameFlowManager.Instance != null)
                {
                    GameFlowManager.Instance.StartNewGame();
                }
            });
        }

        if (continueButton != null)
        {
            continueButton.onClick.RemoveAllListeners();
            continueButton.interactable = GameFlowManager.Instance != null && GameFlowManager.Instance.CanContinueGame();
            continueButton.onClick.AddListener(() =>
            {
                SoundManager.Instance.PlaySE(SoundManager.SEType.UI_Click);
                if (GameFlowManager.Instance != null)
                {
                    GameFlowManager.Instance.ContinueGame();
                }
            });
        }

        if (quitButton != null)
        {
            quitButton.onClick.RemoveAllListeners();
            quitButton.onClick.AddListener(() =>
            {
                SoundManager.Instance.PlaySE(SoundManager.SEType.UI_Click);
                if (GameFlowManager.Instance != null)
                {
                    GameFlowManager.Instance.QuitGame();
                }
                else
                {
                    #if UNITY_EDITOR
                    UnityEditor.EditorApplication.isPlaying = false;
                    #else
                    Application.Quit();
                    #endif
                }
            });
        }
    }
}
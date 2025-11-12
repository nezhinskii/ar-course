using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UIManager : MonoBehaviour
{
    [Header("Panels")]
    [SerializeField] private GameObject mainMenuPanel;
    [SerializeField] private GameObject fieldSetupPanel;
    [SerializeField] private GameObject inGamePanel;
    [SerializeField] private GameObject pauseMenuPanel;
    [SerializeField] private GameObject notEnoughtPlayingFiledPanel;
    [SerializeField] private GameObject screenshotPanel;

    [Header("Main Menu Panel Interface")]
    [SerializeField] private Button startGameButton;
    [SerializeField] private Button prepareFieldButton;
    [SerializeField] private Button mainMenuleaderboardButton;

    [Header("Pause Menu Panel Interface")]
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button toMainMenuButton;
    [SerializeField] private Button pauseMenuleaderboardButton;

    [Header("In Game Panel Interface")]
    [SerializeField] private Button inGamePauseMenuButton;
    [SerializeField] private Button takePhotoButton;
    [SerializeField] private TextMeshProUGUI scoreText;
    [SerializeField] private RectTransform arrow;

    [Header("Field Setup Panel Interface")]
    [SerializeField] private Button fieldSetupMainMenuButton;

    [Header("References")]
    [SerializeField] private GameManager gameManager;
    [SerializeField] private LeaderboardUI leaderboardUI;

    private void Awake()
    {
        PreapreBasicView();

        PrepareMainMenuPanel();
        PreparePauseMenuPanel();
        PrepareInGamePanel();
        PrepareSetupFieldsPanel();
    }

    private void PreapreBasicView()
    {
        mainMenuPanel.SetActive(true);
        fieldSetupPanel.SetActive(false);
        inGamePanel.SetActive(false);
        pauseMenuPanel.SetActive(false);
        notEnoughtPlayingFiledPanel.SetActive(false);
        screenshotPanel.SetActive(false);
    }

    private void PrepareMainMenuPanel()
    {
        notEnoughtPlayingFiledPanel.GetComponentInChildren<Button>().onClick.AddListener(() =>
        {
            notEnoughtPlayingFiledPanel.SetActive(false);
        });
        startGameButton.onClick.AddListener(() => {
            if (gameManager.CanStartGame())
            {
                mainMenuPanel.SetActive(false);
                inGamePanel.SetActive(true);
                gameManager.SetState(GameManager.GameState.PLAYING);
            }
            else
            {
                notEnoughtPlayingFiledPanel.SetActive(true);
            }
        });

        prepareFieldButton.onClick.AddListener(() =>
        {
            mainMenuPanel.SetActive(false);
            fieldSetupPanel.SetActive(true);
            gameManager.SetState(GameManager.GameState.FIELD_SETUP);
        });

        mainMenuleaderboardButton.onClick.AddListener(() => leaderboardUI.Show());
    }

    private void PreparePauseMenuPanel()
    {
        resumeButton.onClick.AddListener(() =>
        {
            pauseMenuPanel.SetActive(false);
            inGamePanel.SetActive(true);
            gameManager.SetState(GameManager.GameState.PLAYING);
        });

        toMainMenuButton.onClick.AddListener(() => {
            pauseMenuPanel.SetActive(false);
            mainMenuPanel.SetActive(true);
            gameManager.SetState(GameManager.GameState.MAIN_MENU);
        });

        pauseMenuleaderboardButton.onClick.AddListener(() => leaderboardUI.Show());
    }

    private void PrepareInGamePanel()
    {
        inGamePauseMenuButton.onClick.AddListener(() =>
        {
            inGamePanel.SetActive(false);
            pauseMenuPanel.SetActive(true);
            gameManager.SetState(GameManager.GameState.PAUSED);
        });

        takePhotoButton.onClick.AddListener(() =>
        {
            gameManager.CaptureScene();
        });

        UpdateScore(0);
    }

    private void PrepareSetupFieldsPanel()
    {
        fieldSetupMainMenuButton.onClick.AddListener(() =>
        {
            fieldSetupPanel.SetActive(false);
            mainMenuPanel.SetActive(true);
            gameManager.SetState(GameManager.GameState.MAIN_MENU);
        });
    }

    public void ShowScreenshotPanel()
    {
        screenshotPanel.SetActive(true);
    }

    public void HideScreenshotPanel()
    {
        screenshotPanel.SetActive(false);
    }

    public void UpdateScore(int newScore)
    {
        if (scoreText != null)
            scoreText.text = newScore.ToString();
    }

    public void onGameOver()
    {
        PreapreBasicView();
    }

    public void UpdateArrow(Quaternion newRotation)
    {
        arrow.transform.rotation = newRotation;
    }
}
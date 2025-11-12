using UnityEngine;
using UnityEngine.XR.ARFoundation;

public class GameManager : MonoBehaviour
{
    public enum GameState
    {
        MAIN_MENU,
        FIELD_SETUP,
        PLAYING,
        PAUSED
    }

    [SerializeField] private UIManager uiManager;
    [SerializeField] private SnakeHeadController snakeController;
    [SerializeField] private GameObject foodPrefab;
    [SerializeField] private ScoreStorage scoreStorage;
    [SerializeField] private ARPlaneManager planeManager;
    [SerializeField] private GameObject snakeHead;
    [SerializeField] private ARPhotoCapture arPhotoCapture;
    [SerializeField] private float minPlaneArea = 2f;

    private Camera _camera;
    private GameState? previousState;
    public GameState CurrentState { get; private set; } = GameState.MAIN_MENU;
    private GameObject currentFood;
    private int score = 0;

    public bool IsPlaying => CurrentState == GameState.PLAYING;
    public bool IsFieldSetup => CurrentState == GameState.FIELD_SETUP;

    private void Awake()
    {
        planeManager.enabled = false;
        _camera = Camera.main;
    }

    public void SetState(GameState newState)
    {
        previousState = CurrentState;
        CurrentState = newState;
        UpdateGameState();
    }

    private void UpdateGameState()
    {
        UpdatePlaneManager();
        switch (CurrentState)
        {
            case GameState.MAIN_MENU:
                if (previousState == GameState.PAUSED || previousState == GameState.PLAYING)
                {
                    scoreStorage.AddScore(score);
                }
                CleanupGame();
                break;

            case GameState.FIELD_SETUP:
                break;

            case GameState.PLAYING:
                if (previousState != GameState.PAUSED)
                {
                    snakeController.Initialize();
                    SpawnInitialFood();
                }
                break;

            case GameState.PAUSED:
                break;
        }
    }

    private void UpdatePlaneManager()
    {
        planeManager.enabled = (CurrentState == GameState.FIELD_SETUP);
    }

    public void RestartGame()
    {
        SetState(GameState.MAIN_MENU);
    }

    private void CleanupGame()
    {
        snakeController.Hide();
        snakeController.ClearBodySegments();
        snakeController.ClearPositionHistory();
        snakeController.ResetPlacement();
        DestroyCurrentFood();
        score = 0;
        uiManager.UpdateScore(score);
    }

    private void SpawnInitialFood()
    {
        if (currentFood != null) Destroy(currentFood);
        currentFood = Instantiate(foodPrefab, Vector3.zero, Quaternion.identity);
        var foodCtrl = currentFood.GetComponent<FoodController>();
        foodCtrl.PlaceOnPlane(snakeController.transform, snakeController.GetCurrentPlane());
    }

    private void DestroyCurrentFood()
    {
        if (currentFood != null)
        {
            Destroy(currentFood);
            currentFood = null;
        }
    }

    public void RespawnFood()
    {
        if (currentFood == null || snakeController.GetCurrentPlane() == null) return;
        var foodCtrl = currentFood.GetComponent<FoodController>();
        foodCtrl.PlaceOnPlane(snakeController.transform, snakeController.GetCurrentPlane());
    }

    public void OnFoodConsumed()
    {
        score++;
        RespawnFood();
        uiManager.UpdateScore(score);
    }

    public void GameOver()
    {
        SetState(GameState.MAIN_MENU);
        uiManager.onGameOver();
    }

    public bool CanStartGame()
    {
        if (planeManager.trackables.count < 1)
            return false;

        float totalArea = 0f;
        foreach (var plane in planeManager.trackables)
        {
            totalArea += plane.size.x * plane.size.y;
        }
        return totalArea >= minPlaneArea;
    }

    private void Update()
    {
        if (CurrentState != GameState.PLAYING)
        {
            return;
        }
        UpdateArrow();
    }

    private void UpdateArrow()
    {
        Vector3 toTarget = currentFood.transform.position - snakeHead.transform.position;
        Vector3 flatDir = Vector3.ProjectOnPlane(toTarget, snakeHead.transform.up).normalized;
        float angle = Mathf.Atan2(
            Vector3.Dot(flatDir, _camera.transform.right),
            Vector3.Dot(flatDir, _camera.transform.forward)
        ) * Mathf.Rad2Deg;

        var rotation = Quaternion.Euler(
            0,
            0,
            -angle
        );

        uiManager.UpdateArrow(rotation);
    }

    public void CaptureScene()
    {
        SetState(GameState.PAUSED);
        uiManager.ShowScreenshotPanel();
        StartCoroutine(arPhotoCapture.Capture(() => {
            SetState(GameState.PLAYING);
            uiManager.HideScreenshotPanel();
        }));
    }
}
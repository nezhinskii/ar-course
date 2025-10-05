using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;

public class GameUIController : MonoBehaviour
{
    [SerializeField] private SnakeHeadController snakeController;
    [SerializeField] private Sprite playSprite;
    [SerializeField] private Sprite stopSprite;
    private ARPlaneManager planeManager;

    private Button button;
    private bool isPlaying = false;

    void Start()
    {
        button = GetComponent<Button>();
        planeManager = FindObjectOfType<ARPlaneManager>();
        button.onClick.AddListener(OnButtonClick);
        UpdateButton();
        planeManager.enabled = true;
    }

    public void OnButtonClick()
    {
        isPlaying = !isPlaying;
        if (isPlaying)
        {
            planeManager.enabled = false;
            snakeController.StartGame();
        }
        else
        {
            planeManager.enabled = true;
            snakeController.StopGame();
            Debug.Log("StopGame");
        }
        UpdateButton();
    }

    void UpdateButton()
    {
        button.image.sprite = isPlaying ? stopSprite : playSprite;
    }
}
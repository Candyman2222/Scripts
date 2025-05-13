using UnityEngine;
using TMPro; // Add this for TextMeshPro
using UnityEngine.UI; // Required for Button

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    public TowerGenerator towerGenerator;
    public ShootingController shootingController;

    public TextMeshProUGUI scoreTextTMP;
    private int currentScore;

    private Camera mainCamera;

    [Header("Game Over Settings")]
    public float gameOverLineY = -5f;
    public GameObject gameOverPanel; // Assign your Game Over Panel GameObject here
    public Button restartButton; // Assign your Restart Button (the component itself) here

    private bool isGameOver = false;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    void Start()
    {
        mainCamera = Camera.main;
        if (mainCamera == null) { Debug.LogError("Main Camera not found!"); enabled = false; return; }
        if (towerGenerator == null) { Debug.LogError("TowerGenerator not assigned!"); enabled = false; return; }
        if (shootingController == null) { Debug.LogError("ShootingController not assigned!"); enabled = false; return; }

        if (scoreTextTMP == null)
        {
            Debug.LogWarning("Score Text (TextMeshPro) UI not assigned in GameManager. Score will not be displayed.");
        }

        if (gameOverPanel == null)
        {
            Debug.LogError("Game Over Panel GameObject not assigned in GameManager!");
            enabled = false;
            return;
        }

        // Ensure panel is initially hidden
        gameOverPanel.SetActive(false);

        // Check if the restartButton is assigned
        if (restartButton == null)
        {
            Debug.LogError("Restart Button (Button component) not assigned in GameManager!");
            // Optionally disable the script or parts of it if the button is crucial
            // enabled = false; 
            // return;
        }
        else
        {
            // Remove any existing listeners (good practice)
            // and add our RestartGame method as a listener.
            restartButton.onClick.RemoveAllListeners();
            restartButton.onClick.AddListener(RestartGame);
        }

        StartNewGame();
    }

    void Update()
    {
        if (isGameOver)
        {
            return;
        }
        CheckGameOverCondition();
    }

    void StartNewGame()
    {
        isGameOver = false;
        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(false); // Hide Game Over panel
        }

        if (shootingController != null)
        {
            shootingController.enabled = true;
        }

        towerGenerator.ClearTower();
        towerGenerator.GenerateTower();
        currentScore = 0;
        UpdateScoreUI();
        Debug.Log($"Game Started! Unlimited Ammo. Score: {currentScore}. Tap/Click to shoot.");
    }

    void CheckGameOverCondition()
    {
        if (towerGenerator == null || towerGenerator.CurrentTowerBlocks == null || towerGenerator.CurrentTowerBlocks.Count == 0)
        {
            return;
        }

        bool allBlocksBelowLine = true;
        int activeBlockCount = 0;

        foreach (GameObject block in towerGenerator.CurrentTowerBlocks)
        {
            if (block == null)
            {
                continue;
            }
            activeBlockCount++;

            if (block.transform.position.y >= gameOverLineY)
            {
                allBlocksBelowLine = false;
                break;
            }
        }

        if (activeBlockCount > 0 && allBlocksBelowLine)
        {
            EndGame();
        }
    }

    void EndGame()
    {
        if (isGameOver) return;

        isGameOver = true;
        Debug.Log("GAME OVER! All tower blocks have fallen below the line.");

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);
        }

        if (shootingController != null)
        {
            shootingController.enabled = false;
        }
    }

    public void RestartGame()
    {
        Debug.Log("Restarting game (called from script-assigned button)...");
        StartNewGame();
    }

    public void AddScore(int amount)
    {
        if (isGameOver) return;
        currentScore += amount;
        UpdateScoreUI();
    }

    public void ResetScoreOnNewTower()
    {
        currentScore = 0;
        UpdateScoreUI();
    }

    void UpdateScoreUI()
    {
        if (scoreTextTMP != null)
        {
            scoreTextTMP.text = "Score: " + currentScore;
        }
    }

    public void ToggleMachineGunMode()
    {
        if (shootingController != null && !isGameOver)
        {
            shootingController.ToggleMachineGunMode();
        }
    }

    void OnDestroy()
    {
        // Good practice to remove listeners when the GameManager is destroyed
        if (restartButton != null)
        {
            restartButton.onClick.RemoveListener(RestartGame);
        }
    }
}
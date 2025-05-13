using UnityEngine;
using TMPro; // Add this for TextMeshPro
using UnityEngine.UI; // Required for Button
using System.Text; // For StringBuilder, efficient string concatenation

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    public TowerGenerator towerGenerator;
    public ShootingController shootingController;
    public EnemySpawner enemySpawner;

    public TextMeshProUGUI scoreTextTMP;
    private int currentScore;

    [Header("Timer Settings")] // Group timer related UI
    public TextMeshProUGUI timerTextTMP; // << ADD THIS (Assign in Inspector)
    private float gameTimeElapsed;
    private StringBuilder timeStringBuilder = new StringBuilder(12); // Pre-allocate for "Time: MM:SS"

    private Camera mainCamera;

    [Header("Game Over Settings")]
    public float gameOverLineY = -5f;
    public GameObject gameOverPanel;
    public Button restartButton;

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
        if (enemySpawner == null) { Debug.LogError("EnemySpawner not assigned! Enemy spawning will not work correctly on restart."); enabled = false; return; }

        if (scoreTextTMP == null)
        {
            Debug.LogWarning("Score Text (TextMeshPro) UI not assigned in GameManager. Score will not be displayed.");
        }
        if (timerTextTMP == null) // << ADD THIS NULL CHECK
        {
            Debug.LogWarning("Timer Text (TextMeshPro) UI not assigned in GameManager. Timer will not be displayed.");
        }


        if (gameOverPanel == null)
        {
            Debug.LogError("Game Over Panel GameObject not assigned in GameManager!");
            enabled = false;
            return;
        }
        gameOverPanel.SetActive(false);

        if (restartButton == null)
        {
            Debug.LogError("Restart Button (Button component) not assigned in GameManager!");
        }
        else
        {
            restartButton.onClick.RemoveAllListeners();
            restartButton.onClick.AddListener(RestartGame);
        }

        StartNewGame();
    }

    void Update()
    {
        if (isGameOver)
        {
            return; // Don't update timer or check game over if already over
        }

        // Update game timer
        gameTimeElapsed += Time.deltaTime;
        UpdateTimerUI();

        CheckGameOverCondition();
    }

    void StartNewGame()
    {
        Debug.Log("Starting new game...");
        isGameOver = false;
        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(false);
        }

        // Clear existing projectiles and enemies before starting fresh
        ClearAllProjectiles();
        ClearAllEnemies();

        if (shootingController != null)
        {
            shootingController.enabled = true;
            shootingController.ResetShooting();
        }

        if (towerGenerator != null)
        {
            towerGenerator.ClearTower();
            towerGenerator.GenerateTower();
        }

        currentScore = 0;
        UpdateScoreUI();

        gameTimeElapsed = 0f; // << RESET TIMER
        UpdateTimerUI();      // << UPDATE TIMER DISPLAY TO 00:00

        if (enemySpawner != null)
        {
            enemySpawner.ResetSpawner();
        }

        Debug.Log($"Game Started! Score: {currentScore}. Timer reset.");
    }

    void ClearAllEnemies()
    {
        GameObject[] enemies = GameObject.FindGameObjectsWithTag("Enemy");
        foreach (GameObject enemy in enemies)
        {
            Destroy(enemy);
        }
        Debug.Log($"Cleared {enemies.Length} enemies.");
    }

    void ClearAllProjectiles()
    {
        GameObject[] projectiles = GameObject.FindGameObjectsWithTag("Projectile");
        foreach (GameObject projectile in projectiles)
        {
            Destroy(projectile);
        }
        Debug.Log($"Cleared {projectiles.Length} projectiles.");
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
        // Timer will stop updating in Update() because of the isGameOver check
        Debug.Log($"GAME OVER! All tower blocks have fallen below the line. Time survived: {FormatTime(gameTimeElapsed)}");


        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);
            // You could also update a TextMeshProUGUI on the gameOverPanel with the final time here
            // e.g., gameOverPanel.GetComponentInChildren<TextMeshProUGUI>(true).text = $"Time Survived: {FormatTime(gameTimeElapsed)}";
            // (Make sure to tag or get the specific Text element correctly)
        }

        if (shootingController != null)
        {
            shootingController.enabled = false;
        }

        if (enemySpawner != null)
        {
            enemySpawner.enabled = false;
        }
    }

    public void RestartGame()
    {
        Debug.Log("RestartGame button clicked. Initiating StartNewGame sequence.");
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
            scoreTextTMP.text = currentScore.ToString();
        }
    }

    // << NEW METHOD TO UPDATE TIMER UI >>
    void UpdateTimerUI()
    {
        if (timerTextTMP != null)
        {
            timerTextTMP.text = FormatTime(gameTimeElapsed);
        }
    }

    // << HELPER METHOD TO FORMAT TIME >>
    string FormatTime(float timeInSeconds)
    {
        int minutes = Mathf.FloorToInt(timeInSeconds / 60);
        int seconds = Mathf.FloorToInt(timeInSeconds % 60);
        // Using StringBuilder for slightly better performance than string.Format in Update, though for this it's minor.
        timeStringBuilder.Clear();
        timeStringBuilder.Append(minutes.ToString("00"));
        timeStringBuilder.Append(":");
        timeStringBuilder.Append(seconds.ToString("00"));
        return timeStringBuilder.ToString();
        // Or simply:
        // return string.Format("Time: {0:00}:{1:00}", minutes, seconds);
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
        if (restartButton != null)
        {
            restartButton.onClick.RemoveListener(RestartGame);
        }
    }
}
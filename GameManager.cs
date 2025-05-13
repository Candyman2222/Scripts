using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Text;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    public TowerGenerator towerGenerator;
    public ShootingController shootingController;
    public EnemySpawner enemySpawner;
    public PowerUpSpawner powerUpSpawner; // << ADD THIS (Assign in Inspector)

    public TextMeshProUGUI scoreTextTMP;
    private int currentScore;

    [Header("Timer Settings")]
    public TextMeshProUGUI timerTextTMP;
    private float gameTimeElapsed;
    private StringBuilder timeStringBuilder = new StringBuilder(12);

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
        if (enemySpawner == null) { Debug.LogError("EnemySpawner not assigned!"); enabled = false; return; }
        if (powerUpSpawner == null) { Debug.LogWarning("PowerUpSpawner not assigned! Power-ups will not spawn."); } // << ADD THIS NULL CHECK


        if (scoreTextTMP == null) Debug.LogWarning("Score Text (TextMeshPro) UI not assigned.");
        if (timerTextTMP == null) Debug.LogWarning("Timer Text (TextMeshPro) UI not assigned.");


        if (gameOverPanel == null) { Debug.LogError("Game Over Panel GameObject not assigned!"); enabled = false; return; }
        gameOverPanel.SetActive(false);

        if (restartButton == null) Debug.LogError("Restart Button (Button component) not assigned!");
        else
        {
            restartButton.onClick.RemoveAllListeners();
            restartButton.onClick.AddListener(RestartGame);
        }

        StartNewGame();
    }

    void Update()
    {
        if (isGameOver) return;

        gameTimeElapsed += Time.deltaTime;
        UpdateTimerUI();
        CheckGameOverCondition();
    }

    void StartNewGame()
    {
        Debug.Log("Starting new game...");
        isGameOver = false;
        if (gameOverPanel != null) gameOverPanel.SetActive(false);

        ClearAllProjectiles();
        ClearAllEnemies();
        ClearAllPowerUps(); // << ADD THIS CALL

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

        gameTimeElapsed = 0f;
        UpdateTimerUI();

        if (enemySpawner != null)
        {
            enemySpawner.enabled = true; // Ensure it's enabled
            enemySpawner.ResetSpawner();
        }
        if (powerUpSpawner != null) // << ADD THIS BLOCK
        {
            powerUpSpawner.enabled = true; // Ensure it's enabled
            powerUpSpawner.ResetSpawner();
        }

        Debug.Log($"Game Started! Score: {currentScore}. Timer reset.");
    }

    void ClearAllEnemies()
    {
        GameObject[] enemies = GameObject.FindGameObjectsWithTag("Enemy");
        foreach (GameObject enemy in enemies) Destroy(enemy);
        Debug.Log($"Cleared {enemies.Length} enemies.");
    }

    void ClearAllProjectiles()
    {
        GameObject[] projectiles = GameObject.FindGameObjectsWithTag("Projectile");
        foreach (GameObject projectile in projectiles) Destroy(projectile);
        Debug.Log($"Cleared {projectiles.Length} projectiles.");
    }

    void ClearAllPowerUps() // << NEW METHOD
    {
        GameObject[] powerUps = GameObject.FindGameObjectsWithTag("PowerUp"); // Make sure your power-up prefab is tagged "PowerUp"
        foreach (GameObject powerUp in powerUps)
        {
            Destroy(powerUp);
        }
        Debug.Log($"Cleared {powerUps.Length} power-ups.");
    }


    void CheckGameOverCondition()
    {
        if (towerGenerator == null || towerGenerator.CurrentTowerBlocks == null || towerGenerator.CurrentTowerBlocks.Count == 0) return;
        bool allBlocksBelowLine = true;
        int activeBlockCount = 0;
        foreach (GameObject block in towerGenerator.CurrentTowerBlocks)
        {
            if (block == null) continue;
            activeBlockCount++;
            if (block.transform.position.y >= gameOverLineY)
            {
                allBlocksBelowLine = false;
                break;
            }
        }
        if (activeBlockCount > 0 && allBlocksBelowLine) EndGame();
    }

    void EndGame()
    {
        if (isGameOver) return;
        isGameOver = true;
        Debug.Log($"GAME OVER! Time survived: {FormatTime(gameTimeElapsed)}");

        if (gameOverPanel != null) gameOverPanel.SetActive(true);
        if (shootingController != null) shootingController.enabled = false;
        if (enemySpawner != null) enemySpawner.enabled = false;
        if (powerUpSpawner != null) powerUpSpawner.enabled = false; // << ADD THIS
    }

    public void RestartGame()
    {
        Debug.Log("RestartGame button clicked.");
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
        if (scoreTextTMP != null) scoreTextTMP.text = currentScore.ToString();
    }

    void UpdateTimerUI()
    {
        if (timerTextTMP != null) timerTextTMP.text = FormatTime(gameTimeElapsed);
    }

    string FormatTime(float timeInSeconds)
    {
        int minutes = Mathf.FloorToInt(timeInSeconds / 60);
        int seconds = Mathf.FloorToInt(timeInSeconds % 60);
        timeStringBuilder.Clear();
        timeStringBuilder.Append(minutes.ToString("00"));
        timeStringBuilder.Append(":");
        timeStringBuilder.Append(seconds.ToString("00"));
        return timeStringBuilder.ToString();
    }

    // This method in GameManager now calls the updated ToggleMachineGunMode in ShootingController
    // which is a manual override. The power-up uses ActivateMachineGunForDuration directly.
    public void ToggleMachineGunMode()
    {
        if (shootingController != null && !isGameOver)
        {
            shootingController.ToggleMachineGunMode();
        }
    }

    void OnDestroy()
    {
        if (restartButton != null) restartButton.onClick.RemoveListener(RestartGame);
    }
}
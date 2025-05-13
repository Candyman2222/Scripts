using UnityEngine;
using TMPro; // Add this for TextMeshPro
using UnityEngine.UI; // Required for Button

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    public TowerGenerator towerGenerator;
    public ShootingController shootingController;
    public EnemySpawner enemySpawner; // << ADD THIS REFERENCE (Assign in Inspector)

    public TextMeshProUGUI scoreTextTMP;
    private int currentScore;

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
        if (enemySpawner == null) { Debug.LogError("EnemySpawner not assigned! Enemy spawning will not work correctly on restart."); enabled = false; return; } // << NULL CHECK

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
            return;
        }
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
            shootingController.ResetShooting(); // Reset its state
        }

        if (towerGenerator != null)
        {
            towerGenerator.ClearTower();
            towerGenerator.GenerateTower();
        }

        currentScore = 0;
        UpdateScoreUI();

        if (enemySpawner != null)
        {
            enemySpawner.ResetSpawner(); // Reset and start the spawner
        }

        Debug.Log($"Game Started! Score: {currentScore}.");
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
            // No tower or tower already cleared, might be mid-restart or initial setup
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

        // Optionally disable enemy spawner on game over
        if (enemySpawner != null)
        {
            enemySpawner.enabled = false;
        }
    }

    public void RestartGame()
    {
        Debug.Log("RestartGame button clicked. Initiating StartNewGame sequence.");
        // StartNewGame now contains all the reset logic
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
        // This is called by TowerGenerator.ClearTower()
        // If RestartGame also resets score, this is fine.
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
        if (restartButton != null)
        {
            restartButton.onClick.RemoveListener(RestartGame);
        }
    }
}

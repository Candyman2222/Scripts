using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Text;
using System.Collections;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    public TowerGenerator towerGenerator;
    public ShootingController shootingController;
    public EnemySpawner enemySpawner;
    public PowerUpSpawner powerUpSpawner;

    public TextMeshProUGUI scoreTextTMP;
    private int currentScore;

    [Header("Timer Settings")]
    public TextMeshProUGUI timerTextTMP;
    private float gameTimeElapsed;
    private StringBuilder timeStringBuilder = new StringBuilder(12);

    [Header("UI Messages")]
    [Tooltip("Text element to display power-up messages like 'MACHINE GUN'. Assign in Inspector.")]
    public TextMeshProUGUI powerUpMessageTextTMP;
    [Tooltip("How long power-up messages should stay on screen (seconds).")]
    public float powerUpMessageDuration = 2.0f;
    [Tooltip("How quickly the power-up message text flashes (duration of one 'on' or 'off' state in seconds).")]
    public float powerUpMessageFlashInterval = 0.1f;
    [Tooltip("The minimum alpha value for the text during flashing (0 = fully transparent, 1 = fully opaque).")]
    [Range(0f, 1f)]
    public float powerUpMessageMinFlashAlpha = 0.2f;
    [Tooltip("The alpha value for the text when it's in its 'bright' flash state (0 = fully transparent, 1 = fully opaque). Set this to the desired initial brightness of the text.")] // << NEW/MODIFIED
    [Range(0f, 1f)]
    public float powerUpMessageMaxFlashAlpha = 1.0f; // << NEW/MODIFIED - Default to fully opaque


    private Camera mainCamera;

    [Header("Game Over Settings")]
    public float gameOverLineY = -5f;
    public GameObject gameOverPanel;
    public Button restartButton;

    private bool isGameOver = false;
    private Coroutine _powerUpMessageCoroutine;
    private Color _initialPowerUpMessageColor; // To store the very first color set in the editor

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    void Start()
    {
        mainCamera = Camera.main;
        if (mainCamera == null) { Debug.LogError("Main Camera not found!"); enabled = false; return; }

        // ... (other null checks)
        if (towerGenerator == null) { Debug.LogError("TowerGenerator not assigned!"); enabled = false; return; }
        if (shootingController == null) { Debug.LogError("ShootingController not assigned!"); enabled = false; return; }
        if (enemySpawner == null) { Debug.LogError("EnemySpawner not assigned!"); enabled = false; return; }
        if (powerUpSpawner == null) { Debug.LogWarning("PowerUpSpawner not assigned! Power-ups will not spawn."); }


        if (scoreTextTMP == null) Debug.LogWarning("Score Text (TextMeshPro) UI not assigned.");
        if (timerTextTMP == null) Debug.LogWarning("Timer Text (TextMeshPro) UI not assigned.");

        if (powerUpMessageTextTMP == null)
        {
            Debug.LogWarning("Power-Up Message Text (TextMeshPro) UI not assigned in GameManager. Messages will not be displayed.");
        }
        else
        {
            // Store the initial color ONLY ONCE at the very start
            _initialPowerUpMessageColor = powerUpMessageTextTMP.color;
            powerUpMessageTextTMP.gameObject.SetActive(false);
        }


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

        // Ensure power-up message is reset and coroutine stopped
        if (_powerUpMessageCoroutine != null)
        {
            StopCoroutine(_powerUpMessageCoroutine);
            _powerUpMessageCoroutine = null;
        }
        if (powerUpMessageTextTMP != null)
        {
            // Reset to initial color and hide
            powerUpMessageTextTMP.color = _initialPowerUpMessageColor; // << RESET COLOR
            powerUpMessageTextTMP.gameObject.SetActive(false);
        }

        ClearAllProjectiles();
        ClearAllEnemies();
        ClearAllPowerUps();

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
            enemySpawner.enabled = true;
            enemySpawner.ResetSpawner();
        }
        if (powerUpSpawner != null)
        {
            powerUpSpawner.enabled = true;
            powerUpSpawner.ResetSpawner();
        }

        Debug.Log($"Game Started! Score: {currentScore}. Timer reset.");
    }

    // ... (ClearAllEnemies, ClearAllProjectiles, ClearAllPowerUps, CheckGameOverCondition methods remain the same)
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

    void ClearAllPowerUps()
    {
        GameObject[] powerUps = GameObject.FindGameObjectsWithTag("PowerUp");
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
        if (powerUpSpawner != null) powerUpSpawner.enabled = false;

        // Ensure power-up message is reset and coroutine stopped on Game Over as well
        if (_powerUpMessageCoroutine != null)
        {
            StopCoroutine(_powerUpMessageCoroutine);
            _powerUpMessageCoroutine = null;
        }
        if (powerUpMessageTextTMP != null)
        {
            powerUpMessageTextTMP.color = _initialPowerUpMessageColor; // << RESET COLOR
            powerUpMessageTextTMP.gameObject.SetActive(false);
        }
    }

    public void RestartGame()
    {
        Debug.Log("RestartGame button clicked. Initiating StartNewGame sequence.");
        StartNewGame();
    }

    // ... (AddScore, ResetScoreOnNewTower, UpdateScoreUI, UpdateTimerUI, FormatTime, ToggleMachineGunMode remain the same)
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

    public void ToggleMachineGunMode()
    {
        if (shootingController != null && !isGameOver)
        {
            shootingController.ToggleMachineGunMode();
        }
    }


    public void ShowPowerUpMessage(string message)
    {
        if (powerUpMessageTextTMP == null) return;

        if (_powerUpMessageCoroutine != null)
        {
            StopCoroutine(_powerUpMessageCoroutine);
            // No need to nullify _powerUpMessageCoroutine here, it will be reassigned.
        }
        powerUpMessageTextTMP.text = message;
        // The coroutine will now handle setting it active and flashing
        _powerUpMessageCoroutine = StartCoroutine(DisplayAndFlashPowerUpMessageCoroutine());
    }

    private IEnumerator DisplayAndFlashPowerUpMessageCoroutine()
    {
        if (powerUpMessageTextTMP == null) yield break;

        // Use the stored _initialPowerUpMessageColor's RGB values
        // but for alpha, use the new powerUpMessageMaxFlashAlpha for the bright state.
        // This ensures we use the RGB from the editor, but control the bright alpha via a public field.
        Color baseFlashColor = new Color(_initialPowerUpMessageColor.r, _initialPowerUpMessageColor.g, _initialPowerUpMessageColor.b, powerUpMessageMaxFlashAlpha);
        powerUpMessageTextTMP.color = baseFlashColor; // Set initial bright state
        powerUpMessageTextTMP.gameObject.SetActive(true);


        float elapsedTime = 0f;
        bool currentlyBright = true; // Start with the bright state (already set above)

        while (elapsedTime < powerUpMessageDuration)
        {
            // Wait first, then toggle, so the initial bright state is shown for flashInterval
            yield return new WaitForSeconds(powerUpMessageFlashInterval);
            elapsedTime += powerUpMessageFlashInterval;
            if (elapsedTime >= powerUpMessageDuration) break; // Exit if duration met after wait

            currentlyBright = !currentlyBright;
            float targetAlpha = currentlyBright ? powerUpMessageMaxFlashAlpha : powerUpMessageMinFlashAlpha;
            powerUpMessageTextTMP.color = new Color(baseFlashColor.r, baseFlashColor.g, baseFlashColor.b, targetAlpha);
        }

        // After duration, hide the text and reset its color to the absolute initial state
        powerUpMessageTextTMP.color = _initialPowerUpMessageColor;
        powerUpMessageTextTMP.gameObject.SetActive(false);
        _powerUpMessageCoroutine = null;
    }

    void OnDestroy()
    {
        if (restartButton != null) restartButton.onClick.RemoveListener(RestartGame);
    }
}
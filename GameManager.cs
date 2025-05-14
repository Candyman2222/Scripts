using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Text;
using System.Collections;
using System.Collections.Generic; // For List if needed later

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
    public TextMeshProUGUI powerUpMessageTextTMP;
    public float powerUpMessageDuration = 2.0f;
    public float powerUpMessageFlashInterval = 0.1f;
    [Range(0f, 1f)]
    public float powerUpMessageMinFlashAlpha = 0.2f;
    [Range(0f, 1f)]
    public float powerUpMessageMaxFlashAlpha = 1.0f;

    private Camera mainCamera;

    [Header("Game Over Settings")]
    public float gameOverLineY = -5f;
    public GameObject gameOverPanel;
    public Button restartButton;

    [Header("Enemy Hit Sounds (by Projectile)")]
    [Tooltip("Assign different sound clips for enemy hits BY PROJECTILES. One will be chosen randomly.")]
    public AudioClip[] enemyHitSounds;
    [Tooltip("Default volume for enemy hit sounds.")]
    public float enemyHitSoundVolume = 0.8f;

    [Header("Generic Cube Impact Sounds")]
    [Tooltip("Sound clips for general cube impacts (cubes hitting ground or other cubes). One chosen randomly.")]
    public AudioClip[] genericImpactSounds;
    [Tooltip("Default volume for generic impact sounds.")]
    public float genericImpactSoundVolume = 0.6f;

    [Header("Tower Block Hit Sounds (by Projectile)")]
    [Tooltip("Sound clips for tower blocks hit BY PROJECTILES. One chosen randomly. Can be same as generic impacts if desired.")]
    public AudioClip[] towerBlockHitSounds;
    [Tooltip("Default volume for tower block hit sounds by projectiles.")]
    public float towerBlockHitSoundVolume = 0.7f;

    private bool isGameOver = false;
    private Coroutine _powerUpMessageCoroutine;
    private Color _initialPowerUpMessageColor;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        // Validate enemyHitSounds (by projectile)
        if (enemyHitSounds == null || enemyHitSounds.Length == 0)
        {
            Debug.LogWarning("Enemy Hit Sounds (by Projectile) array is not assigned or is empty in GameManager. No sounds will play on enemy projectile hits.");
        }
        else
        {
            for (int i = 0; i < enemyHitSounds.Length; i++)
            {
                if (enemyHitSounds[i] == null)
                {
                    Debug.LogWarning($"EnemyHitSounds (by Projectile) element at index {i} in GameManager is not assigned. This sound will be skipped.");
                }
            }
        }

        // Validate genericImpactSounds
        if (genericImpactSounds == null || genericImpactSounds.Length == 0)
        {
            Debug.LogWarning("Generic Impact Sounds array is not assigned or is empty in GameManager. No generic impact sounds will play.");
        }
        else
        {
            for (int i = 0; i < genericImpactSounds.Length; i++)
            {
                if (genericImpactSounds[i] == null)
                {
                    Debug.LogWarning($"GenericImpactSounds element at index {i} in GameManager is not assigned. This sound will be skipped.");
                }
            }
        }

        // Validate towerBlockHitSounds
        if (towerBlockHitSounds == null || towerBlockHitSounds.Length == 0)
        {
            Debug.LogWarning("Tower Block Hit Sounds (by Projectile) array is not assigned or is empty in GameManager. No sounds will play on tower block projectile hits.");
        }
        else
        {
            for (int i = 0; i < towerBlockHitSounds.Length; i++)
            {
                if (towerBlockHitSounds[i] == null)
                {
                    Debug.LogWarning($"TowerBlockHitSounds (by Projectile) element at index {i} in GameManager is not assigned. This sound will be skipped.");
                }
            }
        }
    }

    void Start()
    {
        mainCamera = Camera.main;
        if (mainCamera == null) { Debug.LogError("Main Camera not found!"); enabled = false; return; }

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
        if (isGameOver) return; // This still prevents game logic like timer updates and new game over checks
        gameTimeElapsed += Time.deltaTime;
        UpdateTimerUI();
        CheckGameOverCondition();
    }

    void StartNewGame()
    {
        Debug.Log("Starting new game...");
        isGameOver = false;
        if (gameOverPanel != null) gameOverPanel.SetActive(false);

        if (_powerUpMessageCoroutine != null)
        {
            StopCoroutine(_powerUpMessageCoroutine);
            _powerUpMessageCoroutine = null;
        }
        if (powerUpMessageTextTMP != null)
        {
            powerUpMessageTextTMP.color = _initialPowerUpMessageColor;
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
        foreach (GameObject powerUp in powerUps) Destroy(powerUp);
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

        if (_powerUpMessageCoroutine != null)
        {
            StopCoroutine(_powerUpMessageCoroutine);
            _powerUpMessageCoroutine = null;
        }
        if (powerUpMessageTextTMP != null)
        {
            powerUpMessageTextTMP.color = _initialPowerUpMessageColor;
            powerUpMessageTextTMP.gameObject.SetActive(false);
        }
    }

    public void RestartGame()
    {
        Debug.Log("RestartGame button clicked. Initiating StartNewGame sequence.");
        StartNewGame();
    }

    public void AddScore(int amount)
    {
        if (isGameOver) return; // Score should probably still stop on game over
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
        if (shootingController != null && !isGameOver) // Toggling modes should probably stop on game over
        {
            shootingController.ToggleMachineGunMode();
        }
    }

    public void ShowPowerUpMessage(string message)
    {
        if (powerUpMessageTextTMP == null) return;
        if (isGameOver) return; // Power-up messages likely shouldn't show after game over

        if (_powerUpMessageCoroutine != null)
        {
            StopCoroutine(_powerUpMessageCoroutine);
        }
        powerUpMessageTextTMP.text = message;
        _powerUpMessageCoroutine = StartCoroutine(DisplayAndFlashPowerUpMessageCoroutine());
    }

    private IEnumerator DisplayAndFlashPowerUpMessageCoroutine()
    {
        if (powerUpMessageTextTMP == null) yield break;

        Color baseFlashColor = new Color(_initialPowerUpMessageColor.r, _initialPowerUpMessageColor.g, _initialPowerUpMessageColor.b, powerUpMessageMaxFlashAlpha);
        powerUpMessageTextTMP.color = baseFlashColor;
        powerUpMessageTextTMP.gameObject.SetActive(true);

        float elapsedTime = 0f;
        bool currentlyBright = true;

        while (elapsedTime < powerUpMessageDuration)
        {
            yield return new WaitForSeconds(powerUpMessageFlashInterval);
            elapsedTime += powerUpMessageFlashInterval;
            if (elapsedTime >= powerUpMessageDuration) break;

            currentlyBright = !currentlyBright;
            float targetAlpha = currentlyBright ? powerUpMessageMaxFlashAlpha : powerUpMessageMinFlashAlpha;
            powerUpMessageTextTMP.color = new Color(baseFlashColor.r, baseFlashColor.g, baseFlashColor.b, targetAlpha);
        }

        powerUpMessageTextTMP.color = _initialPowerUpMessageColor;
        powerUpMessageTextTMP.gameObject.SetActive(false);
        _powerUpMessageCoroutine = null;
    }

    // Method to play enemy hit sound (when hit by a projectile)
    public void PlayEnemyHitSound(Vector3 position)
    {
        // if (isGameOver) return; // <<< REMOVED THIS LINE

        if (enemyHitSounds != null && enemyHitSounds.Length > 0)
        {
            int randomIndex = Random.Range(0, enemyHitSounds.Length);
            AudioClip clipToPlay = enemyHitSounds[randomIndex];
            if (clipToPlay != null)
            {
                AudioSource.PlayClipAtPoint(clipToPlay, position, enemyHitSoundVolume);
            }
            else
            {
                Debug.LogWarning($"Randomly selected enemy hit sound (projectile) at index {randomIndex} in GameManager is null. No sound played.");
            }
        }
    }

    // Method to play generic cube impact sound
    public void PlayGenericImpactSound(Vector3 position)
    {
        // if (isGameOver) return; // <<< REMOVED THIS LINE

        if (genericImpactSounds != null && genericImpactSounds.Length > 0)
        {
            int randomIndex = Random.Range(0, genericImpactSounds.Length);
            AudioClip clipToPlay = genericImpactSounds[randomIndex];
            if (clipToPlay != null)
            {
                AudioSource.PlayClipAtPoint(clipToPlay, position, genericImpactSoundVolume);
            }
            else
            {
                Debug.LogWarning($"Randomly selected generic impact sound at index {randomIndex} in GameManager is null. No sound played.");
            }
        }
    }

    // Method to play tower block hit by projectile sound
    public void PlayTowerBlockHitSound(Vector3 position)
    {
        // if (isGameOver) return; // <<< REMOVED THIS LINE

        if (towerBlockHitSounds != null && towerBlockHitSounds.Length > 0)
        {
            int randomIndex = Random.Range(0, towerBlockHitSounds.Length);
            AudioClip clipToPlay = towerBlockHitSounds[randomIndex];
            if (clipToPlay != null)
            {
                AudioSource.PlayClipAtPoint(clipToPlay, position, towerBlockHitSoundVolume);
            }
            else
            {
                Debug.LogWarning($"Randomly selected tower block hit sound (projectile) at index {randomIndex} in GameManager is null. No sound played.");
            }
        }
    }

    void OnDestroy()
    {
        if (restartButton != null) restartButton.onClick.RemoveListener(RestartGame);
    }
}
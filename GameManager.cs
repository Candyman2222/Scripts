using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Text;
using System.Collections;
using System.Collections.Generic; // For List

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
    public TextMeshProUGUI highScoreTextTMP;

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

    // SFX for Power-Up Messages
    [Header("Power-Up Message SFX")]
    [Tooltip("Sound effect to play at each flash interval for the machine gun active message.")]
    public AudioClip machineGunTextFlashSFX;
    [Tooltip("Volume for the machine gun text flash SFX.")]
    public float machineGunTextFlashSFXVolume = 0.7f;
    [Tooltip("The exact text message that, when displayed, will trigger the machine gun flash SFX. Case-sensitive.")]
    public string machineGunActiveMessageText = "MACHINE GUN ACTIVE!";


    private bool isGameOver = false;
    private Coroutine _powerUpMessageCoroutine;
    private Color _initialPowerUpMessageColor;

    // --- High Score ---
    private float highScoreTime; // Stores the best time achieved
    private int highScoreValue;  // Stores the score achieved with the best time
    private const string HighScoreTimeKey = "HighScoreTime";
    private const string HighScoreValueKey = "HighScoreValue"; // PlayerPrefs key for the score value
    // --- End High Score ---

    // --- SFX Pooling ---
    private List<AudioSource> sfxAudioSourcesPool = new List<AudioSource>();
    [Header("SFX Pooling Settings")]
    [Tooltip("Number of AudioSources in the pool for playing SFX.")]
    public int sfxPoolSize = 8;
    private int nextAvailableSfxSourceIndex = 0;
    // --- End SFX Pooling ---

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        InitializeSfxPool();

        if (enemyHitSounds == null || enemyHitSounds.Length == 0)
        {
            Debug.LogWarning("Enemy Hit Sounds (by Projectile) array is not assigned or is empty in GameManager. No sounds will play on enemy projectile hits.");
        }
        if (genericImpactSounds == null || genericImpactSounds.Length == 0)
        {
            Debug.LogWarning("Generic Impact Sounds array is not assigned or is empty in GameManager. No generic impact sounds will play.");
        }
        if (towerBlockHitSounds == null || towerBlockHitSounds.Length == 0)
        {
            Debug.LogWarning("Tower Block Hit Sounds (by Projectile) array is not assigned or is empty in GameManager. No sounds will play on tower block projectile hits.");
        }

        // Load High Score Time and Value
        highScoreTime = PlayerPrefs.GetFloat(HighScoreTimeKey, 0f);
        highScoreValue = PlayerPrefs.GetInt(HighScoreValueKey, 0); // Load the associated score
    }

    void InitializeSfxPool()
    {
        if (sfxPoolSize <= 0)
        {
            Debug.LogWarning("SFX Pool Size is 0 or negative. SFX pooling will be disabled.");
            return;
        }
        for (int i = 0; i < sfxPoolSize; i++)
        {
            GameObject sfxPlayer = new GameObject("SfxPlayer_" + i);
            sfxPlayer.transform.SetParent(this.transform); // Child to GameManager for organization
            AudioSource source = sfxPlayer.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = false;
            // Initial spatialBlend for 3D sounds, can be overridden for 2D
            source.spatialBlend = 1.0f;
            sfxAudioSourcesPool.Add(source);
        }
        Debug.Log($"SFX Pool initialized with {sfxAudioSourcesPool.Count} AudioSources.");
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

        if (string.IsNullOrEmpty(machineGunActiveMessageText))
        {
            Debug.LogWarning("GameManager: 'Machine Gun Active Message Text' is not set in the Inspector. SFX for it might not trigger as expected if relying on a specific message string.");
        }
        // No specific warning for machineGunTextFlashSFX being null, as it's optional (no sound will play).

        if (gameOverPanel == null) { Debug.LogError("Game Over Panel GameObject not assigned!"); enabled = false; return; }
        if (highScoreTextTMP == null)
        {
            Debug.LogWarning("High Score Text (TextMeshPro) UI on GameOverPanel not assigned! High score will not be displayed.");
        }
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

        currentScore = 0; // Reset current score for the new game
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
        Debug.Log($"Game Started! Score: {currentScore}. Timer reset. Current High Score: Time {FormatTime(highScoreTime)}, Score {highScoreValue}");
    }

    void ClearAllEnemies()
    {
        GameObject[] enemies = GameObject.FindGameObjectsWithTag("Enemy");
        foreach (GameObject enemy in enemies) Destroy(enemy);
    }

    void ClearAllProjectiles()
    {
        GameObject[] projectiles = GameObject.FindGameObjectsWithTag("Projectile");
        foreach (GameObject projectile in projectiles) Destroy(projectile);
    }

    void ClearAllPowerUps()
    {
        GameObject[] powerUps = GameObject.FindGameObjectsWithTag("PowerUp");
        foreach (GameObject powerUp in powerUps) Destroy(powerUp);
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
        Debug.Log($"GAME OVER! Time survived: {FormatTime(gameTimeElapsed)}, Score: {currentScore}");

        bool newHighScoreSet = false;
        if (gameTimeElapsed > highScoreTime)
        {
            highScoreTime = gameTimeElapsed;
            highScoreValue = currentScore;
            PlayerPrefs.SetFloat(HighScoreTimeKey, highScoreTime);
            PlayerPrefs.SetInt(HighScoreValueKey, highScoreValue);
            PlayerPrefs.Save();
            newHighScoreSet = true;
            Debug.Log($"New High Score Set: Time {FormatTime(highScoreTime)}, Score {highScoreValue}");
        }

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);
            if (highScoreTextTMP != null)
            {
                highScoreTextTMP.text = $"High: {FormatTime(highScoreTime)} {highScoreValue}";
            }
        }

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
        if (isGameOver) return;

        if (_powerUpMessageCoroutine != null)
        {
            StopCoroutine(_powerUpMessageCoroutine);
        }
        // Set text before starting coroutine so it can check the correct message
        powerUpMessageTextTMP.text = message;
        _powerUpMessageCoroutine = StartCoroutine(DisplayAndFlashPowerUpMessageCoroutine());
    }

    private IEnumerator DisplayAndFlashPowerUpMessageCoroutine()
    {
        if (powerUpMessageTextTMP == null) yield break;

        // Determine if this specific message should play the flash sound
        bool playMachineGunFlashSound = !string.IsNullOrEmpty(machineGunActiveMessageText) &&
                                        powerUpMessageTextTMP.text == machineGunActiveMessageText &&
                                        machineGunTextFlashSFX != null;

        Color baseFlashColor = new Color(_initialPowerUpMessageColor.r, _initialPowerUpMessageColor.g, _initialPowerUpMessageColor.b, powerUpMessageMaxFlashAlpha);
        powerUpMessageTextTMP.color = baseFlashColor; // Start bright
        powerUpMessageTextTMP.gameObject.SetActive(true);

        float elapsedTime = 0f;
        bool currentlyBright = true; // Corresponds to powerUpMessageMaxFlashAlpha

        // Play sound for the initial display if it's the machine gun message
        if (playMachineGunFlashSound)
        {
            PlayPooledSfx2D(machineGunTextFlashSFX, machineGunTextFlashSFXVolume);
        }

        while (elapsedTime < powerUpMessageDuration)
        {
            // This yield marks the DURATION of the current flash state (bright or dim)
            yield return new WaitForSeconds(powerUpMessageFlashInterval);
            elapsedTime += powerUpMessageFlashInterval;

            // If the total duration is up, break before playing another sound or changing alpha for the next state
            if (elapsedTime >= powerUpMessageDuration) break;

            // A "flash interval" has passed, so play the sound (if applicable) before the visual change
            if (playMachineGunFlashSound)
            {
                PlayPooledSfx2D(machineGunTextFlashSFX, machineGunTextFlashSFXVolume);
            }

            currentlyBright = !currentlyBright;
            float targetAlpha = currentlyBright ? powerUpMessageMaxFlashAlpha : powerUpMessageMinFlashAlpha;
            powerUpMessageTextTMP.color = new Color(baseFlashColor.r, baseFlashColor.g, baseFlashColor.b, targetAlpha);
        }

        powerUpMessageTextTMP.color = _initialPowerUpMessageColor; // Restore original color (including alpha)
        powerUpMessageTextTMP.gameObject.SetActive(false);
        _powerUpMessageCoroutine = null;
    }

    // Plays a 3D sound from the pool
    private void PlayPooledSfx(AudioClip clip, Vector3 position, float volume, float pitch = 1.0f)
    {
        if (sfxAudioSourcesPool.Count == 0 || clip == null)
        {
            // Optional: Add warnings if verbose logging is desired for missing clips/pool
            // if (sfxAudioSourcesPool.Count == 0) Debug.LogWarning("SFX Pool is empty or not initialized. Cannot play 3D sound.");
            // if (clip == null) Debug.LogWarning("Attempted to play a null AudioClip (3D).");
            return;
        }

        AudioSource sourceToUse = sfxAudioSourcesPool[nextAvailableSfxSourceIndex];
        nextAvailableSfxSourceIndex = (nextAvailableSfxSourceIndex + 1) % sfxAudioSourcesPool.Count;

        if (sourceToUse.isPlaying) sourceToUse.Stop();

        sourceToUse.gameObject.transform.position = position;
        sourceToUse.spatialBlend = 1.0f; // Ensure it's 3D
        sourceToUse.clip = clip;
        sourceToUse.volume = volume;
        sourceToUse.pitch = pitch;
        sourceToUse.Play();
    }

    // Plays a 2D sound from the pool (new method for UI sounds etc.)
    private void PlayPooledSfx2D(AudioClip clip, float volume, float pitch = 1.0f)
    {
        if (sfxAudioSourcesPool.Count == 0 || clip == null)
        {
            // Optional: Add warnings
            // if (sfxAudioSourcesPool.Count == 0) Debug.LogWarning("SFX Pool is empty or not initialized. Cannot play 2D sound.");
            // if (clip == null) Debug.LogWarning("Attempted to play a null AudioClip (2D).");
            return;
        }

        AudioSource sourceToUse = sfxAudioSourcesPool[nextAvailableSfxSourceIndex];
        nextAvailableSfxSourceIndex = (nextAvailableSfxSourceIndex + 1) % sfxAudioSourcesPool.Count;

        if (sourceToUse.isPlaying) sourceToUse.Stop();

        sourceToUse.spatialBlend = 0.0f; // Make it 2D
        // Position doesn't strictly matter for 2D sounds with spatialBlend = 0,
        // but AudioSource is still a GameObject in the scene.
        // If it needs a specific position (e.g., relative to camera for some 2D effects), set it here.
        // For general UI sounds, its actual world position is often irrelevant.
        // sourceToUse.gameObject.transform.position = mainCamera != null ? mainCamera.transform.position : Vector3.zero;
        sourceToUse.clip = clip;
        sourceToUse.volume = volume;
        sourceToUse.pitch = pitch;
        sourceToUse.Play();
    }


    public void PlayEnemyHitSound(Vector3 position)
    {
        if (enemyHitSounds != null && enemyHitSounds.Length > 0)
        {
            AudioClip clipToPlay = enemyHitSounds[Random.Range(0, enemyHitSounds.Length)];
            if (clipToPlay != null) PlayPooledSfx(clipToPlay, position, enemyHitSoundVolume);
        }
    }

    public void PlayGenericImpactSound(Vector3 position)
    {
        if (genericImpactSounds != null && genericImpactSounds.Length > 0)
        {
            AudioClip clipToPlay = genericImpactSounds[Random.Range(0, genericImpactSounds.Length)];
            if (clipToPlay != null) PlayPooledSfx(clipToPlay, position, genericImpactSoundVolume);
        }
    }

    public void PlayTowerBlockHitSound(Vector3 position)
    {
        if (towerBlockHitSounds != null && towerBlockHitSounds.Length > 0)
        {
            AudioClip clipToPlay = towerBlockHitSounds[Random.Range(0, towerBlockHitSounds.Length)];
            if (clipToPlay != null) PlayPooledSfx(clipToPlay, position, towerBlockHitSoundVolume);
        }
    }

    void OnDestroy()
    {
        if (restartButton != null) restartButton.onClick.RemoveListener(RestartGame);
        if (Instance == this) // Ensure we only nullify if this was the active instance
        {
            Instance = null;
        }
    }
}
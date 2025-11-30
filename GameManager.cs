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
    public ShootingController shootingController; // Ensure this is assigned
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

    // NEW: Machine Gun Timer UI
    [Header("Machine Gun UI")]
    [Tooltip("Text element to display the machine gun timer.")]
    public TextMeshProUGUI machineGunTimerTextTMP;
    // END NEW

    private Camera mainCamera;

    [Header("Game Over Settings")]
    public float gameOverLineY = -5f;
    public GameObject gameOverPanel;
    public Button restartButton;
    public TextMeshProUGUI highScoreTextTMP;

    [Header("Game Over Animation")]
    public float gameOverAnimDuration = 0.5f;
    public float gameOverShakeMagnitude = 10f;
    public float gameOverPanelOffscreenOffset = 800f;

    private RectTransform gameOverPanelRect;
    private Vector2 gameOverPanelOnPos;
    private Vector2 gameOverPanelOffPos;
    private Coroutine _gameOverPanelCoroutine;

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

    private float highScoreTime;
    private int highScoreValue;
    private const string HighScoreTimeKey = "HighScoreTime";
    private const string HighScoreValueKey = "HighScoreValue";

    private List<AudioSource> sfxAudioSourcesPool = new List<AudioSource>();
    [Header("SFX Pooling Settings")]
    [Tooltip("Number of AudioSources in the pool for playing SFX.")]
    public int sfxPoolSize = 8;
    private int nextAvailableSfxSourceIndex = 0;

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

        highScoreTime = PlayerPrefs.GetFloat(HighScoreTimeKey, 0f);
        highScoreValue = PlayerPrefs.GetInt(HighScoreValueKey, 0);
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
            sfxPlayer.transform.SetParent(this.transform);
            AudioSource source = sfxPlayer.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = false;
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
        if (shootingController == null) { Debug.LogError("ShootingController not assigned! Machine gun timer UI will not work."); enabled = false; return; } // Critical for new UI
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

        // NEW: Initialize Machine Gun Timer UI
        if (machineGunTimerTextTMP == null)
        {
            Debug.LogWarning("Machine Gun Timer Text (TextMeshPro) UI not assigned in GameManager. Timer will not be displayed.");
        }
        else
        {
            machineGunTimerTextTMP.gameObject.SetActive(false); // Hide it initially
        }
        // END NEW

        if (string.IsNullOrEmpty(machineGunActiveMessageText))
        {
            Debug.LogWarning("GameManager: 'Machine Gun Active Message Text' is not set in the Inspector. SFX for it might not trigger as expected if relying on a specific message string.");
        }

        if (gameOverPanel == null) { Debug.LogError("Game Over Panel GameObject not assigned!"); enabled = false; return; }
        if (highScoreTextTMP == null)
        {
            Debug.LogWarning("High Score Text (TextMeshPro) UI on GameOverPanel not assigned! High score will not be displayed.");
        }

        gameOverPanel.SetActive(false);
        gameOverPanelRect = gameOverPanel.GetComponent<RectTransform>();
        if (gameOverPanelRect != null)
        {
            gameOverPanelOnPos = gameOverPanelRect.anchoredPosition;
            gameOverPanelOffPos = gameOverPanelOnPos + Vector2.down * gameOverPanelOffscreenOffset;
            gameOverPanelRect.anchoredPosition = gameOverPanelOffPos;
        }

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

        // NEW: Update Machine Gun Timer UI every frame
        UpdateMachineGunTimerUI();
        // END NEW
    }

    void StartNewGame()
    {
        Debug.Log("Starting new game...");
        isGameOver = false;
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        if (gameOverPanelRect != null) gameOverPanelRect.anchoredPosition = gameOverPanelOffPos;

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

        // NEW: Ensure Machine Gun Timer UI is reset/hidden
        if (machineGunTimerTextTMP != null)
        {
            machineGunTimerTextTMP.gameObject.SetActive(false);
        }
        // END NEW

        ClearAllProjectiles();
        ClearAllEnemies();
        ClearAllPowerUps();

        if (shootingController != null)
        {
            shootingController.enabled = true;
            shootingController.ResetShooting(); // This will also call UpdateMachineGunTimerUI via ShootingController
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

        if (gameOverPanelRect != null)
        {
            if (_gameOverPanelCoroutine != null) StopCoroutine(_gameOverPanelCoroutine);
            _gameOverPanelCoroutine = StartCoroutine(AnimateGameOverPanel(true, false));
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

        // NEW: Hide Machine Gun Timer UI on game over
        if (machineGunTimerTextTMP != null)
        {
            machineGunTimerTextTMP.gameObject.SetActive(false);
        }
        // END NEW
    }

    public void RestartGame()
    {
        Debug.Log("RestartGame button clicked. Initiating StartNewGame sequence.");
        if (gameOverPanelRect != null)
        {
            if (_gameOverPanelCoroutine != null) StopCoroutine(_gameOverPanelCoroutine);
            gameOverPanel.SetActive(true);
            _gameOverPanelCoroutine = StartCoroutine(AnimateGameOverPanel(false, true));
        }
        else
        {
            StartNewGame();
        }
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

    public void ToggleMachineGunMode() // This is the GameManager's public method
    {
        if (shootingController != null && !isGameOver)
        {
            shootingController.ToggleMachineGunMode(); // Calls the ShootingController's method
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
        powerUpMessageTextTMP.text = message;
        _powerUpMessageCoroutine = StartCoroutine(DisplayAndFlashPowerUpMessageCoroutine());
    }

    private IEnumerator DisplayAndFlashPowerUpMessageCoroutine()
    {
        if (powerUpMessageTextTMP == null) yield break;

        bool playMachineGunFlashSound = !string.IsNullOrEmpty(machineGunActiveMessageText) &&
                                        powerUpMessageTextTMP.text == machineGunActiveMessageText &&
                                        machineGunTextFlashSFX != null;

        Color baseFlashColor = new Color(_initialPowerUpMessageColor.r, _initialPowerUpMessageColor.g, _initialPowerUpMessageColor.b, powerUpMessageMaxFlashAlpha);
        powerUpMessageTextTMP.color = baseFlashColor;
        powerUpMessageTextTMP.gameObject.SetActive(true);

        float elapsedTime = 0f;
        bool currentlyBright = true;

        if (playMachineGunFlashSound)
        {
            PlayPooledSfx2D(machineGunTextFlashSFX, machineGunTextFlashSFXVolume);
        }

        while (elapsedTime < powerUpMessageDuration)
        {
            yield return new WaitForSeconds(powerUpMessageFlashInterval);
            elapsedTime += powerUpMessageFlashInterval;

            if (elapsedTime >= powerUpMessageDuration) break;

            if (playMachineGunFlashSound)
            {
                PlayPooledSfx2D(machineGunTextFlashSFX, machineGunTextFlashSFXVolume);
            }

            currentlyBright = !currentlyBright;
            float targetAlpha = currentlyBright ? powerUpMessageMaxFlashAlpha : powerUpMessageMinFlashAlpha;
            powerUpMessageTextTMP.color = new Color(baseFlashColor.r, baseFlashColor.g, baseFlashColor.b, targetAlpha);
        }

        powerUpMessageTextTMP.color = _initialPowerUpMessageColor;
        powerUpMessageTextTMP.gameObject.SetActive(false);
        _powerUpMessageCoroutine = null;
    }

    // NEW: Method to update the Machine Gun Timer UI
    public void UpdateMachineGunTimerUI()
    {
        if (shootingController == null || machineGunTimerTextTMP == null)
        {
            if (machineGunTimerTextTMP != null) machineGunTimerTextTMP.gameObject.SetActive(false);
            return;
        }

        // Check if the machine gun is active AND there's time remaining (for timed power-up)
        if (shootingController.IsMachineGunCurrentlyActive && shootingController.MachineGunTimeRemaining > 0)
        {
            machineGunTimerTextTMP.gameObject.SetActive(true);
            machineGunTimerTextTMP.text = $"{shootingController.MachineGunTimeRemaining:F1}";
        }
        else
        {
            machineGunTimerTextTMP.gameObject.SetActive(false);
        }
    }
    // END NEW

    private void PlayPooledSfx(AudioClip clip, Vector3 position, float volume, float pitch = 1.0f)
    {
        if (sfxAudioSourcesPool.Count == 0 || clip == null) return;
        AudioSource sourceToUse = sfxAudioSourcesPool[nextAvailableSfxSourceIndex];
        nextAvailableSfxSourceIndex = (nextAvailableSfxSourceIndex + 1) % sfxAudioSourcesPool.Count;
        if (sourceToUse.isPlaying) sourceToUse.Stop();
        sourceToUse.gameObject.transform.position = position;
        sourceToUse.spatialBlend = 1.0f;
        sourceToUse.clip = clip;
        sourceToUse.volume = volume;
        sourceToUse.pitch = pitch;
        sourceToUse.Play();
    }

    private void PlayPooledSfx2D(AudioClip clip, float volume, float pitch = 1.0f)
    {
        if (sfxAudioSourcesPool.Count == 0 || clip == null) return;
        AudioSource sourceToUse = sfxAudioSourcesPool[nextAvailableSfxSourceIndex];
        nextAvailableSfxSourceIndex = (nextAvailableSfxSourceIndex + 1) % sfxAudioSourcesPool.Count;
        if (sourceToUse.isPlaying) sourceToUse.Stop();
        sourceToUse.spatialBlend = 0.0f;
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

    private IEnumerator AnimateGameOverPanel(bool show, bool restartAfter)
    {
        if (gameOverPanelRect == null) yield break;

        Vector2 start = show ? gameOverPanelOffPos : gameOverPanelOnPos;
        Vector2 end = show ? gameOverPanelOnPos : gameOverPanelOffPos;

        if (show && !gameOverPanel.activeSelf) gameOverPanel.SetActive(true);

        float elapsed = 0f;
        while (elapsed < gameOverAnimDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / gameOverAnimDuration);
            float eased = t * t * (3f - 2f * t);

            Vector2 pos = Vector2.Lerp(start, end, eased);
            float shake = gameOverShakeMagnitude * (1f - t);
            if (shake > 0.001f) pos += Random.insideUnitCircle * shake;

            gameOverPanelRect.anchoredPosition = pos;
            yield return null;
        }

        gameOverPanelRect.anchoredPosition = end;

        if (!show) gameOverPanel.SetActive(false);

        _gameOverPanelCoroutine = null;

        if (restartAfter) StartNewGame();
    }

    void OnDestroy()
    {
        if (restartButton != null) restartButton.onClick.RemoveListener(RestartGame);
        if (Instance == this)
        {
            Instance = null;
        }
    }
}

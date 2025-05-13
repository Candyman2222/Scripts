using UnityEngine;
// Remove or comment out: using UnityEngine.UI; // No longer needed if you only use TextMeshPro
using TMPro; // Add this for TextMeshPro

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    public TowerGenerator towerGenerator;
    public ShootingController shootingController; // Reference to our new ShootingController

    public TextMeshProUGUI scoreTextTMP; // Assign your TextMeshPro UI element here
    private int currentScore;

    private Camera mainCamera;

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

        StartNewGame(); // Initialize the game, build tower, reset score
    }

    void StartNewGame() // This method now sets up the game once
    {
        towerGenerator.ClearTower();
        towerGenerator.GenerateTower();
        currentScore = 0;
        UpdateScoreUI();
        Debug.Log($"Game Started! Unlimited Ammo. Score: {currentScore}. Tap/Click to shoot.");
    }

    public void AddScore(int amount)
    {
        currentScore += amount;
        UpdateScoreUI();
    }

    // This method is no longer called by the "3 shots reset" logic.
    // It will only be effective if called from elsewhere (e.g., if TowerGenerator itself calls it).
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

    // Method to toggle machine gun mode from UI or other game logic
    public void ToggleMachineGunMode()
    {
        if (shootingController != null)
        {
            shootingController.ToggleMachineGunMode();
        }
    }
}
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

    [Header("Game Over Settings")]
    public float gameOverLineY = -5f; // Y-coordinate below which blocks contribute to game over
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

        StartNewGame(); // Initialize the game, build tower, reset score
    }

    void Update()
    {
        if (isGameOver)
        {
            return; // Don't do any game logic if game is over
        }

        CheckGameOverCondition();
    }

    void StartNewGame()
    {
        towerGenerator.ClearTower();
        towerGenerator.GenerateTower();
        currentScore = 0;
        UpdateScoreUI();
        isGameOver = false; // Reset game over state
        Debug.Log($"Game Started! Unlimited Ammo. Score: {currentScore}. Tap/Click to shoot.");
    }

    void CheckGameOverCondition()
    {
        if (towerGenerator == null || towerGenerator.CurrentTowerBlocks == null || towerGenerator.CurrentTowerBlocks.Count == 0)
        {
            // No tower generated yet, or all blocks are already gone (e.g., cleared for a new game)
            // In this case, the "all blocks fell" condition isn't met.
            return;
        }

        bool allBlocksBelowLine = true;
        int activeBlockCount = 0; // Count non-null blocks

        foreach (GameObject block in towerGenerator.CurrentTowerBlocks)
        {
            if (block == null)
            {
                // This block might have been destroyed by other means.
                // We'll effectively ignore it for the "still above line" check.
                continue;
            }
            activeBlockCount++;

            if (block.transform.position.y >= gameOverLineY)
            {
                allBlocksBelowLine = false; // Found at least one block still above or on the line
                break; // No need to check further
            }
        }

        // Only trigger game over if there were active blocks to check AND all of them are below the line.
        if (activeBlockCount > 0 && allBlocksBelowLine)
        {
            EndGame();
        }
    }

    void EndGame()
    {
        if (isGameOver) return; // Ensure EndGame is called only once

        isGameOver = true;
        Debug.Log("GAME OVER! All tower blocks have fallen below the line.");

        // Future enhancements:
        // - Disable shootingController: if (shootingController != null) shootingController.enabled = false;
        // - Show a Game Over UI panel
        // - Stop any other ongoing game processes
        // - Offer a restart button
    }

    public void AddScore(int amount)
    {
        if (isGameOver) return; // Don't add score if game is over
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
        if (shootingController != null && !isGameOver) // Prevent toggling if game is over
        {
            shootingController.ToggleMachineGunMode();
        }
    }
}

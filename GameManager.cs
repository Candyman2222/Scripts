using UnityEngine;
// Remove or comment out: using UnityEngine.UI; // No longer needed if you only use TextMeshPro
using TMPro; // Add this for TextMeshPro

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    public TowerGenerator towerGenerator;
    public GameObject projectilePrefab;
    public Transform shootSpawnPoint;
    public float shootForce = 30f;
    // Removed: public int maxTries = 3;

    public TextMeshProUGUI scoreTextTMP; // Assign your TextMeshPro UI element here
    private int currentScore;

    // Removed: private int currentTries;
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
        if (projectilePrefab == null) { Debug.LogError("Projectile Prefab not assigned!"); enabled = false; return; }

        if (shootSpawnPoint == null)
        {
            GameObject defaultSpawn = new GameObject("DefaultShootSpawn");
            defaultSpawn.transform.SetParent(mainCamera.transform);
            defaultSpawn.transform.localPosition = new Vector3(0, -0.2f, 1f);
            shootSpawnPoint = defaultSpawn.transform;
            Debug.LogWarning("ShootSpawnPoint not assigned. Created default.");
        }

        if (scoreTextTMP == null)
        {
            Debug.LogWarning("Score Text (TextMeshPro) UI not assigned in GameManager. Score will not be displayed.");
        }

        StartNewGame(); // Initialize the game, build tower, reset score
    }

    void Update()
    {
        if (Input.GetMouseButtonDown(0))
        {
            Shoot(); // Always allow shooting
        }
    }

    void StartNewGame() // This method now sets up the game once
    {
        towerGenerator.ClearTower();
        towerGenerator.GenerateTower();
        // Removed: currentTries = maxTries;
        currentScore = 0;
        UpdateScoreUI();
        Debug.Log($"Game Started! Unlimited Ammo. Score: {currentScore}. Tap/Click to shoot.");
    }

    void Shoot()
    {
        if (projectilePrefab == null || shootSpawnPoint == null || mainCamera == null) return;

        // Removed: currentTries--;
        Debug.Log("Shot fired!"); // Updated log message

        Vector3 screenTapPosition = Input.mousePosition;
        Ray ray = mainCamera.ScreenPointToRay(screenTapPosition);
        RaycastHit hitInfo;
        Vector3 targetPoint;

        if (Physics.Raycast(ray, out hitInfo, 200f))
        {
            targetPoint = hitInfo.point;
        }
        else
        {
            targetPoint = ray.GetPoint(100f);
        }

        Vector3 directionToTarget = (targetPoint - shootSpawnPoint.position).normalized;
        Quaternion initialRotation = Quaternion.LookRotation(directionToTarget);

        GameObject projectileInstance = Instantiate(projectilePrefab, shootSpawnPoint.position, initialRotation);
        if (projectileInstance.GetComponent<Projectile>() == null) projectileInstance.AddComponent<Projectile>();

        Rigidbody rb = projectileInstance.GetComponent<Rigidbody>();
        if (rb != null) rb.AddForce(directionToTarget * shootForce, ForceMode.Impulse);
        else Debug.LogError("Projectile prefab missing Rigidbody!");

        // Removed: The block checking if currentTries <= 0 and logging "Last try used!"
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
}
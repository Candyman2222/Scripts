using UnityEngine;
using System.Collections;
using System.Collections.Generic; // For List
using System.Linq; // For Linq operations like Where and Sum

public class EnemySpawner : MonoBehaviour
{
    // Enum to clearly define the spawn side option
    public enum SpawnSideOption
    {
        AlwaysLeft,
        AlwaysRight,
        Random
    }

    [Header("References")]
    [Tooltip("The main camera used to determine screen boundaries. Will try Camera.main if not set.")]
    public Camera mainCamera;

    [Header("Enemy Types")]
    [Tooltip("Define all possible enemy types that can be spawned.")]
    public EnemyDefinition[] enemyTypes; // Array of our new enemy definitions

    [Header("General Spawning Behaviour")]
    [Tooltip("Which side of the screen should enemies spawn from?")]
    public SpawnSideOption spawnSide = SpawnSideOption.Random;
    // Removed: public float enemyLifetime = 10.0f; // This is now in EnemyDefinition

    [Header("Difficulty Progression Over Time")]
    [Tooltip("How spawn delay changes. Time (X-axis) is game duration, Value (Y-axis) is multiplier (1=no change, 0.5=halved).")]
    public AnimationCurve spawnDelayMultiplierCurve = AnimationCurve.Linear(0, 1, 120, 0.5f); // Example: Halves delay over 120s
    [Tooltip("Base minimum time delay between spawns (seconds). This will be scaled by the curve.")]
    public float baseMinSpawnDelay = 0.8f;
    [Tooltip("Base maximum time delay between spawns (seconds). This will be scaled by the curve.")]
    public float baseMaxSpawnDelay = 2.5f;

    [Tooltip("How enemy speed changes. Time (X-axis) is game duration, Value (Y-axis) is a multiplier for the enemy's defined base speed (1=no change, 1.5=50% faster).")]
    public AnimationCurve speedMultiplierCurve = AnimationCurve.Linear(0, 1, 120, 1.5f); // Example: 50% faster over 120s

    [Tooltip("Maximum game time considered for scaling (seconds). Curves will be evaluated up to this point.")]
    public float maxDifficultyTime = 120f;


    [Header("Spawn Positioning")]
    [Tooltip("Minimum height (normalized viewport coords, 0=bottom, 1=top)")]
    [Range(0.05f, 0.95f)]
    public float spawnHeightMin = 0.1f;
    [Tooltip("Maximum height (normalized viewport coords, 0=bottom, 1=top)")]
    [Range(0.05f, 0.95f)]
    public float spawnHeightMax = 0.9f;
    [Tooltip("How far off-screen (in world units) the enemy should spawn horizontally.")]
    public float horizontalSpawnBuffer = 2.0f;
    [Tooltip("The Z-coordinate where enemies should spawn and travel.")]
    public float spawnZCoordinate = 0f;

    // --- Internal State ---
    private float nextSpawnTime;
    private float currentGameTime = 0f; // Tracks how long the spawner has been active

    // Current dynamic values for spawn delay
    private float currentMinSpawnDelay;
    private float currentMaxSpawnDelay;

    void Start()
    {
        if (enemyTypes == null || enemyTypes.Length == 0)
        {
            Debug.LogError("No Enemy Types defined in the EnemySpawner!", this);
            enabled = false;
            return;
        }

        foreach (var enemyDef in enemyTypes)
        {
            if (enemyDef.prefab == null)
            {
                Debug.LogError($"Enemy Definition '{enemyDef.prefab?.name ?? "Unknown"}' has no prefab assigned!", this);
                enabled = false;
                return;
            }
            // Ensure enemy prefabs are tagged "Enemy" for easy cleanup during restart
            if (!enemyDef.prefab.CompareTag("Enemy"))
            {
                Debug.LogWarning($"Enemy prefab '{enemyDef.prefab.name}' is not tagged 'Enemy'. Restart logic might not clear it properly. Please add the tag.", enemyDef.prefab);
            }

            Rigidbody prefabRb = enemyDef.prefab.GetComponent<Rigidbody>();
            if (prefabRb == null)
            {
                Debug.LogError($"The Enemy Prefab '{enemyDef.prefab.name}' is MISSING a Rigidbody component!", this);
                enabled = false;
                return;
            }

            if (enemyDef.minBaseSpeed <= 0)
            {
                Debug.LogWarning($"Enemy Definition '{enemyDef.prefab.name}' has minBaseSpeed <= 0 ({enemyDef.minBaseSpeed}).", this);
            }
            if (enemyDef.maxBaseSpeed <= 0)
            {
                Debug.LogWarning($"Enemy Definition '{enemyDef.prefab.name}' has maxBaseSpeed <= 0 ({enemyDef.maxBaseSpeed}).", this);
            }
            if (enemyDef.maxBaseSpeed < enemyDef.minBaseSpeed)
            {
                Debug.LogWarning($"Enemy Definition '{enemyDef.prefab.name}' has maxBaseSpeed ({enemyDef.maxBaseSpeed}) < minBaseSpeed ({enemyDef.minBaseSpeed}). Max speed will be treated as min speed.", this);
            }
        }


        if (mainCamera == null)
        {
            mainCamera = Camera.main;
            if (mainCamera == null)
            {
                Debug.LogError("Main Camera not found or assigned in the EnemySpawner!", this);
                enabled = false;
                return;
            }
        }

        InitializeSpawnerState();
    }

    void InitializeSpawnerState()
    {
        currentGameTime = 0f; // Reset time for calculations
        UpdateDynamicParameters(); // Set initial values for spawn delay & other scaled params
        ScheduleNextSpawn();
        this.enabled = true; // Ensure spawner is active
    }

    void Update()
    {
        if (!enabled) return;

        currentGameTime += Time.deltaTime;
        UpdateDynamicParameters();

        if (Time.time >= nextSpawnTime)
        {
            SpawnEnemy();
            ScheduleNextSpawn();
        }
    }

    void UpdateDynamicParameters()
    {
        float timeProgress = Mathf.Clamp01(currentGameTime / maxDifficultyTime);

        float delayMultiplier = 1f;
        if (spawnDelayMultiplierCurve != null && spawnDelayMultiplierCurve.keys.Length > 0)
        {
            float curveDuration = spawnDelayMultiplierCurve.keys[spawnDelayMultiplierCurve.length - 1].time;
            if (curveDuration <= 0f) curveDuration = 1f; // Prevent division by zero or negative duration
            delayMultiplier = spawnDelayMultiplierCurve.Evaluate(timeProgress * curveDuration);
        }
        currentMinSpawnDelay = baseMinSpawnDelay * delayMultiplier;
        currentMaxSpawnDelay = baseMaxSpawnDelay * delayMultiplier;

        currentMinSpawnDelay = Mathf.Max(0.01f, currentMinSpawnDelay); // Ensure minimum delay is not too small
        currentMaxSpawnDelay = Mathf.Max(currentMinSpawnDelay, currentMaxSpawnDelay); // Ensure max is not less than min
    }


    void ScheduleNextSpawn()
    {
        float spawnDelay = Random.Range(currentMinSpawnDelay, currentMaxSpawnDelay);
        nextSpawnTime = Time.time + spawnDelay;
    }

    EnemyDefinition SelectEnemyToSpawn()
    {
        List<EnemyDefinition> availableEnemies = enemyTypes.Where(e => currentGameTime >= e.minTimeToAppear).ToList();

        if (availableEnemies.Count == 0)
        {
            // Fallback: try to find any enemy that has minTimeToAppear <= currentGameTime, or the first one if none match
            var fallbackEnemy = enemyTypes.FirstOrDefault(e => e.minTimeToAppear <= currentGameTime) ?? (enemyTypes.Length > 0 ? enemyTypes[0] : null);
            if (fallbackEnemy == null)
            {
                // Debug.LogError("No enemy types configured or available to spawn, and no fallback possible.");
                return null;
            }
            // Debug.LogWarning($"No enemies available to spawn at time {currentGameTime} based on minTimeToAppear. Using fallback: {fallbackEnemy.prefab.name}.");
            return fallbackEnemy;
        }

        float totalWeight = availableEnemies.Sum(e => e.spawnWeight);
        if (totalWeight <= 0)
        {
            // Debug.LogWarning($"Total spawn weight is {totalWeight} for available enemies. Defaulting to first available.");
            return availableEnemies.Count > 0 ? availableEnemies[0] : null; // Return first available if weights are invalid
        }

        float randomPoint = Random.Range(0, totalWeight);
        foreach (var enemyDef in availableEnemies)
        {
            if (randomPoint < enemyDef.spawnWeight)
            {
                return enemyDef;
            }
            else
            {
                randomPoint -= enemyDef.spawnWeight;
            }
        }
        // Fallback in case of floating point inaccuracies or if all weights were zero (though handled above)
        return availableEnemies.LastOrDefault();
    }

    void SpawnEnemy()
    {
        EnemyDefinition enemyToSpawn = SelectEnemyToSpawn();
        if (enemyToSpawn == null || enemyToSpawn.prefab == null)
        {
            // Debug.LogWarning("Could not select an enemy to spawn or its prefab is null.");
            return;
        }

        bool spawnOnLeft;
        switch (spawnSide)
        {
            case SpawnSideOption.AlwaysLeft: spawnOnLeft = true; break;
            case SpawnSideOption.AlwaysRight: spawnOnLeft = false; break;
            case SpawnSideOption.Random:
            default: spawnOnLeft = Random.value > 0.5f; break;
        }

        float randomViewportY = Random.Range(spawnHeightMin, spawnHeightMax);
        float viewportX = spawnOnLeft ? 0f : 1f;
        // Calculate distance from camera to spawn plane for ViewportToWorldPoint
        float distance = Mathf.Abs(spawnZCoordinate - mainCamera.transform.position.z);
        Vector3 viewportPoint = new Vector3(viewportX, randomViewportY, distance);
        Vector3 edgeWorldPos = mainCamera.ViewportToWorldPoint(viewportPoint);
        float spawnX = spawnOnLeft ? (edgeWorldPos.x - horizontalSpawnBuffer) : (edgeWorldPos.x + horizontalSpawnBuffer);
        Vector3 spawnPosition = new Vector3(spawnX, edgeWorldPos.y, spawnZCoordinate);

        GameObject enemyInstance = Instantiate(enemyToSpawn.prefab, spawnPosition, Quaternion.identity);
        // Ensure the prefab has the "Enemy" tag for cleanup. This is a runtime check, but ideally set in prefab.
        // if (!enemyInstance.CompareTag("Enemy")) enemyInstance.tag = "Enemy"; // Less ideal than setting on prefab

        Rigidbody rb = enemyInstance.GetComponent<Rigidbody>();
        if (rb == null)
        {
            Debug.LogError($"Spawned enemy instance '{enemyInstance.name}' is missing a Rigidbody!", enemyInstance);
            Destroy(enemyInstance); // Clean up instance if Rigidbody is missing
            return;
        }
        rb.useGravity = false; // Typically, space shooters or side-scrollers don't use gravity for enemies
        rb.isKinematic = false; // Ensure physics can move it via velocity
        rb.linearVelocity = Vector3.zero; // Reset any initial velocity from prefab
        rb.angularVelocity = Vector3.zero; // Reset any initial angular velocity

        // Calculate speed multiplier based on game time
        float speedMultiplier = 1f;
        if (speedMultiplierCurve != null && speedMultiplierCurve.keys.Length > 0)
        {
            float timeProgress = Mathf.Clamp01(currentGameTime / maxDifficultyTime);
            float curveDuration = speedMultiplierCurve.keys[speedMultiplierCurve.length - 1].time;
            if (curveDuration <= 0f) curveDuration = 1f; // Prevent division by zero or negative duration
            speedMultiplier = speedMultiplierCurve.Evaluate(timeProgress * curveDuration);
        }

        // Apply speed multiplier to the enemy's base speed range
        float currentEnemyMinSpeed = enemyToSpawn.minBaseSpeed * speedMultiplier;
        float currentEnemyMaxSpeed = enemyToSpawn.maxBaseSpeed * speedMultiplier;

        // Ensure max speed is not less than min speed after multiplication
        if (currentEnemyMaxSpeed < currentEnemyMinSpeed)
        {
            currentEnemyMaxSpeed = currentEnemyMinSpeed;
        }

        // Ensure speeds are not excessively small or negative
        currentEnemyMinSpeed = Mathf.Max(0.01f, currentEnemyMinSpeed);
        currentEnemyMaxSpeed = Mathf.Max(currentEnemyMinSpeed, currentEnemyMaxSpeed);

        float speed = Random.Range(currentEnemyMinSpeed, currentEnemyMaxSpeed);
        Vector3 launchDirection = spawnOnLeft ? Vector3.right : Vector3.left;
        rb.linearVelocity = launchDirection * speed;

        // Use the lifetime from the EnemyDefinition
        if (enemyToSpawn.lifetime > 0)
        {
            Destroy(enemyInstance, enemyToSpawn.lifetime);
        }
    }

    /// <summary>
    /// Resets the spawner to its initial state, clearing current game time and rescheduling the first spawn.
    /// </summary>
    public void ResetSpawner()
    {
        Debug.Log("Enemy Spawner: Resetting state.");
        InitializeSpawnerState(); // Re-use the initialization logic
    }
}
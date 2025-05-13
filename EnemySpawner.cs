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
    [Tooltip("How long each spawned enemy should exist before being automatically destroyed (seconds). Set to 0 for no auto-destroy.")]
    public float enemyLifetime = 10.0f;

    [Header("Difficulty Progression Over Time")]
    [Tooltip("How spawn delay changes. Time (X-axis) is game duration, Value (Y-axis) is multiplier (1=no change, 0.5=halved).")]
    public AnimationCurve spawnDelayMultiplierCurve = AnimationCurve.Linear(0, 1, 120, 0.5f); // Example: Halves delay over 120s
    [Tooltip("Base minimum time delay between spawns (seconds). This will be scaled by the curve.")]
    public float baseMinSpawnDelay = 0.8f;
    [Tooltip("Base maximum time delay between spawns (seconds). This will be scaled by the curve.")]
    public float baseMaxSpawnDelay = 2.5f;

    [Tooltip("How enemy speed changes. Time (X-axis) is game duration, Value (Y-axis) is a multiplier for the enemy's defined base speed (1=no change, 1.5=50% faster).")]
    public AnimationCurve speedMultiplierCurve = AnimationCurve.Linear(0, 1, 120, 1.5f); // Example: 50% faster over 120s
    // BaseMinSpeed and BaseMaxSpeed are now per EnemyDefinition
    // [Tooltip("Base minimum launch speed for enemies.")]
    // public float baseMinSpeed = 5f; // REMOVED
    // [Tooltip("Base maximum launch speed for enemies.")]
    // public float baseMaxSpeed = 10f; // REMOVED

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
    // currentMinSpeed and currentMaxSpeed are no longer global spawner properties
    // private float currentMinSpeed; // REMOVED
    // private float currentMaxSpeed; // REMOVED

    void Start()
    {
        if (enemyTypes == null || enemyTypes.Length == 0)
        {
            Debug.LogError("No Enemy Types defined in the EnemySpawner!", this);
            enabled = false;
            return;
        }

        // Validate all enemy prefabs and definitions
        foreach (var enemyDef in enemyTypes)
        {
            if (enemyDef.prefab == null)
            {
                Debug.LogError($"Enemy Definition '{enemyDef.prefab?.name ?? "Unknown"}' has no prefab assigned!", this);
                enabled = false;
                return;
            }
            Rigidbody prefabRb = enemyDef.prefab.GetComponent<Rigidbody>();
            if (prefabRb == null)
            {
                Debug.LogError($"The Enemy Prefab '{enemyDef.prefab.name}' is MISSING a Rigidbody component!", this);
                enabled = false;
                return;
            }

            // Validate new speed parameters
            if (enemyDef.minBaseSpeed <= 0)
            {
                Debug.LogWarning($"Enemy Definition '{enemyDef.prefab.name}' has minBaseSpeed <= 0 ({enemyDef.minBaseSpeed}). This might lead to very slow or static enemies depending on the speed multiplier curve.", this);
            }
            if (enemyDef.maxBaseSpeed <= 0)
            {
                Debug.LogWarning($"Enemy Definition '{enemyDef.prefab.name}' has maxBaseSpeed <= 0 ({enemyDef.maxBaseSpeed}). This might lead to very slow or static enemies depending on the speed multiplier curve.", this);
            }
            if (enemyDef.maxBaseSpeed < enemyDef.minBaseSpeed)
            {
                Debug.LogWarning($"Enemy Definition '{enemyDef.prefab.name}' has maxBaseSpeed ({enemyDef.maxBaseSpeed}) < minBaseSpeed ({enemyDef.minBaseSpeed}). Max speed will be treated as min speed during gameplay.", this);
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

        UpdateDynamicParameters(); // Set initial values for spawn delay
        ScheduleNextSpawn();
    }

    void Update()
    {
        if (!enabled) return;

        currentGameTime += Time.deltaTime;
        UpdateDynamicParameters(); // Update parameters based on game time (currently just spawn delay)

        if (Time.time >= nextSpawnTime)
        {
            SpawnEnemy();
            ScheduleNextSpawn();
        }
    }

    void UpdateDynamicParameters()
    {
        // Evaluate curves based on normalized progress towards maxDifficultyTime
        float timeProgress = Mathf.Clamp01(currentGameTime / maxDifficultyTime);

        // Spawn Delay Scaling
        float delayMultiplier = 1f; // Default if curve is not set
        if (spawnDelayMultiplierCurve != null && spawnDelayMultiplierCurve.keys.Length > 0)
        {
            float curveDuration = spawnDelayMultiplierCurve.keys[spawnDelayMultiplierCurve.length - 1].time;
            if (curveDuration <= 0f) curveDuration = 1f; // Prevent division by zero or invalid scaling
            delayMultiplier = spawnDelayMultiplierCurve.Evaluate(timeProgress * curveDuration);
        }
        currentMinSpawnDelay = baseMinSpawnDelay * delayMultiplier;
        currentMaxSpawnDelay = baseMaxSpawnDelay * delayMultiplier;

        // Ensure min is not greater than max after multiplication
        currentMinSpawnDelay = Mathf.Max(0.01f, currentMinSpawnDelay); // Prevent zero or negative delay
        currentMaxSpawnDelay = Mathf.Max(currentMinSpawnDelay, currentMaxSpawnDelay); // Max must be >= min

        // Speed multiplier and individual enemy speeds are now handled in SpawnEnemy()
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
            if (enemyTypes.Length > 0)
            {
                // Fallback: try to find any enemy that could have appeared or the first one.
                var fallbackEnemy = enemyTypes.FirstOrDefault(e => e.minTimeToAppear <= currentGameTime) ?? enemyTypes[0];
                // Debug.LogWarning($"No enemies available to spawn at time {currentGameTime} based on minTimeToAppear. Trying fallback: {fallbackEnemy.prefab.name}. Check configurations.");
                return fallbackEnemy; // Return a fallback to prevent errors, though it might not be ideal.
            }
            Debug.LogError("No enemy types configured or available to spawn.");
            return null;
        }

        float totalWeight = availableEnemies.Sum(e => e.spawnWeight);
        if (totalWeight <= 0) // All available enemies have zero or negative weight
        {
            // Debug.LogWarning($"Total spawn weight is {totalWeight} for available enemies. Defaulting to first available.");
            return availableEnemies.Count > 0 ? availableEnemies[0] : null;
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
        // Fallback (should ideally not be reached if weights are positive and totalWeight > 0)
        return availableEnemies.LastOrDefault();
    }

    void SpawnEnemy()
    {
        EnemyDefinition enemyToSpawn = SelectEnemyToSpawn();
        if (enemyToSpawn == null || enemyToSpawn.prefab == null)
        {
            // Debug.LogWarning("Could not select an enemy to spawn or its prefab is null.");
            return; // Don't attempt to spawn if selection failed
        }

        // --- Determine Spawn Side ---
        bool spawnOnLeft;
        switch (spawnSide)
        {
            case SpawnSideOption.AlwaysLeft: spawnOnLeft = true; break;
            case SpawnSideOption.AlwaysRight: spawnOnLeft = false; break;
            case SpawnSideOption.Random:
            default: spawnOnLeft = Random.value > 0.5f; break;
        }

        // --- Calculate Spawn Position ---
        float randomViewportY = Random.Range(spawnHeightMin, spawnHeightMax);
        float viewportX = spawnOnLeft ? 0f : 1f;
        float distance = Mathf.Abs(spawnZCoordinate - mainCamera.transform.position.z); // Use distance for ViewportToWorldPoint
        Vector3 viewportPoint = new Vector3(viewportX, randomViewportY, distance);
        Vector3 edgeWorldPos = mainCamera.ViewportToWorldPoint(viewportPoint);
        float spawnX = spawnOnLeft ? (edgeWorldPos.x - horizontalSpawnBuffer) : (edgeWorldPos.x + horizontalSpawnBuffer);
        Vector3 spawnPosition = new Vector3(spawnX, edgeWorldPos.y, spawnZCoordinate);

        // --- Instantiate Enemy ---
        GameObject enemyInstance = Instantiate(enemyToSpawn.prefab, spawnPosition, Quaternion.identity);

        // --- Configure Rigidbody ---
        Rigidbody rb = enemyInstance.GetComponent<Rigidbody>();
        if (rb == null)
        {
            Debug.LogError($"Spawned enemy instance '{enemyInstance.name}' is missing a Rigidbody!", enemyInstance);
            Destroy(enemyInstance);
            return;
        }
        rb.useGravity = false;
        rb.isKinematic = false;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        // --- Apply Speed and Direction ---
        // 1. Get the global speed multiplier from the curve
        float speedMultiplier = 1f; // Default to no multiplication
        if (speedMultiplierCurve != null && speedMultiplierCurve.keys.Length > 0)
        {
            float timeProgress = Mathf.Clamp01(currentGameTime / maxDifficultyTime);
            float curveDuration = speedMultiplierCurve.keys[speedMultiplierCurve.length - 1].time;
            if (curveDuration <= 0f) curveDuration = 1f; // Prevent division by zero or invalid scaling
            speedMultiplier = speedMultiplierCurve.Evaluate(timeProgress * curveDuration);
        }

        // 2. Get enemy's base speeds and apply the multiplier
        float currentEnemyMinSpeed = enemyToSpawn.minBaseSpeed * speedMultiplier;
        float currentEnemyMaxSpeed = enemyToSpawn.maxBaseSpeed * speedMultiplier;

        // 3. Validate and clamp speeds
        // Ensure max is not less than min (can happen if baseMax < baseMin, or multiplier is weird)
        if (currentEnemyMaxSpeed < currentEnemyMinSpeed)
        {
            // This can happen if minBaseSpeed > maxBaseSpeed, or if multiplier is negative and flips them.
            // For safety, clamp max to be at least min.
            currentEnemyMaxSpeed = currentEnemyMinSpeed;
        }

        // Ensure speeds are positive (minimum threshold)
        currentEnemyMinSpeed = Mathf.Max(0.01f, currentEnemyMinSpeed);
        currentEnemyMaxSpeed = Mathf.Max(currentEnemyMinSpeed, currentEnemyMaxSpeed); // Max must be >= min after positive clamping

        float speed = Random.Range(currentEnemyMinSpeed, currentEnemyMaxSpeed);
        Vector3 launchDirection = spawnOnLeft ? Vector3.right : Vector3.left;
        rb.linearVelocity = launchDirection * speed;

        // --- Schedule Destruction (if lifetime > 0) ---
        if (enemyLifetime > 0)
        {
            Destroy(enemyInstance, enemyLifetime);
        }
    }
}
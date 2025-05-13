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

    [Tooltip("How enemy speed changes. Time (X-axis) is game duration, Value (Y-axis) is multiplier (1=no change, 1.5=50% faster).")]
    public AnimationCurve speedMultiplierCurve = AnimationCurve.Linear(0, 1, 120, 1.5f); // Example: 50% faster over 120s
    [Tooltip("Base minimum launch speed for enemies.")]
    public float baseMinSpeed = 5f;
    [Tooltip("Base maximum launch speed for enemies.")]
    public float baseMaxSpeed = 10f;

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

    // Current dynamic values
    private float currentMinSpawnDelay;
    private float currentMaxSpawnDelay;
    private float currentMinSpeed;
    private float currentMaxSpeed;

    void Start()
    {
        if (enemyTypes == null || enemyTypes.Length == 0)
        {
            Debug.LogError("No Enemy Types defined in the EnemySpawner!", this);
            enabled = false;
            return;
        }

        // Validate all enemy prefabs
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
            // Optional: Check useGravity. If your enemies are simple projectiles, gravity is usually off.
            // if (prefabRb.useGravity)
            // {
            //     Debug.LogWarning($"Enemy Prefab '{enemyDef.prefab.name}' Rigidbody has 'Use Gravity' enabled.", this);
            // }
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

        UpdateDynamicParameters(); // Set initial values
        ScheduleNextSpawn();
    }

    void Update()
    {
        if (!enabled) return;

        currentGameTime += Time.deltaTime;
        UpdateDynamicParameters(); // Update parameters based on game time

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

        float delayMultiplier = spawnDelayMultiplierCurve.Evaluate(timeProgress * spawnDelayMultiplierCurve.keys[spawnDelayMultiplierCurve.length - 1].time); // Scale time for curve
        currentMinSpawnDelay = baseMinSpawnDelay * delayMultiplier;
        currentMaxSpawnDelay = baseMaxSpawnDelay * delayMultiplier;

        float speedMultiplier = speedMultiplierCurve.Evaluate(timeProgress * speedMultiplierCurve.keys[speedMultiplierCurve.length - 1].time); // Scale time for curve
        currentMinSpeed = baseMinSpeed * speedMultiplier;
        currentMaxSpeed = baseMaxSpeed * speedMultiplier;

        // Ensure min is not greater than max after multiplication
        currentMinSpawnDelay = Mathf.Max(0.01f, currentMinSpawnDelay); // Prevent zero or negative delay
        currentMaxSpawnDelay = Mathf.Max(currentMinSpawnDelay, currentMaxSpawnDelay); // Max must be >= min

        currentMinSpeed = Mathf.Max(0.1f, currentMinSpeed); // Prevent zero or negative speed
        currentMaxSpeed = Mathf.Max(currentMinSpeed, currentMaxSpeed);
    }


    void ScheduleNextSpawn()
    {
        float spawnDelay = Random.Range(currentMinSpawnDelay, currentMaxSpawnDelay);
        nextSpawnTime = Time.time + spawnDelay;
    }

    EnemyDefinition SelectEnemyToSpawn()
    {
        // 1. Filter available enemies based on currentGameTime
        List<EnemyDefinition> availableEnemies = new List<EnemyDefinition>();
        foreach (var enemyDef in enemyTypes)
        {
            if (currentGameTime >= enemyDef.minTimeToAppear)
            {
                availableEnemies.Add(enemyDef);
            }
        }

        if (availableEnemies.Count == 0)
        {
            // This can happen if no enemies are configured to spawn at the current time
            // Or if all minTimeToAppear are in the future.
            // You might want to log a warning or have a default fallback.
            // For now, if nothing is available, try to return the first configured enemy type if any exist.
            if (enemyTypes.Length > 0)
            {
                Debug.LogWarning($"No enemies available to spawn at time {currentGameTime}. Defaulting (if possible) or check configurations.");
                return enemyTypes.FirstOrDefault(e => e.minTimeToAppear <= currentGameTime) ?? enemyTypes[0];
            }
            return null; // Should not happen if Start() validation passes
        }

        // 2. Perform weighted random selection
        float totalWeight = 0f;
        foreach (var enemyDef in availableEnemies)
        {
            totalWeight += enemyDef.spawnWeight;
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

        // Fallback (should ideally not be reached if weights are positive)
        return availableEnemies[availableEnemies.Count - 1];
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
        float distance = Mathf.Abs(spawnZCoordinate - mainCamera.transform.position.z);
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
        rb.useGravity = false; // Assuming most simple projectile enemies don't use gravity
        rb.isKinematic = false;
        rb.linearVelocity = Vector3.zero; // Clear any inherited velocity from prefab
        rb.angularVelocity = Vector3.zero;

        // --- Apply Speed and Direction ---
        float speed = Random.Range(currentMinSpeed, currentMaxSpeed);
        Vector3 launchDirection = spawnOnLeft ? Vector3.right : Vector3.left;
        rb.linearVelocity = launchDirection * speed;

        // --- Schedule Destruction (if lifetime > 0) ---
        if (enemyLifetime > 0)
        {
            Destroy(enemyInstance, enemyLifetime);
        }

        // --- Optional Visual Flair (can be enemy-specific if you add it to EnemyDefinition) ---
        // Renderer rend = enemyInstance.GetComponent<Renderer>();
        // if (rend) rend.material.color = Random.ColorHSV(0f, 1f, 0.8f, 1f, 0.8f, 1f);
        // rb.AddTorque(Random.insideUnitSphere * 0.5f, ForceMode.Impulse);
    }
}
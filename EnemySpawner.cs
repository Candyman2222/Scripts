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
    [Tooltip("Minimum height (normalized viewport coords, 0=bottom, 1=top). This is the global default and can be overridden per enemy.")]
    [Range(0.05f, 0.95f)]
    public float spawnHeightMin = 0.1f;
    [Tooltip("Maximum height (normalized viewport coords, 0=bottom, 1=top). This is the global default. If tower exists, its top will be used as max.")] // MODIFIED TOOLTIP
    [Range(0.05f, 0.95f)]
    public float spawnHeightMax = 0.9f;
    [Tooltip("How far off-screen (in world units) the enemy should spawn horizontally.")]
    public float horizontalSpawnBuffer = 2.0f;
    [Tooltip("The Z-coordinate where enemies should spawn and travel.")]
    public float spawnZCoordinate = 0f;

    [Header("Enemy Effects")]
    [Tooltip("Duration of the fade-out effect before an enemy is destroyed (seconds). Set to 0 to disable fade and destroy immediately after lifetime.")]
    public float enemyFadeOutDuration = 1.0f;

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

            if (enemyDef.overrideGlobalSpawnHeight)
            {
                if (enemyDef.enemySpecificSpawnHeightMax < enemyDef.enemySpecificSpawnHeightMin)
                {
                    Debug.LogWarning($"Enemy Definition '{enemyDef.prefab.name}' has specific spawn height max ({enemyDef.enemySpecificSpawnHeightMax}) < min ({enemyDef.enemySpecificSpawnHeightMin}). Max height will be treated as min height.", this);
                }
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
        currentGameTime = 0f;
        UpdateDynamicParameters();
        ScheduleNextSpawn();
        this.enabled = true;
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
            if (curveDuration <= 0f) curveDuration = 1f;
            delayMultiplier = spawnDelayMultiplierCurve.Evaluate(timeProgress * curveDuration);
        }
        currentMinSpawnDelay = baseMinSpawnDelay * delayMultiplier;
        currentMaxSpawnDelay = baseMaxSpawnDelay * delayMultiplier;

        currentMinSpawnDelay = Mathf.Max(0.01f, currentMinSpawnDelay);
        currentMaxSpawnDelay = Mathf.Max(currentMinSpawnDelay, currentMaxSpawnDelay);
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
            var fallbackEnemy = enemyTypes.FirstOrDefault(e => e.minTimeToAppear <= currentGameTime) ?? (enemyTypes.Length > 0 ? enemyTypes[0] : null);
            if (fallbackEnemy == null)
            {
                return null;
            }
            return fallbackEnemy;
        }

        float totalWeight = availableEnemies.Sum(e => e.spawnWeight);
        if (totalWeight <= 0)
        {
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
        return availableEnemies.LastOrDefault();
    }

    /// <summary>
    /// Gets the viewport Y-coordinate of the highest tower block.
    /// Returns float.NegativeInfinity if tower/blocks not found or camera not set.
    /// </summary>
    private float GetHighestTowerBlockViewportY()
    {
        if (mainCamera == null || GameManager.Instance == null || GameManager.Instance.towerGenerator == null)
        {
            return float.NegativeInfinity;
        }

        List<GameObject> towerBlocks = GameManager.Instance.towerGenerator.CurrentTowerBlocks;
        if (towerBlocks == null || towerBlocks.Count == 0)
        {
            return float.NegativeInfinity;
        }

        float maxY = float.NegativeInfinity;
        bool foundBlock = false;
        foreach (GameObject block in towerBlocks)
        {
            if (block != null) // Check for destroyed blocks that might still be in the list
            {
                maxY = Mathf.Max(maxY, block.transform.position.y);
                foundBlock = true;
            }
        }

        if (!foundBlock)
        {
            return float.NegativeInfinity; // All blocks in list were null or list was effectively empty
        }

        // Convert the highest world Y to viewport Y.
        // The X and Z of worldPointAtMaxY don't affect the resulting viewport Y,
        // but Z distance from camera is implicitly used by WorldToViewportPoint.
        // Using spawnZCoordinate for the Z of this temporary point is consistent.
        Vector3 worldPointAtMaxY = new Vector3(0, maxY, spawnZCoordinate);
        Vector3 viewportPoint = mainCamera.WorldToViewportPoint(worldPointAtMaxY);

        return viewportPoint.y;
    }

    void SpawnEnemy()
    {
        EnemyDefinition enemyToSpawn = SelectEnemyToSpawn();
        if (enemyToSpawn == null || enemyToSpawn.prefab == null)
        {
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

        // --- Determine Spawn Height Min and Max ---
        float actualSpawnHeightMin;
        float baseSpawnHeightMax; // Initial max before considering tower height

        if (enemyToSpawn.overrideGlobalSpawnHeight)
        {
            actualSpawnHeightMin = enemyToSpawn.enemySpecificSpawnHeightMin;
            baseSpawnHeightMax = enemyToSpawn.enemySpecificSpawnHeightMax;
            // Ensure enemy-specific max is not less than its min
            if (baseSpawnHeightMax < actualSpawnHeightMin)
            {
                baseSpawnHeightMax = actualSpawnHeightMin;
            }
        }
        else
        {
            actualSpawnHeightMin = spawnHeightMin; // Global min
            baseSpawnHeightMax = spawnHeightMax;   // Global max
        }

        // Attempt to use tower's highest block for the max spawn height
        float finalSpawnHeightMax = baseSpawnHeightMax; // Default to inspector/enemy setting
        float highestTowerViewportY = GetHighestTowerBlockViewportY();

        if (highestTowerViewportY > float.NegativeInfinity) // Check if a valid tower Y was found
        {
            // Tower's top Y becomes the new max spawn height, clamped to reasonable screen limits
            finalSpawnHeightMax = Mathf.Clamp(highestTowerViewportY, 0.05f, 0.95f);
        }
        // else, finalSpawnHeightMax remains baseSpawnHeightMax (from inspector/enemy settings)

        // Ensure the final max spawn height is not less than the minimum spawn height.
        // If tower top is very low, enemies will spawn at actualSpawnHeightMin.
        if (finalSpawnHeightMax < actualSpawnHeightMin)
        {
            finalSpawnHeightMax = actualSpawnHeightMin;
        }
        // --- End Spawn Height Min and Max Determination ---

        float randomViewportY = Random.Range(actualSpawnHeightMin, finalSpawnHeightMax);
        float viewportX = spawnOnLeft ? 0f : 1f;
        // Use distance from camera to spawnZCoordinate for correct perspective projection
        float distanceToSpawnPlane = Mathf.Abs(spawnZCoordinate - mainCamera.transform.position.z);
        Vector3 viewportPoint = new Vector3(viewportX, randomViewportY, distanceToSpawnPlane);
        Vector3 edgeWorldPos = mainCamera.ViewportToWorldPoint(viewportPoint);

        float spawnX = spawnOnLeft ? (edgeWorldPos.x - horizontalSpawnBuffer) : (edgeWorldPos.x + horizontalSpawnBuffer);
        Vector3 spawnPosition = new Vector3(spawnX, edgeWorldPos.y, spawnZCoordinate);

        GameObject enemyInstance = Instantiate(enemyToSpawn.prefab, spawnPosition, Quaternion.identity);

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

        float speedMultiplier = 1f;
        if (speedMultiplierCurve != null && speedMultiplierCurve.keys.Length > 0)
        {
            float timeProgress = Mathf.Clamp01(currentGameTime / maxDifficultyTime);
            float curveDuration = speedMultiplierCurve.keys[speedMultiplierCurve.length - 1].time;
            if (curveDuration <= 0f) curveDuration = 1f;
            speedMultiplier = speedMultiplierCurve.Evaluate(timeProgress * curveDuration);
        }

        float currentEnemyMinSpeed = enemyToSpawn.minBaseSpeed * speedMultiplier;
        float currentEnemyMaxSpeed = enemyToSpawn.maxBaseSpeed * speedMultiplier;

        if (currentEnemyMaxSpeed < currentEnemyMinSpeed) currentEnemyMaxSpeed = currentEnemyMinSpeed;
        currentEnemyMinSpeed = Mathf.Max(0.01f, currentEnemyMinSpeed);
        currentEnemyMaxSpeed = Mathf.Max(currentEnemyMinSpeed, currentEnemyMaxSpeed);

        float speed = Random.Range(currentEnemyMinSpeed, currentEnemyMaxSpeed);
        Vector3 launchDirection = spawnOnLeft ? Vector3.right : Vector3.left;
        rb.linearVelocity = launchDirection * speed;

        if (enemyToSpawn.isSpinner)
        {
            SpinningEnemy spinnerComponent = enemyInstance.GetComponent<SpinningEnemy>();
            if (spinnerComponent != null)
            {
                spinnerComponent.InitializeRotation(spawnOnLeft);
            }
            else
            {
                Debug.LogWarning($"Enemy '{enemyInstance.name}' is marked as 'isSpinner' but SpinningEnemy component not found.", enemyInstance);
            }
        }

        if (enemyToSpawn.lifetime > 0)
        {
            FadeOutAndDestroy fader = enemyInstance.GetComponent<FadeOutAndDestroy>();
            if (fader == null) fader = enemyInstance.AddComponent<FadeOutAndDestroy>();
            fader.InitiateFadeOut(enemyToSpawn.lifetime, enemyFadeOutDuration);
        }
    }

    public void ResetSpawner()
    {
        Debug.Log("Enemy Spawner: Resetting state.");
        InitializeSpawnerState();
    }
}
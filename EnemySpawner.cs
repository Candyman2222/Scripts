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
    [Tooltip("Minimum height (normalized viewport coords, 0=bottom, 1=top). This is the global default and can be overridden per enemy.")] // MODIFIED TOOLTIP
    [Range(0.05f, 0.95f)]
    public float spawnHeightMin = 0.1f;
    [Tooltip("Maximum height (normalized viewport coords, 0=bottom, 1=top). This is the global default and can be overridden per enemy.")] // MODIFIED TOOLTIP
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

            // << NEW VALIDATION >>
            if (enemyDef.overrideGlobalSpawnHeight)
            {
                if (enemyDef.enemySpecificSpawnHeightMax < enemyDef.enemySpecificSpawnHeightMin)
                {
                    Debug.LogWarning($"Enemy Definition '{enemyDef.prefab.name}' has specific spawn height max ({enemyDef.enemySpecificSpawnHeightMax}) < min ({enemyDef.enemySpecificSpawnHeightMin}). Max height will be treated as min height.", this);
                }
            }
            // << END NEW VALIDATION >>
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

    void SpawnEnemy()
    {
        EnemyDefinition enemyToSpawn = SelectEnemyToSpawn();
        if (enemyToSpawn == null || enemyToSpawn.prefab == null)
        {
            // Debug.LogWarning("Could not select an enemy to spawn or prefab is null.");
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

        float currentActiveSpawnHeightMin = spawnHeightMin;
        float currentActiveSpawnHeightMax = spawnHeightMax;

        if (enemyToSpawn.overrideGlobalSpawnHeight)
        {
            currentActiveSpawnHeightMin = enemyToSpawn.enemySpecificSpawnHeightMin;
            currentActiveSpawnHeightMax = enemyToSpawn.enemySpecificSpawnHeightMax;
        }

        if (currentActiveSpawnHeightMax < currentActiveSpawnHeightMin)
        {
            currentActiveSpawnHeightMax = currentActiveSpawnHeightMin;
        }

        float randomViewportY = Random.Range(currentActiveSpawnHeightMin, currentActiveSpawnHeightMax);
        float viewportX = spawnOnLeft ? 0f : 1f;
        float distance = Mathf.Abs(spawnZCoordinate - mainCamera.transform.position.z); // Use distance for correct perspective
        Vector3 viewportPoint = new Vector3(viewportX, randomViewportY, distance);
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
        rb.isKinematic = false; // Ensure it can be moved by velocity
        rb.linearVelocity = Vector3.zero; // Reset any physics from instantiation
        rb.angularVelocity = Vector3.zero; // Reset any physics from instantiation

        // Calculate current speed based on curves and enemy definition
        float speedMultiplier = 1f;
        if (speedMultiplierCurve != null && speedMultiplierCurve.keys.Length > 0)
        {
            float timeProgress = Mathf.Clamp01(currentGameTime / maxDifficultyTime);
            float curveDuration = speedMultiplierCurve.keys[speedMultiplierCurve.length - 1].time;
            if (curveDuration <= 0f) curveDuration = 1f; // Avoid division by zero if curve is not set up properly
            speedMultiplier = speedMultiplierCurve.Evaluate(timeProgress * curveDuration);
        }

        float currentEnemyMinSpeed = enemyToSpawn.minBaseSpeed * speedMultiplier;
        float currentEnemyMaxSpeed = enemyToSpawn.maxBaseSpeed * speedMultiplier;

        // Ensure max is not less than min after multiplication
        if (currentEnemyMaxSpeed < currentEnemyMinSpeed)
        {
            currentEnemyMaxSpeed = currentEnemyMinSpeed;
        }
        // Ensure speeds are positive
        currentEnemyMinSpeed = Mathf.Max(0.01f, currentEnemyMinSpeed);
        currentEnemyMaxSpeed = Mathf.Max(currentEnemyMinSpeed, currentEnemyMaxSpeed);


        float speed = Random.Range(currentEnemyMinSpeed, currentEnemyMaxSpeed);
        Vector3 launchDirection = spawnOnLeft ? Vector3.right : Vector3.left;
        rb.linearVelocity = launchDirection * speed;

        // ---------------------------------------------------------------------------
        // << NEW CODE FOR SPINNING BEHAVIOR INITIALIZATION >>
        // ---------------------------------------------------------------------------
        if (enemyToSpawn.isSpinner)
        {
            SpinningEnemy spinnerComponent = enemyInstance.GetComponent<SpinningEnemy>();
            if (spinnerComponent != null)
            {
                spinnerComponent.InitializeRotation(spawnOnLeft);
            }
            else
            {
                Debug.LogWarning($"Enemy '{enemyInstance.name}' is marked as 'isSpinner' in its EnemyDefinition, " +
                                 $"but the SpinningEnemy component was not found on the prefab. It will not spin.", enemyInstance);
            }
        }
        // ---------------------------------------------------------------------------

        // Handle lifetime and fade out
        if (enemyToSpawn.lifetime > 0)
        {
            FadeOutAndDestroy fader = enemyInstance.GetComponent<FadeOutAndDestroy>();
            if (fader == null)
            {
                fader = enemyInstance.AddComponent<FadeOutAndDestroy>();
            }
            fader.InitiateFadeOut(enemyToSpawn.lifetime, enemyFadeOutDuration);
        }
    }

    public void ResetSpawner()
    {
        Debug.Log("Enemy Spawner: Resetting state.");
        InitializeSpawnerState();
    }
}
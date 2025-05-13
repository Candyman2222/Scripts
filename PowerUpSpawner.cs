using UnityEngine;
using System.Collections; // Required for IEnumerator if you add delays/coroutines

public class PowerUpSpawner : MonoBehaviour
{
    [Header("References")]
    [Tooltip("The main camera used to determine screen boundaries. Will try Camera.main if not set.")]
    public Camera mainCamera;
    [Tooltip("The prefab for the power-up cube.")]
    public GameObject powerUpPrefab;

    [Header("Spawning Behaviour")]
    [Tooltip("Which side of the screen should power-ups spawn from?")]
    public EnemySpawner.SpawnSideOption spawnSide = EnemySpawner.SpawnSideOption.Random; // Reusing enum from EnemySpawner
    [Tooltip("Minimum time delay between power-up spawns (seconds).")]
    public float minSpawnDelay = 15f;
    [Tooltip("Maximum time delay between power-up spawns (seconds).")]
    public float maxSpawnDelay = 30f;

    [Header("Power-Up Properties")]
    [Tooltip("Minimum speed for the power-up cube.")]
    public float minSpeed = 2f;
    [Tooltip("Maximum speed for the power-up cube.")]
    public float maxSpeed = 4f;
    [Tooltip("How long the power-up cube should exist before being automatically destroyed if not collected (seconds). Set to 0 for no auto-destroy.")]
    public float lifetime = 20.0f;
    [Tooltip("Duration of the fade-out effect before a power-up is destroyed (seconds). Set to 0 to disable fade.")]
    public float fadeOutDuration = 1.0f;

    [Header("Spawn Positioning")]
    [Tooltip("Minimum height (normalized viewport coords, 0=bottom, 1=top).")]
    [Range(0.05f, 0.95f)]
    public float spawnHeightMin = 0.2f;
    [Tooltip("Maximum height (normalized viewport coords, 0=bottom, 1=top).")]
    [Range(0.05f, 0.95f)]
    public float spawnHeightMax = 0.8f;
    [Tooltip("How far off-screen (in world units) the power-up should spawn horizontally.")]
    public float horizontalSpawnBuffer = 2.0f;
    [Tooltip("The Z-coordinate where power-ups should spawn and travel.")]
    public float spawnZCoordinate = 0f;

    // --- Internal State ---
    private float nextSpawnTime;

    void Start()
    {
        if (powerUpPrefab == null)
        {
            Debug.LogError("PowerUp Prefab not assigned in PowerUpSpawner!", this);
            enabled = false;
            return;
        }
        if (!powerUpPrefab.CompareTag("PowerUp")) // Important: Tag your power-up prefab as "PowerUp"
        {
            Debug.LogWarning($"PowerUp prefab '{powerUpPrefab.name}' is not tagged 'PowerUp'. Please add the tag.", powerUpPrefab);
        }
        if (powerUpPrefab.GetComponent<PowerUpCube>() == null)
        {
            Debug.LogError($"PowerUp prefab '{powerUpPrefab.name}' is missing the PowerUpCube script!", this);
            enabled = false;
            return;
        }
        if (powerUpPrefab.GetComponent<Rigidbody>() == null)
        {
            Debug.LogError($"The PowerUp Prefab '{powerUpPrefab.name}' is MISSING a Rigidbody component!", this);
            enabled = false;
            return;
        }


        if (mainCamera == null)
        {
            mainCamera = Camera.main;
            if (mainCamera == null)
            {
                Debug.LogError("Main Camera not found or assigned in the PowerUpSpawner!", this);
                enabled = false;
                return;
            }
        }
        InitializeSpawnerState();
    }

    void InitializeSpawnerState()
    {
        ScheduleNextSpawn();
        this.enabled = true;
    }

    void Update()
    {
        if (!enabled) return;

        if (Time.time >= nextSpawnTime)
        {
            SpawnPowerUp();
            ScheduleNextSpawn();
        }
    }

    void ScheduleNextSpawn()
    {
        if (minSpawnDelay <= 0 || maxSpawnDelay <= 0 || maxSpawnDelay < minSpawnDelay)
        {
            Debug.LogWarning("PowerUpSpawner: Invalid min/max spawn delay. Using default of 15-30s.", this);
            minSpawnDelay = Mathf.Max(0.1f, minSpawnDelay); // Ensure positive
            maxSpawnDelay = Mathf.Max(minSpawnDelay, maxSpawnDelay); // Ensure max >= min
        }
        float spawnDelay = Random.Range(minSpawnDelay, maxSpawnDelay);
        nextSpawnTime = Time.time + spawnDelay;
    }

    void SpawnPowerUp()
    {
        if (powerUpPrefab == null) return;

        bool spawnOnLeft;
        switch (spawnSide)
        {
            case EnemySpawner.SpawnSideOption.AlwaysLeft: spawnOnLeft = true; break;
            case EnemySpawner.SpawnSideOption.AlwaysRight: spawnOnLeft = false; break;
            case EnemySpawner.SpawnSideOption.Random:
            default: spawnOnLeft = Random.value > 0.5f; break;
        }

        float randomViewportY = Random.Range(spawnHeightMin, spawnHeightMax);
        float viewportX = spawnOnLeft ? 0f : 1f;
        // Use distance for correct perspective calculation
        float distance = Mathf.Abs(spawnZCoordinate - mainCamera.transform.position.z);
        Vector3 viewportPoint = new Vector3(viewportX, randomViewportY, distance);
        Vector3 edgeWorldPos = mainCamera.ViewportToWorldPoint(viewportPoint);

        float spawnX = spawnOnLeft ? (edgeWorldPos.x - horizontalSpawnBuffer) : (edgeWorldPos.x + horizontalSpawnBuffer);
        Vector3 spawnPosition = new Vector3(spawnX, edgeWorldPos.y, spawnZCoordinate);

        GameObject powerUpInstance = Instantiate(powerUpPrefab, spawnPosition, Quaternion.identity);

        Rigidbody rb = powerUpInstance.GetComponent<Rigidbody>();
        if (rb == null)
        {
            Debug.LogError($"Spawned power-up instance '{powerUpInstance.name}' is missing a Rigidbody!", powerUpInstance);
            Destroy(powerUpInstance);
            return;
        }
        rb.useGravity = false; // Power-ups usually don't use gravity
        rb.isKinematic = false;
        rb.linearVelocity = Vector3.zero; // Reset any physics from instantiation

        float currentMinSpeed = Mathf.Max(0.01f, minSpeed);
        float currentMaxSpeed = Mathf.Max(currentMinSpeed, maxSpeed);
        float speed = Random.Range(currentMinSpeed, currentMaxSpeed);

        Vector3 launchDirection = spawnOnLeft ? Vector3.right : Vector3.left;
        rb.linearVelocity = launchDirection * speed;

        // Handle lifetime and fade out
        if (lifetime > 0)
        {
            FadeOutAndDestroy fader = powerUpInstance.GetComponent<FadeOutAndDestroy>();
            if (fader == null)
            {
                fader = powerUpInstance.AddComponent<FadeOutAndDestroy>();
            }
            fader.InitiateFadeOut(lifetime, fadeOutDuration);
        }
    }

    public void ResetSpawner()
    {
        Debug.Log("PowerUp Spawner: Resetting state.");
        InitializeSpawnerState();
    }
}
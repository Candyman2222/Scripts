using UnityEngine;
using System.Collections;

public class EnemyTestSpawner : MonoBehaviour
{
    
    public enum SpawnSideOption
    {
        AlwaysLeft,
        AlwaysRight,
        Random 
    }

    [Header("References")]
    [Tooltip("The Rigidbody Cube prefab to spawn.")]
    public GameObject cubePrefab;
    [Tooltip("The main camera used to determine screen boundaries. Will try Camera.main if not set.")]
    public Camera mainCamera;

    [Header("Spawning Behaviour")]
    [Tooltip("Which side of the screen should cubes spawn from?")]
    public SpawnSideOption spawnSide = SpawnSideOption.Random; 
    [Tooltip("Minimum time delay between cube spawns (seconds).")]
    public float minSpawnDelay = 0.5f;
    [Tooltip("Maximum time delay between cube spawns (seconds).")]
    public float maxSpawnDelay = 2.0f;
    [Tooltip("How long each cube should exist before being automatically destroyed (seconds).")]
    public float cubeLifetime = 10.0f;

    [Header("Cube Movement")]
    [Tooltip("Minimum launch speed for the cube.")]
    public float minSpeed = 5f;
    [Tooltip("Maximum launch speed for the cube.")]
    public float maxSpeed = 15f;

    [Header("Spawn Positioning")]
    [Tooltip("Minimum height (normalized viewport coords, 0=bottom, 1=top)")]
    [Range(0.05f, 0.95f)]
    public float spawnHeightMin = 0.1f;
    [Tooltip("Maximum height (normalized viewport coords, 0=bottom, 1=top)")]
    [Range(0.05f, 0.95f)]
    public float spawnHeightMax = 0.9f;
    [Tooltip("How far off-screen (in world units) the cube should spawn horizontally.")]
    public float horizontalSpawnBuffer = 2.0f;
    [Tooltip("The Z-coordinate where the cubes should spawn and travel.")]
    public float spawnZCoordinate = 0f;

    
    private float nextSpawnTime;
    private bool isPrefabValid = false;

    void Start()
    {
        
        if (cubePrefab == null)
        {
            Debug.LogError("Cube Prefab not assigned in the CubeLauncher!", this);
            enabled = false;
            return;
        }

        Rigidbody prefabRb = cubePrefab.GetComponent<Rigidbody>();
        if (prefabRb == null)
        {
            Debug.LogError("The assigned Cube Prefab is MISSING a Rigidbody component! Add one to the prefab.", this);
            enabled = false;
            return;
        }
        if (prefabRb.useGravity)
        {
            Debug.LogWarning("The Cube Prefab's Rigidbody has 'Use Gravity' enabled. It will fall unless you disable it on the prefab.", this);
        }

        isPrefabValid = true;

        if (mainCamera == null)
        {
            mainCamera = Camera.main;
            if (mainCamera == null)
            {
                Debug.LogError("Main Camera not found (no camera tagged 'MainCamera') or assigned in the CubeLauncher!", this);
                enabled = false;
                return;
            }
        }

        ScheduleNextSpawn();
    }

    void Update()
    {
        if (!enabled) return;

        if (Time.time >= nextSpawnTime)
        {
            SpawnCube();
            ScheduleNextSpawn();
        }
    }

    void ScheduleNextSpawn()
    {
        float spawnDelay = Random.Range(minSpawnDelay, maxSpawnDelay);
        nextSpawnTime = Time.time + spawnDelay;
    }

    void SpawnCube()
    {
        if (!isPrefabValid) return;

        
        bool spawnOnLeft;
        switch (spawnSide)
        {
            case SpawnSideOption.AlwaysLeft:
                spawnOnLeft = true;
                break;
            case SpawnSideOption.AlwaysRight:
                spawnOnLeft = false;
                break;
            case SpawnSideOption.Random:
            default: 
                spawnOnLeft = Random.value > 0.5f;
                break;
        }
        


        
        float randomViewportY = Random.Range(spawnHeightMin, spawnHeightMax);
        
        float viewportX = spawnOnLeft ? 0f : 1f;

        
        float distance = Mathf.Abs(spawnZCoordinate - mainCamera.transform.position.z);
        Vector3 viewportPoint = new Vector3(viewportX, randomViewportY, distance);
        Vector3 edgeWorldPos = mainCamera.ViewportToWorldPoint(viewportPoint);

        
        float spawnX = spawnOnLeft ? (edgeWorldPos.x - horizontalSpawnBuffer) : (edgeWorldPos.x + horizontalSpawnBuffer);

        Vector3 spawnPosition = new Vector3(spawnX, edgeWorldPos.y, spawnZCoordinate);

        
        GameObject cubeInstance = Instantiate(cubePrefab, spawnPosition, Quaternion.identity);

        
        Rigidbody rb = cubeInstance.GetComponent<Rigidbody>();
        if (rb == null)
        {
            Debug.LogError("Spawned cube instance is missing a Rigidbody!", cubeInstance);
            Destroy(cubeInstance);
            return;
        }

        rb.useGravity = false;
        rb.isKinematic = false;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;


        
        float speed = Random.Range(minSpeed, maxSpeed);
        
        Vector3 launchDirection = spawnOnLeft ? Vector3.right : Vector3.left;

        
        rb.linearVelocity = launchDirection * speed;

        
        Destroy(cubeInstance, cubeLifetime);

        
        
        
    }
}
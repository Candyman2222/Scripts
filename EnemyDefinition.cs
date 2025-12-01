using UnityEngine; 

[System.Serializable] 
public class EnemyDefinition
{
    [Tooltip("The prefab for this enemy type.")]
    public GameObject prefab;

    [Tooltip("How likely this enemy is to spawn compared to others (higher is more likely).")]
    public float spawnWeight = 1f;

    [Tooltip("Minimum game time (seconds) before this enemy type can start spawning.")]
    public float minTimeToAppear = 0f;

    [Header("Movement")]
    [Tooltip("Minimum base speed for this specific enemy type. This will be affected by the Spawner's Speed Multiplier Curve.")]
    public float minBaseSpeed = 5f;
    [Tooltip("Maximum base speed for this specific enemy type. This will be affected by the Spawner's Speed Multiplier Curve.")]
    public float maxBaseSpeed = 10f;

    [Header("Lifetime")]
    [Tooltip("How long this enemy type should exist before being automatically destroyed (seconds). Set to 0 for no auto-destroy.")]
    public float lifetime = 10.0f; 

    [Header("Spawn Positioning Override")]
    [Tooltip("If true, use the specific spawn height settings below instead of the Spawner's global settings for this enemy type.")]
    public bool overrideGlobalSpawnHeight = false;

    [Tooltip("Minimum height (normalized viewport coords, 0=bottom, 1=top) for this specific enemy. Only used if 'Override Global Spawn Height' is true.")]
    [Range(0.05f, 0.95f)]
    public float enemySpecificSpawnHeightMin = 0.1f;

    [Tooltip("Maximum height (normalized viewport coords, 0=bottom, 1=top) for this specific enemy. Only used if 'Override Global Spawn Height' is true.")]
    [Range(0.05f, 0.95f)]
    public float enemySpecificSpawnHeightMax = 0.9f;

    
    
    
    [Header("Spinning Behavior")]
    [Tooltip("If true, this enemy prefab should have the SpinningEnemy script and will be initialized to spin.")]
    public bool isSpinner = false;
    
    
}
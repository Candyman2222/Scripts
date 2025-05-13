using UnityEngine; // You need this if you use [Tooltip] or other Unity attributes

[System.Serializable] // Makes it show up in the Inspector when used in another class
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
    public float lifetime = 10.0f; // Default lifetime for this enemy type

    // Optional: You could add specific speed/health modifiers here if you want the
    // spawner to override prefab defaults, but it's often cleaner to let prefabs manage their stats.
    // public float speedMultiplier = 1f;
    // IGNORE_WHEN_COPYING_START
    // content_copy
    // download
    // Use code with caution.
    // IGNORE_WHEN_COPYING_END
}

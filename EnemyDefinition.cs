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

    // Optional: You could add specific speed/health modifiers here if you want the
    // spawner to override prefab defaults, but it's often cleaner to let prefabs manage their stats.
    // public float speedMultiplier = 1f;
}
using UnityEngine;

public class CubeImpactSound : MonoBehaviour
{
    [Header("Sound Settings")]
    [Tooltip("Minimum time (seconds) between playing impact sounds for this object to prevent spam.")]
    public float soundCooldown = 0.1f;
    [Tooltip("Minimum relative velocity magnitude of the collision to trigger a sound.")]
    public float minImpactVelocityMagnitude = 1.0f; // Adjusted default, tune as needed

    private float lastSoundPlayTime;
    private Rigidbody rb; // Cache Rigidbody for performance if needed for other checks

    void Awake()
    {
        rb = GetComponent<Rigidbody>(); // Ensure there's a Rigidbody
        if (rb == null)
        {
            Debug.LogWarning($"CubeImpactSound on {gameObject.name} requires a Rigidbody component to function correctly for velocity checks. Disabling sound for this instance if velocity check is critical, or it might rely solely on collision events.", this);
            // Depending on strictness, you might disable the component:
            // enabled = false;
            // return;
        }
        lastSoundPlayTime = -soundCooldown; // Allow first impact immediately
    }

    void OnCollisionEnter(Collision collision)
    {
        // 1. Check Cooldown
        if (Time.time < lastSoundPlayTime + soundCooldown)
        {
            return;
        }

        // 2. Check Impact Velocity
        if (collision.relativeVelocity.magnitude < minImpactVelocityMagnitude)
        {
            // Optional: Debug.Log($"{gameObject.name} impact with {collision.gameObject.name} too soft: {collision.relativeVelocity.magnitude}");
            return;
        }

        GameObject otherObject = collision.gameObject;
        bool shouldPlaySound = false;

        // Determine if the other object is "Ground" or another "Cube"
        bool isGroundCollision = otherObject.CompareTag("Ground");
        bool isCubeCollision = otherObject.CompareTag("TowerBlock") || otherObject.CompareTag("Enemy");

        // This script is on a "Cube" (TowerBlock or Enemy).
        // Condition 1: This cube hits the Ground.
        if (isGroundCollision)
        {
            shouldPlaySound = true;
            // Debug.Log($"{gameObject.name} (This Cube) hit Ground ({otherObject.name}). Velocity: {collision.relativeVelocity.magnitude}");
        }
        // Condition 2: This cube hits another Cube.
        else if (isCubeCollision)
        {
            // Ensure the other object is also a dynamic physics object (has a Rigidbody)
            // This helps differentiate from static scenery that might accidentally get a cube tag.
            if (otherObject.GetComponent<Rigidbody>() != null)
            {
                shouldPlaySound = true;
                // Debug.Log($"{gameObject.name} (This Cube) hit another Cube ({otherObject.name}). Velocity: {collision.relativeVelocity.magnitude}");
            }
        }

        if (shouldPlaySound)
        {
            if (GameManager.Instance != null)
            {
                // Use the first contact point for accurate 3D sound positioning
                Vector3 impactPosition = collision.contacts.Length > 0 ? collision.contacts[0].point : transform.position;
                GameManager.Instance.PlayGenericImpactSound(impactPosition);
                lastSoundPlayTime = Time.time;
            }
            else
            {
                Debug.LogWarning("GameManager.Instance is null. Cannot play generic impact sound.");
            }
        }
    }
}
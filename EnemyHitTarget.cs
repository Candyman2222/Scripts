using UnityEngine;

public class EnemyHitTarget : MonoBehaviour
{
    private bool hasBeenHitAndScored = false; // For non-fracturable enemies

    // Components for fracturable enemy logic
    private FracturableEnemy fracturableEnemyComponent;
    private bool isThisEnemyFracturable;

    // --- NEW: Reference to SpinningEnemy component ---
    private SpinningEnemy spinningEnemyComponent;
    // --- END NEW ---

    void Awake()
    {
        fracturableEnemyComponent = GetComponent<FracturableEnemy>();
        isThisEnemyFracturable = (fracturableEnemyComponent != null);

        // --- NEW: Get SpinningEnemy component ---
        spinningEnemyComponent = GetComponent<SpinningEnemy>();
        // --- END NEW ---
    }

    void OnCollisionEnter(Collision collision)
    {
        HandleHit(collision.gameObject, collision);
    }

    // void OnTriggerEnter(Collider other)
    // {
    //     HandleHit(other.gameObject, null);
    // }

    private void HandleHit(GameObject hittingObject, Collision collisionDetails)
    {
        if (hittingObject.CompareTag("Projectile"))
        {
            // --- NEW: Stop spinning on first projectile hit ---
            if (spinningEnemyComponent != null)
            {
                spinningEnemyComponent.StopSpinning();
                // The SpinningEnemy.StopSpinning() method is idempotent,
                // so calling it multiple times will have no further effect after the first.
            }
            // --- END NEW ---

            // --- Sound Play Logic for Projectile Hit ---
            // Play sound on EVERY projectile hit on an enemy.
            // This happens regardless of whether it's the first hit, scores, or fractures.
            if (GameManager.Instance != null)
            {
                Vector3 hitSoundPosition = transform.position; // Default position for sound
                // Try to get a more precise impact point if collisionDetails are available
                if (collisionDetails != null && collisionDetails.contacts.Length > 0)
                {
                    hitSoundPosition = collisionDetails.contacts[0].point;
                }
                GameManager.Instance.PlayEnemyHitSound(hitSoundPosition);
            }
            // --- End Sound Play Logic ---


            // --- Game Mechanics Logic (Fracturing, Scoring) ---
            if (isThisEnemyFracturable)
            {
                if (!fracturableEnemyComponent.IsFractured()) // Only attempt to fracture if not already fractured
                {
                    // Original logic for getting impact direction and force
                    Rigidbody projectileRb = hittingObject.GetComponent<Rigidbody>();
                    Vector3 impactDirection;
                    float projectileContributionForce = 0f;

                    if (projectileRb != null && projectileRb.linearVelocity.sqrMagnitude > 0.01f)
                    {
                        impactDirection = projectileRb.linearVelocity.normalized;
                        projectileContributionForce = projectileRb.linearVelocity.magnitude * projectileRb.mass * 0.3f;
                    }
                    else if (collisionDetails != null && collisionDetails.contacts.Length > 0)
                    {
                        impactDirection = -collisionDetails.contacts[0].normal; // Use collision normal
                        projectileContributionForce = 5f; // Default force if projectile velocity is negligible
                    }
                    else
                    {
                        // Fallback if no collision details or rigidbody velocity
                        impactDirection = (transform.position - hittingObject.transform.position).normalized;
                        projectileContributionForce = 2f;
                    }

                    if (impactDirection == Vector3.zero) impactDirection = transform.forward; // Ensure a valid direction

                    fracturableEnemyComponent.NotifyHitByProjectile(impactDirection, projectileContributionForce, hittingObject);
                }
            }
            else // Standard, non-fracturable enemy
            {
                if (!hasBeenHitAndScored) // Only score on the first hit for non-fracturable enemies
                {
                    if (GameManager.Instance != null)
                    {
                        GameManager.Instance.AddScore(100);
                        hasBeenHitAndScored = true;
                    }
                    else
                    {
                        Debug.LogError("GameManager.Instance is null. Cannot award score for enemy hit.");
                    }
                }
            }
            // --- End Game Mechanics Logic ---
            // Note: Projectile destruction is handled by the Projectile.cs script itself.
        }
    }

    public void ResetState()
    {
        hasBeenHitAndScored = false;
        // If fracturableEnemyComponent needs resetting, do it here
        // e.g., if (fracturableEnemyComponent != null) fracturableEnemyComponent.ResetFractureState();

        // --- NEW: If enemies are pooled and reused, spinning might need to be re-initialized. ---
        // However, the EnemySpawner's InitializeRotation call on the SpinningEnemy component
        // should already handle making it spin again when it's "re-spawned".
        // If you had a manual reset for spinning separate from spawning, you'd add it here:
        // if (spinningEnemyComponent != null)
        // {
        //     // spinningEnemyComponent.InitializeRotation(defaultSpawnDirection); // or a ResumeSpinning() if it exists
        // }
        // For now, relying on EnemySpawner's re-initialization is likely sufficient.
        // --- END NEW ---
    }
}
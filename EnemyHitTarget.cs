using UnityEngine;

public class EnemyHitTarget : MonoBehaviour
{
    private bool hasBeenHitAndScored = false; // For non-fracturable enemies

    // Components for fracturable enemy logic
    private FracturableEnemy fracturableEnemyComponent;
    private bool isThisEnemyFracturable;

    void Awake()
    {
        // Check if this enemy has the FracturableEnemy component
        fracturableEnemyComponent = GetComponent<FracturableEnemy>();
        isThisEnemyFracturable = (fracturableEnemyComponent != null);
    }

    // This method is called when this GameObject's collider/rigidbody has begun
    // touching another rigidbody/collider.
    void OnCollisionEnter(Collision collision)
    {
        // Pass both the hitting object and the collision details
        HandleHit(collision.gameObject, collision);
    }

    // If your projectiles are Triggers, or your enemies use Trigger colliders for hits,
    // you might use OnTriggerEnter instead:
    // void OnTriggerEnter(Collider other)
    // {
    //     HandleHit(other.gameObject, null); // Pass null for collisionDetails if it's a trigger
    // }

    private void HandleHit(GameObject hittingObject, Collision collisionDetails)
    {
        // Check if the object that hit this enemy is a projectile
        if (hittingObject.CompareTag("Projectile"))
        {
            if (isThisEnemyFracturable)
            {
                // --- This is a FRACTURABLE enemy ---
                if (!fracturableEnemyComponent.IsFractured()) // Check if it hasn't been fractured yet
                {
                    Rigidbody projectileRb = hittingObject.GetComponent<Rigidbody>();
                    Vector3 impactDirection;
                    float projectileContributionForce = 0f; // This is the force component from the projectile itself

                    // Determine impact direction primarily from projectile's velocity if available
                    if (projectileRb != null && projectileRb.linearVelocity.sqrMagnitude > 0.01f)
                    {
                        impactDirection = projectileRb.linearVelocity.normalized;
                        // Calculate projectile's contribution to the explosion force
                        // This could be based on its speed, mass, or a fixed value
                        // Example: scaled by projectile's kinetic energy or momentum
                        projectileContributionForce = projectileRb.linearVelocity.magnitude * projectileRb.mass * 0.3f; // Adjust multiplier as needed
                    }
                    // Fallback to collision normal if projectile has no velocity (e.g., just instantiated and hit immediately)
                    else if (collisionDetails != null && collisionDetails.contacts.Length > 0)
                    {
                        impactDirection = -collisionDetails.contacts[0].normal; // Normal points out from the surface hit
                        projectileContributionForce = 5f; // A default small push force if projectile details are minimal
                    }
                    else // Further fallback if no collision details (e.g., trigger with no Rigidbody info)
                    {
                        impactDirection = (transform.position - hittingObject.transform.position).normalized;
                        projectileContributionForce = 2f; // Minimal push
                    }

                    // Ensure a valid direction
                    if (impactDirection == Vector3.zero)
                    {
                        impactDirection = transform.forward; // Last resort: enemy's forward
                    }

                    // Notify the FracturableEnemy component to handle the hit
                    // Pass the direction, the projectile's force contribution, and the projectile itself
                    fracturableEnemyComponent.NotifyHitByProjectile(impactDirection, projectileContributionForce, hittingObject);

                    // Scoring and destruction for fracturable enemies are handled within FracturableEnemy.cs
                }
                // If already fractured, the pieces are independent. Do nothing more to the root object.
            }
            else
            {
                // --- This is a STANDARD, non-fracturable enemy ---
                if (!hasBeenHitAndScored) // Only score if not previously hit
                {
                    if (GameManager.Instance != null)
                    {
                        GameManager.Instance.AddScore(1); // Award 1 point for standard enemies
                        hasBeenHitAndScored = true;
                        // Debug.Log(gameObject.name + " (standard) hit by projectile. Score +1. Projectile: " + hittingObject.name);
                    }
                    else
                    {
                        Debug.LogError("GameManager.Instance is null. Cannot award score for enemy hit.");
                    }
                    // Note: Destruction of standard enemies is not handled here.
                    // It's assumed they are destroyed by a lifetime component (like FadeOutAndDestroy)
                    // or other game logic. If they should be destroyed immediately on hit, add Destroy(gameObject); here.
                }
                else
                {
                    // This standard enemy has already been hit and scored.
                    // Debug.Log(gameObject.name + " (standard) hit again by projectile " + hittingObject.name + ", but already scored.");
                }
            }

            // The projectile itself will be destroyed by its own script (Projectile.cs)
            // upon detecting a collision with an "Enemy" tagged object, regardless of enemy type.
        }
    }

    // Optional: If enemies are pooled and reused, you might need a Reset method
    public void ResetState()
    {
        hasBeenHitAndScored = false;
        // If you were to re-enable a fractured enemy (not typical for this design),
        // you'd also need to reset its state in FracturableEnemy.cs
    }
}
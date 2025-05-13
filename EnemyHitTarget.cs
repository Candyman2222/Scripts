using UnityEngine;

public class EnemyHitTarget : MonoBehaviour
{
    private bool hasBeenHitAndScored = false;

    // This method is called when this GameObject's collider/rigidbody has begun
    // touching another rigidbody/collider.
    void OnCollisionEnter(Collision collision)
    {
        HandleHit(collision.gameObject);
    }

    // If your projectiles are Triggers, or your enemies use Trigger colliders for hits,
    // you might use OnTriggerEnter instead:
    // void OnTriggerEnter(Collider other)
    // {
    //     HandleHit(other.gameObject);
    // }

    private void HandleHit(GameObject hittingObject)
    {
        // Check if the object that hit this enemy is a projectile
        if (hittingObject.CompareTag("Projectile"))
        {
            if (!hasBeenHitAndScored) // Only score if not previously hit
            {
                if (GameManager.Instance != null)
                {
                    GameManager.Instance.AddScore(1); // Award 1 point
                    hasBeenHitAndScored = true;
                    // Debug.Log(gameObject.name + " hit by projectile for the FIRST time. Score +1. Projectile: " + hittingObject.name);

                    // Optional: Add visual/audio feedback on the enemy for being hit
                    // e.g., change color, play sound, spawn particle effect
                }
                else
                {
                    Debug.LogError("GameManager.Instance is null. Cannot award score for enemy hit.");
                }
            }
            else
            {
                // This enemy has already been hit and scored. Subsequent projectile hits do nothing for score.
                // Debug.Log(gameObject.name + " hit again by projectile " + hittingObject.name + ", but already scored.");
            }

            // The projectile itself will be destroyed by its own script (Projectile.cs)
            // upon detecting a collision with an "Enemy" tagged object.
        }
    }

    // Optional: If enemies are pooled and reused, you might need a Reset method
    // public void ResetState()
    // {
    //    hasBeenHitAndScored = false;
    // }
}
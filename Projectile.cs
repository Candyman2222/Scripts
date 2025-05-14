using UnityEngine;

public class Projectile : MonoBehaviour
{
    void OnCollisionEnter(Collision collision)
    {
        GameObject hitObject = collision.gameObject;

        // Check if it hit an enemy
        if (hitObject.CompareTag("Enemy"))
        {
            // The EnemyHitTarget script (on the enemy) will handle its own sound logic.
            // Destroy the projectile immediately upon hitting an enemy.
            //Destroy(gameObject);
        }
        // Check if it hit a TowerBlock
        else if (hitObject.CompareTag("TowerBlock"))
        {
            if (GameManager.Instance != null)
            {
                Vector3 hitPosition = transform.position; // Default position
                if (collision.contacts.Length > 0)
                {
                    hitPosition = collision.contacts[0].point; // More precise position
                }
                GameManager.Instance.PlayTowerBlockHitSound(hitPosition); // New method call
            }
            //Destroy(gameObject);
        }
        // Optional: If projectiles should also be destroyed on hitting other specific things:
        // else if (hitObject.CompareTag("Ground"))
        // {
        //     // Potentially play a sound for projectile hitting ground?
        //     // GameManager.Instance.PlayProjectileGroundHitSound(hitPosition);
        //     Destroy(gameObject);
        // }
    }
}
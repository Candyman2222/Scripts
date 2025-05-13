using UnityEngine;

public class Projectile : MonoBehaviour
{
    // The lifetime and fade-out are now handled by the FadeOutAndDestroy component
    // attached by the ShootingController. This script focuses on collision effects.

    void OnCollisionEnter(Collision collision)
    {
        // Check if it hit an enemy
        if (collision.gameObject.CompareTag("Enemy"))
        {
            // The EnemyHitTarget script (on the enemy) will handle the scoring logic.
            // Destroy the projectile immediately upon hitting an enemy.
            // This prevents the projectile from passing through or hitting multiple times.
            // Debug.Log("Projectile hit enemy: " + collision.gameObject.name + ". Destroying projectile.");
            Destroy(gameObject);
        }
        // Optional: If projectiles should also be destroyed on hitting other specific things:
        // else if (collision.gameObject.CompareTag("Ground"))
        // {
        //     Destroy(gameObject);
        // }
        // else if (collision.gameObject.CompareTag("TowerBlock")) // Assuming TowerBlock prefab is tagged "TowerBlock"
        // {
        //     Destroy(gameObject);
        // }
    }
}
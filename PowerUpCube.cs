using UnityEngine;

public class PowerUpCube : MonoBehaviour
{
    [Tooltip("How long the machine gun mode should last when this power-up is collected.")]
    public float machineGunDuration = 10f;

    private bool _wasHit = false;

    // Make sure your PowerUpCube prefab has a Collider component (IsTrigger can be true or false)
    // and your Projectile prefab has a Rigidbody and a Collider.
    // If PowerUpCube's Collider is NOT a trigger:
    void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Projectile"))
        {
            ActivatePowerUp();
            Destroy(collision.gameObject); // Destroy the projectile
            Destroy(gameObject); // Destroy the power-up cube
        }
    }

    // If PowerUpCube's Collider IS a trigger:
    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Projectile"))
        {
            ActivatePowerUp();
            Destroy(other.gameObject); // Destroy the projectile
            Destroy(gameObject); // Destroy the power-up cube
        }
    }

    void ActivatePowerUp()
    {
        if (_wasHit) return; // Already processed this hit
        _wasHit = true;

        if (GameManager.Instance != null && GameManager.Instance.shootingController != null)
        {
            GameManager.Instance.shootingController.ActivateMachineGunForDuration(machineGunDuration);
            Debug.Log("Machine Gun Power-Up Activated!");
        }
        else
        {
            Debug.LogError("Could not activate power-up: GameManager.Instance or GameManager.Instance.shootingController is null.");
        }
    }

    // Optional: If you want the power-up to also be destroyed by enemies if they collide
    // void OnCollisionEnter(Collision collision)
    // {
    //     if (collision.gameObject.CompareTag("Projectile"))
    //     {
    //         // ... (as above)
    //     }
    //     else if (collision.gameObject.CompareTag("Enemy"))
    //     {
    //         Destroy(gameObject); // Power-up gets destroyed by enemy
    //     }
    // }
    // void OnTriggerEnter(Collider other)
    // {
    //     if (other.CompareTag("Projectile"))
    //     {
    //         // ... (as above)
    //     }
    //     else if (other.CompareTag("Enemy"))
    //     {
    //         Destroy(gameObject); // Power-up gets destroyed by enemy
    //     }
    // }
}
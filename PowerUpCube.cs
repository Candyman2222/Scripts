using UnityEngine;

public class PowerUpCube : MonoBehaviour
{
    [Tooltip("How long the machine gun mode should last when this power-up is collected.")]
    public float machineGunDuration = 10f;

    private bool _wasHit = false;

    void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Projectile"))
        {
            ActivatePowerUp();
            Destroy(collision.gameObject);
            Destroy(gameObject);
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Projectile"))
        {
            ActivatePowerUp();
            Destroy(other.gameObject);
            Destroy(gameObject);
        }
    }

    void ActivatePowerUp()
    {
        if (_wasHit) return;
        _wasHit = true;

        if (GameManager.Instance != null) // Check GameManager instance first
        {
            // Show the message
            GameManager.Instance.ShowPowerUpMessage("MACHINE GUN"); // << ADD THIS LINE

            // Activate shooting controller if it exists
            if (GameManager.Instance.shootingController != null)
            {
                GameManager.Instance.shootingController.ActivateMachineGunForDuration(machineGunDuration);
                Debug.Log("Machine Gun Power-Up Activated!");
            }
            else
            {
                Debug.LogWarning("ShootingController not found on GameManager.Instance. Machine gun not activated.");
            }
        }
        else
        {
            Debug.LogError("Could not activate power-up or show message: GameManager.Instance is null.");
        }
    }
}
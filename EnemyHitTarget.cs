using UnityEngine;

public class EnemyHitTarget : MonoBehaviour
{
    private bool hasBeenHitAndScored = false; // For non-fracturable enemies

    // Components for fracturable enemy logic
    private FracturableEnemy fracturableEnemyComponent;
    private bool isThisEnemyFracturable;

    // >>> REMOVED: Sound related fields and Awake logic for AudioSource/hitSounds
    // [Header("Sound Effects")]
    // [Tooltip("Assign different sound clips for enemy hits. One will be chosen randomly.")]
    // public AudioClip[] hitSounds;
    // private AudioSource audioSource;

    void Awake()
    {
        fracturableEnemyComponent = GetComponent<FracturableEnemy>();
        isThisEnemyFracturable = (fracturableEnemyComponent != null);

        // >>> REMOVED: AudioSource and hitSounds array setup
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
            bool shouldPlayHitSound = false;
            Vector3 hitSoundPosition = transform.position; // Default position for sound

            // Try to get a more precise impact point if collisionDetails are available
            if (collisionDetails != null && collisionDetails.contacts.Length > 0)
            {
                hitSoundPosition = collisionDetails.contacts[0].point;
            }


            if (isThisEnemyFracturable)
            {
                if (!fracturableEnemyComponent.IsFractured())
                {
                    shouldPlayHitSound = true; // Play sound on the hit that causes fracture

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
                        impactDirection = -collisionDetails.contacts[0].normal;
                        projectileContributionForce = 5f;
                    }
                    else
                    {
                        impactDirection = (transform.position - hittingObject.transform.position).normalized;
                        projectileContributionForce = 2f;
                    }

                    if (impactDirection == Vector3.zero) impactDirection = transform.forward;

                    fracturableEnemyComponent.NotifyHitByProjectile(impactDirection, projectileContributionForce, hittingObject);
                }
            }
            else // Standard, non-fracturable enemy
            {
                if (!hasBeenHitAndScored)
                {
                    shouldPlayHitSound = true; // Play sound on the hit that scores

                    if (GameManager.Instance != null)
                    {
                        GameManager.Instance.AddScore(1);
                        hasBeenHitAndScored = true;
                    }
                    else
                    {
                        Debug.LogError("GameManager.Instance is null. Cannot award score for enemy hit.");
                    }
                }
            }

            // >>> MODIFIED: Call GameManager to play the sound
            if (shouldPlayHitSound && GameManager.Instance != null)
            {
                GameManager.Instance.PlayEnemyHitSound(hitSoundPosition);
            }
            // <<< END MODIFIED
        }
    }

    // >>> REMOVED: PlayRandomHitSound() method

    public void ResetState()
    {
        hasBeenHitAndScored = false;
    }
}
using UnityEngine;

public class EnemyHitTarget : MonoBehaviour
{
    private bool hasBeenHitAndScored = false; 

    
    private FracturableEnemy fracturableEnemyComponent;
    private bool isThisEnemyFracturable;

    
    private SpinningEnemy spinningEnemyComponent;
    

    void Awake()
    {
        fracturableEnemyComponent = GetComponent<FracturableEnemy>();
        isThisEnemyFracturable = (fracturableEnemyComponent != null);

        
        spinningEnemyComponent = GetComponent<SpinningEnemy>();
        
    }

    void OnCollisionEnter(Collision collision)
    {
        HandleHit(collision.gameObject, collision);
    }

    
    
    
    

    private void HandleHit(GameObject hittingObject, Collision collisionDetails)
    {
        if (hittingObject.CompareTag("Projectile"))
        {
            
            if (spinningEnemyComponent != null)
            {
                spinningEnemyComponent.StopSpinning();
                
                
            }
            

            
            
            
            if (GameManager.Instance != null)
            {
                Vector3 hitSoundPosition = transform.position; 
                
                if (collisionDetails != null && collisionDetails.contacts.Length > 0)
                {
                    hitSoundPosition = collisionDetails.contacts[0].point;
                }
                GameManager.Instance.PlayEnemyHitSound(hitSoundPosition);
            }
            


            
            if (isThisEnemyFracturable)
            {
                if (!fracturableEnemyComponent.IsFractured()) 
                {
                    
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
            else 
            {
                if (!hasBeenHitAndScored) 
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
            
            
        }
    }

    public void ResetState()
    {
        hasBeenHitAndScored = false;
        
        

        
        
        
        
        
        
        
        
        
        
    }
}
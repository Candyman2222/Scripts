using UnityEngine;

public class CubeImpactSound : MonoBehaviour
{
    [Header("Sound Settings")]
    [Tooltip("Minimum time (seconds) between playing impact sounds for this object to prevent spam.")]
    public float soundCooldown = 0.1f;
    [Tooltip("Minimum relative velocity magnitude of the collision to trigger a sound.")]
    public float minImpactVelocityMagnitude = 1.0f; 

    private float lastSoundPlayTime;
    private Rigidbody rb; 

    void Awake()
    {
        rb = GetComponent<Rigidbody>(); 
        if (rb == null)
        {
            Debug.LogWarning($"CubeImpactSound on {gameObject.name} requires a Rigidbody component to function correctly for velocity checks. Disabling sound for this instance if velocity check is critical, or it might rely solely on collision events.", this);
            
            
            
        }
        lastSoundPlayTime = -soundCooldown; 
    }

    void OnCollisionEnter(Collision collision)
    {
        
        if (Time.time < lastSoundPlayTime + soundCooldown)
        {
            return;
        }

        
        if (collision.relativeVelocity.magnitude < minImpactVelocityMagnitude)
        {
            
            return;
        }

        GameObject otherObject = collision.gameObject;
        bool shouldPlaySound = false;

        
        bool isGroundCollision = otherObject.CompareTag("Ground");
        bool isCubeCollision = otherObject.CompareTag("TowerBlock") || otherObject.CompareTag("Enemy");

        
        
        if (isGroundCollision)
        {
            shouldPlaySound = true;
            
        }
        
        else if (isCubeCollision)
        {
            
            
            if (otherObject.GetComponent<Rigidbody>() != null)
            {
                shouldPlaySound = true;
                
            }
        }

        if (shouldPlaySound)
        {
            if (GameManager.Instance != null)
            {
                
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
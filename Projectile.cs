using UnityEngine;

public class Projectile : MonoBehaviour
{
    void OnCollisionEnter(Collision collision)
    {
        GameObject hitObject = collision.gameObject;

        
        if (hitObject.CompareTag("Enemy"))
        {
            
            
            
        }
        
        else if (hitObject.CompareTag("TowerBlock"))
        {
            if (GameManager.Instance != null)
            {
                Vector3 hitPosition = transform.position; 
                if (collision.contacts.Length > 0)
                {
                    hitPosition = collision.contacts[0].point; 
                }
                GameManager.Instance.PlayTowerBlockHitSound(hitPosition); 
            }
            
        }
        
        
        
        
        
        
        
    }
}
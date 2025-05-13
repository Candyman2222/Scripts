using UnityEngine;

public class Projectile : MonoBehaviour
{
    public float lifeTime = 5.0f; // How long before it self-destructs

    void Start()
    {
        Destroy(gameObject, lifeTime);
    }

    // Optional: Add some collision logic if needed later (e.g., sound, particles)
    // void OnCollisionEnter(Collision collision)
    // {
    //     Debug.Log("Projectile hit: " + collision.gameObject.name);
    // }
}
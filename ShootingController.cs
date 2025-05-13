using UnityEngine;

public class ShootingController : MonoBehaviour
{
    public GameObject projectilePrefab;
    public Transform shootSpawnPoint;
    public float shootForce = 30f;

    // Machine gun mode parameters
    public bool machineGunMode = false;
    public float fireRate = 0.1f; // Time between shots in machine gun mode
    private float nextFireTime = 0f;

    [Header("Projectile Lifetime & Fade")] // << NEW SECTION
    [Tooltip("How long projectiles exist before disappearing (seconds). Set to 0 for infinite lifetime (manual destruction needed).")]
    public float projectileLifetime = 5.0f; // << NEW FIELD
    [Tooltip("Duration of the fade-out effect for projectiles (seconds). Set to 0 to disable fade.")]
    public float projectileFadeOutDuration = 0.5f; // << NEW FIELD

    private Camera mainCamera;

    void Start()
    {
        mainCamera = Camera.main;
        if (mainCamera == null) { Debug.LogError("Main Camera not found!"); enabled = false; return; }

        if (projectilePrefab == null)
        {
            Debug.LogError("Projectile Prefab not assigned!"); enabled = false; return;
        }
        else
        {
            if (!projectilePrefab.CompareTag("Projectile"))
            {
                Debug.LogWarning($"Projectile prefab '{projectilePrefab.name}' is not tagged 'Projectile'. Restart logic might not clear it properly. Please add the tag.", projectilePrefab);
            }
        }

        if (shootSpawnPoint == null)
        {
            GameObject defaultSpawn = new GameObject("DefaultShootSpawn");
            defaultSpawn.transform.SetParent(mainCamera.transform);
            defaultSpawn.transform.localPosition = new Vector3(0, -0.2f, 1f);
            shootSpawnPoint = defaultSpawn.transform;
            Debug.LogWarning("ShootSpawnPoint not assigned. Created default at camera's near plane.");
        }
        ResetShooting();
    }

    void Update()
    {
        if (!enabled) return;

        if (machineGunMode)
        {
            if (Input.GetMouseButton(0) && Time.time >= nextFireTime)
            {
                Shoot();
                nextFireTime = Time.time + fireRate;
            }
        }
        else
        {
            if (Input.GetMouseButtonDown(0))
            {
                Shoot();
            }
        }
    }

    public void Shoot()
    {
        if (projectilePrefab == null || shootSpawnPoint == null || mainCamera == null) return;

        Vector3 screenTapPosition = Input.mousePosition;
        Ray ray = mainCamera.ScreenPointToRay(screenTapPosition);
        RaycastHit hitInfo;
        Vector3 targetPoint;

        if (Physics.Raycast(ray, out hitInfo, 200f))
        {
            targetPoint = hitInfo.point;
        }
        else
        {
            targetPoint = ray.GetPoint(100f);
        }

        Vector3 directionToTarget = (targetPoint - shootSpawnPoint.position).normalized;
        if (directionToTarget == Vector3.zero) directionToTarget = shootSpawnPoint.forward;

        Quaternion initialRotation = Quaternion.LookRotation(directionToTarget);

        GameObject projectileInstance = Instantiate(projectilePrefab, shootSpawnPoint.position, initialRotation);

        // If you have a Projectile.cs script, it's fine.
        // Just ensure it doesn't prematurely Destroy() the object if you want the fade to complete.
        // For example, if Projectile.cs handles collision and destruction, that's separate from lifetime expiry.
        if (projectileInstance.GetComponent<Projectile>() == null)
        {
            // projectileInstance.AddComponent<Projectile>(); // Add if your Projectile.cs has other logic
        }

        Rigidbody rb = projectileInstance.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.AddForce(directionToTarget * shootForce, ForceMode.Impulse);
        }
        else
        {
            Debug.LogError("Projectile prefab missing Rigidbody!");
            Destroy(projectileInstance);
            return; // Don't proceed with fader if projectile is invalid
        }

        // --- ADDED LIFETIME AND FADE HANDLING ---
        if (projectileLifetime > 0)
        {
            FadeOutAndDestroy fader = projectileInstance.GetComponent<FadeOutAndDestroy>();
            if (fader == null)
            {
                fader = projectileInstance.AddComponent<FadeOutAndDestroy>();
            }
            fader.InitiateFadeOut(projectileLifetime, projectileFadeOutDuration);
        }
    }

    public void ToggleMachineGunMode()
    {
        machineGunMode = !machineGunMode;
        Debug.Log($"Machine Gun Mode: {(machineGunMode ? "Enabled" : "Disabled")}");
        if (machineGunMode) nextFireTime = Time.time;
    }

    public void ResetShooting()
    {
        nextFireTime = Time.time;
    }
}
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
            // Ensure projectile prefab is tagged "Projectile" for easy cleanup during restart
            if (!projectilePrefab.CompareTag("Projectile"))
            {
                Debug.LogWarning($"Projectile prefab '{projectilePrefab.name}' is not tagged 'Projectile'. Restart logic might not clear it properly. Please add the tag.", projectilePrefab);
            }
        }


        if (shootSpawnPoint == null)
        {
            GameObject defaultSpawn = new GameObject("DefaultShootSpawn");
            defaultSpawn.transform.SetParent(mainCamera.transform);
            defaultSpawn.transform.localPosition = new Vector3(0, -0.2f, 1f); // Adjusted Z for visibility
            shootSpawnPoint = defaultSpawn.transform;
            Debug.LogWarning("ShootSpawnPoint not assigned. Created default at camera's near plane.");
        }
        ResetShooting(); // Initialize nextFireTime
    }

    void Update()
    {
        if (!enabled) return; // Check if controller is enabled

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

        // Debug.Log("Shot fired!"); // Can be noisy, enable if needed

        Vector3 screenTapPosition = Input.mousePosition;
        Ray ray = mainCamera.ScreenPointToRay(screenTapPosition);
        RaycastHit hitInfo;
        Vector3 targetPoint;

        // Use a layer mask if you want to control what projectiles can hit for targeting
        // For now, default raycast
        if (Physics.Raycast(ray, out hitInfo, 200f))
        {
            targetPoint = hitInfo.point;
        }
        else
        {
            targetPoint = ray.GetPoint(100f); // Fallback if nothing is hit
        }

        Vector3 directionToTarget = (targetPoint - shootSpawnPoint.position).normalized;
        // Ensure the projectile doesn't spawn looking straight up/down if target is directly above/below
        if (directionToTarget == Vector3.zero) directionToTarget = shootSpawnPoint.forward;

        Quaternion initialRotation = Quaternion.LookRotation(directionToTarget);

        GameObject projectileInstance = Instantiate(projectilePrefab, shootSpawnPoint.position, initialRotation);
        // Ensure the prefab has the "Projectile" tag. This is a runtime check, but ideally set on prefab.
        // if (!projectileInstance.CompareTag("Projectile")) projectileInstance.tag = "Projectile"; // Less ideal

        if (projectileInstance.GetComponent<Projectile>() == null) projectileInstance.AddComponent<Projectile>();

        Rigidbody rb = projectileInstance.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.AddForce(directionToTarget * shootForce, ForceMode.Impulse);
        }
        else
        {
            Debug.LogError("Projectile prefab missing Rigidbody!");
            Destroy(projectileInstance); // Clean up if no Rigidbody
        }
    }

    public void ToggleMachineGunMode()
    {
        machineGunMode = !machineGunMode;
        Debug.Log($"Machine Gun Mode: {(machineGunMode ? "Enabled" : "Disabled")}");
        if (machineGunMode) nextFireTime = Time.time; // Allow immediate fire if switching on
    }

    /// <summary>
    /// Resets the shooting state, primarily for nextFireTime.
    /// </summary>
    public void ResetShooting()
    {
        nextFireTime = Time.time; // Allow immediate firing after reset
    }
}
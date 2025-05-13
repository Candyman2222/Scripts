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
        if (projectilePrefab == null) { Debug.LogError("Projectile Prefab not assigned!"); enabled = false; return; }

        if (shootSpawnPoint == null)
        {
            GameObject defaultSpawn = new GameObject("DefaultShootSpawn");
            defaultSpawn.transform.SetParent(mainCamera.transform);
            defaultSpawn.transform.localPosition = new Vector3(0, -0.2f, 1f);
            shootSpawnPoint = defaultSpawn.transform;
            Debug.LogWarning("ShootSpawnPoint not assigned. Created default.");
        }
    }

    void Update()
    {
        if (machineGunMode)
        {
            // In machine gun mode, continuously shoot while holding down the mouse button
            if (Input.GetMouseButton(0) && Time.time >= nextFireTime)
            {
                Shoot();
                nextFireTime = Time.time + fireRate; // Set the next time we can fire
            }
        }
        else
        {
            // In normal mode, shoot only on mouse down
            if (Input.GetMouseButtonDown(0))
            {
                Shoot();
            }
        }
    }

    public void Shoot()
    {
        if (projectilePrefab == null || shootSpawnPoint == null || mainCamera == null) return;

        Debug.Log("Shot fired!");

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
        Quaternion initialRotation = Quaternion.LookRotation(directionToTarget);

        GameObject projectileInstance = Instantiate(projectilePrefab, shootSpawnPoint.position, initialRotation);
        if (projectileInstance.GetComponent<Projectile>() == null) projectileInstance.AddComponent<Projectile>();

        Rigidbody rb = projectileInstance.GetComponent<Rigidbody>();
        if (rb != null) rb.AddForce(directionToTarget * shootForce, ForceMode.Impulse);
        else Debug.LogError("Projectile prefab missing Rigidbody!");
    }

    // Method to toggle machine gun mode at runtime
    public void ToggleMachineGunMode()
    {
        machineGunMode = !machineGunMode;
        Debug.Log($"Machine Gun Mode: {(machineGunMode ? "Enabled" : "Disabled")}");
    }
}
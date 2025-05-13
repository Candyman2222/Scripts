using UnityEngine;
using System.Collections; // Required for IEnumerator

public class ShootingController : MonoBehaviour
{
    public GameObject projectilePrefab;
    public Transform shootSpawnPoint;
    public float shootForce = 30f;

    // Machine gun mode parameters
    // public bool machineGunMode = false; // OLD - Will be replaced by _isMachineGunActiveInternal
    // public float fireRate = 0.1f; // OLD - Will be renamed to machineGunFireRate
    // private float nextFireTime = 0f; // This will still be used

    [Header("Machine Gun Settings")]
    [Tooltip("Time between shots in machine gun mode (seconds).")]
    public float machineGunFireRate = 0.1f;
    private bool _isMachineGunActiveInternal = false; // Internal state for machine gun
    private Coroutine _timedMachineGunCoroutine = null;
    private float _nextFireTime = 0f; // Renamed to avoid conflict with old 'nextFireTime' if any remained

    [Header("Projectile Lifetime & Fade")]
    [Tooltip("How long projectiles exist before disappearing (seconds). Set to 0 for infinite lifetime (manual destruction needed).")]
    public float projectileLifetime = 5.0f;
    [Tooltip("Duration of the fade-out effect for projectiles (seconds). Set to 0 to disable fade.")]
    public float projectileFadeOutDuration = 0.5f;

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
            defaultSpawn.transform.localPosition = new Vector3(0, -0.2f, 1f); // Example position
            shootSpawnPoint = defaultSpawn.transform;
            Debug.LogWarning("ShootSpawnPoint not assigned. Created default at camera's near plane.");
        }
        ResetShooting();
    }

    void Update()
    {
        if (!enabled) return;

        if (_isMachineGunActiveInternal)
        {
            if (Input.GetMouseButton(0) && Time.time >= _nextFireTime)
            {
                Shoot();
                _nextFireTime = Time.time + machineGunFireRate;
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

        // Prioritize hitting something in the scene for more accurate aiming
        if (Physics.Raycast(ray, out hitInfo, 200f)) // Raycast further
        {
            targetPoint = hitInfo.point;
        }
        else
        {
            // If nothing is hit, project the ray to a default distance on the spawn Z-plane
            // This ensures projectiles go roughly towards where the mouse is pointing in 3D space
            float distanceToSpawnPlane = Mathf.Abs(shootSpawnPoint.position.z - GameManager.Instance.enemySpawner.spawnZCoordinate); // Use enemy spawner's Z or a fixed one
            targetPoint = ray.GetPoint(distanceToSpawnPlane > 0 ? distanceToSpawnPlane : 100f); // Fallback distance
        }

        Vector3 directionToTarget = (targetPoint - shootSpawnPoint.position).normalized;
        if (directionToTarget == Vector3.zero) directionToTarget = shootSpawnPoint.forward; // Fallback

        Quaternion initialRotation = Quaternion.LookRotation(directionToTarget);

        GameObject projectileInstance = Instantiate(projectilePrefab, shootSpawnPoint.position, initialRotation);

        Rigidbody rb = projectileInstance.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.AddForce(directionToTarget * shootForce, ForceMode.Impulse);
        }
        else
        {
            Debug.LogError("Projectile prefab missing Rigidbody!");
            Destroy(projectileInstance);
            return;
        }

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

    // Call this method to activate machine gun mode for a specific duration
    public void ActivateMachineGunForDuration(float duration)
    {
        if (_timedMachineGunCoroutine != null)
        {
            StopCoroutine(_timedMachineGunCoroutine);
        }
        _isMachineGunActiveInternal = true;
        _nextFireTime = Time.time; // Allow immediate first shot
        _timedMachineGunCoroutine = StartCoroutine(MachineGunTimerCoroutine(duration));
        Debug.Log($"ShootingController: Machine Gun ACTIVE for {duration} seconds.");
    }

    private IEnumerator MachineGunTimerCoroutine(float duration)
    {
        yield return new WaitForSeconds(duration);
        _isMachineGunActiveInternal = false;
        _timedMachineGunCoroutine = null;
        Debug.Log("ShootingController: Machine Gun DEACTIVATED (timer expired).");
    }

    // This is the original manual toggle. It will override any timed activation.
    public void ToggleMachineGunMode()
    {
        if (_timedMachineGunCoroutine != null)
        {
            StopCoroutine(_timedMachineGunCoroutine);
            _timedMachineGunCoroutine = null;
            // If it was active due to timer, toggling now means turning it off.
            // If we want toggle to always switch from current state, then:
            // _isMachineGunActiveInternal = false; // Ensure it's off before toggle
        }
        _isMachineGunActiveInternal = !_isMachineGunActiveInternal;

        if (_isMachineGunActiveInternal)
        {
            _nextFireTime = Time.time; // Allow immediate first shot if toggled on
            Debug.Log("ShootingController: Machine Gun Mode TOGGLED ON (manual).");
        }
        else
        {
            Debug.Log("ShootingController: Machine Gun Mode TOGGLED OFF (manual).");
        }
    }

    public void ResetShooting()
    {
        if (_timedMachineGunCoroutine != null)
        {
            StopCoroutine(_timedMachineGunCoroutine);
            _timedMachineGunCoroutine = null;
        }
        _isMachineGunActiveInternal = false;
        _nextFireTime = Time.time; // Reset fire time
        Debug.Log("ShootingController: Reset.");
    }
}
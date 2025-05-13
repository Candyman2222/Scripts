using UnityEngine;
using System.Collections; // Required for IEnumerator

public class ShootingController : MonoBehaviour
{
    [Header("Core Setup")] // Grouped core references
    public GameObject projectilePrefab;
    public Transform shootSpawnPoint;

    [Header("Aiming Settings")] // New header for aiming-related parameters
    public float shootForce = 30f;
    [Tooltip("Adjusts the vertical aiming angle in degrees. Positive values aim higher, negative values aim lower. E.g., 5.0 for 5 degrees higher.")]
    public float aimAngleAdjustment = 5.0f; // Defaulting to 5 degrees higher. Set to 0 for no adjustment.

    [Header("Machine Gun Settings")]
    [Tooltip("Time between shots in machine gun mode (seconds).")]
    public float machineGunFireRate = 0.1f;
    private bool _isMachineGunActiveInternal = false; // Internal state for machine gun
    private Coroutine _timedMachineGunCoroutine = null;
    private float _nextFireTime = 0f;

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
                _nextFireTime = Time.time + machineGunFireRate; // Set next fire time before shooting to prevent rapid fire if Shoot() takes time
                Shoot();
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
            float distanceToSpawnPlane = 100f; // Default distance if no specific plane known
            // Check if GameManager and enemySpawner exist to refine distance
            if (GameManager.Instance != null && GameManager.Instance.enemySpawner != null)
            {
                distanceToSpawnPlane = Mathf.Abs(shootSpawnPoint.position.z - GameManager.Instance.enemySpawner.spawnZCoordinate);
                if (distanceToSpawnPlane <= 0) distanceToSpawnPlane = 100f; // Fallback if on the same plane or behind
            }
            targetPoint = ray.GetPoint(distanceToSpawnPlane);
        }

        Vector3 directionToTarget = (targetPoint - shootSpawnPoint.position).normalized;

        // Fallback if targetPoint is exactly at shootSpawnPoint.position (e.g. aiming at self with center spawn)
        if (directionToTarget == Vector3.zero)
        {
            directionToTarget = shootSpawnPoint.forward; // Default to spawn point's forward direction
        }

        // --- AIM ADJUSTMENT START ---
        // Adjust aim angle if specified (e.g. to aim slightly higher)
        if (Mathf.Abs(aimAngleAdjustment) > 0.001f) // Use a small epsilon for floating point comparison
        {
            // The axis of rotation for pitching up/down is typically the camera's local right vector.
            // This makes the projectile aim higher/lower relative to the camera's view.
            Vector3 rotationAxis = mainCamera.transform.right;

            // Create the rotation quaternion.
            // A positive aimAngleAdjustment means aiming higher (pitching up).
            // Quaternion.AngleAxis applies counter-clockwise rotation when looking along the axis.
            // For transform.right (X+), positive angle rotates Z+ (forward) towards Y+ (up).
            Quaternion angleOffsetRotation = Quaternion.AngleAxis(aimAngleAdjustment, rotationAxis);

            // Apply the rotation to the direction vector.
            // directionToTarget is already normalized and will remain normalized after quaternion multiplication.
            directionToTarget = angleOffsetRotation * directionToTarget;
        }
        // --- AIM ADJUSTMENT END ---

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

    public void ActivateMachineGunForDuration(float duration)
    {
        if (_timedMachineGunCoroutine != null)
        {
            StopCoroutine(_timedMachineGunCoroutine);
        }
        _isMachineGunActiveInternal = true;
        _nextFireTime = Time.time;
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

    public void ToggleMachineGunMode()
    {
        if (_timedMachineGunCoroutine != null)
        {
            StopCoroutine(_timedMachineGunCoroutine);
            _timedMachineGunCoroutine = null;
        }
        _isMachineGunActiveInternal = !_isMachineGunActiveInternal;

        if (_isMachineGunActiveInternal)
        {
            _nextFireTime = Time.time;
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
        _nextFireTime = Time.time;
        Debug.Log("ShootingController: Reset.");
    }
}
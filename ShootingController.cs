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

    [Tooltip("Layer mask to determine what the aiming ray can hit.")]
    public LayerMask aimLayerMask = ~0; // Initialize to 'Everything'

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

        // MODIFIED RAYCAST: Use the aimLayerMask
        if (Physics.Raycast(ray, out hitInfo, 200f, aimLayerMask)) // <<< ADD aimLayerMask HERE
        {
            targetPoint = hitInfo.point;
            // Debug.Log($"Ray HIT: {hitInfo.collider.gameObject.name} on layer {LayerMask.LayerToName(hitInfo.collider.gameObject.layer)} at {hitInfo.point}");
        }
        else
        {
            float distanceToSpawnPlane = 100f;
            if (GameManager.Instance != null && GameManager.Instance.enemySpawner != null)
            {
                distanceToSpawnPlane = Mathf.Abs(shootSpawnPoint.position.z - GameManager.Instance.enemySpawner.spawnZCoordinate);
                if (distanceToSpawnPlane <= 0) distanceToSpawnPlane = 100f;
            }
            targetPoint = ray.GetPoint(distanceToSpawnPlane);
            // Debug.Log($"Ray MISS. Using fallback point at {debugTargetPoint}");
        }

        Vector3 directionToTarget = (targetPoint - shootSpawnPoint.position).normalized;

        if (directionToTarget == Vector3.zero)
        {
            directionToTarget = shootSpawnPoint.forward;
        }

        if (Mathf.Abs(aimAngleAdjustment) > 0.001f)
        {
            Vector3 rotationAxis = mainCamera.transform.right;
            Quaternion angleOffsetRotation = Quaternion.AngleAxis(aimAngleAdjustment, rotationAxis);
            directionToTarget = angleOffsetRotation * directionToTarget;
        }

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
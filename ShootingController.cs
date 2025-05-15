using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class ShootingController : MonoBehaviour
{
    [Header("Core Setup")]
    public GameObject projectilePrefab;
    public Transform shootSpawnPoint;

    [Header("Aiming Settings")]
    public float shootForce = 30f;
    [Tooltip("Adjusts the vertical aiming angle in degrees. Positive values aim higher, negative values aim lower. E.g., 5.0 for 5 degrees higher.")]
    public float aimAngleAdjustment = 5.0f;
    [Tooltip("Layer mask to determine what the aiming ray can hit.")]
    public LayerMask aimLayerMask = ~0;

    [Header("Machine Gun Settings")]
    [Tooltip("Time between shots in machine gun mode (seconds).")]
    public float machineGunFireRate = 0.1f;
    private bool _isMachineGunActiveInternal = false;
    private Coroutine _timedMachineGunCoroutine = null;
    private float _nextFireTime = 0f;

    // NEW: Public property to get remaining machine gun time
    public float MachineGunTimeRemaining { get; private set; }
    // NEW: Public property to check if machine gun (any type) is active
    public bool IsMachineGunCurrentlyActive => _isMachineGunActiveInternal;


    [Header("Projectile Lifetime & Fade")]
    [Tooltip("How long projectiles exist before disappearing (seconds). Set to 0 for infinite lifetime (manual destruction needed).")]
    public float projectileLifetime = 5.0f;
    [Tooltip("Duration of the fade-out effect for projectiles (seconds). Set to 0 to disable fade.")]
    public float projectileFadeOutDuration = 0.5f;

    [Header("Sound Effects")]
    [Tooltip("Assign 4 (or more) different sound clips for shooting. One will be chosen randomly.")]
    public AudioClip[] shootSounds;
    [Tooltip("Volume for the shooting sound effects (0.0 to 1.0).")]
    [Range(0f, 1f)]
    public float shootSoundVolume = 0.8f;

    private Camera mainCamera;
    private AudioSource audioSource;

    void Awake()
    {
        mainCamera = Camera.main;
        if (mainCamera == null) { Debug.LogError("Main Camera not found!"); enabled = false; return; }

        if (projectilePrefab == null)
        {
            Debug.LogError("Projectile Prefab not assigned!"); enabled = false; return;
        }
        else if (!projectilePrefab.CompareTag("Projectile"))
        {
            Debug.LogWarning($"Projectile prefab '{projectilePrefab.name}' is not tagged 'Projectile'. Restart logic might not clear it properly. Please add the tag.", projectilePrefab);
        }

        if (shootSpawnPoint == null)
        {
            GameObject defaultSpawn = new GameObject("DefaultShootSpawn");
            defaultSpawn.transform.SetParent(mainCamera.transform);
            defaultSpawn.transform.localPosition = new Vector3(0, -0.2f, 1f);
            shootSpawnPoint = defaultSpawn.transform;
            Debug.LogWarning("ShootSpawnPoint not assigned. Created default at camera's near plane.");
        }

        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            Debug.Log("AudioSource component not found on this GameObject. Adding one automatically for shoot sounds.");
            audioSource = gameObject.AddComponent<AudioSource>();
        }
        audioSource.playOnAwake = false;

        if (shootSounds == null || shootSounds.Length == 0)
        {
            Debug.LogWarning("Shoot Sounds array is not assigned or is empty in the Inspector. No sounds will play on shoot.");
        }
        else
        {
            for (int i = 0; i < shootSounds.Length; i++)
            {
                if (shootSounds[i] == null)
                {
                    Debug.LogWarning($"ShootSounds element at index {i} is not assigned. This sound will be skipped if chosen randomly.");
                }
            }
        }
        ResetShooting(); // This will also initialize MachineGunTimeRemaining
    }

    void Update()
    {
        if (!enabled) return;

        if (_isMachineGunActiveInternal)
        {
            if (Input.GetMouseButton(0) && Time.time >= _nextFireTime)
            {
                _nextFireTime = Time.time + machineGunFireRate;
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

        if (Physics.Raycast(ray, out hitInfo, 200f, aimLayerMask))
        {
            targetPoint = hitInfo.point;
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
        }

        Vector3 directionToTarget = (targetPoint - shootSpawnPoint.position).normalized;

        if (directionToTarget == Vector3.zero)
        {
            directionToTarget = shootSpawnPoint.forward;
        }

        if (Mathf.Abs(aimAngleAdjustment) > 0.001f)
        {
            Vector3 rotationAxis = mainCamera.transform.right; // Use camera's right for consistent up/down aim adjustment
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

        if (audioSource != null && shootSounds != null && shootSounds.Length > 0)
        {
            int randomIndex = Random.Range(0, shootSounds.Length);
            AudioClip clipToPlay = shootSounds[randomIndex];
            if (clipToPlay != null)
            {
                audioSource.PlayOneShot(clipToPlay, shootSoundVolume);
            }
            else
            {
                Debug.LogWarning($"Randomly selected shoot sound at index {randomIndex} is null. No sound played for this shot.");
            }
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
        if (duration <= 0) return;

        if (_timedMachineGunCoroutine != null)
        {
            StopCoroutine(_timedMachineGunCoroutine);
        }
        _timedMachineGunCoroutine = StartCoroutine(MachineGunTimerCoroutine(duration));
        Debug.Log($"ShootingController: Machine Gun ACTIVE for {duration} seconds.");

        // Notify GameManager to update UI immediately
        if (GameManager.Instance != null)
        {
            GameManager.Instance.UpdateMachineGunTimerUI();
        }
    }

    private IEnumerator MachineGunTimerCoroutine(float duration)
    {
        _isMachineGunActiveInternal = true;
        _nextFireTime = Time.time; // Allow immediate first shot
        MachineGunTimeRemaining = duration;

        float endTime = Time.time + duration;

        while (Time.time < endTime)
        {
            MachineGunTimeRemaining = endTime - Time.time;
            yield return null; // Update every frame
        }

        MachineGunTimeRemaining = 0f;
        _isMachineGunActiveInternal = false; // Only turn off if this coroutine was the one managing it
        _timedMachineGunCoroutine = null;
        Debug.Log("ShootingController: Machine Gun DEACTIVATED (timer expired).");

        // Notify GameManager to update UI
        if (GameManager.Instance != null)
        {
            GameManager.Instance.UpdateMachineGunTimerUI();
        }
    }

    public void ToggleMachineGunMode() // For manual/indefinite toggling
    {
        if (_timedMachineGunCoroutine != null) // If a timed power-up is active, cancel it
        {
            StopCoroutine(_timedMachineGunCoroutine);
            _timedMachineGunCoroutine = null;
            _isMachineGunActiveInternal = false; // Turn off the timed mode
            MachineGunTimeRemaining = 0f;
            Debug.Log("ShootingController: Timed Machine Gun DEACTIVATED by toggle.");
        }

        // Now toggle the indefinite state
        _isMachineGunActiveInternal = !_isMachineGunActiveInternal;
        MachineGunTimeRemaining = 0f; // Indefinite mode doesn't use this timer

        if (_isMachineGunActiveInternal)
        {
            _nextFireTime = Time.time;
            Debug.Log("ShootingController: Machine Gun Mode TOGGLED ON (manual/indefinite).");
        }
        else
        {
            Debug.Log("ShootingController: Machine Gun Mode TOGGLED OFF (manual/indefinite).");
        }

        // Notify GameManager to update UI
        if (GameManager.Instance != null)
        {
            GameManager.Instance.UpdateMachineGunTimerUI();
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
        _nextFireTime = Time.time; // Can be Time.time or 0, depending on desired behavior on reset
        MachineGunTimeRemaining = 0f; // Ensure timer is reset
        Debug.Log("ShootingController: Reset.");

        // Notify GameManager to update UI if it exists
        if (GameManager.Instance != null)
        {
            GameManager.Instance.UpdateMachineGunTimerUI();
        }
    }
}

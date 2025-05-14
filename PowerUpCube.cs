using UnityEngine;
using System.Collections;

public class PowerUpCube : MonoBehaviour
{
    [Header("Power-Up Settings")]
    [Tooltip("How long the machine gun mode should last when this power-up is collected.")]
    public float machineGunDuration = 10f;

    [Header("Hit Visual Effect Settings")]
    [Tooltip("The HDR color and intensity for the emission spike.")]
    [ColorUsage(true, true)]
    public Color emissionSpikeColor = new Color(2f, 2f, 0f, 1f);

    [Tooltip("Duration the emission stays at its peak spiked value.")]
    public float emissionSpikeDuration = 0.15f;

    [Tooltip("Duration it takes for the cube to fade out (alpha and emission to zero) after the spike.")]
    public float fadeOutEffectDuration = 0.75f; // Ensure this is > 0

    [Header("Material Property Names (Advanced)")]
    [Tooltip("The shader property name for the main color (that controls alpha). Common: _Color, _BaseColor")]
    public string mainColorPropertyName = "_BaseColor"; // Default to Standard Shader's _Color
    [Tooltip("The shader property name for the emission color. Common: _EmissionColor")]
    public string emissionColorPropertyName = "_EmissionColor";


    private bool _wasHit = false;
    private Renderer _renderer;
    private Material _materialInstance;
    private Color _originalBaseColor;
    private Collider _collider;

    void Awake()
    {
        _renderer = GetComponent<Renderer>();
        _collider = GetComponent<Collider>();

        if (_renderer == null)
        {
            Debug.LogError("PowerUpCube is missing a Renderer component!", this);
            enabled = false;
            return;
        }
        if (_collider == null)
        {
            Debug.LogWarning("PowerUpCube is missing a Collider component. It might not be interactable.", this);
        }

        // Defensive check for material
        if (_renderer.sharedMaterial == null)
        {
            Debug.LogError("PowerUpCube's Renderer has no material assigned!", this);
            enabled = false;
            return;
        }

        _materialInstance = _renderer.material; // Creates an instance
        _materialInstance.EnableKeyword("_EMISSION"); // Common keyword for enabling emission

        // Validate material property names
        if (!_materialInstance.HasProperty(emissionColorPropertyName))
        {
            Debug.LogWarning($"Material on PowerUpCube does not have '{emissionColorPropertyName}' property. Emission effects might not work.", this);
        }
        if (!_materialInstance.HasProperty(mainColorPropertyName))
        {
            Debug.LogWarning($"Material on PowerUpCube does not have '{mainColorPropertyName}' property. Alpha fade might not work. Trying _BaseColor as fallback.", this);
            // Fallback for common URP/HDRP name if _Color isn't found
            if (mainColorPropertyName == "_Color" && _materialInstance.HasProperty("_BaseColor"))
            {
                mainColorPropertyName = "_BaseColor";
                Debug.Log($"Using '{mainColorPropertyName}' for main color property.", this);
            }
        }

        // Store original base color only if the property exists
        if (_materialInstance.HasProperty(mainColorPropertyName))
        {
            _originalBaseColor = _materialInstance.GetColor(mainColorPropertyName);
        }
        else
        {
            Debug.LogError($"Could not find main color property '{mainColorPropertyName}' on material. Alpha fade will fail.", this);
            _originalBaseColor = Color.white; // Default, but fade will likely fail visually
        }

        // Sanity check for duration
        if (fadeOutEffectDuration <= 0)
        {
            Debug.LogWarning("Fade Out Effect Duration is 0 or less. The cube will disappear instantly after spike.", this);
            fadeOutEffectDuration = 0.01f; // Prevent division by zero, but it will be near instant
        }
    }

    void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Projectile"))
        {
            HandleHit(collision.gameObject);
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Projectile"))
        {
            HandleHit(other.gameObject);
        }
    }

    void HandleHit(GameObject projectile)
    {
        if (_wasHit) return;
        _wasHit = true;

        if (_collider != null)
        {
            _collider.enabled = false;
        }

        ActivatePowerUp();
        Destroy(projectile);

        if (_materialInstance != null && _materialInstance.HasProperty(emissionColorPropertyName) && _materialInstance.HasProperty(mainColorPropertyName))
        {
            Debug.Log("PowerUpCube: Starting HitVisualEffectCoroutine.", this);
            StartCoroutine(HitVisualEffectCoroutine());
        }
        else
        {
            Debug.LogWarning("Material instance or required properties missing, destroying PowerUpCube immediately after hit.", this);
            Destroy(gameObject);
        }
    }

    void ActivatePowerUp()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.ShowPowerUpMessage(GameManager.Instance.machineGunActiveMessageText);

            if (GameManager.Instance.shootingController != null)
            {
                GameManager.Instance.shootingController.ActivateMachineGunForDuration(machineGunDuration);
            }
            else
            {
                Debug.LogWarning("ShootingController not found on GameManager.Instance. Machine gun not activated.");
            }
        }
        else
        {
            Debug.LogError("Could not activate power-up or show message: GameManager.Instance is null.");
        }
    }

    IEnumerator HitVisualEffectCoroutine()
    {
        Debug.Log($"PowerUpCube: Coroutine started. Spike duration: {emissionSpikeDuration}, Fade duration: {fadeOutEffectDuration}", this);

        // --- Part 1: Emission Spike ---
        if (_materialInstance.HasProperty(emissionColorPropertyName))
        {
            _materialInstance.SetColor(emissionColorPropertyName, emissionSpikeColor);
        }
        yield return new WaitForSeconds(emissionSpikeDuration);
        Debug.Log("PowerUpCube: Emission spike finished.", this);


        // --- Part 2: Fade Out Emission (to black/zero intensity) and Alpha ---
        float elapsedTime = 0f;
        Color baseColorForAlphaFade = _originalBaseColor; // Use the stored original base color

        // The target emission color is black (no emission)
        Color targetEmissionColor = Color.black;

        if (fadeOutEffectDuration <= 0f) // Safety check in case it was modified or initial value was bad
        {
            Debug.LogWarning("PowerUpCube: fadeOutEffectDuration is zero or negative in coroutine. Forcing immediate end of fade.", this);
            elapsedTime = fadeOutEffectDuration; // This will make the loop not run or run once and exit
        }


        while (elapsedTime < fadeOutEffectDuration)
        {
            // IMPORTANT: Ensure Time.timeScale is not 0, otherwise Time.deltaTime will be 0 and loop will stall
            if (Time.timeScale == 0) {
                yield return null; // Wait a frame if game is paused, prevents infinite loop
                continue;
            }

            elapsedTime += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsedTime / fadeOutEffectDuration);

            // Debug.Log($"PowerUpCube: Fade progress: {progress * 100:F1}%, Elapsed Time: {elapsedTime:F2}s", this);

            // Fade emission from spike color back to BLACK (zero intensity)
            if (_materialInstance.HasProperty(emissionColorPropertyName))
            {
                _materialInstance.SetColor(emissionColorPropertyName, Color.Lerp(emissionSpikeColor, targetEmissionColor, progress));
            }

            // Fade alpha of the base color from its original alpha to 0
            if (_materialInstance.HasProperty(mainColorPropertyName))
            {
                float newAlpha = Mathf.Lerp(baseColorForAlphaFade.a, 0f, progress);
                Color newBaseColor = new Color(baseColorForAlphaFade.r, baseColorForAlphaFade.g, baseColorForAlphaFade.b, newAlpha);
                _materialInstance.SetColor(mainColorPropertyName, newBaseColor);
                // Debug.Log($"PowerUpCube: Setting alpha to {newAlpha:F2} on '{mainColorPropertyName}'", this);
            }
            yield return null; // Wait for the next frame
        }
        Debug.Log("PowerUpCube: Fade loop finished.", this);


        // --- Final State & Cleanup ---
        // Ensure emission is fully black and alpha is zero
        if (_materialInstance.HasProperty(emissionColorPropertyName))
        {
            _materialInstance.SetColor(emissionColorPropertyName, targetEmissionColor);
        }
        if (_materialInstance.HasProperty(mainColorPropertyName))
        {
            Color finalBaseColor = new Color(baseColorForAlphaFade.r, baseColorForAlphaFade.g, baseColorForAlphaFade.b, 0f);
            _materialInstance.SetColor(mainColorPropertyName, finalBaseColor);
            Debug.Log($"PowerUpCube: Final alpha set to 0 on '{mainColorPropertyName}'.", this);
        }

        Debug.Log("PowerUpCube: Destroying GameObject.", this);
        Destroy(gameObject);
    }

    void OnDestroy()
    {
        if (_materialInstance != null)
        {
            // Restore original material on sharedMaterial if this was the only instance using it?
            // Generally, for instanced materials from .material, just destroying the instance is fine.
            Destroy(_materialInstance);
            _materialInstance = null;
        }
    }
}
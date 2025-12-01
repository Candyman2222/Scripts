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
    public float fadeOutEffectDuration = 0.75f; 

    [Header("Material Property Names (Advanced)")]
    [Tooltip("The shader property name for the main color (that controls alpha). Common: _Color, _BaseColor")]
    public string mainColorPropertyName = "_BaseColor"; 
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

        
        if (_renderer.sharedMaterial == null)
        {
            Debug.LogError("PowerUpCube's Renderer has no material assigned!", this);
            enabled = false;
            return;
        }

        _materialInstance = _renderer.material; 
        _materialInstance.EnableKeyword("_EMISSION"); 

        
        if (!_materialInstance.HasProperty(emissionColorPropertyName))
        {
            Debug.LogWarning($"Material on PowerUpCube does not have '{emissionColorPropertyName}' property. Emission effects might not work.", this);
        }
        if (!_materialInstance.HasProperty(mainColorPropertyName))
        {
            Debug.LogWarning($"Material on PowerUpCube does not have '{mainColorPropertyName}' property. Alpha fade might not work. Trying _BaseColor as fallback.", this);
            
            if (mainColorPropertyName == "_Color" && _materialInstance.HasProperty("_BaseColor"))
            {
                mainColorPropertyName = "_BaseColor";
                Debug.Log($"Using '{mainColorPropertyName}' for main color property.", this);
            }
        }

        
        if (_materialInstance.HasProperty(mainColorPropertyName))
        {
            _originalBaseColor = _materialInstance.GetColor(mainColorPropertyName);
        }
        else
        {
            Debug.LogError($"Could not find main color property '{mainColorPropertyName}' on material. Alpha fade will fail.", this);
            _originalBaseColor = Color.white; 
        }

        
        if (fadeOutEffectDuration <= 0)
        {
            Debug.LogWarning("Fade Out Effect Duration is 0 or less. The cube will disappear instantly after spike.", this);
            fadeOutEffectDuration = 0.01f; 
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

        
        if (_materialInstance.HasProperty(emissionColorPropertyName))
        {
            _materialInstance.SetColor(emissionColorPropertyName, emissionSpikeColor);
        }
        yield return new WaitForSeconds(emissionSpikeDuration);
        Debug.Log("PowerUpCube: Emission spike finished.", this);


        
        float elapsedTime = 0f;
        Color baseColorForAlphaFade = _originalBaseColor; 

        
        Color targetEmissionColor = Color.black;

        if (fadeOutEffectDuration <= 0f) 
        {
            Debug.LogWarning("PowerUpCube: fadeOutEffectDuration is zero or negative in coroutine. Forcing immediate end of fade.", this);
            elapsedTime = fadeOutEffectDuration; 
        }


        while (elapsedTime < fadeOutEffectDuration)
        {
            
            if (Time.timeScale == 0) {
                yield return null; 
                continue;
            }

            elapsedTime += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsedTime / fadeOutEffectDuration);

            

            
            if (_materialInstance.HasProperty(emissionColorPropertyName))
            {
                _materialInstance.SetColor(emissionColorPropertyName, Color.Lerp(emissionSpikeColor, targetEmissionColor, progress));
            }

            
            if (_materialInstance.HasProperty(mainColorPropertyName))
            {
                float newAlpha = Mathf.Lerp(baseColorForAlphaFade.a, 0f, progress);
                Color newBaseColor = new Color(baseColorForAlphaFade.r, baseColorForAlphaFade.g, baseColorForAlphaFade.b, newAlpha);
                _materialInstance.SetColor(mainColorPropertyName, newBaseColor);
                
            }
            yield return null; 
        }
        Debug.Log("PowerUpCube: Fade loop finished.", this);


        
        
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
            
            
            Destroy(_materialInstance);
            _materialInstance = null;
        }
    }
}
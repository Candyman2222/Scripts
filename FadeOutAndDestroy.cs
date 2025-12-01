using UnityEngine;
using System.Collections;

public class FadeOutAndDestroy : MonoBehaviour
{
    private Renderer _renderer;
    private Material _materialInstance; 
    private Color _originalColor;
    private bool _isFading = false;

    
    private static readonly int BaseColorProp = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorProp = Shader.PropertyToID("_Color"); 

    void Awake()
    {
        _renderer = GetComponent<Renderer>();
        if (_renderer == null)
        {
            _renderer = GetComponentInChildren<Renderer>(); 
        }

        if (_renderer != null)
        {
            
            
            _materialInstance = _renderer.material;

            
            if (_materialInstance.HasProperty(BaseColorProp)) 
            {
                _originalColor = _materialInstance.GetColor(BaseColorProp);
            }
            else if (_materialInstance.HasProperty(ColorProp)) 
            {
                _originalColor = _materialInstance.GetColor(ColorProp);
            }
            else
            {
                
                
                Debug.LogWarning($"Material on '{gameObject.name}' does not have a recognized main color property (_BaseColor or _Color). Fading might not work as expected. Attempting to use material.color.", this);
                try
                {
                    _originalColor = _materialInstance.color; 
                }
                catch
                {
                    _originalColor = Color.white; 
                    Debug.LogError($"Could not get or set color on material for {gameObject.name}. Fading will likely fail.", this);
                }
            }
        }
        else
        {
            Debug.LogError($"No Renderer found on '{gameObject.name}' or its children. FadeOutAndDestroy cannot function.", this);
            enabled = false; 
        }
    }

    
    
    
    
    
    public void InitiateFadeOut(float totalLifetime, float fadeDuration)
    {
        if (_isFading || !_renderer || _materialInstance == null) return;

        if (fadeDuration <= 0) 
        {
            Destroy(gameObject, totalLifetime);
            return;
        }

        
        fadeDuration = Mathf.Min(fadeDuration, totalLifetime);

        float timeBeforeFadeStarts = totalLifetime - fadeDuration;

        StartCoroutine(FadeCoroutine(timeBeforeFadeStarts, fadeDuration));
    }

    private IEnumerator FadeCoroutine(float delayBeforeFade, float duration)
    {
        _isFading = true;

        
        if (delayBeforeFade > 0)
        {
            yield return new WaitForSeconds(delayBeforeFade);
        }

        
        float startAlpha = _originalColor.a;
        Color currentColor = _originalColor;
        float elapsedTime = 0f;

        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;
            float newAlpha = Mathf.Lerp(startAlpha, 0f, elapsedTime / duration);
            currentColor.a = newAlpha;

            
            if (_materialInstance.HasProperty(BaseColorProp))
            {
                _materialInstance.SetColor(BaseColorProp, currentColor);
            }
            else if (_materialInstance.HasProperty(ColorProp))
            {
                _materialInstance.SetColor(ColorProp, currentColor);
            }
            else
            {
                
                try { _materialInstance.color = currentColor; } catch { /* Already logged error in Awake */ }
            }
            yield return null;
        }

        
        currentColor.a = 0f;
        if (_materialInstance.HasProperty(BaseColorProp))
        {
            _materialInstance.SetColor(BaseColorProp, currentColor);
        }
        else if (_materialInstance.HasProperty(ColorProp))
        {
            _materialInstance.SetColor(ColorProp, currentColor);
        }
        else
        {
            try { _materialInstance.color = currentColor; } catch { /* Already logged error in Awake */ }
        }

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
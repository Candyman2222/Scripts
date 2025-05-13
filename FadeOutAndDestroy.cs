using UnityEngine;
using System.Collections;

public class FadeOutAndDestroy : MonoBehaviour
{
    private Renderer _renderer;
    private Material _materialInstance; // Unique instance of the material for this object
    private Color _originalColor;
    private bool _isFading = false;

    // Shader property IDs for performance (avoids string lookups repeatedly)
    private static readonly int BaseColorProp = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorProp = Shader.PropertyToID("_Color"); // For non-URP Lit shaders

    void Awake()
    {
        _renderer = GetComponent<Renderer>();
        if (_renderer == null)
        {
            _renderer = GetComponentInChildren<Renderer>(); // Try children if not on root
        }

        if (_renderer != null)
        {
            // Create a unique instance of the material for this object.
            // This is crucial to avoid modifying the shared material asset in your project.
            _materialInstance = _renderer.material;

            // Determine which color property the material uses
            if (_materialInstance.HasProperty(BaseColorProp)) // URP Lit, etc.
            {
                _originalColor = _materialInstance.GetColor(BaseColorProp);
            }
            else if (_materialInstance.HasProperty(ColorProp)) // Standard, Sprites/Default, etc.
            {
                _originalColor = _materialInstance.GetColor(ColorProp);
            }
            else
            {
                // Fallback if no common color property is found
                // Some shaders might not have an easily accessible main color.
                Debug.LogWarning($"Material on '{gameObject.name}' does not have a recognized main color property (_BaseColor or _Color). Fading might not work as expected. Attempting to use material.color.", this);
                try
                {
                    _originalColor = _materialInstance.color; // General attempt
                }
                catch
                {
                    _originalColor = Color.white; // Absolute fallback
                    Debug.LogError($"Could not get or set color on material for {gameObject.name}. Fading will likely fail.", this);
                }
            }
        }
        else
        {
            Debug.LogError($"No Renderer found on '{gameObject.name}' or its children. FadeOutAndDestroy cannot function.", this);
            enabled = false; // Disable script if no renderer
        }
    }

    /// <summary>
    /// Starts the fade-out process.
    /// </summary>
    /// <param name="totalLifetime">The total time the object should exist before being destroyed (including fade time).</param>
    /// <param name="fadeDuration">How long the fade-out animation should last.</param>
    public void InitiateFadeOut(float totalLifetime, float fadeDuration)
    {
        if (_isFading || !_renderer || _materialInstance == null) return;

        if (fadeDuration <= 0) // No fade, just destroy after lifetime
        {
            Destroy(gameObject, totalLifetime);
            return;
        }

        // Ensure fade duration isn't longer than total lifetime
        fadeDuration = Mathf.Min(fadeDuration, totalLifetime);

        float timeBeforeFadeStarts = totalLifetime - fadeDuration;

        StartCoroutine(FadeCoroutine(timeBeforeFadeStarts, fadeDuration));
    }

    private IEnumerator FadeCoroutine(float delayBeforeFade, float duration)
    {
        _isFading = true;

        // Wait for the time before fading begins
        if (delayBeforeFade > 0)
        {
            yield return new WaitForSeconds(delayBeforeFade);
        }

        // Store the starting alpha from the original color (in case it was already transparent)
        float startAlpha = _originalColor.a;
        Color currentColor = _originalColor;
        float elapsedTime = 0f;

        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;
            float newAlpha = Mathf.Lerp(startAlpha, 0f, elapsedTime / duration);
            currentColor.a = newAlpha;

            // Apply the new color (with updated alpha) to the material instance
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
                // Attempt general material.color if specific properties failed
                try { _materialInstance.color = currentColor; } catch { /* Already logged error in Awake */ }
            }
            yield return null;
        }

        // Ensure alpha is precisely 0 at the end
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
        // IMPORTANT: Clean up the instanced material when the GameObject is destroyed
        // to prevent memory leaks.
        if (_materialInstance != null)
        {
            Destroy(_materialInstance);
            _materialInstance = null;
        }
    }
}
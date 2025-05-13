using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class FracturableEnemy : MonoBehaviour
{
    [Header("References")]
    public GameObject wholeMeshObject;
    public List<Rigidbody> fracturedPiecesRbs;

    [Header("Behavior Timings & Forces")]
    public float timeToAutoExplode = 7.0f;
    public float forceOnAutoExplode = 10f;
    public float baseForceOnHit = 12f;
    public float upwardModifier = 0.3f;
    public int scoreValue = 25;

    [Header("Flashing Effect (Whole Enemy)")]
    public Color flashColor = Color.red;
    public float timeToStartFlashing = 2.0f;
    public float flashCycleDuration = 0.5f;
    private bool _isFlashing = false;
    private Coroutine _flashingCoroutine;
    private List<Renderer> _wholeMeshRenderers = new List<Renderer>();
    private Dictionary<Renderer, Color[]> _originalWholeMeshColors = new Dictionary<Renderer, Color[]>();

    [Header("Fractured Piece Physics & Lifetime")]
    public float pieceMass = 0.5f;
    public float pieceDrag = 0.5f;
    public float pieceAngularDrag = 0.5f;
    public float pieceVisibleLifetime = 3.0f;
    public float pieceFadeOutDuration = 1.0f;
    public bool useGravityOnPieces = true;
    public bool piecesInheritFlashColor = true;

    private Rigidbody mainRigidbody;
    private Collider mainCollider;
    private Vector3 currentVelocity = Vector3.zero;
    private bool _isFractured = false;
    private Coroutine _autoExplodeCoroutine;

    private Dictionary<Renderer, Material[]> originalPieceMaterialsCache = new Dictionary<Renderer, Material[]>();
    private Dictionary<Renderer, Color[]> originalPieceColorsCache = new Dictionary<Renderer, Color[]>();

    void Awake()
    {
        mainRigidbody = GetComponent<Rigidbody>();
        mainCollider = GetComponent<Collider>();

        // --- Whole Mesh Setup ---
        if (wholeMeshObject == null)
        {
            Debug.LogError("FracturableEnemy: Whole Mesh Object not assigned!", this);
        }
        else
        {
            wholeMeshObject.SetActive(true);
            wholeMeshObject.GetComponentsInChildren<Renderer>(true, _wholeMeshRenderers);
            if (_wholeMeshRenderers.Count == 0)
            {
                Debug.LogWarning("No renderers found in wholeMeshObject. Flashing won't work.", wholeMeshObject);
            }
            else
            {
                foreach (Renderer rend in _wholeMeshRenderers)
                {
                    Material[] instanceMats = new Material[rend.materials.Length];
                    Color[] originalColors = new Color[rend.materials.Length];
                    for (int i = 0; i < rend.materials.Length; i++)
                    {
                        instanceMats[i] = new Material(rend.materials[i]);
                        originalColors[i] = instanceMats[i].color;
                    }
                    rend.materials = instanceMats;
                    _originalWholeMeshColors[rend] = originalColors;
                }
            }
        }

        // --- Fractured Pieces Setup ---
        if (fracturedPiecesRbs == null || fracturedPiecesRbs.Count == 0)
        {
            Debug.LogError("No fractured pieces' Rigidbodies assigned!", this);
            enabled = false; return;
        }

        int validPieceCount = 0;
        for (int i = 0; i < fracturedPiecesRbs.Count; i++)
        {
            Rigidbody pieceRb = fracturedPiecesRbs[i];
            if (pieceRb == null || pieceRb == mainRigidbody) continue;

            // *** KEY CHANGE: Deactivate piece GameObjects initially ***
            pieceRb.gameObject.SetActive(false); // This will hide them and stop their components

            // The rest of the setup still happens, so when activated, they are ready
            pieceRb.isKinematic = true;
            pieceRb.useGravity = false;

            Collider pieceCollider = pieceRb.GetComponent<Collider>();
            if (pieceCollider != null) pieceCollider.enabled = false; // Already implicitly disabled by SetActive(false), but good for clarity
            else Debug.LogWarning($"Piece '{pieceRb.gameObject.name}' missing Collider.", pieceRb.gameObject);

            Renderer pieceRenderer = pieceRb.GetComponentInChildren<MeshRenderer>();
            if (pieceRenderer != null)
            {
                Material[] instanceMaterials = new Material[pieceRenderer.materials.Length];
                Color[] instanceColors = new Color[pieceRenderer.materials.Length];
                for (int matIdx = 0; matIdx < pieceRenderer.materials.Length; matIdx++)
                {
                    instanceMaterials[matIdx] = new Material(pieceRenderer.materials[matIdx]);
                    instanceColors[matIdx] = instanceMaterials[matIdx].color;
                }
                pieceRenderer.materials = instanceMaterials; // Assign instances
                originalPieceMaterialsCache[pieceRenderer] = instanceMaterials;
                originalPieceColorsCache[pieceRenderer] = instanceColors;

                // (Material property check for fading - can remain)
            }
            else Debug.LogWarning($"Piece '{pieceRb.gameObject.name}' missing MeshRenderer.", pieceRb.gameObject);
            validPieceCount++;
        }

        if (validPieceCount == 0 && fracturedPiecesRbs.Count > 0)
        {
            Debug.LogError("All assigned fractured pieces are invalid.", this);
            enabled = false; return;
        }

        if (mainRigidbody != null) mainRigidbody.isKinematic = false;
        else Debug.LogWarning("Main Rigidbody not found.", this);
    }

    // ... (Start, Update, AutoExplodeTimerAndFlashCoroutine, FlashWholeMeshCoroutine, GetOriginalRendererColor, NotifyHitByProjectile, SetWholeMeshColor, _wholeMeshRenderersInitialized methods remain the same) ...
    void Start()
    {
        _autoExplodeCoroutine = StartCoroutine(AutoExplodeTimerAndFlashCoroutine());
    }

    void Update()
    {
        if (!_isFractured && mainRigidbody != null && !mainRigidbody.isKinematic)
        {
            currentVelocity = mainRigidbody.linearVelocity;
        }
    }

    IEnumerator AutoExplodeTimerAndFlashCoroutine()
    {
        float waitTimeBeforeFlash = Mathf.Max(0, timeToAutoExplode - timeToStartFlashing);
        if (waitTimeBeforeFlash > 0)
        {
            yield return new WaitForSeconds(waitTimeBeforeFlash);
        }

        if (!_isFractured && isActiveAndEnabled) // Check again before starting flash
        {
            _isFlashing = true;
            _flashingCoroutine = StartCoroutine(FlashWholeMeshCoroutine());
            yield return new WaitForSeconds(Mathf.Max(0, timeToStartFlashing)); // Wait for remaining time
        }

        if (!_isFractured && isActiveAndEnabled)
        {
            Vector3 explosionDir = (mainRigidbody != null && currentVelocity.sqrMagnitude > 0.01f) ? currentVelocity.normalized : transform.forward;
            FractureAndExplode(explosionDir, forceOnAutoExplode, true, true); // isAutoExplosion = true, wasFlashing = true
        }
    }

    IEnumerator FlashWholeMeshCoroutine()
    {
        bool currentlyFlashed = false;
        while (_isFlashing && !_isFractured) // Keep flashing as long as _isFlashing is true and not fractured
        {
            currentlyFlashed = !currentlyFlashed;
            // Color targetColor = currentlyFlashed ? flashColor : GetOriginalRendererColor(null); // Gets first original color or white

            foreach (Renderer rend in _wholeMeshRenderers)
            {
                if (_originalWholeMeshColors.TryGetValue(rend, out Color[] originalColors))
                {
                    for (int i = 0; i < rend.materials.Length; i++)
                    {
                        if (rend.materials[i].HasProperty("_Color"))
                        {
                            rend.materials[i].color = currentlyFlashed ? flashColor : originalColors[i];
                        }
                    }
                }
            }
            yield return new WaitForSeconds(flashCycleDuration / 2f); // Half cycle for on, half for off
        }
        // Ensure color is reset if flashing stops for reasons other than fracture (e.g. script disabled)
        if (!_isFractured)
        {
            SetWholeMeshColorToOriginal();
        }
    }
    void SetWholeMeshColorToOriginal()
    {
        if (wholeMeshObject == null || !_wholeMeshRenderersInitialized()) return;
        foreach (Renderer rend in _wholeMeshRenderers)
        {
            if (_originalWholeMeshColors.TryGetValue(rend, out Color[] originalColors))
            {
                for (int i = 0; i < rend.materials.Length; i++)
                {
                    if (rend.materials[i].HasProperty("_Color"))
                    {
                        rend.materials[i].color = originalColors[i];
                    }
                }
            }
        }
    }


    // Helper to get an original color for a specific renderer (or a default)
    private Color GetOriginalRendererColor(Renderer specificRenderer, int materialIndex = 0)
    {
        if (specificRenderer != null && _originalWholeMeshColors.TryGetValue(specificRenderer, out Color[] colors) && materialIndex < colors.Length)
        {
            return colors[materialIndex];
        }
        // Fallback if specific renderer not found or if called with null
        foreach (var kvp in _originalWholeMeshColors)
        {
            if (kvp.Value.Length > materialIndex) return kvp.Value[materialIndex];
        }
        return Color.white; // Absolute fallback
    }


    public void NotifyHitByProjectile(Vector3 hitDirection, float projectileImpactForce, GameObject projectileThatHit)
    {
        if (_isFractured) return;

        if (_autoExplodeCoroutine != null) StopCoroutine(_autoExplodeCoroutine);
        if (_flashingCoroutine != null) StopCoroutine(_flashingCoroutine);
        _isFlashing = false;

        SetWholeMeshColor(flashColor);

        float actualForceToApply = baseForceOnHit + projectileImpactForce;
        FractureAndExplode(hitDirection.normalized, actualForceToApply, false, true);
    }

    void SetWholeMeshColor(Color color)
    {
        if (wholeMeshObject == null || !_wholeMeshRenderersInitialized()) return;
        foreach (Renderer rend in _wholeMeshRenderers)
        {
            for (int i = 0; i < rend.materials.Length; i++)
            {
                if (rend.materials[i].HasProperty("_Color"))
                {
                    rend.materials[i].color = color;
                }
            }
        }
    }

    private bool _wholeMeshRenderersInitialized()
    {
        return _wholeMeshRenderers != null && _wholeMeshRenderers.Count > 0 && _originalWholeMeshColors.Count > 0;
    }


    void FractureAndExplode(Vector3 explosionPrimaryDirection, float forceToApply, bool isAutoExplosion, bool wasFlashingOrHit)
    {
        if (_isFractured) return;
        _isFractured = true;
        _isFlashing = false;

        if (GameManager.Instance != null) GameManager.Instance.AddScore(scoreValue);

        if (wholeMeshObject != null) wholeMeshObject.SetActive(false);
        if (mainCollider != null) mainCollider.enabled = false;
        if (mainRigidbody != null) mainRigidbody.isKinematic = true;

        foreach (Rigidbody pieceRb in fracturedPiecesRbs)
        {
            if (pieceRb == null || pieceRb == mainRigidbody) continue;

            // *** KEY CHANGE: Activate piece GameObject ***
            pieceRb.gameObject.SetActive(true);

            Collider pieceCollider = pieceRb.GetComponent<Collider>();
            if (pieceCollider != null) pieceCollider.enabled = true;

            if (pieceRb.isKinematic) pieceRb.isKinematic = false; // Should already be true from Awake

            pieceRb.useGravity = useGravityOnPieces;
            pieceRb.mass = pieceMass;
            pieceRb.linearDamping = pieceDrag;
            pieceRb.angularDamping = pieceAngularDrag;

            Vector3 initialPieceVelocity = isAutoExplosion && mainRigidbody != null ? currentVelocity * 0.5f : Vector3.zero;
            pieceRb.linearVelocity = initialPieceVelocity;

            Vector3 forceDirection = (explosionPrimaryDirection + (Vector3.up * upwardModifier)).normalized;
            if (forceDirection == Vector3.zero) forceDirection = Vector3.up;

            pieceRb.AddForce(forceDirection * forceToApply, ForceMode.Impulse);
            pieceRb.AddTorque(Random.insideUnitSphere * forceToApply * 0.1f, ForceMode.Impulse);

            Renderer pieceRenderer = pieceRb.GetComponentInChildren<MeshRenderer>();
            if (pieceRenderer != null)
            {
                Color pieceStartColor;
                if (piecesInheritFlashColor && wasFlashingOrHit)
                {
                    pieceStartColor = flashColor;
                }
                else
                {
                    if (originalPieceColorsCache.TryGetValue(pieceRenderer, out Color[] pieceOriginalColors) && pieceOriginalColors.Length > 0)
                    {
                        pieceStartColor = pieceOriginalColors[0];
                    }
                    else
                    {
                        pieceStartColor = Color.white;
                    }
                }
                for (int i = 0; i < pieceRenderer.materials.Length; i++)
                {
                    if (pieceRenderer.materials[i].HasProperty("_Color"))
                    {
                        pieceRenderer.materials[i].color = pieceStartColor;
                    }
                }
                if (originalPieceColorsCache.ContainsKey(pieceRenderer))
                {
                    for (int i = 0; i < pieceRenderer.materials.Length; i++) originalPieceColorsCache[pieceRenderer][i] = pieceRenderer.materials[i].color;
                }
                StartCoroutine(FadeOutPieceCoroutine(pieceRenderer, pieceVisibleLifetime, pieceFadeOutDuration));
            }
            else
            {
                Destroy(pieceRb.gameObject, pieceVisibleLifetime + pieceFadeOutDuration);
            }
        }
        Destroy(gameObject, pieceVisibleLifetime + pieceFadeOutDuration + 0.5f);
    }

    // ... (FadeOutPieceCoroutine, IsFractured, OnDisable, OnDestroy methods remain the same) ...
    IEnumerator FadeOutPieceCoroutine(Renderer pieceRenderer, float visibleDuration, float fadeDuration)
    {
        yield return new WaitForSeconds(visibleDuration);

        Material[] currentMaterials = pieceRenderer.materials;
        foreach (Material mat in currentMaterials)
        {
            if (mat.HasProperty("_Mode")) // Standard Shader
            {
                mat.SetOverrideTag("RenderType", "Transparent");
                mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.DisableKeyword("_ALPHATEST_ON");
                mat.EnableKeyword("_ALPHABLEND_ON");
                mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                mat.SetFloat("_Mode", 2); // Mode 2 is Fade
            }
        }

        float elapsedTime = 0f;
        Color[] startColors = new Color[currentMaterials.Length];

        if (originalPieceColorsCache.TryGetValue(pieceRenderer, out Color[] cachedColors))
        {
            for (int i = 0; i < currentMaterials.Length; i++) startColors[i] = cachedColors[i];
        }
        else
        {
            for (int i = 0; i < currentMaterials.Length; i++) startColors[i] = currentMaterials[i].color;
        }

        while (elapsedTime < fadeDuration)
        {
            elapsedTime += Time.deltaTime;
            float alpha = Mathf.Clamp01(1.0f - (elapsedTime / fadeDuration));
            for (int i = 0; i < currentMaterials.Length; i++)
            {
                if (currentMaterials[i].HasProperty("_Color"))
                {
                    Color newColor = startColors[i];
                    newColor.a = alpha;
                    currentMaterials[i].color = newColor;
                }
            }
            yield return null;
        }

        for (int i = 0; i < currentMaterials.Length; i++)
        {
            if (currentMaterials[i].HasProperty("_Color"))
            {
                Color finalColor = startColors[i];
                finalColor.a = 0;
                currentMaterials[i].color = finalColor;
            }
        }
        if (pieceRenderer != null && pieceRenderer.gameObject != null) Destroy(pieceRenderer.gameObject);
    }

    public bool IsFractured() => _isFractured;

    void OnDisable()
    {
        if (_autoExplodeCoroutine != null) StopCoroutine(_autoExplodeCoroutine);
        if (_flashingCoroutine != null)
        {
            StopCoroutine(_flashingCoroutine);
            // If disabling while flashing, ensure color is reset to original
            if (!_isFractured) SetWholeMeshColorToOriginal();
        }
        _isFlashing = false;
    }

    void OnDestroy()
    {
        foreach (var kvp in _originalWholeMeshColors)
        {
            if (kvp.Key != null)
            {
                foreach (Material mat in kvp.Key.materials)
                {
                    if (mat != null) Destroy(mat);
                }
            }
        }
        _originalWholeMeshColors.Clear();
        _wholeMeshRenderers.Clear();

        foreach (var kvp in originalPieceMaterialsCache)
        {
            foreach (Material mat in kvp.Value)
            {
                if (mat != null) Destroy(mat);
            }
        }
        originalPieceMaterialsCache.Clear();
        originalPieceColorsCache.Clear();
    }
}
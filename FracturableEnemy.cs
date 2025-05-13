using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class FracturableEnemy : MonoBehaviour
{
    [Header("References")]
    [Tooltip("The GameObject holding the visual mesh for the 'whole' enemy. This will be hidden on fracture.")]
    public GameObject wholeMeshObject;
    [Tooltip("Assign all Rigidbody components of the pre-fractured pieces here. Ensure these are distinct from the main Rigidbody.")]
    public List<Rigidbody> fracturedPiecesRbs;

    [Header("Behavior Timings & Forces")]
    public float timeToAutoExplode = 7.0f;
    public float forceOnAutoExplode = 10f;
    public float baseForceOnHit = 12f;
    public float upwardModifier = 0.3f;
    public int scoreValue = 25;

    [Header("Fractured Piece Physics & Lifetime")]
    public float pieceMass = 0.5f;
    public float pieceDrag = 0.5f;
    public float pieceAngularDrag = 0.5f;
    [Tooltip("How long (seconds) fractured pieces exist before starting to fade.")]
    public float pieceVisibleLifetime = 3.0f; // Renamed from pieceLifetime for clarity
    [Tooltip("How long (seconds) the fade-out effect for fractured pieces lasts.")]
    public float pieceFadeOutDuration = 1.0f; // New: Duration of the fade
    public bool useGravityOnPieces = true;

    private Rigidbody mainRigidbody;
    private Collider mainCollider;
    private Vector3 currentVelocity = Vector3.zero;
    private bool _isFractured = false;
    private Coroutine _autoExplodeCoroutine;

    // To store original materials for fading
    private Dictionary<Renderer, Material[]> originalPieceMaterials = new Dictionary<Renderer, Material[]>();
    private Dictionary<Renderer, Color[]> originalPieceColors = new Dictionary<Renderer, Color[]>();


    void Awake()
    {
        mainRigidbody = GetComponent<Rigidbody>();
        mainCollider = GetComponent<Collider>();

        if (wholeMeshObject == null)
        {
            Debug.LogError("FracturableEnemy: Whole Mesh Object not assigned! Enemy will be invisible.", this);
        }
        else
        {
            wholeMeshObject.SetActive(true);
        }

        if (fracturedPiecesRbs == null || fracturedPiecesRbs.Count == 0)
        {
            Debug.LogError("FracturableEnemy: No fractured pieces' Rigidbodies assigned! Will not fracture.", this);
            enabled = false;
            return;
        }

        int validPieceCount = 0;
        for (int i = 0; i < fracturedPiecesRbs.Count; i++)
        {
            Rigidbody pieceRb = fracturedPiecesRbs[i];
            if (pieceRb == null)
            {
                Debug.LogWarning($"FracturableEnemy: Fractured piece Rigidbody at index {i} is null. It will be skipped.", this);
                continue;
            }

            if (pieceRb == mainRigidbody)
            {
                Debug.LogError("FracturableEnemy: The main Rigidbody was found in the fracturedPiecesRbs list. This is incorrect. Please remove it from the list in the Inspector.", this);
                continue;
            }

            pieceRb.gameObject.SetActive(true);
            pieceRb.isKinematic = true;
            pieceRb.useGravity = false;

            Collider pieceCollider = pieceRb.GetComponent<Collider>();
            if (pieceCollider != null)
            {
                pieceCollider.enabled = false;
            }
            else
            {
                Debug.LogWarning($"FracturableEnemy: Fractured piece '{pieceRb.gameObject.name}' is missing a Collider.", pieceRb.gameObject);
            }

            // Cache original materials for fading
            Renderer pieceRenderer = pieceRb.GetComponentInChildren<MeshRenderer>(); // Assuming MeshRenderer for simplicity
            if (pieceRenderer != null)
            {
                // It's important to instantiate materials if you're changing their properties directly
                // to avoid modifying the shared material asset.
                Material[] instanceMaterials = new Material[pieceRenderer.materials.Length];
                Color[] instanceColors = new Color[pieceRenderer.materials.Length];
                for (int matIdx = 0; matIdx < pieceRenderer.materials.Length; matIdx++)
                {
                    instanceMaterials[matIdx] = new Material(pieceRenderer.materials[matIdx]); // Create instance
                    instanceColors[matIdx] = instanceMaterials[matIdx].color; // Store original color from instance
                }
                pieceRenderer.materials = instanceMaterials; // Assign the new instanced materials

                originalPieceMaterials[pieceRenderer] = instanceMaterials;
                originalPieceColors[pieceRenderer] = instanceColors;

                // Ensure material supports transparency (Standard shader does by default if you change rendering mode)
                foreach (Material mat in instanceMaterials)
                {
                    if (mat.HasProperty("_Mode")) // Standard Shader
                    {
                        // We'll change to Fade/Transparent mode when fading starts
                    }
                    else if (!mat.HasProperty("_Color"))
                    {
                        Debug.LogWarning($"FracturableEnemy: Material '{mat.name}' on piece '{pieceRb.gameObject.name}' might not support color/alpha fading easily (no _Color property).", pieceRb.gameObject);
                    }
                }
            }
            else
            {
                Debug.LogWarning($"FracturableEnemy: Fractured piece '{pieceRb.gameObject.name}' is missing a MeshRenderer. It might be invisible or not fade.", pieceRb.gameObject);
            }
            validPieceCount++;
        }

        if (validPieceCount == 0 && fracturedPiecesRbs.Count > 0)
        {
            Debug.LogError("FracturableEnemy: All assigned fractured pieces are invalid. Fracturing will not work.", this);
            enabled = false;
            return;
        }

        if (mainRigidbody != null)
        {
            mainRigidbody.isKinematic = false;
        }
        else
        {
            Debug.LogWarning("FracturableEnemy: Main Rigidbody not found.", this);
        }
    }

    void Start()
    {
        _autoExplodeCoroutine = StartCoroutine(AutoExplodeTimerCoroutine());
    }

    void Update()
    {
        if (!_isFractured && mainRigidbody != null && !mainRigidbody.isKinematic)
        {
            currentVelocity = mainRigidbody.linearVelocity;
        }
    }

    IEnumerator AutoExplodeTimerCoroutine()
    {
        yield return new WaitForSeconds(timeToAutoExplode);
        if (!_isFractured && isActiveAndEnabled)
        {
            Vector3 explosionDir = (mainRigidbody != null && currentVelocity.sqrMagnitude > 0.01f) ? currentVelocity.normalized : transform.forward;
            FractureAndExplode(explosionDir, forceOnAutoExplode, true);
        }
    }

    public void NotifyHitByProjectile(Vector3 hitDirection, float projectileImpactForce, GameObject projectileThatHit)
    {
        if (_isFractured) return;

        if (_autoExplodeCoroutine != null)
        {
            StopCoroutine(_autoExplodeCoroutine);
            _autoExplodeCoroutine = null;
        }

        float actualForceToApply = baseForceOnHit + projectileImpactForce;
        FractureAndExplode(hitDirection.normalized, actualForceToApply, false);
    }

    void FractureAndExplode(Vector3 explosionPrimaryDirection, float forceToApply, bool isAutoExplosion)
    {
        if (_isFractured) return;
        _isFractured = true;

        if (GameManager.Instance != null)
        {
            GameManager.Instance.AddScore(scoreValue);
        }

        if (wholeMeshObject != null) wholeMeshObject.SetActive(false);
        if (mainCollider != null) mainCollider.enabled = false;

        if (mainRigidbody != null)
        {
            mainRigidbody.isKinematic = true;
        }

        foreach (Rigidbody pieceRb in fracturedPiecesRbs)
        {
            if (pieceRb == null || pieceRb == mainRigidbody) continue;

            pieceRb.gameObject.SetActive(true);
            Collider pieceCollider = pieceRb.GetComponent<Collider>();
            if (pieceCollider != null) pieceCollider.enabled = true;

            if (pieceRb.isKinematic) pieceRb.isKinematic = false;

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

            // Start the fade out coroutine for this piece
            Renderer pieceRenderer = pieceRb.GetComponentInChildren<MeshRenderer>();
            if (pieceRenderer != null)
            {
                StartCoroutine(FadeOutPieceCoroutine(pieceRenderer, pieceVisibleLifetime, pieceFadeOutDuration));
            }
            else
            {
                // If no renderer, just destroy after combined lifetime
                Destroy(pieceRb.gameObject, pieceVisibleLifetime + pieceFadeOutDuration);
            }
        }
        // Destroy the root enemy object after pieces have fully faded and been destroyed
        Destroy(gameObject, pieceVisibleLifetime + pieceFadeOutDuration + 0.5f);
    }

    IEnumerator FadeOutPieceCoroutine(Renderer pieceRenderer, float visibleDuration, float fadeDuration)
    {
        // Wait for the piece to be visible
        yield return new WaitForSeconds(visibleDuration);

        // --- Prepare for fading (Standard Shader specific) ---
        // This part is crucial for the Standard Shader. Other shaders might not need it
        // or have different ways to enable transparency.
        Material[] currentMaterials = pieceRenderer.materials; // These are already instances from Awake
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
                mat.SetFloat("_Mode", 2); // Mode 2 is Fade for Standard Shader
            }
        }


        // --- Actual Fade ---
        float elapsedTime = 0f;
        // Get original colors that were stored from the instanced materials
        Color[] startColors = new Color[currentMaterials.Length];
        if (originalPieceColors.TryGetValue(pieceRenderer, out Color[] storedOriginalColors))
        {
            for (int i = 0; i < currentMaterials.Length; i++) startColors[i] = storedOriginalColors[i];
        }
        else
        {
            // Fallback if something went wrong with caching (should not happen with current Awake)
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

        // --- Cleanup ---
        // Ensure alpha is zero and destroy
        for (int i = 0; i < currentMaterials.Length; i++)
        {
            if (currentMaterials[i].HasProperty("_Color"))
            {
                Color finalColor = startColors[i];
                finalColor.a = 0;
                currentMaterials[i].color = finalColor;
            }
        }

        if (pieceRenderer != null && pieceRenderer.gameObject != null)
        {
            Destroy(pieceRenderer.gameObject); // Destroy the piece's GameObject
        }
    }


    public bool IsFractured()
    {
        return _isFractured;
    }

    void OnDisable()
    {
        if (_autoExplodeCoroutine != null)
        {
            StopCoroutine(_autoExplodeCoroutine);
            _autoExplodeCoroutine = null;
        }
        // Could also stop all piece fade coroutines if needed, though destroying the root will eventually get them.
    }

    // Optional: If you need to reset materials if this object was pooled (not typical for this design)
    void OnDestroy()
    {
        // Clean up instanced materials to prevent memory leaks if they are not destroyed with the object
        foreach (var kvp in originalPieceMaterials)
        {
            Renderer renderer = kvp.Key;
            if (renderer != null) // Renderer might have been destroyed if a piece was destroyed early
            {
                // Restore original shared materials if necessary, or just let Unity handle cleanup of instances
                // For this script, since we destroy the pieces, Unity should clean up their instanced materials.
            }
            foreach (Material mat in kvp.Value)
            {
                if (mat != null) // Material instance might have been destroyed
                {
                    Destroy(mat); // Explicitly destroy the instanced material
                }
            }
        }
        originalPieceMaterials.Clear();
        originalPieceColors.Clear();
    }
}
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

    [Header("Audio")]
    public AudioClip beepSoundClip;
    [Range(0f, 1f)]
    public float beepVolume = 0.75f;
    public AudioClip[] fractureSoundClips; // Array to hold multiple fracture sounds
    // If you want a separate volume for fracture sounds:
    // [Range(0f, 1f)]
    public float fractureSoundVolume = 0.5f;
    private AudioSource _audioSource;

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

        _audioSource = GetComponent<AudioSource>();
        if (_audioSource == null)
        {
            _audioSource = gameObject.AddComponent<AudioSource>();
        }
        _audioSource.playOnAwake = false;
        _audioSource.loop = false;
        _audioSource.volume = beepVolume; // Beep volume is the default for this AudioSource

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

            pieceRb.gameObject.SetActive(false);
            pieceRb.isKinematic = true;
            pieceRb.useGravity = false;

            Collider pieceCollider = pieceRb.GetComponent<Collider>();
            if (pieceCollider != null) pieceCollider.enabled = false;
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
                pieceRenderer.materials = instanceMaterials;
                originalPieceMaterialsCache[pieceRenderer] = instanceMaterials;
                originalPieceColorsCache[pieceRenderer] = instanceColors;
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

        if (!_isFractured && isActiveAndEnabled)
        {
            _isFlashing = true;
            _flashingCoroutine = StartCoroutine(FlashWholeMeshCoroutine());
            yield return new WaitForSeconds(Mathf.Max(0, timeToStartFlashing));
        }

        if (!_isFractured && isActiveAndEnabled)
        {
            Vector3 explosionDir = (mainRigidbody != null && currentVelocity.sqrMagnitude > 0.01f) ? currentVelocity.normalized : transform.forward;
            FractureAndExplode(explosionDir, forceOnAutoExplode, true, _isFlashing);
        }
    }

    IEnumerator FlashWholeMeshCoroutine()
    {
        bool currentlyFlashedState = false;
        float halfCycleDuration = flashCycleDuration / 2f;

        while (_isFlashing && !_isFractured)
        {
            currentlyFlashedState = !currentlyFlashedState;

            foreach (Renderer rend in _wholeMeshRenderers)
            {
                if (_originalWholeMeshColors.TryGetValue(rend, out Color[] originalColors))
                {
                    for (int i = 0; i < rend.materials.Length; i++)
                    {
                        if (rend.materials[i].HasProperty("_Color"))
                        {
                            rend.materials[i].color = currentlyFlashedState ? flashColor : originalColors[i];
                        }
                    }
                }
            }

            if (currentlyFlashedState && beepSoundClip != null && _audioSource != null)
            {
                _audioSource.PlayOneShot(beepSoundClip); // Uses _audioSource.volume (beepVolume)
            }

            yield return new WaitForSeconds(halfCycleDuration);
        }

        if (!_isFractured && wholeMeshObject != null && wholeMeshObject.activeSelf)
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
    public void NotifyHitByProjectile(Vector3 hitDirection, float projectileImpactForce, GameObject projectileThatHit)
    {
        if (_isFractured) return;

        bool wasFlashingBeforeHit = _isFlashing;

        if (_autoExplodeCoroutine != null)
        {
            StopCoroutine(_autoExplodeCoroutine);
            _autoExplodeCoroutine = null;
        }
        if (_flashingCoroutine != null)
        {
            StopCoroutine(_flashingCoroutine);
            _flashingCoroutine = null;
        }
        _isFlashing = false;

        float actualForceToApply = baseForceOnHit + projectileImpactForce;
        FractureAndExplode(hitDirection.normalized, actualForceToApply, false, wasFlashingBeforeHit);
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

        // --- PLAY FRACTURE SOUND EARLY ---
        if (_audioSource != null && fractureSoundClips != null && fractureSoundClips.Length > 0)
        {
            int randomIndex = Random.Range(0, fractureSoundClips.Length);
            AudioClip clipToPlay = fractureSoundClips[randomIndex];
            if (clipToPlay != null)
            {
                // PlayOneShot will use the _audioSource.volume set in Awake (which is beepVolume by default)
                //If you added a separate fractureSoundVolume field and want to use it:
                _audioSource.PlayOneShot(clipToPlay, fractureSoundVolume);
            }
        }
        // --- END FRACTURE SOUND ---

        _isFractured = true; // Set fractured state AFTER playing sound but before disabling things

        _isFlashing = false; // Ensure flashing stops
        if (_flashingCoroutine != null)
        {
            StopCoroutine(_flashingCoroutine);
            _flashingCoroutine = null;
        }
        // AutoExplodeCoroutine might be the one calling this, or already stopped by NotifyHit
        if (_autoExplodeCoroutine != null && !isAutoExplosion) // Only stop if not self-triggered
        {
            StopCoroutine(_autoExplodeCoroutine);
            _autoExplodeCoroutine = null;
        }
        else if (isAutoExplosion && _autoExplodeCoroutine != null)
        {
            // Let the auto explode coroutine finish its current execution if it called this
        }


        if (GameManager.Instance != null) GameManager.Instance.AddScore(scoreValue);

        if (wholeMeshObject != null) wholeMeshObject.SetActive(false);
        if (mainCollider != null) mainCollider.enabled = false;
        if (mainRigidbody != null) mainRigidbody.isKinematic = true;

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
    IEnumerator FadeOutPieceCoroutine(Renderer pieceRenderer, float visibleDuration, float fadeDuration)
    {
        yield return new WaitForSeconds(visibleDuration);

        if (pieceRenderer == null) yield break;

        Material[] currentMaterials = pieceRenderer.materials;
        foreach (Material mat in currentMaterials)
        {
            if (mat == null) continue;
            if (mat.HasProperty("_Mode"))
            {
                mat.SetOverrideTag("RenderType", "Transparent");
                mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.DisableKeyword("_ALPHATEST_ON");
                mat.EnableKeyword("_ALPHABLEND_ON");
                mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                mat.SetFloat("_Mode", 2);
            }
        }

        float elapsedTime = 0f;
        Color[] startColors = new Color[currentMaterials.Length];

        if (originalPieceColorsCache.TryGetValue(pieceRenderer, out Color[] cachedColors) && cachedColors.Length == currentMaterials.Length)
        {
            for (int i = 0; i < currentMaterials.Length; i++) startColors[i] = cachedColors[i];
        }
        else
        {
            for (int i = 0; i < currentMaterials.Length; i++)
            {
                if (currentMaterials[i] != null && currentMaterials[i].HasProperty("_Color"))
                {
                    startColors[i] = currentMaterials[i].color;
                }
                else
                {
                    startColors[i] = Color.white;
                }
            }
        }


        while (elapsedTime < fadeDuration)
        {
            if (pieceRenderer == null) yield break;

            elapsedTime += Time.deltaTime;
            float alpha = Mathf.Clamp01(1.0f - (elapsedTime / fadeDuration));
            for (int i = 0; i < currentMaterials.Length; i++)
            {
                if (currentMaterials[i] != null && currentMaterials[i].HasProperty("_Color"))
                {
                    Color newColor = startColors[i];
                    newColor.a = alpha;
                    currentMaterials[i].color = newColor;
                }
            }
            yield return null;
        }

        if (pieceRenderer != null)
        {
            for (int i = 0; i < currentMaterials.Length; i++)
            {
                if (currentMaterials[i] != null && currentMaterials[i].HasProperty("_Color"))
                {
                    Color finalColor = startColors[i];
                    finalColor.a = 0;
                    currentMaterials[i].color = finalColor;
                }
            }
            Destroy(pieceRenderer.gameObject);
        }
    }
    public bool IsFractured() => _isFractured;

    void OnDisable()
    {
        if (_autoExplodeCoroutine != null)
        {
            StopCoroutine(_autoExplodeCoroutine);
            _autoExplodeCoroutine = null;
        }
        if (_flashingCoroutine != null)
        {
            StopCoroutine(_flashingCoroutine);
            if (!_isFractured && wholeMeshObject != null && wholeMeshObject.activeInHierarchy)
            {
                SetWholeMeshColorToOriginal();
            }
            _flashingCoroutine = null;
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
            if (kvp.Value != null)
            {
                foreach (Material mat in kvp.Value)
                {
                    if (mat != null) Destroy(mat);
                }
            }
        }
        originalPieceMaterialsCache.Clear();
        originalPieceColorsCache.Clear();
    }
}
using UnityEngine;
using System.Collections; // Required for IEnumerator

/// <summary>
/// Makes the GameObject this script is attached to spin around its Y-axis.
/// The direction of rotation is determined by how it's initialized.
/// Can be stopped by calling StopSpinning().
/// Plays a swoosh sound synchronized with its rotation speed (e.g., once per full rotation).
/// </summary>
public class SpinningEnemy : MonoBehaviour
{
    [Header("Rotation Settings")]
    [Tooltip("Speed of rotation in degrees per second. Should be a positive value. Actual direction is set by initialization.")]
    public float rotationSpeed = 180f;
    [Tooltip("How many swooshes to play per full 360-degree rotation. '1' means once per rotation, '2' means twice, etc.")]
    public float swooshesPerRotation = 2f;


    [Header("Audio Settings")]
    [Tooltip("The sound effect to play while spinning.")]
    public AudioClip swooshSoundClip;
    [Tooltip("Volume of the swoosh sound.")]
    [Range(0f, 1f)]
    public float swooshVolume = 0.6f;

    private AudioSource _audioSource;
    private bool rotatePositively;
    private bool isSpinningActive = false;
    private Coroutine _swooshCoroutine;

    void Awake()
    {
        _audioSource = GetComponent<AudioSource>();
        if (_audioSource == null)
        {
            _audioSource = gameObject.AddComponent<AudioSource>();
        }

        _audioSource.playOnAwake = false;
        _audioSource.loop = false;
        _audioSource.volume = swooshVolume;
    }

    /// <summary>
    /// Initializes the rotation direction of the enemy and starts the spinning and swoosh sounds.
    /// </summary>
    /// <param name="spawnedFromLeft">True if the enemy spawned from the left side, false if from the right.</param>
    public void InitializeRotation(bool spawnedFromLeft)
    {
        this.rotatePositively = spawnedFromLeft;
        this.isSpinningActive = true;

        // Stop any existing swoosh coroutine before starting a new one
        if (_swooshCoroutine != null)
        {
            StopCoroutine(_swooshCoroutine);
            _swooshCoroutine = null;
        }

        // Start playing swoosh sounds if a clip is assigned and speed is not zero
        if (swooshSoundClip != null && _audioSource != null &&
            !Mathf.Approximately(rotationSpeed, 0f) && swooshesPerRotation > 0f)
        {
            _swooshCoroutine = StartCoroutine(SwooshSoundRoutine());
        }
    }

    void Update()
    {
        if (!isSpinningActive)
        {
            return;
        }

        float rotationAmountThisFrame = rotationSpeed * Time.deltaTime;

        if (!rotatePositively)
        {
            rotationAmountThisFrame *= -1;
        }

        transform.Rotate(0f, rotationAmountThisFrame, 0f);
    }

    /// <summary>
    /// Coroutine to play the swoosh sound synchronized with rotation speed.
    /// </summary>
    private IEnumerator SwooshSoundRoutine()
    {
        // Ensure rotationSpeed and swooshesPerRotation are valid before calculating interval
        if (Mathf.Approximately(rotationSpeed, 0f) || swooshesPerRotation <= 0f)
        {
            _swooshCoroutine = null; // Clear reference as it won't run
            yield break; // Exit the coroutine
        }

        // Calculate time for one swoosh based on rotation speed and desired swooshes per rotation
        // Time for one full rotation = 360.0f / Abs(rotationSpeed)
        // Interval between swooshes = (Time for one full rotation) / swooshesPerRotation
        float timePerSwoosh = (360.0f / Mathf.Abs(rotationSpeed)) / swooshesPerRotation;

        // Safety check for extremely small intervals to prevent issues with WaitForSeconds
        if (timePerSwoosh < 0.01f) // If interval is less than 10ms, it might be too fast
        {
            Debug.LogWarning("Swoosh interval is very small. Sounds might be too frequent.", this);
            // Optionally, cap timePerSwoosh to a minimum value, e.g., timePerSwoosh = Mathf.Max(timePerSwoosh, 0.05f);
        }


        // Optional: Initial delay before the first swoosh.
        // For example, if you want the first swoosh to happen after a partial rotation.
        // If swooshesPerRotation is 1, this would be timePerSwoosh / 2 for first swoosh at 180deg.
        // For simplicity, we'll play the first swoosh, then wait.
        // yield return new WaitForSeconds(timePerSwoosh / 2f); // Example initial delay

        while (isSpinningActive)
        {
            // Play the sound
            if (swooshSoundClip != null && _audioSource != null)
            {
                _audioSource.PlayOneShot(swooshSoundClip); // Volume is already set on _audioSource
            }

            // Wait for the calculated interval before the next swoosh
            yield return new WaitForSeconds(timePerSwoosh);

            // This coroutine assumes rotationSpeed and swooshesPerRotation don't change after initialization.
            // If they could, you'd need to recalculate timePerSwoosh inside the loop.
        }
        _swooshCoroutine = null; // Clear the reference when the coroutine ends
    }

    /// <summary>
    /// Stops the continuous spinning and the swoosh sound coroutine.
    /// </summary>
    public void StopSpinning()
    {
        isSpinningActive = false;

        if (_swooshCoroutine != null)
        {
            StopCoroutine(_swooshCoroutine);
            _swooshCoroutine = null;
        }
    }

    void OnDisable()
    {
        // Ensure coroutines are stopped if the object is disabled
        if (_swooshCoroutine != null)
        {
            StopCoroutine(_swooshCoroutine);
            _swooshCoroutine = null;
        }
    }
}
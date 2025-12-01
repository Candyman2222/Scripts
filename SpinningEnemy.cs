using UnityEngine;
using System.Collections; 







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

    
    
    
    
    public void InitializeRotation(bool spawnedFromLeft)
    {
        this.rotatePositively = spawnedFromLeft;
        this.isSpinningActive = true;

        
        if (_swooshCoroutine != null)
        {
            StopCoroutine(_swooshCoroutine);
            _swooshCoroutine = null;
        }

        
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

    
    
    
    private IEnumerator SwooshSoundRoutine()
    {
        
        if (Mathf.Approximately(rotationSpeed, 0f) || swooshesPerRotation <= 0f)
        {
            _swooshCoroutine = null; 
            yield break; 
        }

        
        
        
        float timePerSwoosh = (360.0f / Mathf.Abs(rotationSpeed)) / swooshesPerRotation;

        
        if (timePerSwoosh < 0.01f) 
        {
            Debug.LogWarning("Swoosh interval is very small. Sounds might be too frequent.", this);
            
        }


        
        
        
        
        

        while (isSpinningActive)
        {
            
            if (swooshSoundClip != null && _audioSource != null)
            {
                _audioSource.PlayOneShot(swooshSoundClip); 
            }

            
            yield return new WaitForSeconds(timePerSwoosh);

            
            
        }
        _swooshCoroutine = null; 
    }

    
    
    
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
        
        if (_swooshCoroutine != null)
        {
            StopCoroutine(_swooshCoroutine);
            _swooshCoroutine = null;
        }
    }
}
using UnityEngine;

/// <summary>
/// Makes the GameObject this script is attached to spin around its Y-axis.
/// The direction of rotation is determined by how it's initialized.
/// Can be stopped by calling StopSpinning().
/// </summary>
public class SpinningEnemy : MonoBehaviour
{
    [Tooltip("Speed of rotation in degrees per second. Positive values spin one way, can be overridden by initialization logic.")]
    public float rotationSpeed = 180f; // Default rotation speed, e.g., 180 degrees per second

    private bool rotatePositively; // Internal flag to determine rotation direction
    private bool isSpinningActive = false; // Flag to control if spinning is active. Start false.

    /// <summary>
    /// Initializes the rotation direction of the enemy and starts the spinning.
    /// </summary>
    /// <param name="spawnedFromLeft">True if the enemy spawned from the left side, false if from the right.</param>
    public void InitializeRotation(bool spawnedFromLeft)
    {
        this.rotatePositively = spawnedFromLeft;
        this.isSpinningActive = true; // Activate spinning upon initialization
    }

    void Update()
    {
        if (!isSpinningActive) // Only spin if active
        {
            return;
        }

        // Calculate the rotation amount for this frame
        float rotationAmountThisFrame = rotationSpeed * Time.deltaTime;

        // Apply rotation: positive if spawned from left, negative if from right
        if (!rotatePositively)
        {
            rotationAmountThisFrame *= -1;
        }

        // Rotate the enemy around its local Y-axis
        transform.Rotate(0f, rotationAmountThisFrame, 0f);
    }

    /// <summary>
    /// Stops the continuous spinning managed by this script.
    /// Any physics-based rotation (e.g., from an impact) will not be affected by this.
    /// </summary>
    public void StopSpinning()
    {
        isSpinningActive = false;
    }

    // Optional: If you ever need to re-enable spinning externally after stopping it,
    // without going through full re-initialization.
    // public void ResumeSpinning()
    // {
    //     isSpinningActive = true;
    // }
}
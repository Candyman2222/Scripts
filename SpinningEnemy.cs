using UnityEngine;

/// <summary>
/// Makes the GameObject this script is attached to spin around its Y-axis.
/// The direction of rotation is determined by how it's initialized.
/// </summary>
public class SpinningEnemy : MonoBehaviour
{
    [Tooltip("Speed of rotation in degrees per second. Positive values spin one way, can be overridden by initialization logic.")]
    public float rotationSpeed = 180f; // Default rotation speed, e.g., 180 degrees per second

    private bool rotatePositively; // Internal flag to determine rotation direction

    /// <summary>
    /// Initializes the rotation direction of the enemy.
    /// </summary>
    /// <param name="spawnedFromLeft">True if the enemy spawned from the left side, false if from the right.</param>
    public void InitializeRotation(bool spawnedFromLeft)
    {
        this.rotatePositively = spawnedFromLeft;
    }

    void Update()
    {
        // Calculate the rotation amount for this frame
        float rotationAmountThisFrame = rotationSpeed * Time.deltaTime;

        // Apply rotation: positive if spawned from left, negative if from right
        if (!rotatePositively)
        {
            rotationAmountThisFrame *= -1;
        }

        // Rotate the enemy around its local Y-axis
        // transform.Rotate(axis, angle, relativeTo)
        // Using (0, 1, 0) or Vector3.up for Y-axis.
        // Default space is Space.Self, which is usually what's desired for "its Y axis".
        transform.Rotate(0f, rotationAmountThisFrame, 0f); // CHANGED HERE
        // Alternatively, you could use:
        // transform.Rotate(Vector3.up, rotationAmountThisFrame, Space.Self);
    }
}
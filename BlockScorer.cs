using UnityEngine;
using System.Collections; // Required for Coroutines

public class BlockScorer : MonoBehaviour
{
    [HideInInspector]
    public bool isBottomRowBlock = false;

    private bool hasBeenScored = false;
    private Rigidbody rb;
    private Coroutine _settleCheckCoroutine; // To manage the coroutine instance

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        if (rb == null)
        {
            Debug.LogError("BlockScorer on " + gameObject.name + " requires a Rigidbody component!");
            enabled = false; // Disable this script if no Rigidbody
            return;
        }
        // Ensure hasBeenScored is fresh for newly pooled or instantiated objects
        hasBeenScored = false;
    }

    void OnCollisionEnter(Collision collision)
    {
        // If already scored, or is a bottom row block, or has no Rigidbody, do nothing.
        if (hasBeenScored || isBottomRowBlock || rb == null)
        {
            return;
        }

        // --- 1. Check for Ground Collision (Immediate Score) ---
        if (collision.gameObject.CompareTag("Ground"))
        {
            // If there was a pending check for settling on another brick, cancel it, ground takes precedence.
            if (_settleCheckCoroutine != null)
            {
                StopCoroutine(_settleCheckCoroutine);
                _settleCheckCoroutine = null;
            }
            TryScore("Ground");
        }
        // --- 2. Check for Collision with Another Lego Block ---
        // We use TryGetComponent for safety, though our blocks should always have BlockScorer
        else if (collision.gameObject.TryGetComponent<BlockScorer>(out BlockScorer otherBlock))
        {
            // Don't try to score by colliding with itself (shouldn't happen with OnCollisionEnter, but good practice)
            if (otherBlock == this) return;

            // If we hit another block, start (or restart) a coroutine to check if we settle on it.
            // This handles cases where it might bounce off one brick and quickly land on another.
            if (_settleCheckCoroutine != null)
            {
                StopCoroutine(_settleCheckCoroutine);
            }
            // We pass the otherBlock.gameObject to confirm later if we are still "on" something similar
            // For simplicity now, just checking if *this* brick is sleeping is enough
            _settleCheckCoroutine = StartCoroutine(CheckIfSettledOnBrick());
        }
    }

    // Optional: If the block stops colliding with *anything* that might have triggered a settle check,
    // you might want to cancel the coroutine. However, IsSleeping() check is often sufficient.
    // void OnCollisionExit(Collision collision)
    // {
    //     if (_settleCheckCoroutine != null && collision.gameObject.GetComponent<BlockScorer>() != null)
    //     {
    //         // This can be tricky: if it just lifts off slightly then resettles,
    //         // this might prematurely cancel the check.
    //         // StopCoroutine(_settleCheckCoroutine);
    //         // _settleCheckCoroutine = null;
    //     }
    // }


    IEnumerator CheckIfSettledOnBrick()
    {
        // Wait a short moment to see if the brick actually settles.
        // Tune this delay: too short and it might not be sleeping yet, too long and it feels unresponsive.
        yield return new WaitForSeconds(0.3f); // e.g., 0.2 to 0.5 seconds

        // Re-check hasBeenScored: if it hit the ground during the WaitForSeconds delay,
        // it would have been scored already and the coroutine should stop.
        if (hasBeenScored || rb == null)
        {
            _settleCheckCoroutine = null; // Ensure coroutine reference is cleared
            yield break;
        }

        // Check if this brick is now "sleeping" (i.e., at rest according to the physics engine)
        if (rb.IsSleeping())
        {
            // At this point, the brick collided with another brick and is now at rest.
            TryScore("Another Brick");
        }
        _settleCheckCoroutine = null; // Coroutine finished or exited
    }

    void TryScore(string reason)
    {
        if (hasBeenScored) return; // Double-check to prevent multiple scores

        if (GameManager.Instance != null)
        {
            GameManager.Instance.AddScore(100);
            hasBeenScored = true;
            // Debug.Log($"{gameObject.name} scored (+1) by landing on {reason}. isBottomRow: {isBottomRowBlock}");

            // If this block just scored, ensure any pending settle check coroutine is stopped.
            if (_settleCheckCoroutine != null)
            {
                StopCoroutine(_settleCheckCoroutine);
                _settleCheckCoroutine = null;
            }
        }
        else
        {
            Debug.LogError("GameManager.Instance is null. Cannot add score from BlockScorer on " + gameObject.name);
        }
    }

    // Called when the GameObject is destroyed, good for cleaning up coroutines if needed,
    // though StopCoroutine handles non-existent coroutines gracefully.
    void OnDestroy()
    {
        if (_settleCheckCoroutine != null)
        {
            StopCoroutine(_settleCheckCoroutine);
            _settleCheckCoroutine = null;
        }
    }
}

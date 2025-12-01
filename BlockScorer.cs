using UnityEngine;
using System.Collections; 

public class BlockScorer : MonoBehaviour
{
    [HideInInspector]
    public bool isBottomRowBlock = false;

    private bool hasBeenScored = false;
    private Rigidbody rb;
    private Coroutine _settleCheckCoroutine; 

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        if (rb == null)
        {
            Debug.LogError("BlockScorer on " + gameObject.name + " requires a Rigidbody component!");
            enabled = false; 
            return;
        }
        
        hasBeenScored = false;
    }

    void OnCollisionEnter(Collision collision)
    {
        
        if (hasBeenScored || isBottomRowBlock || rb == null)
        {
            return;
        }

        
        if (collision.gameObject.CompareTag("Ground"))
        {
            
            if (_settleCheckCoroutine != null)
            {
                StopCoroutine(_settleCheckCoroutine);
                _settleCheckCoroutine = null;
            }
            TryScore("Ground");
        }
        
        
        else if (collision.gameObject.TryGetComponent<BlockScorer>(out BlockScorer otherBlock))
        {
            
            if (otherBlock == this) return;

            
            
            if (_settleCheckCoroutine != null)
            {
                StopCoroutine(_settleCheckCoroutine);
            }
            
            
            _settleCheckCoroutine = StartCoroutine(CheckIfSettledOnBrick());
        }
    }

    
    
    
    
    
    
    
    
    
    
    
    


    IEnumerator CheckIfSettledOnBrick()
    {
        
        
        yield return new WaitForSeconds(0.3f); 

        
        
        if (hasBeenScored || rb == null)
        {
            _settleCheckCoroutine = null; 
            yield break;
        }

        
        if (rb.IsSleeping())
        {
            
            TryScore("Another Brick");
        }
        _settleCheckCoroutine = null; 
    }

    void TryScore(string reason)
    {
        if (hasBeenScored) return; 

        if (GameManager.Instance != null)
        {
            GameManager.Instance.AddScore(100);
            hasBeenScored = true;
            

            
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

    
    
    void OnDestroy()
    {
        if (_settleCheckCoroutine != null)
        {
            StopCoroutine(_settleCheckCoroutine);
            _settleCheckCoroutine = null;
        }
    }
}

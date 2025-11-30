using UnityEngine;
using UnityEngine.EventSystems;

public class ButtonShake : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler
{
    [Header("Hover Shake")]
    public float hoverShakeDuration = 0.15f;
    public float hoverShakeAngle = 10f;
    public int hoverVibrato = 3;

    [Header("Press Shake")]
    public float pressShakeDuration = 0.2f;
    public float pressShakeAngle = 20f;
    public int pressVibrato = 4;

    Quaternion originalRotation;
    Coroutine hoverRoutine;
    Coroutine pressRoutine;

    void Awake()
    {
        originalRotation = transform.localRotation;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (hoverRoutine != null) StopCoroutine(hoverRoutine);
        hoverRoutine = StartCoroutine(Shake(hoverShakeDuration, hoverShakeAngle, hoverVibrato));
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (hoverRoutine != null) StopCoroutine(hoverRoutine);
        transform.localRotation = originalRotation;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (pressRoutine != null) StopCoroutine(pressRoutine);
        pressRoutine = StartCoroutine(Shake(pressShakeDuration, pressShakeAngle, pressVibrato));
    }

    System.Collections.IEnumerator Shake(float duration, float angle, int vibrato)
    {
        float elapsed = 0f;

        while (elapsed < duration)
        {
            float t = elapsed / duration;
            float damper = 1f - t;
            float wave = Mathf.Sin(t * vibrato * Mathf.PI);
            float z = wave * angle * damper;

            transform.localRotation = originalRotation * Quaternion.Euler(0f, 0f, z);

            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        transform.localRotation = originalRotation;
    }
}

using System.Collections;
using UnityEngine;

/// <summary>
/// Fades a page in and slides it up a little when it is shown. Uses unscaled time, so it
/// also plays while the game is paused. Outside play mode the page stays at rest.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(CanvasGroup))]
public class UIScreenTransition : MonoBehaviour
{
    [Tooltip("Seconds the page takes to appear")]
    public float duration = 0.2f;
    [Tooltip("How far below its place the page starts, in canvas units")]
    public float slideDistance = 24f;

    private CanvasGroup group;
    private RectTransform rect;
    private Vector2 restPosition;
    private bool hasRestPosition;
    private Coroutine running;

    private void Awake()
    {
        group = GetComponent<CanvasGroup>();
        rect = transform as RectTransform;
        if (rect != null)
        {
            restPosition = rect.anchoredPosition;
            hasRestPosition = true;
        }
    }

    private void OnEnable()
    {
        if (!Application.isPlaying || duration <= 0f)
        {
            Apply(1f);
            return;
        }
        Apply(0f);
        running = StartCoroutine(Play());
    }

    private void OnDisable()
    {
        if (running != null)
        {
            StopCoroutine(running);
            running = null;
        }
        Apply(1f);
    }

    private IEnumerator Play()
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            Apply(EaseOut(Mathf.Clamp01(elapsed / duration)));
            yield return null;
        }
        Apply(1f);
        running = null;
    }

    private void Apply(float progress)
    {
        if (group != null)
        {
            group.alpha = progress;
        }
        if (rect != null && hasRestPosition)
        {
            rect.anchoredPosition = restPosition + new Vector2(0f, -slideDistance * (1f - progress));
        }
    }

    private static float EaseOut(float t)
    {
        float inverse = 1f - t;
        return 1f - inverse * inverse * inverse;
    }
}

using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Flashes a screen-edge vignette when the player takes damage, then fades it out.
/// </summary>
[RequireComponent(typeof(Graphic))]
public class DamageVignette : MonoBehaviour
{
    [Tooltip("The health to watch. Found from GameManager.player when empty")]
    public Health targetHealth;
    [Range(0f, 1f)]
    public float peakAlpha = 0.55f;
    [Tooltip("Seconds the flash takes to fade")]
    public float duration = 0.35f;

    private Graphic graphic;
    private Health subscribed;
    private float flashStart = -1f;

    private void Awake()
    {
        graphic = GetComponent<Graphic>();
        SetAlpha(0f);
    }

    private void OnEnable()
    {
        Subscribe();
    }

    private void Start()
    {
        if (targetHealth == null && GameManager.instance != null && GameManager.instance.player != null)
        {
            targetHealth = GameManager.instance.player.GetComponentInChildren<Health>();
        }
        Subscribe();
    }

    private void OnDisable()
    {
        if (subscribed != null)
        {
            subscribed.eventsOnDamaged.RemoveListener(Flash);
            subscribed = null;
        }
        flashStart = -1f;
        SetAlpha(0f);
    }

    private void Subscribe()
    {
        if (targetHealth == null || subscribed == targetHealth || targetHealth.eventsOnDamaged == null)
        {
            return;
        }
        targetHealth.eventsOnDamaged.AddListener(Flash);
        subscribed = targetHealth;
    }

    public void Flash()
    {
        flashStart = Time.unscaledTime;
        SetAlpha(peakAlpha);
    }

    private void Update()
    {
        if (flashStart < 0f)
        {
            return;
        }
        float progress = duration > 0f ? (Time.unscaledTime - flashStart) / duration : 1f;
        if (progress >= 1f)
        {
            flashStart = -1f;
            SetAlpha(0f);
            return;
        }
        float remaining = 1f - progress;
        SetAlpha(peakAlpha * remaining * remaining);
    }

    private void SetAlpha(float alpha)
    {
        if (graphic != null)
        {
            Color color = graphic.color;
            color.a = alpha;
            graphic.color = color;
        }
    }
}

using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The HUD health ring: a radial fill, the health number, and one pip per remaining life.
/// Below the low-health fraction the ring turns coral and pulses, so the warning does not
/// rely on colour alone.
/// </summary>
public class HealthBar : UIelement
{
    [Tooltip("The health to show. Found from GameManager.player when empty")]
    public Health targetHealth;
    [Tooltip("A filled (radial) image")]
    public Image fill;
    public Text valueText;
    [Tooltip("A fixed pool of pips, one per life")]
    public Image[] lifePips = new Image[0];
    [Tooltip("Shows +N when there are more lives than pips")]
    public Text extraLivesText;

    public Color healthyColor = new Color(1f, 0.70f, 0.28f, 1f);
    public Color lowColor = new Color(0.91f, 0.34f, 0.42f, 1f);
    [Range(0f, 1f)]
    public float lowHealthFraction = 0.3f;
    [Tooltip("Scaled up and down while health is low")]
    public RectTransform pulseTarget;
    public float pulseSpeed = 6f;
    public float pulseAmount = 0.06f;

    private bool isLow;

    private void Start()
    {
        if (targetHealth == null && GameManager.instance != null && GameManager.instance.player != null)
        {
            targetHealth = GameManager.instance.player.GetComponentInChildren<Health>();
        }
        UpdateUI();
    }

    public override void UpdateUI()
    {
        base.UpdateUI();
        if (targetHealth == null)
        {
            return;
        }
        float maximum = Mathf.Max(1, targetHealth.maximumHealth);
        float fraction = Mathf.Clamp01(targetHealth.currentHealth / maximum);
        isLow = fraction <= lowHealthFraction;

        if (fill != null)
        {
            fill.fillAmount = fraction;
            fill.color = isLow ? lowColor : healthyColor;
        }
        if (valueText != null)
        {
            valueText.text = Mathf.Max(0, targetHealth.currentHealth).ToString();
        }
        ShowLives(targetHealth.useLives ? targetHealth.currentLives : 0);
        if (!isLow)
        {
            ResetPulse();
        }
    }

    private void ShowLives(int lives)
    {
        int pipCount = lifePips != null ? lifePips.Length : 0;
        for (int i = 0; i < pipCount; i++)
        {
            if (lifePips[i] != null)
            {
                lifePips[i].gameObject.SetActive(i < lives);
            }
        }
        if (extraLivesText != null)
        {
            int extra = lives - pipCount;
            extraLivesText.gameObject.SetActive(extra > 0);
            extraLivesText.text = "+" + extra;
        }
    }

    private void Update()
    {
        if (!isLow || pulseTarget == null)
        {
            return;
        }
        float wave = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * pulseSpeed);
        pulseTarget.localScale = Vector3.one * (1f + pulseAmount * wave);
    }

    private void ResetPulse()
    {
        if (pulseTarget != null)
        {
            pulseTarget.localScale = Vector3.one;
        }
    }
}

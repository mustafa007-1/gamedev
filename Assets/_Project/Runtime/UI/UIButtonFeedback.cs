using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Plays the UIManager's navigation sound when a control is selected by the player, and its
/// click sound when a button is pressed or a toggle flipped. A page selecting its default
/// control when it opens stays silent.
/// </summary>
[RequireComponent(typeof(Selectable))]
public class UIButtonFeedback : MonoBehaviour, ISelectHandler
{
    [Tooltip("Play the click sound on press. Off for Back buttons, which play the back sound.")]
    public bool playClick = true;

    private Selectable selectable;

    private void Awake()
    {
        selectable = GetComponent<Selectable>();
    }

    private void OnEnable()
    {
        Button button = selectable as Button;
        if (button != null)
        {
            button.onClick.AddListener(OnPressed);
        }
        Toggle toggle = selectable as Toggle;
        if (toggle != null)
        {
            toggle.onValueChanged.AddListener(OnToggled);
        }
    }

    private void OnDisable()
    {
        Button button = selectable as Button;
        if (button != null)
        {
            button.onClick.RemoveListener(OnPressed);
        }
        Toggle toggle = selectable as Toggle;
        if (toggle != null)
        {
            toggle.onValueChanged.RemoveListener(OnToggled);
        }
    }

    public void OnSelect(BaseEventData eventData)
    {
        UIManager manager = UIManager.Current;
        if (manager != null && !manager.IsSelectingProgrammatically)
        {
            manager.CreateNavigationEffect();
        }
    }

    private void OnPressed()
    {
        UIManager manager = UIManager.Current;
        if (playClick && manager != null)
        {
            manager.CreateClickEffect();
        }
    }

    private void OnToggled(bool isOn)
    {
        OnPressed();
    }
}

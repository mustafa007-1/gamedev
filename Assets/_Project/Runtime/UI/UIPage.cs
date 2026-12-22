using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// One screen of a UIManager. Selects its default control when shown, so a gamepad or
/// keyboard player always has something focused.
/// </summary>
public class UIPage : MonoBehaviour
{
    [Tooltip("The default UI to have selected when opening this page")]
    public GameObject defaultSelected;

    public void SetSelectedUIToDefault()
    {
        EventSystem system = EventSystem.current;
        if (system == null && UIManager.Current != null)
        {
            system = UIManager.Current.eventSystem;
        }
        if (system == null)
        {
            return;
        }
        system.SetSelectedGameObject(null);
        if (defaultSelected != null && defaultSelected.activeInHierarchy)
        {
            system.SetSelectedGameObject(defaultSelected);
        }
    }
}

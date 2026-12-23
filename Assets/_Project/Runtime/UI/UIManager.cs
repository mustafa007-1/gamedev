using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

/// <summary>
/// Owns the pages of one canvas: which page is shown, the Back history, pausing, and the
/// buttons' scene actions (restart, next level, main menu, quit).
///
/// Root pages (the HUD, the main page, pause, results) clear the history. GoToPage pushes the
/// current page, so Back (Esc or gamepad East) returns to it with the same control selected.
/// On the pause page with nothing behind it, Back resumes the game. One navigation step is
/// allowed per frame, so one Esc press never both closes a page and resumes.
/// </summary>
public class UIManager : MonoBehaviour
{
    /// <summary>The UIManager of the loaded scene.</summary>
    public static UIManager Current { get; private set; }

    [Header("Page Management")]
    [Tooltip("The pages (Panels) managed by the UI Manager")]
    public List<UIPage> pages;
    [Tooltip("The index of the active page in the UI")]
    public int currentPage = 0;
    [Tooltip("The page (by index) switched to when the UI Manager starts up")]
    public int defaultPage = 0;

    [Header("Pause Settings")]
    [Tooltip("The index of the pause page in the pages list")]
    public int pausePageIndex = 1;
    [Tooltip("Whether or not to allow pausing")]
    public bool allowPause = true;
    [Tooltip("Captures and blurs the game frame behind the pause page (optional)")]
    public PauseBackdrop pauseBackdrop;

    [Header("Polish Effects")]
    [Tooltip("The effect to create when navigating between UI")]
    public GameObject navigationEffect;
    [Tooltip("The effect to create when clicking on or pressing a UI element")]
    public GameObject clickEffect;
    [Tooltip("The effect to create when the player is backing out of a Menu page")]
    public GameObject backEffect;

    [Header("Scenes")]
    [Tooltip("The first level, loaded by New Game")]
    public string firstLevelScene = "Level1";

    // The event system handling UI navigation
    [HideInInspector]
    public EventSystem eventSystem;
    // The Input Manager to listen for pausing
    [SerializeField]
    private InputManager inputManager;

    private bool isPaused = false;
    private List<UIelement> UIelements;
    private InputSystemUIInputModule uiInputModule;
    private readonly UINavigationHistory history = new UINavigationHistory();
    private Coroutine pendingPause;

    /// <summary>True while the game is paused by this manager.</summary>
    public bool IsPaused
    {
        get { return isPaused; }
    }

    /// <summary>
    /// True while a page is selecting its default control, so selection sounds can stay quiet.
    /// </summary>
    public bool IsSelectingProgrammatically { get; private set; }

    /// <summary>Pages behind the current one.</summary>
    public int HistoryCount
    {
        get { return history.Count; }
    }

    public void CreateBackEffect()
    {
        CreateEffect(backEffect);
    }

    public void CreateClickEffect()
    {
        CreateEffect(clickEffect);
    }

    public void CreateNavigationEffect()
    {
        CreateEffect(navigationEffect);
    }

    private void CreateEffect(GameObject effect)
    {
        if (effect != null)
        {
            Instantiate(effect, transform.position, Quaternion.identity, null);
        }
    }

    private void OnEnable()
    {
        Current = this;
        if (GameManager.instance != null && GameManager.instance.uiManager == null)
        {
            GameManager.instance.uiManager = this;
        }
    }

    private void OnDisable()
    {
        if (Current == this)
        {
            Current = null;
        }
    }

    private void Start()
    {
        SetUpInputManager();
        SetUpEventSystem();
        SetUpUIElements();
        ShowRootPage(defaultPage);
        UpdateUI();
    }

    private void SetUpUIElements()
    {
        // Pages start inactive, so collect inactive elements under this canvas as well.
        var found = new HashSet<UIelement>(GetComponentsInChildren<UIelement>(true));
        found.UnionWith(FindObjectsByType<UIelement>(FindObjectsSortMode.None));
        UIelements = found.ToList();
    }

    private void SetUpEventSystem()
    {
        eventSystem = EventSystem.current != null ? EventSystem.current : FindFirstObjectByType<EventSystem>();
        if (eventSystem == null)
        {
            // The UI prefabs are rebuilt from code and carry no EventSystem, so make one here.
            // Without it no button takes a click, a key press or a gamepad press.
            var go = new GameObject("EventSystem");
            eventSystem = go.AddComponent<EventSystem>();
            var module = go.AddComponent<InputSystemUIInputModule>();
            module.AssignDefaultActions();
        }
        uiInputModule = eventSystem.GetComponent<InputSystemUIInputModule>();
    }

    private void SetUpInputManager()
    {
        if (inputManager == null)
        {
            inputManager = InputManager.instance;
        }
    }

    public void UpdateUI()
    {
        if (UIelements == null)
        {
            SetUpUIElements();
        }
        foreach (UIelement uiElement in UIelements)
        {
            if (uiElement != null)
            {
                uiElement.UpdateUI();
            }
        }
    }

    private void Update()
    {
        CheckPauseInput();
        CheckBackInput();
    }

    private void CheckPauseInput()
    {
        if (inputManager == null || !inputManager.pausePressed)
        {
            return;
        }
        if (isPaused)
        {
            GoBack();
        }
        else
        {
            TogglePause();
        }
    }

    private void CheckBackInput()
    {
        if (uiInputModule == null || uiInputModule.cancel == null)
        {
            return;
        }
        var cancel = uiInputModule.cancel.action;
        if (cancel != null && cancel.triggered)
        {
            GoBack();
        }
    }

    /// <summary>Pauses or resumes. Does nothing when pausing is not allowed.</summary>
    public void TogglePause()
    {
        if (!allowPause || !history.TryBeginNavigation(Time.frameCount))
        {
            return;
        }
        SetPaused(!isPaused);
    }

    /// <summary>Resumes the game (the pause page's Resume button).</summary>
    public void ResumeGame()
    {
        if (isPaused)
        {
            SetPaused(false);
        }
    }

    private void SetPaused(bool paused)
    {
        history.Clear();
        if (paused)
        {
            isPaused = true;
            Time.timeScale = 0;
            SetCursor(CursorManager.CursorState.Menu);
            if (pauseBackdrop != null && isActiveAndEnabled)
            {
                pendingPause = StartCoroutine(ShowPauseAfterCapture());
            }
            else
            {
                ShowPage(pausePageIndex, null);
            }
            return;
        }

        if (pendingPause != null)
        {
            StopCoroutine(pendingPause);
            pendingPause = null;
        }
        isPaused = false;
        SetCursor(CursorManager.CursorState.FPS);
        ShowPage(defaultPage, null);
        Time.timeScale = 1;
        if (pauseBackdrop != null)
        {
            pauseBackdrop.Release();
        }
    }

    private IEnumerator ShowPauseAfterCapture()
    {
        // The frame must be finished before it can be captured.
        yield return new WaitForEndOfFrame();
        pendingPause = null;
        // A game over or level clear in the same frame takes over the screen; leave it there.
        if (!isPaused || !allowPause)
        {
            yield break;
        }
        pauseBackdrop.Capture();
        ShowPage(pausePageIndex, null);
    }

    private static void SetCursor(CursorManager.CursorState state)
    {
        if (CursorManager.instance != null)
        {
            CursorManager.instance.ChangeCursorMode(state);
        }
    }

    /// <summary>
    /// Goes one step back: to the previous page, or out of the pause menu.
    /// Returns false when there is nothing to go back to (a root page).
    /// </summary>
    public bool GoBack()
    {
        if (!history.TryBeginNavigation(Time.frameCount))
        {
            return false;
        }
        UINavigationHistory.Entry entry;
        if (history.TryPop(out entry))
        {
            CreateBackEffect();
            ShowPage(entry.page, entry.selected);
            return true;
        }
        if (isPaused && allowPause)
        {
            CreateBackEffect();
            SetPaused(false);
            return true;
        }
        return false;
    }

    /// <summary>For buttons: the same as GoBack.</summary>
    public void GoBackFromButton()
    {
        GoBack();
    }

    /// <summary>Opens a page on top of the current one. Back returns to the current one.</summary>
    public void GoToPage(int pageIndex)
    {
        if (!IsValidPage(pageIndex) || pageIndex == currentPage)
        {
            return;
        }
        GameObject selected = eventSystem != null ? eventSystem.currentSelectedGameObject : null;
        if (IsValidPage(currentPage) && pages[currentPage].gameObject.activeInHierarchy)
        {
            history.Push(currentPage, selected);
        }
        ShowPage(pageIndex, null);
    }

    public void GoToPageByName(string pageName)
    {
        GoToPage(PageIndex(pageName));
    }

    /// <summary>Shows a page with nothing behind it (HUD, main page, results).</summary>
    public void ShowRootPage(int pageIndex)
    {
        history.Clear();
        ShowPage(pageIndex, null);
    }

    public int PageIndex(string pageName)
    {
        if (pages == null)
        {
            return -1;
        }
        return pages.FindIndex(page => page != null && page.name == pageName);
    }

    private bool IsValidPage(int pageIndex)
    {
        return pages != null && pageIndex >= 0 && pageIndex < pages.Count && pages[pageIndex] != null;
    }

    private void ShowPage(int pageIndex, GameObject select)
    {
        if (!IsValidPage(pageIndex))
        {
            return;
        }
        SetActiveAllPages(false);
        UIPage page = pages[pageIndex];
        page.gameObject.SetActive(true);
        currentPage = pageIndex;

        IsSelectingProgrammatically = true;
        try
        {
            if (select != null && select.activeInHierarchy && eventSystem != null)
            {
                eventSystem.SetSelectedGameObject(null);
                eventSystem.SetSelectedGameObject(select);
            }
            else
            {
                page.SetSelectedUIToDefault();
            }
        }
        finally
        {
            IsSelectingProgrammatically = false;
        }
    }

    public void SetActiveAllPages(bool activated)
    {
        if (pages == null)
        {
            return;
        }
        foreach (UIPage page in pages)
        {
            if (page != null)
            {
                page.gameObject.SetActive(activated);
            }
        }
    }

    /// <summary>Starts a new run at the first level: score, lives and health start fresh.</summary>
    public void StartNewGame()
    {
        StartLevel(firstLevelScene);
    }

    /// <summary>Starts a fresh run at the named level (Level Select), if that level is open.</summary>
    public void StartLevel(string sceneName)
    {
        if (!IsLevelUnlocked(sceneName))
        {
            Debug.LogWarning("Level " + sceneName + " is locked until the level before it is cleared.");
            return;
        }
        PlayerPrefs.SetInt("score", 0);
        PlayerPrefs.SetInt("lives", 0);
        PlayerPrefs.SetInt("health", 0);
        LoadScene(sceneName);
    }

    /// <summary>Levels open in Build Settings order: each needs the one before it cleared.</summary>
    private static bool IsLevelUnlocked(string sceneName)
    {
        for (int index = 0; index < SceneManager.sceneCountInBuildSettings; index++)
        {
            if (BuildSceneName(index) != sceneName)
            {
                continue;
            }
            int required = LevelFlow.RequiredLevelIndex(index);
            return required < 0 || LevelProgress.IsUnlocked(BuildSceneName(required));
        }
        return true; // not a Build Settings scene; LoadScene reports that itself
    }

    private static string BuildSceneName(int buildIndex)
    {
        return System.IO.Path.GetFileNameWithoutExtension(SceneUtility.GetScenePathByBuildIndex(buildIndex));
    }

    public void RestartLevel()
    {
        LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    /// <summary>The next scene in Build Settings, or the main menu after the last level.</summary>
    public void LoadNextLevel()
    {
        int current = SceneManager.GetActiveScene().buildIndex;
        LoadScene(LevelFlow.NextSceneIndex(current, SceneManager.sceneCountInBuildSettings));
    }

    public void LoadMainMenu()
    {
        LoadScene(LevelFlow.MainMenuIndex);
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private static void LoadScene(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName))
        {
            Debug.LogWarning("UIManager: no scene name given.");
            return;
        }
        Time.timeScale = 1;
        SceneManager.LoadScene(sceneName);
    }

    private static void LoadScene(int buildIndex)
    {
        Time.timeScale = 1;
        SceneManager.LoadScene(buildIndex);
    }
}

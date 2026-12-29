using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenuController : MonoBehaviour
{
    [SerializeField] GameObject exitConfirmation;
    [SerializeField] CanvasGroup menu;
    [SerializeField] Slider musicVolume;
    [SerializeField] TMP_Text percentage;
    MenuAudio audioBus;
    bool leaving;

    void Awake()
    {
        var camera = FindAnyObjectByType<Camera>();
        if (camera)
        {
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
        }
        Time.timeScale = 1;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        audioBus = MenuAudio.GetOrCreate();
        if (exitConfirmation)
        {
            var t = UITheme.Main;
            var root = menu.transform.Find("Background");
            DeckUI.StyleMenu(root);
            exitConfirmation.SetActive(false);
            var dialog = exitConfirmation.transform;
            dialog.GetComponent<Image>().color = UITheme.Alpha(t.background,.85f);
            var panel = dialog.Find("ConfirmationPanel");
            panel.GetComponent<Image>().color = t.surface;
            panel.Find("Rule").gameObject.SetActive(false);
            var question = dialog.Find("ConfirmationTitle").GetComponent<TMP_Text>();
            question.font = t.Heading;
            question.color = t.paper;
            question.fontSize = t.buttonSize;
        }
        if (musicVolume)
        {
            var background = menu.transform.Find("Background");
            foreach (Transform child in background)
                if (child.name != "Cryo bay") child.gameObject.SetActive(false);
            OptionsPanel.Open(background,BackToMainMenu);
        }
        if (menu) menu.alpha = 0;
    }

    void Start()
    {
        if (exitConfirmation) menu.transform.Find("Background/StartButton").GetComponent<Button>().Select();
    }

    void Update()
    {
        if (leaving) return;
        if (menu) menu.alpha = Mathf.MoveTowards(menu.alpha, 1, Mathf.Min(Time.unscaledDeltaTime, .05f) / UITheme.Main.fadeTime);
        if (Keyboard.current?.escapeKey.wasPressedThisFrame != true) return;
        if (!exitConfirmation) BackToMainMenu();
        else if (exitConfirmation.activeSelf) CancelQuit();
        else ShowExitConfirmation();
    }

    public void StartGame()
    {
        if (!leaving) StartCoroutine(Launch());
    }

    IEnumerator Launch()
    {
        leaving = true;
        menu.interactable = false;
        var load = SceneManager.LoadSceneAsync("SampleScene");
        load.allowSceneActivation = false;
        for (float t = 0; t < 1; t += Mathf.Min(Time.unscaledDeltaTime, .05f) / .55f)
        {
            menu.alpha = 1 - t;
            audioBus.FadeOut(1 - t);
            yield return null;
        }
        menu.alpha = 0;
        audioBus.FadeOut(0);
        load.allowSceneActivation = true;
        Destroy(audioBus.gameObject);
    }

    public void OpenSettings() => SceneManager.LoadScene("Settings");
    public void BackToMainMenu()
    {
        PlayerPrefs.Save();
        SceneManager.LoadScene("MainMenu");
    }

    public void QuitGame() => ShowExitConfirmation();
    public void ShowExitConfirmation()
    {
        foreach (var button in exitConfirmation.transform.parent.GetComponentsInChildren<Button>())
            button.interactable = false;
        exitConfirmation.SetActive(true);
        UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(
            exitConfirmation.transform.Find("NoButton").gameObject);
    }
    public void ConfirmQuit() => Application.Quit();
    public void CancelQuit()
    {
        exitConfirmation.SetActive(false);
        foreach (var button in exitConfirmation.transform.parent.GetComponentsInChildren<Button>())
            button.interactable = true;
        exitConfirmation.transform.parent.Find("ExitButton").GetComponent<Button>().Select();
    }
}

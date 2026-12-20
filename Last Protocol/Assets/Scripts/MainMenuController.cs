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
        if (exitConfirmation) exitConfirmation.SetActive(false);
        if (musicVolume)
        {
            musicVolume.SetValueWithoutNotify(audioBus.Volume);
            ShowVolume(audioBus.Volume);
            musicVolume.onValueChanged.AddListener(value =>
            {
                audioBus.SetVolume(value);
                ShowVolume(value);
            });
        }
        if (menu) menu.alpha = 0;
    }

    void ShowVolume(float value) => percentage.text = Mathf.RoundToInt(value * 100) + "%";

    void Update()
    {
        if (leaving) return;
        if (menu) menu.alpha = Mathf.MoveTowards(menu.alpha, 1, Mathf.Min(Time.unscaledDeltaTime, .05f) * 1.25f);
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
        exitConfirmation.SetActive(true);
        UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(
            exitConfirmation.transform.Find("NoButton").gameObject);
    }
    public void ConfirmQuit() => Application.Quit();
    public void CancelQuit() => exitConfirmation.SetActive(false);
}

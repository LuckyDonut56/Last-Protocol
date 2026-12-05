using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuController : MonoBehaviour
{
    public void StartGame()
    {
        SceneManager.LoadScene("SampleScene");
    }

    public void OpenSettings()
    {
        Debug.Log("Settings menu is not implemented yet.");
    }

    public void QuitGame()
    {
        Debug.Log("Exit requested.");
        Application.Quit();
    }
}
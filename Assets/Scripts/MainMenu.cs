
using UnityEngine;

public class MainMenu : MonoBehaviour
{
    public GameObject mainPanel, levelsPanel;

    void Start()
    {
        Time.timeScale = 1;
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
        ShowMain();
    }

    public void Play()
    {
        Debug.Log("PLAY CLICKED");
        GameProgress.LoadLevel(GameProgress.Unlocked);
    }

    public void ShowLevels()
    {
        mainPanel.SetActive(false);
        levelsPanel.SetActive(true);
    }

    public void ShowMain()
    {
        mainPanel.SetActive(true);
        levelsPanel.SetActive(false);
    }

    public void Quit()
{
    Debug.Log("QUIT BUTTON PRESSED");

    #if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
    #else
        Application.Quit();
    #endif
}
}

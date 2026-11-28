using UnityEngine;
using UnityEngine.SceneManagement;

public static class GameProgress
{
    const string Key = "unlockedLevel";
    public static int Unlocked => PlayerPrefs.GetInt(Key, 1);

    public static void CompleteLevel(int level)
    {
        if (level + 1 > Unlocked)
        {
            PlayerPrefs.SetInt(Key, Mathf.Min(level + 1, 10));
            PlayerPrefs.Save();
        }
    }

    public static void LoadLevel(int n)
    {
        Time.timeScale = 1;
        string s = "Level" + n;
        SceneManager.LoadScene(Application.CanStreamedLevelBeLoaded(s) ? s : "MainMenu");
    }
}
using UnityEngine;
using UnityEngine.UI;

public class LevelSelect : MonoBehaviour
{
    public Button[] levelButtons;
    public GameObject[] lockIcons;

    void OnEnable()
    {
        if (levelButtons == null) return;

        for (int i = 0; i < levelButtons.Length; i++)
        {
            if (levelButtons[i] == null) continue;

            int level = i + 1;
            bool unlocked = level <= GameProgress.Unlocked;

            // Always interactable, so locked cards look the same as unlocked ones
            levelButtons[i].interactable = true;

            if (lockIcons != null && i < lockIcons.Length && lockIcons[i] != null)
                lockIcons[i].SetActive(!unlocked);

            levelButtons[i].onClick.RemoveAllListeners();
            levelButtons[i].onClick.AddListener(() =>
            {
                if (level <= GameProgress.Unlocked)
                    GameProgress.LoadLevel(level);
            });
        }
    }
}
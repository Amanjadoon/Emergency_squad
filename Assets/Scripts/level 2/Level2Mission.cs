
using System.Collections;
using UnityEngine.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public partial class Level2Manager : MonoBehaviour
{
    void Tick(int index)
    {
        if (index < 0 || index >= checklistItems.Count) return;

        CheckItem item = checklistItems[index];

        if (item.done) return;

        item.done = true;

        if (item.box != null)
            item.box.color = Green;

        if (item.tick != null)
            item.tick.SetActive(true);

        if (item.label != null)
            item.label.color = Green;

        int completed = 0;

        foreach (CheckItem check in checklistItems)
        {
            if (check.done)
                completed++;
        }

        if (checklistCounter != null)
            checklistCounter.text = completed + " / " + checklistItems.Count;
    }

    void ShowPhone()
    {
        if (phonePanel == null) return;

        if (phonePanel.activeSelf)
        {
            phonePanel.SetActive(false);
            CloseCursor();
            ClearSelection();
            return;
        }

        Open(phonePanel);
        OpenCursor();

        if (phoneStatus != null)
            phoneStatus.text = "Select a contact to call";
    }

    void CallContact(int index)
    {
        if (index < 0 || index >= contactNames.Length) return;

        if (index != 3)
        {
            Wrong("That is not an emergency contact. Select 911 - Emergency Police.");
            phoneStatus.text = "Wrong contact selected!";
            return;
        }

        if (phase < 4)
        {
            Wrong("Complete first aid before calling the police.");
            phoneStatus.text = "Help the injured person first.";
            return;
        }

        phonePanel.SetActive(false);
        CloseCursor();

        if (phase == 4)
        {
            phase = 5;
            Tick(3);

            phoneStatus.text = "Police contacted successfully.";

            Say("Police have been called. Wait for them to arrive.");

            StartCoroutine(PoliceArrivalRoutine());
        }
        else if (phase == 8)
        {
            phase = 9;
            Tick(6);

            Say("The police are on their way to arrest the driver.");

            StartCoroutine(ArrestRoutine());
        }
    }

    IEnumerator PoliceArrivalRoutine()
    {
        yield return new WaitForSeconds(5f);

        if (ended) yield break;

        phase = 6;

        Say("Police have arrived. Go to the driver and question him.");
    }

    void ShowQuestions()
    {
        if (qPanel == null || ended || phase != 6) return;

        Open(qPanel);
        OpenCursor();

        relevantAsked = 0;

        for (int i = 0; i < qButtons.Length; i++)
        {
            int questionIndex = qOrder[i];

            qButtons[i].gameObject.SetActive(true);
            qButtons[i].onClick.RemoveAllListeners();

            qButtons[i].GetComponentInChildren<TextMeshProUGUI>().text =
                qTexts[questionIndex];

            int capturedIndex = questionIndex;

            qButtons[i].onClick.AddListener(
                () => AnswerQuestion(capturedIndex)
            );
        }

        if (qProgress != null)
            qProgress.text = "Ask the driver questions";

        if (qAnswerText != null)
            qAnswerText.text = "";
    }

    void AnswerQuestion(int index)
    {
        if (index < 0 || index >= qTexts.Length) return;
        if (qAsked[index]) return;

        qAsked[index] = true;

        if (qRelevant[index])
        {
            relevantAsked++;

            if (qProgress != null)
                qProgress.text = "Relevant questions: " + relevantAsked + " / 5";
        }
        else
        {
            Wrong("Ask questions related to the accident.");
        }

        if (qAnswerText != null)
        {
            qAnswerText.text =
                "DRIVER: " + qAnswers[index];
        }

        qButtons[index].interactable = false;

        bool allRelevant = true;

        for (int i = 0; i < qRelevant.Length; i++)
        {
            if (qRelevant[i] && !qAsked[i])
            {
                allRelevant = false;
                break;
            }
        }

        if (allRelevant)
        {
            StartCoroutine(FinishQuestionsRoutine());
        }
    }

    IEnumerator FinishQuestionsRoutine()
    {
        yield return new WaitForSeconds(2f);

        if (ended) yield break;

        qPanel.SetActive(false);
        CloseCursor();

        Tick(4);
        phase = 7;

        Say("Questioning completed. Now check the driver's license.");
    }

    void ShowLicense()
    {
        if (licPanel == null || ended || phase != 7) return;

        Open(licPanel);
        OpenCursor();

        if (licHint != null)
            licHint.text = "Inspect the driver's license carefully.";
    }

    void CheckLicense()
    {
        if (phase != 7 || ended) return;

        if (licHint != null)
            licHint.text = "WARNING: This license is FAKE!";

        Tick(5);

        Say("The driver's license is fake! Call 911 to arrest him.");

        licPanel.SetActive(false);
        CloseCursor();

        phase = 8;
    }

    IEnumerator ArrestRoutine()
    {
        yield return new WaitForSeconds(5f);

        if (ended) yield break;

        Win();
    }

    void Win()
    {
        if (ended) return;

        ended = true;

        PlayerPrefs.SetInt(
            "UnlockedLevel",
            Mathf.Max(PlayerPrefs.GetInt("UnlockedLevel", 1), 3)
        );

        PlayerPrefs.Save();

        int stars =
            mistakes <= 1 ? 3 :
            mistakes <= 3 ? 2 : 1;

        ShowEnd(
            "MISSION COMPLETE",
            "Patient saved and the driver arrested!\n" +
            "Mistakes: " + mistakes +
            "     Rating: " + stars + " Stars"
        );
    }

    void Fail(string reason)
    {
        if (ended) return;

        ended = true;

        ShowEnd(
            "MISSION FAILED",
            reason + "\nTry again and save the patient."
        );
    }

    void ShowEnd(string title, string body)
    {
        if (endPanel == null) return;

        endTitle.text = title;
        endBody.text = body;

        Open(endPanel);
        OpenCursor();

        if (endButton != null)
        {
            endButton.onClick.RemoveAllListeners();

            endButton.onClick.AddListener(() =>
            {
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            });
        }
    }
    void ClosePhone()
{
    phonePanel.SetActive(false);
    CloseCursor();
    ClearSelection();
}

void CloseQuestions()
{
    qPanel.SetActive(false);
    CloseCursor();
    ClearSelection();
}

void CloseLicense()
{
    licPanel.SetActive(false);
    CloseCursor();
    ClearSelection();
}
void OnLicenseChoice(bool matches)
{
    if (phase != 7 || ended) return;

    if (matches)
    {
        Wrong("The names do not match! The license is fake.");

        licHint.text = "Incorrect! The license name does not match the driver.";
        return;
    }

    licHint.text = "CORRECT! This is a fake license.";
    CheckLicense();
}
}

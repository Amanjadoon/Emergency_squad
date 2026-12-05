
using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public partial class Level2Manager
{
    // ------------------------------------------------------------ CHECKLIST

    void Tick(int index)
    {
        if (index < 0 || index >= checklistItems.Count) return;

        CheckItem item = checklistItems[index];
        if (item.done) return;

        item.done = true;
        item.box.color = Green;
        item.tick.SetActive(true);
        item.label.color = Green;

        RefreshChecklist();
        StartCoroutine(Pop(item.box.rectTransform));
    }

    IEnumerator Pop(RectTransform r)
    {
        float t = 0f;

        while (t < 0.3f)
        {
            t += Time.unscaledDeltaTime;
            float s = 1f + 0.5f * Mathf.Sin(Mathf.Clamp01(t / 0.3f) * Mathf.PI);
            r.localScale = new Vector3(s, s, 1f);
            yield return null;
        }

        r.localScale = Vector3.one;
    }

    // ------------------------------------------------------------ PHONE

    void ShowPhone()
    {
        if (ended || !missionStarted || calling) return;

        if (phonePanel.activeSelf)
        {
            ClosePhone();
            return;
        }

        if (panelsOpen > 0) return;

        // Phone is available only after the fake license is discovered
        if (phase != 8) return;

        contactOrder = ShuffledOrder(5);

        for (int i = 0; i < 5; i++)
        {
            contactTexts[i].text = contactNames[contactOrder[i]];
            contactBtns[i].interactable = true;
        }

        phoneTask.text = "Task: report the fake license and ask for an arrest";

        phoneStatus.text = "Select a contact to call";

        Open(phonePanel);
        OpenCursor();
    }

    void ClosePhone()
    {
        if (calling || !phonePanel.activeSelf) return;

        phonePanel.SetActive(false);
        CloseCursor();
        ClearSelection();
    }

    void CallContact(int index)
    {
        if (calling || ended) return;

        string n = contactNames[contactOrder[index]];

        if (n != "911 - Emergency Police")
        {
            mistakes++;
            phoneStatus.text = n + ": nobody answers. This is NOT an emergency number!";
            contactBtns[index].interactable = false;
            return;
        }

        if (phase != 8)
        {
            phoneStatus.text = "911: There is nothing to report right now. Follow your checklist.";
            return;
        }

        StartCoroutine(CallRoutine());
    }

    IEnumerator CallRoutine()
    {
        calling = true;

        float t = 0f;

        while (t < 2.4f)
        {
            t += Time.deltaTime;
            int dots = Mathf.FloorToInt(t * 3f) % 4;
            phoneStatus.text = "Calling 911" + new string('.', dots);
            yield return null;
        }

        phoneStatus.text = "911: Units dispatched! Stay near the driver.";

        yield return new WaitForSeconds(1.4f);

        calling = false;
        ClosePhone();
        phoneNeeded = false;

        if (ended) yield break;
        phase = 9;

        StartCoroutine(ArrestFlow());
    }

    IEnumerator ArrestFlow()
    {
        Say("A police unit is arriving to arrest the driver...");

        yield return StartCoroutine(scene.ArrestSequence());

        if (ended) yield break;

        Tick(6);
        Say("The driver has been arrested!");

        yield return new WaitForSeconds(1.8f);

        Win();
    }

    // ------------------------------------------------------------ QUESTIONING

    void ShowQuestions()
    {
        if (ended || phase != 6 || qPanel.activeSelf) return;

        if (relevantAsked == 0 && qAnswerText.text == "")
            qAnswerText.text = "\"What do you want? I did not do anything wrong!\"";

        UpdateQuestionUI();

        Open(qPanel);
        OpenCursor();
    }

    void CloseQuestions()
    {
        if (!qPanel.activeSelf) return;

        qPanel.SetActive(false);
        CloseCursor();
        ClearSelection();
    }

    void UpdateQuestionUI()
    {
        qProgress.text = "Good questions asked: " + Mathf.Min(relevantAsked, 5) + " / 5";

        checkLicBtn.SetActive(relevantAsked >= 5);
    }

void AnswerQuestion(int b)
{
    if (ended || b < 0 || b >= qOrder.Length) return;

    int q = qOrder[b];

    TypeAnswer("\"" + qAnswers[q] + "\"");

    if (!qAsked[q])
    {
        qAsked[q] = true;

        if (qRelevant[q])
        {
            relevantAsked++;
            qImgs[b].color = BtnGood;
        }
        else
        {
            qImgs[b].color = BtnBad;
            Wrong("Stay professional! Ask questions about the accident.");
        }
    }

    if (relevantAsked >= 5)
        Tick(3);

    UpdateQuestionUI();
}

    void TypeAnswer(string s)
    {
        if (typeCo != null)
            StopCoroutine(typeCo);

        typeCo = StartCoroutine(TypeRoutine(s));
    }

    IEnumerator TypeRoutine(string s)
    {
        qAnswerText.text = "";

        for (int i = 1; i <= s.Length; i++)
        {
            qAnswerText.text = s.Substring(0, i);
            yield return new WaitForSecondsRealtime(0.022f);
        }
    }

    void OnCheckLicense()
    {
        if (ended || phase != 6 || relevantAsked < 5) return;

        CloseQuestions();

        Tick(4);
        phase = 7;

        ShowLicense();
    }

    // ------------------------------------------------------------ LICENSE

    void ShowLicense()
    {
        if (ended || phase != 7 || licPanel.activeSelf) return;

        licHint.text = "";

        Open(licPanel);
        OpenCursor();
    }

    void CloseLicense()
    {
        if (!licPanel.activeSelf) return;

        licPanel.SetActive(false);
        CloseCursor();
        ClearSelection();
    }

    void OnLicenseChoice(bool matches)
    {
        if (ended || phase != 7) return;

        if (matches)
        {
            Wrong("Look again! Compare the hair, the beard, the glasses and the name.");

            licHint.text = "Wrong! The photo and the name do not match the driver.";

            return;
        }

        Tick(5);

        phase = 8;
        phoneNeeded = true;

        CloseLicense();

        Say("FAKE LICENSE! Open your PHONE and call 911 to arrest him.");
    }

    // ------------------------------------------------------------ END


void Win()
{
    if (ended) return;

    ended = true;
    SetMoveEnabled(false);

    Level2CompleteUI completeUI =
        FindFirstObjectByType<Level2CompleteUI>();

    if (completeUI == null)
    {
        completeUI = new GameObject("Level2CompleteUI")
            .AddComponent<Level2CompleteUI>();
    }

    completeUI.CompleteLevel();
}

// ------------------------------------------------------------ END

void Fail(string reason)
{
    if (ended) return;

    ended = true;

    ShowEnd(
        "MISSION FAILED",
        reason,
        "Retry",
        () => SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex)
    );
}

void ShowEnd(string title, string body, string buttonLabel, UnityAction action)
{
    tracing = false;

    alertPanel.SetActive(false);
    faPanel.SetActive(false);
    phonePanel.SetActive(false);
    qPanel.SetActive(false);
    licPanel.SetActive(false);
    envelopeButton.SetActive(false);
    phoneButton.SetActive(false);

    bigOpen = false;
    bigPanel.SetActive(false);
    bigCam.enabled = false;

    promptText.text = "";
    objectiveText.text = "";

    panelsOpen = 0;
    SetMoveEnabled(false);

    Cursor.lockState = CursorLockMode.None;
    Cursor.visible = true;

    endTitle.text = title;
    endBody.text = body;

    TextMeshProUGUI lbl = endButton.GetComponentInChildren<TextMeshProUGUI>();

    if (lbl != null)
        lbl.text = buttonLabel;

    endButton.onClick.RemoveAllListeners();
    endButton.onClick.AddListener(action);

    Open(endPanel);
}
}

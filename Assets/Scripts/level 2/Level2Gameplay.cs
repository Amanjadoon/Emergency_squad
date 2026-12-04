using UnityEngine.EventSystems;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public partial class Level2Manager : MonoBehaviour
{
    IEnumerator FirstAidRoutine()
    {
        if (busy || firstAidDone) yield break;

        busy = true;
        phase = 3;

        Say("Stay calm! Check the injured person and provide first aid.");

        yield return new WaitForSeconds(0.5f);
        Open(faPanel);
        OpenCursor();

        stepIndex = 0;
        stepDone = false;

        ShowAidStep();

        while (!firstAidDone && !ended)
            yield return null;

        busy = false;
    }

    void ShowAidStep()
    {
        if (stepIndex >= aidSteps.Length)
        {
            AfterFirstAid();
            return;
        }

        AidStep step = aidSteps[stepIndex];

        faTitle.text = step.title;
        faQuestion.text = step.question;
        faHint.text = step.hint;
        faStep.text = "STEP " + (stepIndex + 1) + " / " + aidSteps.Length;
        faProgress.text = "Complete the correct first-aid action";

        for (int i = 0; i < faButtons.Length; i++)
        {
            int index = i;

            faTexts[i].text = step.options[i];

            faImgs[i].color = Color.white;

            faButtons[i].onClick.RemoveAllListeners();
            faButtons[i].onClick.AddListener(() => SelectAidTool(index));
        }

        toolChosen = false;
        tracing = false;
        traceClosed = false;

        ClearChildren(linksRoot);
        ClearChildren(dotsRoot);

        traceDots.Clear();
        tracePts.Clear();

        blanketBox.SetActive(false);
        bandagePad.SetActive(false);
    }

    void SelectAidTool(int index)
    {
        if (toolChosen || stepIndex >= aidSteps.Length) return;

        AidStep step = aidSteps[stepIndex];

        if (index != step.path)
        {
            Wrong(step.hint);
            faHint.text = step.hint;
            faImgs[index].color = RedBright;
            return;
        }

        toolChosen = true;
        faImgs[index].color = Green;

        faHint.text = step.instruction;
        BuildAidTrace(step.path);

        tracing = true;
        traceClosed = false;
        traceIdx = 0;

        Say("Correct item selected. Follow the glowing dots carefully.");
    }

    void UpdateTrace()
    {
        if (!tracing || tracePts.Count == 0) return;

        Vector2 mouse = Input.mousePosition;

        if (Input.GetMouseButtonDown(0))
        {
            wasDown = true;
            lastMouse = mouse;
        }

        if (Input.GetMouseButtonUp(0))
        {
            wasDown = false;
        }

        if (!wasDown) return;

        Vector2 localPoint;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            diagram,
            mouse,
            null,
            out localPoint
        );

        float distance = Vector2.Distance(localPoint, tracePts[traceIdx]);

        if (distance < 38f)
        {
            traceDots[traceIdx].GetComponent<Image>().color = Green;
            traceIdx++;

            if (traceIdx >= tracePts.Count)
                StepFinished();
        }
    }

    void StepFinished()
    {
        tracing = false;
        traceClosed = true;

        faProgress.text = "ACTION COMPLETED";
        faHint.text = aidSteps[stepIndex].result;

        Say(aidSteps[stepIndex].result);

        StartCoroutine(MoveLinks());
    }

    IEnumerator MoveLinks()
    {
        yield return new WaitForSeconds(1.3f);

        stepIndex++;

        if (stepIndex >= aidSteps.Length)
        {
            AfterFirstAid();
        }
        else
        {
            ShowAidStep();
        }
    }

    void AfterFirstAid()
    {
        firstAidDone = true;
        life = Mathf.Max(life, 65f);

        faPanel.SetActive(false);
        CloseCursor();

        Tick(2);

        phase = 4;

        Say("First aid completed! Now open your phone and call the police.");
        phoneButton.SetActive(true);
    }

    void ClearChildren(Transform parent)
    {
        if (parent == null) return;

        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            Destroy(parent.GetChild(i).gameObject);
        }
    }

    void FreezePlayer(bool freeze)
    {
        if (player == null) return;

        CharacterController controller =
            player.GetComponent<CharacterController>();

        if (controller != null)
            controller.enabled = !freeze;

        Rigidbody rb = player.GetComponent<Rigidbody>();

        if (rb != null)
        {
            rb.isKinematic = freeze;

            if (freeze)
                rb.linearVelocity = Vector3.zero;
        }
    }

    void SetMoveEnabled(bool enabled)
    {
        if (player == null) return;

        MonoBehaviour[] scripts =
            player.GetComponents<MonoBehaviour>();

        foreach (MonoBehaviour script in scripts)
        {
            if (script == null || script == this) continue;

            string n = script.GetType().Name.ToLower();

            if (n.Contains("move") ||
                n.Contains("controller") ||
                n.Contains("player"))
            {
                script.enabled = enabled;
            }
        }

        FreezePlayer(!enabled);
    }

    void OpenCursor()
    {
        prevLock = Cursor.lockState;
        prevVisible = Cursor.visible;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        SetMoveEnabled(false);
    }

    void CloseCursor()
    {
        Cursor.lockState = prevLock;
        Cursor.visible = prevVisible;

        SetMoveEnabled(true);
    }

    void ClearSelection()
    {
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
    }

    void PulseEnvelope()
    {
        if (envelopeButton == null || !envelopeButton.activeSelf)
            return;

        RectTransform rt =
            envelopeButton.GetComponent<RectTransform>();

        float pulse = 1f + Mathf.Sin(Time.unscaledTime * 4f) * 0.07f;

        rt.localScale = Vector3.one * pulse;
    }

    void PulsePhone()
    {
        if (phoneButton == null || !phoneButton.activeSelf)
            return;

        RectTransform rt =
            phoneButton.GetComponent<RectTransform>();

        float pulse = 1f + Mathf.Sin(Time.unscaledTime * 4f) * 0.05f;

        rt.localScale = Vector3.one * pulse;
    }
}

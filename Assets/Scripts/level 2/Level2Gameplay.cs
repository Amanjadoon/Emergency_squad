
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

public partial class Level2Manager
{
    List<MonoBehaviour> frozenScripts = new List<MonoBehaviour>();
    bool ccFrozen;

    // ------------------------------------------------------------ FIRST AID

    IEnumerator FirstAidRoutine()
    {
        if (busy || firstAidDone || ended || player == null) yield break;

        busy = true;
        promptText.text = "";
        objectiveText.text = "";
        SetMoveEnabled(false);

        // Walk to the patient and kneel
        Vector3 startPos = player.position;
        Vector3 kneel = scene.KneelPoint();
        kneel.y = startPos.y;

        Vector3 look = scene.PatientCenter() - kneel;
        look.y = 0f;

        float yaw = look.sqrMagnitude > 0.01f
            ? Quaternion.LookRotation(look).eulerAngles.y
            : player.eulerAngles.y;

        Quaternion r0 = player.rotation;
        Quaternion r1 = Quaternion.Euler(28f, yaw, 0f);
        Vector3 down = Vector3.down * 0.25f;

        float t = 0f;

        while (t < 1f)
        {
            t += Time.deltaTime / 0.9f;
            float e = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));

            player.position = Vector3.Lerp(startPos, kneel, e) + down * e;
            player.rotation = Quaternion.Slerp(r0, r1, e);

            yield return null;
        }

        Vector3 kneelBase = kneel + down;

        scene.ShowFirstAidKit();
        OpenFirstAidPanel();

        for (int s = 0; s < aidSteps.Length; s++)
        {
            if (ended) break;

            stepIndex = s;
            stepDone = false;

            SetupAidStep(s);

            while (!stepDone && !ended)
                yield return null;

            if (ended) break;

            yield return StartCoroutine(StepFinishedRoutine(s));
        }

        if (ended)
        {
            busy = false;
            yield break;
        }

        CloseFirstAidPanel();

        // Stand up
        Quaternion rk = player.rotation;
        Quaternion rs = Quaternion.Euler(0f, yaw, 0f);

        t = 0f;

        while (t < 1f)
        {
            t += Time.deltaTime / 0.6f;
            float e = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));

            player.rotation = Quaternion.Slerp(rk, rs, e);
            player.position = Vector3.Lerp(kneelBase, kneelBase - down, e);

            yield return null;
        }

        busy = false;

        if (panelsOpen == 0)
            SetMoveEnabled(true);

        firstAidDone = true;
        life = Mathf.Max(life, 65f);

        Tick(2);
        phase = 3;

        StartCoroutine(AfterFirstAid());
    }

    IEnumerator AfterFirstAid()
    {
        Say("Patient stabilised! The ambulance will take him to hospital.");

        while (Time.time < ambulanceArriveAt + 0.5f && !ended)
            yield return null;

        if (ended) yield break;

        Say("Paramedics are loading the patient...");

        yield return new WaitForSeconds(2f);

        if (ended) yield break;

        scene.TakePatient();

        phase = 6;
        phoneNeeded = false;

        Say("The patient is safe! Now go to the driver and question him.");
    }

    void OpenFirstAidPanel()
    {
        ClearChildren(keepRoot);
        ClearChildren(linksRoot);
        ClearChildren(dotsRoot);

        traceDots.Clear();
        tracePts.Clear();

        tracing = false;

        bandagePad.SetActive(false);
        blanketBox.SetActive(false);

        Open(faPanel);
        OpenCursor();
    }

    void CloseFirstAidPanel()
    {
        tracing = false;

        if (faPanel.activeSelf)
        {
            faPanel.SetActive(false);
            CloseCursor();
        }

        ClearSelection();
    }

    void SetupAidStep(int s)
    {
        AidStep st = aidSteps[s];

        toolChosen = false;
        tracing = false;
        wasDown = false;

        ClearChildren(dotsRoot);
        ClearChildren(linksRoot);

        traceDots.Clear();
        tracePts.Clear();

        faStep.text = "FIRST AID  -  STEP " + (s + 1) + " OF " + aidSteps.Length;
        faTitle.text = st.title;
        faQuestion.text = st.question;

        faHint.color = SoftText;
        faHint.text = "";

        faProgress.text = "Choose the right item first";

        faOrder = ShuffledOrder(3);

        for (int b = 0; b < 3; b++)
        {
            ClearChildren(faIcons[b]);

            BuildToolIcon(faIcons[b], st.options[faOrder[b]]);

            faTexts[b].text = st.options[faOrder[b]];
            faButtons[b].interactable = true;
            faImgs[b].color = BtnBase;
        }
    }

    void SelectAidTool(int index)
    {
        if (ended || toolChosen || stepDone) return;

        AidStep st = aidSteps[stepIndex];

        if (faOrder[index] != 0)
        {
            Wrong("WRONG! " + st.hint);

            faHint.color = RedBright;
            faHint.text = "WRONG! " + st.hint;

            faImgs[index].color = BtnBad;
            faButtons[index].interactable = false;

            return;
        }

        toolChosen = true;
        faImgs[index].color = BtnGood;

        for (int k = 0; k < 3; k++)
        {
            if (k != index)
                faButtons[k].interactable = false;
        }

        faHint.color = Gold;
        faHint.text = st.instruction;

        BeginTrace(stepIndex);

        Say("Correct item! Follow the glowing dots carefully.");
    }

    // ------------------------------------------------------------ TRACE PATTERNS

    
Vector2[] GetTracePoints(int path)
{
    PatientPanelView view =
        diagram.GetComponentInChildren<PatientPanelView>(true);

    Vector2 chest = view != null && view.tracePositionsReady
        ? view.chestTraceCenter
        : new Vector2(-150, 0);

    Vector2 leg = view != null && view.tracePositionsReady
        ? view.legTraceCenter
        : new Vector2(110, 36);

    Vector2 neck = view != null && view.tracePositionsReady
        ? view.neckTraceCenter
        : new Vector2(-250, 0);

    switch (path)
    {
        // HEARTBEAT: around the actual chest
        case 0:
            return new Vector2[]
            {
                chest + new Vector2(-65, 0),
                chest + new Vector2(-45, 0),
                chest + new Vector2(-25, 0),
                chest + new Vector2(-12, 15),
                chest + new Vector2(0, -15),
                chest + new Vector2(15, 28),
                chest + new Vector2(28, -20),
                chest + new Vector2(40, 0),
                chest + new Vector2(55, 0),
                chest + new Vector2(70, 0)
            };

        // BANDAGE: around the actual leg
        case 1:
            return new Vector2[]
            {
                leg + new Vector2(-30, 0),
                leg + new Vector2(-20, 20),
                leg + new Vector2(0, 28),
                leg + new Vector2(20, 20),
                leg + new Vector2(30, 0),
                leg + new Vector2(20, -20),
                leg + new Vector2(0, -28),
                leg + new Vector2(-20, -20),
                leg + new Vector2(-30, 0)
            };

        // COLLAR: around the actual neck
        case 2:
            return new Vector2[]
            {
                neck + new Vector2(-28, 0),
                neck + new Vector2(-20, 15),
                neck + new Vector2(0, 20),
                neck + new Vector2(20, 15),
                neck + new Vector2(28, 0),
                neck + new Vector2(20, -15),
                neck + new Vector2(0, -20),
                neck + new Vector2(-20, -15),
                neck + new Vector2(-28, 0)
            };

        // BLANKET
        default:
            return new Vector2[]
            {
                new Vector2(-220, 90),
                new Vector2(-150, 90),
                new Vector2(-70, 90),
                new Vector2(70, 90),
                new Vector2(150, 90),
                new Vector2(220, 90),
                new Vector2(220, 35),
                new Vector2(220, -35),
                new Vector2(220, -90),
                new Vector2(150, -90),
                new Vector2(70, -90),
                new Vector2(-70, -90),
                new Vector2(-150, -90),
                new Vector2(-220, -90),
                new Vector2(-220, -35),
                new Vector2(-220, 35),
                new Vector2(-220, 90)
            };
    }
}


    // ------------------------------------------------------------ TRACE SYSTEM


void BeginTrace(int s)
{
    AidStep st = aidSteps[s];

    Vector2[] pts = GetTracePoints(st.path);

    // Move tracing patterns onto the real patient's body
    if (patientView != null && patientView.tracePositionsReady)
    {
        Vector2 target = Vector2.zero;

        bool useRealPosition = true;

        if (st.path == 0)
            target = patientView.chestTraceCenter;
        else if (st.path == 1)
            target = patientView.legTraceCenter;
        else if (st.path == 2)
            target = patientView.neckTraceCenter;
        else
            useRealPosition = false;

        if (useRealPosition && pts.Length > 0)
        {
            float minX = float.MaxValue;
            float maxX = float.MinValue;
            float minY = float.MaxValue;
            float maxY = float.MinValue;

            foreach (Vector2 p in pts)
            {
                minX = Mathf.Min(minX, p.x);
                maxX = Mathf.Max(maxX, p.x);
                minY = Mathf.Min(minY, p.y);
                maxY = Mathf.Max(maxY, p.y);
            }

            Vector2 oldCenter = new Vector2(
                (minX + maxX) * 0.5f,
                (minY + maxY) * 0.5f
            );

            Vector2 offset = target - oldCenter;

            for (int i = 0; i < pts.Length; i++)
                pts[i] += offset;
        }
    }

    ClearChildren(dotsRoot);
    ClearChildren(linksRoot);

    traceDots.Clear();
    tracePts.Clear();

    traceCol = st.col;

    for (int i = 0; i < pts.Length; i++)
    {
        tracePts.Add(pts[i]);

        RectTransform dot = MakeRect(
            "TraceDot" + i,
            dotsRoot,
            CENTER,
            pts[i],
            new Vector2(24, 24)
        );

        Image img = dot.gameObject.AddComponent<Image>();

        img.sprite = circleSprite;
        img.color = new Color(1f, 1f, 1f, 0.5f);
        img.raycastTarget = false;

        CreateText(
            "N",
            dot,
            (i + 1).ToString(),
            14,
            Navy,
            CENTER,
            Vector2.zero,
            new Vector2(24, 24),
            FontStyles.Bold,
            0f,
            TextAlignmentOptions.Center
        );

        traceDots.Add(dot);
    }

    traceIdx = 0;
    tracing = true;
    wasDown = false;

    traceDots[0].GetComponent<Image>().color = Gold;

    faProgress.text = "TRACE  0 / " + traceDots.Count;
}


    void UpdateTrace()
    {
        if (!tracing || traceIdx >= traceDots.Count) return;

        float pulse = 1f + 0.18f * Mathf.Sin(Time.unscaledTime * 8f);

        traceDots[traceIdx].localScale = new Vector3(pulse, pulse, 1f);

        if (!MouseHeld())
        {
            wasDown = false;
            return;
        }

        Vector2 mouse = MousePos();

        if (!wasDown)
        {
            wasDown = true;
            lastMouse = mouse;
        }

        // Sample along mouse movement
        for (int k = 1; k <= 5 && traceIdx < traceDots.Count; k++)
        {
            Vector2 sample = Vector2.Lerp(lastMouse, mouse, k / 5f);

            Vector2 local;

            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                diagram,
                sample,
                null,
                out local
            );

            while (
                traceIdx < traceDots.Count &&
                Vector2.Distance(local, tracePts[traceIdx]) <= 34f
            )
            {
                CompleteDot(traceIdx);
                traceIdx++;
            }
        }

        lastMouse = mouse;

        if (traceIdx >= traceDots.Count)
        {
            tracing = false;
            stepDone = true;
        }
    }

    void CompleteDot(int i)
    {
        traceDots[i].GetComponent<Image>().color = traceCol;
        traceDots[i].localScale = Vector3.one;

        if (i > 0)
            MakeLink(tracePts[i - 1], tracePts[i]);

        if (i + 1 < traceDots.Count)
            traceDots[i + 1].GetComponent<Image>().color = Gold;

        faProgress.text = "TRACE  " + (i + 1) + " / " + traceDots.Count;
    }

    void MakeLink(Vector2 a, Vector2 b)
    {
        RectTransform r = MakeRect(
            "Link",
            linksRoot,
            CENTER,
            (a + b) * 0.5f,
            new Vector2(Vector2.Distance(a, b) + 10f, 14f)
        );

        Image im = r.gameObject.AddComponent<Image>();

        im.color = traceCol;
        im.raycastTarget = false;

        r.localRotation = Quaternion.Euler(
            0,
            0,
            Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg
        );
    }

    // ------------------------------------------------------------ STEP FINISHED

    IEnumerator StepFinishedRoutine(int s)
    {
        AidStep st = aidSteps[s];

        faHint.color = Green;
        faHint.text = "PERFECT!  " + st.result;

        faProgress.text = "DONE!";

        Say(st.result);

        yield return new WaitForSeconds(0.5f);

        // Remove all temporary tracing dots and lines
        ClearChildren(dotsRoot);
        ClearChildren(linksRoot);

        traceDots.Clear();
        tracePts.Clear();

        tracing = false;

        // Show only the actual treatment object
        switch (st.effect)
        {
            case 1:
                bandagePad.SetActive(true);
                scene.ShowBandage();
                break;

     case 2:
    scene.ShowCollar();
    collarOnPatient.SetActive(true);
    break;

            case 3:
                blanketBox.SetActive(true);
                scene.ShowBlanket();
                break;

            default:
                break;
        }

        yield return new WaitForSeconds(0.9f);
    }

    void MoveLinksToKeep()
    {
        for (int i = linksRoot.childCount - 1; i >= 0; i--)
            linksRoot.GetChild(i).SetParent(keepRoot, false);
    }

    void ClearChildren(Transform parent)
    {
        if (parent == null) return;

        for (int i = parent.childCount - 1; i >= 0; i--)
            Destroy(parent.GetChild(i).gameObject);
    }

    // ------------------------------------------------------------ MOVEMENT + CURSOR

    void SetMoveEnabled(bool on)
    {
        if (player == null) return;

        if (!on)
        {
            foreach (MonoBehaviour m in player.GetComponents<MonoBehaviour>())
            {
                if (m == null || m == this || !m.enabled)
                    continue;

                string n = m.GetType().Name.ToLower();

                if (
                    n.Contains("move") ||
                    n.Contains("controller") ||
                    n.Contains("player")
                )
                {
                    m.enabled = false;
                    frozenScripts.Add(m);
                }
            }

            CharacterController ccOff = player.GetComponent<CharacterController>();

            if (ccOff != null && ccOff.enabled)
            {
                ccOff.enabled = false;
                ccFrozen = true;
            }
        }
        else
        {
            foreach (MonoBehaviour m in frozenScripts)
                if (m != null)
                    m.enabled = true;

            frozenScripts.Clear();

            if (ccFrozen)
            {
                CharacterController ccOn = player.GetComponent<CharacterController>();

                if (ccOn != null)
                    ccOn.enabled = true;

                ccFrozen = false;
            }
        }
    }

    void OpenCursor()
    {
        if (panelsOpen == 0)
        {
            prevLock = Cursor.lockState;
            prevVisible = Cursor.visible;
        }

        panelsOpen++;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        SetMoveEnabled(false);
    }

    void CloseCursor()
    {
        panelsOpen = Mathf.Max(0, panelsOpen - 1);

        if (panelsOpen > 0)
            return;

        Cursor.lockState = prevLock;
        Cursor.visible = prevVisible;

        if (!busy && !ended)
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

        RectTransform rt = envelopeButton.GetComponent<RectTransform>();

        float pulse = 1f + Mathf.Sin(Time.unscaledTime * 4f) * 0.07f;

        rt.localScale = Vector3.one * pulse;
    }

    void PulsePhone()
    {
        if (phoneButton == null)
            return;

        RectTransform rt = phoneButton.GetComponent<RectTransform>();

        float pulse = phoneNeeded
            ? 1f + Mathf.Sin(Time.unscaledTime * 6f) * 0.1f
            : 1f;

        rt.localScale = Vector3.one * pulse;

        if (phoneBadge != null)
            phoneBadge.SetActive(phoneNeeded);
    }
}

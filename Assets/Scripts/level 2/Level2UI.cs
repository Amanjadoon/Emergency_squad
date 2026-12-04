
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

public partial class Level2Manager
{
    void RefreshChecklist()
    {
        int count = 0;
        foreach (var it in checklistItems)
            if (it.done) count++;

        checklistCounter.text = count + " / " + checklistItems.Count;
        checklistCounter.color = (count == checklistItems.Count) ? Green : Gold;
    }

    void UpdateBars()
    {
        shownLife = Mathf.MoveTowards(shownLife, life, 80f * Time.deltaTime);
        patientFill.anchorMax = new Vector2(Mathf.Clamp01(shownLife / 100f), 1f);
        patientFillImg.color = life > 50f ? Green : (life > 25f ? new Color(1f, 0.6f, 0.1f) : Red);
        patientText.text = "PATIENT CONDITION  " + Mathf.CeilToInt(life) + "%" + (firstAidDone ? "  (STABLE)" : "");
    }

    // MAPS

    void ToggleBigMap()
    {
        bigOpen = !bigOpen;
        if (bigOpen) Open(bigPanel);
        else bigPanel.SetActive(false);
        bigCam.enabled = bigOpen;
    }

    Transform CurrentTarget()
    {
        if (!missionStarted || player == null) return null;
        return phase <= 3 ? injured : driver;
    }

    Vector2 MapPos(Vector3 world, Vector3 center, float ortho, float size)
    {
        Vector2 off = new Vector2(world.x - center.x, world.z - center.z) * (size / (ortho * 2f));
        float limit = size * 0.5f - 14f;
        float m = Mathf.Max(Mathf.Abs(off.x), Mathf.Abs(off.y));
        if (m > limit) off *= limit / m;
        return off;
    }

    void UpdateMaps()
    {
        if (player == null || miniCam == null) return;

        Vector3 pp = player.position;
        float yawRot = 180f - player.eulerAngles.y;

        miniCam.transform.position = new Vector3(pp.x, pp.y + 100f, pp.z);
        miniPlayerIcon.localRotation = Quaternion.Euler(0, 0, yawRot);

        Transform tgt = CurrentTarget();
        bool has = tgt != null && tgt.gameObject.activeInHierarchy;

        miniTargetIcon.gameObject.SetActive(has);
        if (has)
            miniTargetIcon.anchoredPosition = MapPos(tgt.position, pp, miniOrtho, miniSize);

        if (!bigOpen) return;

        Vector3 center = pp;
        float ortho = 60f;

        if (has)
        {
            center = (pp + tgt.position) * 0.5f;
            ortho = Mathf.Max(45f, Flat(pp, tgt.position) * 0.75f + 25f);
        }

        bigCam.orthographicSize = ortho;
        bigCam.transform.position = new Vector3(center.x, center.y + 100f, center.z);

        Vector2 pPos = MapPos(pp, center, ortho, bigSize);
        bigPlayerIcon.anchoredPosition = pPos;
        bigPlayerIcon.localRotation = Quaternion.Euler(0, 0, yawRot);
        bigPlayerLabel.rectTransform.anchoredPosition = pPos + new Vector2(0, 38);

        bigTargetIcon.gameObject.SetActive(has);
        bigTargetLabel.gameObject.SetActive(has);

        if (has)
        {
            Vector2 tPos = MapPos(tgt.position, center, ortho, bigSize);
            bigTargetIcon.anchoredPosition = tPos;
            bigTargetLabel.rectTransform.anchoredPosition = tPos + new Vector2(0, 36);
        }
    }

    // UI BUILDING

    void BuildUI()
    {
        Vector2 TL = new Vector2(0, 1);
        Vector2 TC = new Vector2(0.5f, 1);
        Vector2 TR = new Vector2(1, 1);
        Vector2 BC = new Vector2(0.5f, 0);

        // Checklist
        float rowH = 40f, width = 440f, height = 95f + rowH * labels.Length;

        GameObject root = new GameObject("ChecklistPanel", typeof(RectTransform), typeof(Image));
        root.transform.SetParent(canvasT, false);

        RectTransform rt = root.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
rt.pivot = new Vector2(0f, 1f);
rt.sizeDelta = new Vector2(width, height);
rt.anchoredPosition = new Vector2(20, -10);

        Image outer = root.GetComponent<Image>();
        outer.sprite = GetRounded(24);
        outer.type = Image.Type.Sliced;
        outer.color = Red;
        outer.raycastTarget = false;

        GameObject inner = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        inner.transform.SetParent(root.transform, false);

        RectTransform irt = inner.GetComponent<RectTransform>();
        irt.anchorMin = Vector2.zero;
        irt.anchorMax = Vector2.one;
        irt.offsetMin = new Vector2(3, 3);
        irt.offsetMax = new Vector2(-3, -3);

        Image fill = inner.GetComponent<Image>();
        fill.sprite = GetRounded(21);
        fill.type = Image.Type.Sliced;
        fill.color = new Color(Navy.r, Navy.g, Navy.b, 0.94f);
        fill.raycastTarget = false;

        Transform c = inner.transform;
        float top = height / 2f;

        CreateText("Header", c, "MISSIONS", 25, Color.white, CENTER,
            new Vector2(-width / 2f + 140, top - 34), new Vector2(260, 44),
            FontStyles.Bold, 5f, TextAlignmentOptions.Left);

        checklistCounter = CreateText("Counter", c, "0 / 0", 26, Gold, CENTER,
            new Vector2(width / 2f - 100, top - 34), new Vector2(140, 44),
            FontStyles.Bold, 2f, TextAlignmentOptions.Right);

        CreateRounded("Divider", c, new Vector2(0, top - 68),
            new Vector2(width - 60, 3), Red, 1);

        for (int i = 0; i < labels.Length; i++)
        {
            float y = top - 100f - i * rowH;
            CheckItem it = new CheckItem();

            it.box = CreateRounded("Box" + i, c,
                new Vector2(-width / 2f + 46, y),
                new Vector2(30, 30),
                new Color(0.55f, 0.62f, 0.78f, 1f), 9);

            CreateRounded("BoxInner" + i, it.box.transform,
                Vector2.zero, new Vector2(24, 24), NavyLight, 7);

            it.tick = new GameObject("Tick" + i, typeof(RectTransform));
            it.tick.transform.SetParent(it.box.transform, false);

            RectTransform trt = it.tick.GetComponent<RectTransform>();
            trt.anchorMin = trt.anchorMax = CENTER;
            trt.sizeDelta = Vector2.zero;
            trt.anchoredPosition = Vector2.zero;

            CreateRounded("TickBg", it.tick.transform,
                Vector2.zero, new Vector2(24, 24), Green, 7);

            Image s = CreateRounded("TickShort", it.tick.transform,
                new Vector2(-5, -2), new Vector2(12, 5), Color.white, 2);
            s.rectTransform.localRotation = Quaternion.Euler(0, 0, -45);

            Image l = CreateRounded("TickLong", it.tick.transform,
                new Vector2(4, 2), new Vector2(22, 5), Color.white, 2);
            l.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);

            it.tick.SetActive(false);

            it.label = CreateText("Label" + i, c, labels[i], 20,
                Color.white, CENTER, new Vector2(16, y),
                new Vector2(width - 120, 40),
                FontStyles.Normal, 0f, TextAlignmentOptions.MidlineLeft);

            checklistItems.Add(it);
        }

        RefreshChecklist();

        // Patient condition and objective
RectTransform pg = MakeRect("PatientGroup", canvasT,
    new Vector2(0.5f, 1f), new Vector2(0, -20),
    new Vector2(720, 140));

patientGroup = pg.gameObject;

patientText = CreateText("PText", pg, "PATIENT CONDITION  100%",
    24, Color.white, TC, new Vector2(0, 10),
    new Vector2(580, 35), FontStyles.Bold, 0f,
    TextAlignmentOptions.Center);

MakeBar(pg, "PBar", TC, new Vector2(0, -30),
    new Vector2(500, 24), Green, out patientFill);

patientFillImg = patientFill.GetComponent<Image>();

objectiveText = CreateText("Objective", pg, "", 22, Gold,
    TC, new Vector2(0, -65), new Vector2(620, 40),
    FontStyles.Bold, 0f, TextAlignmentOptions.Center);

patientGroup.SetActive(false);

        // Messages
        messageText = CreateText("Message", canvasT, "", 30, Gold,
            BC, new Vector2(0, 60), new Vector2(1200, 80),
            FontStyles.Bold, 0f, TextAlignmentOptions.Center);

        promptText = CreateText("Prompt", canvasT, "", 32, Color.white,
            BC, new Vector2(0, 150), new Vector2(1000, 60),
            FontStyles.Bold, 0f, TextAlignmentOptions.Center);

        // Envelope button
        envelopeButton = CreateCard("EnvelopeButton", canvasT,
            new Vector2(110, 80), Red,
            new Color(0.96f, 0.93f, 0.86f, 1f), 16,
            out Transform envContent, 4f);

        RectTransform envRT = envelopeButton.GetComponent<RectTransform>();
        envRT.anchorMin = envRT.anchorMax = TR;
        envRT.pivot = CENTER;
        envRT.anchoredPosition = new Vector2(-85, -65);

        Image left = CreateRounded("FlapL", envContent,
            new Vector2(-15, 8), new Vector2(56, 5),
            new Color(0.55f, 0.08f, 0.08f, 1f), 2);
        left.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -28f);

        Image right = CreateRounded("FlapR", envContent,
            new Vector2(15, 8), new Vector2(56, 5),
            new Color(0.55f, 0.08f, 0.08f, 1f), 2);
        right.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 28f);

        CreateRounded("Dot", envelopeButton.transform,
            new Vector2(50, 32), new Vector2(26, 26), RedBright, 13);

        Button eb = envelopeButton.AddComponent<Button>();
        eb.targetGraphic = envelopeButton.GetComponent<Image>();

        ColorBlock ecb = eb.colors;
        ecb.normalColor = Color.white;
        ecb.highlightedColor = new Color(1f, 0.85f, 0.85f, 1f);
        ecb.pressedColor = new Color(0.75f, 0.75f, 0.75f, 1f);
        ecb.fadeDuration = 0.1f;
        eb.colors = ecb;
        eb.onClick.AddListener(ShowAlert);

        envelopeButton.SetActive(false);

        // Phone button
        phoneButton = MakeRect("PhoneButton", canvasT, TR,
            new Vector2(-220, -25), new Vector2(60, 100)).gameObject;

        Image pbody = phoneButton.AddComponent<Image>();
        pbody.color = NavyLight;

        RectTransform scr = MakeRect("Screen", phoneButton.transform,
            CENTER, new Vector2(0, 4), new Vector2(48, 74));

        Image si = scr.gameObject.AddComponent<Image>();
        si.color = new Color(0.15f, 0.5f, 0.95f);
        si.raycastTarget = false;

        CreateText("T", scr, "911", 22, Color.white, CENTER,
            Vector2.zero, new Vector2(48, 40), FontStyles.Bold, 0f,
            TextAlignmentOptions.Center);

        Image pb = CreateRounded("PBadge", phoneButton.transform,
            new Vector2(26, 46), new Vector2(30, 30), RedBright, 15);

        CreateText("BT", pb.transform, "!", 22, Color.white, CENTER,
            Vector2.zero, new Vector2(30, 30), FontStyles.Bold, 0f,
            TextAlignmentOptions.Center);

        phoneBadge = pb.gameObject;

        Button phb = phoneButton.AddComponent<Button>();
        phb.targetGraphic = pbody;
        phb.onClick.AddListener(ShowPhone);
        phoneButton.SetActive(false);

        // Alert panel
        

Transform aContent;

alertPanel = CreateCard("AlertPanel", canvasT,
    new Vector2(960, 760), Red, Navy, 30, out aContent);

// Emergency badge
Image badge = CreateRounded("AlertBadge", aContent,
    new Vector2(0, 305), new Vector2(300, 46),
    new Color(0.55f, 0.08f, 0.08f, 1f), 23);

CreateText("BadgeText", badge.transform,
    "EMERGENCY CALL", 21, Color.white,
    CENTER, Vector2.zero, new Vector2(280, 42),
    FontStyles.Bold, 2f, TextAlignmentOptions.Center);

// Title
CreateText("ATitle", aContent, "EMERGENCY ALERT", 48, Red,
    CENTER, new Vector2(0, 235), new Vector2(850, 65),
    FontStyles.Bold, 2f, TextAlignmentOptions.Center);

// Divider
CreateRounded("AlertDivider", aContent,
    new Vector2(0, 190), new Vector2(150, 5), Red, 2);

// Location
CreateText("AWhere", aContent,
    "ROAD ACCIDENT - MAIN ROAD CROSSING",
    24, Gold, CENTER, new Vector2(0, 145),
    new Vector2(860, 40), FontStyles.Bold, 0f,
    TextAlignmentOptions.Center);

// Distance
alertDist = CreateText("ADist", aContent, "", 23,
    new Color(0.6f, 0.85f, 1f), CENTER,
    new Vector2(0, 100), new Vector2(860, 35),
    FontStyles.Normal, 0f, TextAlignmentOptions.Center);

// Description
CreateText("ABody", aContent,
    "A speeding car has hit a pedestrian.\n" +
    "The injured person is losing blood fast.\n" +
    "Every second counts!",
    26, SoftText, CENTER, new Vector2(0, 5),
    new Vector2(820, 120), FontStyles.Normal, 0f,
    TextAlignmentOptions.Center);

// Question
CreateText("AAsk", aContent,
    "WHO DO YOU CALL FIRST?", 30,
    Color.white, CENTER, new Vector2(0, -105),
    new Vector2(820, 50), FontStyles.Bold, 1f,
    TextAlignmentOptions.Center);

// Department buttons
Vector2 bs = new Vector2(350, 72);

CreateButton("AmbBtn", aContent, "Ambulance", CENTER,
    new Vector2(-190, -195), bs,
    () => OnDepartment("Ambulance"));

CreateButton("PolBtn", aContent, "Police", CENTER,
    new Vector2(190, -195), bs,
    () => OnDepartment("Police"));

CreateButton("FireBtn", aContent, "Fire Brigade", CENTER,
    new Vector2(-190, -285), bs,
    () => OnDepartment("Fire Brigade"));

CreateButton("ResBtn", aContent, "Rescue Team", CENTER,
    new Vector2(190, -285), bs,
    () => OnDepartment("Rescue Team"));

// Warning
alertWarn = CreateText("AWarn", aContent, "",
    21, RedBright, CENTER,
    new Vector2(0, -355), new Vector2(850, 45),
    FontStyles.Bold, 0f, TextAlignmentOptions.Center);

// Close button
CreateCloseButton(aContent, CloseAlert);

alertPanel.SetActive(false);

        // First aid panel
        Transform fContent;
        faPanel = CreateCard("FirstAidPanel", canvasT,
            new Vector2(1200, 700), Red, Navy, 30, out fContent);

        faStep = CreateText("FAStepVal", fContent, "", 24, Gold,
            CENTER, new Vector2(0, 300), new Vector2(700, 34),
            FontStyles.Bold, 0f, TextAlignmentOptions.Center);

        faTitle = CreateText("FATitle", fContent, "", 40, Red,
            CENTER, new Vector2(0, 250), new Vector2(800, 60),
            FontStyles.Bold, 0f, TextAlignmentOptions.Center);

        faQuestion = CreateText("FAQuestion", fContent, "", 26,
            SoftText, CENTER, new Vector2(-400, 150),
            new Vector2(400, 150), FontStyles.Normal, 0f,
            TextAlignmentOptions.Center);

        CreateText("FAChoose", fContent, "CHOOSE THE RIGHT ITEM",
            20, Gold, CENTER, new Vector2(-400, 50),
            new Vector2(400, 30), FontStyles.Bold, 0f,
            TextAlignmentOptions.Center);

        for (int b = 0; b < 3; b++)
        {
            int idx = b;

            faButtons[b] = MakeToolCard(fContent, "Tool" + b,
    new Vector2(-400, -5 - b * 95),
    new Vector2(380, 82),
    out faTexts[b], out faImgs[b], out faIcons[b]);

            faButtons[b].onClick.AddListener(() => SelectAidTool(idx));
        }

        faHint = CreateText("FAHint", fContent, "", 22, SoftText,
    CENTER, new Vector2(-400, -300),
    new Vector2(400, 90), FontStyles.Italic, 0f,
    TextAlignmentOptions.Center);

faProgress = CreateText("FAProgress", fContent, "", 24,
    Gold, CENTER, new Vector2(200, -300),
    new Vector2(700, 34), FontStyles.Bold, 0f,
    TextAlignmentOptions.Center);

        BuildDiagram(fContent);
        faPanel.SetActive(false);

        // Phone panel
        Transform phContent;
        phonePanel = CreateCard("PhonePanel", canvasT,
            new Vector2(440, 750),
            new Color(0.6f, 0.62f, 0.68f, 1f),
            Navy, 30, out phContent);

        CreateText("PhTime", phContent, "9:41", 22, Color.white,
            CENTER, new Vector2(0, 330), new Vector2(200, 30),
            FontStyles.Bold, 0f, TextAlignmentOptions.Center);

        CreateText("PhTitle", phContent, "CONTACTS", 36, Gold,
            CENTER, new Vector2(0, 275), new Vector2(400, 50),
            FontStyles.Bold, 0f, TextAlignmentOptions.Center);

        phoneTask = CreateText("PhTask", phContent, "", 22,
            new Color(0.6f, 0.85f, 1f), CENTER,
            new Vector2(0, 215), new Vector2(400, 60),
            FontStyles.Normal, 0f, TextAlignmentOptions.Center);

        for (int i = 0; i < 5; i++)
        {
            int idx = i;

            contactBtns[i] = CreateButton("Contact" + i,
                phContent, "", CENTER,
                new Vector2(0, 120 - i * 85),
                new Vector2(380, 70), () => CallContact(idx));

            contactTexts[i] = contactBtns[i].GetComponentInChildren<TextMeshProUGUI>();
        }

        phoneStatus = CreateText("PhStatus", phContent, "", 24,
            Gold, CENTER, new Vector2(0, -270),
            new Vector2(400, 70), FontStyles.Bold, 0f,
            TextAlignmentOptions.Center);

        CreateButton("Hang", phContent, "CLOSE", CENTER,
            new Vector2(0, -330), new Vector2(280, 50), ClosePhone);

        CreateCloseButton(phContent, ClosePhone);
        phonePanel.SetActive(false);

        // Questioning panel
        Transform qContent;
        qPanel = CreateCard("QuestionPanel", canvasT,
            new Vector2(1100, 700), Red, Navy, 30, out qContent);

        CreateText("QTitle", qContent, "QUESTION THE DRIVER", 40,
            Red, CENTER, new Vector2(0, 290),
            new Vector2(800, 60), FontStyles.Bold, 0f,
            TextAlignmentOptions.Center);

        CreateText("QHead", qContent, "ASK A QUESTION", 22,
            Gold, CENTER, new Vector2(-300, 230),
            new Vector2(500, 30), FontStyles.Bold, 0f,
            TextAlignmentOptions.Center);

        for (int i = 0; i < 7; i++)
        {
            int idx = i;

            qButtons[i] = CreateButton("Q" + i, qContent,
                qTexts[qOrder[i]], CENTER,
                new Vector2(-300, 170 - i * 68),
                new Vector2(520, 60), () => AnswerQuestion(idx));

            qImgs[i] = qButtons[i].GetComponent<Image>();
        }

        CreateText("QDriverLabel", qContent, "THE DRIVER", 22,
            Gold, CENTER, new Vector2(320, 250),
            new Vector2(300, 30), FontStyles.Bold, 0f,
            TextAlignmentOptions.Center);

        BuildFace(qContent, new Vector2(320, 120), 220f,
            new Color(0.95f, 0.78f, 0.65f),
            new Color(0.08f, 0.06f, 0.05f), 1.05f,
            false, false, new Color(0.2f, 0.35f, 0.65f),
            new Color(0.85f, 0.9f, 0.95f));

        RectTransform bubble = MakeRect("Bubble", qContent,
            CENTER, new Vector2(320, -100), new Vector2(480, 220));

        bubble.gameObject.AddComponent<Image>().color = new Color(0.97f, 0.95f, 0.86f);

        qAnswerText = CreateText("Answer", bubble, "", 26,
            new Color(0.1f, 0.12f, 0.25f), CENTER,
            Vector2.zero, new Vector2(440, 190),
            FontStyles.Normal, 0f, TextAlignmentOptions.Center);

        qProgress = CreateText("QProgress", qContent, "", 24,
            Color.white, CENTER, new Vector2(-300, -280),
            new Vector2(520, 36), FontStyles.Bold, 0f,
            TextAlignmentOptions.Center);

        Button chk = CreateButton("CheckLic", qContent,
            "CHECK HIS LICENSE", CENTER,
            new Vector2(320, -280), new Vector2(460, 65),
            CheckLicense);

        checkLicBtn = chk.gameObject;
        checkLicBtn.SetActive(false);

        CreateCloseButton(qContent, CloseQuestions);
        qPanel.SetActive(false);

        // License panel
        Transform lContent;
        licPanel = CreateCard("LicensePanel", canvasT,
            new Vector2(1000, 620), Red, Navy, 30, out lContent);

        CreateText("LTitle", lContent, "LICENSE CHECK", 42,
            Red, CENTER, new Vector2(0, 260),
            new Vector2(800, 60), FontStyles.Bold, 0f,
            TextAlignmentOptions.Center);

        RectTransform card = MakeRect("Card", lContent,
            CENTER, new Vector2(-240, 70), new Vector2(520, 310));

        card.gameObject.AddComponent<Image>().color = new Color(0.96f, 0.93f, 0.82f);

        RectTransform head = MakeRect("Head", card, CENTER,
            new Vector2(0, 130), new Vector2(520, 46));

        head.gameObject.AddComponent<Image>().color = new Color(0.1f, 0.25f, 0.6f);

        CreateText("HT", head, "DRIVING LICENSE", 26,
            Color.white, CENTER, Vector2.zero,
            new Vector2(520, 46), FontStyles.Bold, 0f,
            TextAlignmentOptions.Center);

        BuildFace(card, new Vector2(-160, -10), 180f,
            new Color(0.78f, 0.6f, 0.45f),
            new Color(0.65f, 0.65f, 0.68f), 0.78f,
            true, true, new Color(0.4f, 0.35f, 0.3f),
            new Color(0.7f, 0.8f, 0.9f));

        Color ink = new Color(0.1f, 0.1f, 0.2f);

        string[] lines =
        {
            "NAME:  ADNAN QURESHI",
            "DOB:  03 NOV 1978",
            "LIC NO:  LHR-48291-77",
            "EXPIRY:  14 AUG 2029",
            "CLASS:  LTV"
        };

        for (int i = 0; i < lines.Length; i++)
        {
            CreateText("L" + i, card, lines[i], 20, ink,
                CENTER, new Vector2(90, 55 - i * 40),
                new Vector2(310, 36), FontStyles.Normal, 0f,
                TextAlignmentOptions.MidlineLeft);
        }

        CreateText("LDriverLabel", lContent,
            "THE DRIVER (in front of you)", 22, Gold,
            CENTER, new Vector2(310, 245), new Vector2(360, 30),
            FontStyles.Bold, 0f, TextAlignmentOptions.Center);

        RectTransform frame = MakeRect("DriverFrame", lContent,
            CENTER, new Vector2(310, 115), new Vector2(230, 230));

        frame.gameObject.AddComponent<Image>().color = Red;

        BuildFace(lContent, new Vector2(310, 115), 220f,
            new Color(0.95f, 0.78f, 0.65f),
            new Color(0.08f, 0.06f, 0.05f), 1.05f,
            false, false, new Color(0.2f, 0.35f, 0.65f),
            new Color(0.85f, 0.9f, 0.95f));

        CreateText("LSays", lContent,
            "He told you his name is \"Bilal Ahmed\".", 22,
            new Color(0.6f, 0.85f, 1f), CENTER,
            new Vector2(310, -20), new Vector2(360, 70),
            FontStyles.Normal, 0f, TextAlignmentOptions.Center);

        CreateText("LAsk", lContent,
            "Does the photo on the license match the driver?", 28,
            Color.white, CENTER, new Vector2(0, -120),
            new Vector2(900, 50), FontStyles.Bold, 0f,
            TextAlignmentOptions.Center);

        CreateButton("LYes", lContent, "YES - it matches",
            CENTER, new Vector2(-240, -190),
            new Vector2(440, 70), () => OnLicenseChoice(true));

        CreateButton("LNo", lContent, "NO - it is a FAKE license!",
            CENTER, new Vector2(240, -190),
            new Vector2(440, 70), () => OnLicenseChoice(false));

        licHint = CreateText("LHint", lContent, "", 24,
            RedBright, CENTER, new Vector2(0, -260),
            new Vector2(900, 60), FontStyles.Bold, 0f,
            TextAlignmentOptions.Center);

        CreateCloseButton(lContent, CloseLicense);
        licPanel.SetActive(false);

        // End panel
        Transform eContent;
        endPanel = CreateCard("EndPanel", canvasT,
            new Vector2(780, 440), Red, Navy, 30, out eContent);

        endTitle = CreateText("EndTitle", eContent, "", 54,
            Color.white, CENTER, new Vector2(0, 120),
            new Vector2(700, 90), FontStyles.Bold, 0f,
            TextAlignmentOptions.Center);

        endBody = CreateText("EndBody", eContent, "", 28,
            SoftText, CENTER, new Vector2(0, 0),
            new Vector2(700, 160), FontStyles.Normal, 0f,
            TextAlignmentOptions.Center);

        endButton = CreateButton("EndButton", eContent, "OK",
            CENTER, new Vector2(0, -140),
            new Vector2(360, 80), () => { });

        CreateCloseButton(eContent, () => { endPanel.SetActive(false); });
        endPanel.SetActive(false);

        // Cinematic bars
        barTop = MakeStretchBar("BarTop", true);
        barBottom = MakeStretchBar("BarBottom", false);
    }

    GameObject MakeStretchBar(string name, bool top)
    {
        RectTransform rt = MakeRect(name, canvasT,
            new Vector2(0.5f, top ? 1f : 0f),
            Vector2.zero, new Vector2(0, 110));

        rt.anchorMin = new Vector2(0, top ? 1f : 0f);
        rt.anchorMax = new Vector2(1, top ? 1f : 0f);
        rt.pivot = new Vector2(0.5f, top ? 1f : 0f);
        rt.sizeDelta = new Vector2(0, 110);
        rt.anchoredPosition = Vector2.zero;

        Image im = rt.gameObject.AddComponent<Image>();
        im.color = Color.black;
        im.raycastTarget = false;

        return rt.gameObject;
    }
void BuildDiagram(Transform parent)
{
    RectTransform frame = MakeRect("DiagramFrame", parent,
        CENTER, new Vector2(200, -10), new Vector2(730, 510));

    Image fi = frame.gameObject.AddComponent<Image>();
    fi.color = Gold;
    fi.raycastTarget = false;

    diagram = MakeRect("Diagram", frame, CENTER,
        Vector2.zero, new Vector2(718, 498));

    Image bgI = diagram.gameObject.AddComponent<Image>();
    bgI.color = new Color(0.07f, 0.11f, 0.19f, 1f);
    bgI.raycastTarget = false;

    Color skin = new Color(0.95f, 0.78f, 0.65f);
    Color skinD = new Color(0.85f, 0.66f, 0.53f);
    Color shirt = new Color(0.9f, 0.55f, 0.1f);
    Color pants = new Color(0.15f, 0.2f, 0.4f);
    Color hair = new Color(0.1f, 0.07f, 0.05f);
    Color shoe = new Color(0.05f, 0.05f, 0.05f);

    Dot(diagram, 54, 84, -318, 0, hair);
    Dot(diagram, 84, 84, -298, 0, skin);
    Box(diagram, 44, 36, -245, 0, skinD);

    torsoRT = Box(diagram, 200, 120, -130, 0, shirt).rectTransform;

    Box(diagram, 170, 34, -140, 84, shirt);
    Box(diagram, 170, 34, -140, -84, shirt);

    Dot(diagram, 32, 32, -45, 84, skin);
    Dot(diagram, 32, 32, -45, -84, skin);

    Box(diagram, 260, 56, 115, 36, pants);
    Box(diagram, 260, 56, 115, -36, pants);

    Dot(diagram, 48, 48, 258, 36, shoe);
    Dot(diagram, 48, 48, 258, -36, shoe);

    Dot(diagram, 50, 36, 110, 36, new Color(0.5f, 0.02f, 0.02f));
    Dot(diagram, 24, 24, 110, 36, new Color(0.85f, 0.05f, 0.05f));

    keepRoot = MakeRect("Keep", diagram, CENTER,
        Vector2.zero, new Vector2(718, 498));

    RectTransform pad = MakeRect("Pad", diagram, CENTER,
        Vector2.zero, new Vector2(718, 498));

    Dot(pad, 62, 62, 110, 36, Color.white);
    Box(pad, 10, 36, 110, 36, Red);
    Box(pad, 36, 10, 110, 36, Red);

    bandagePad = pad.gameObject;
    bandagePad.SetActive(false);

    Image bl = Box(diagram, 460, 200, 15, 0,
        new Color(0.72f, 0.78f, 0.9f));

    blanketBox = bl.gameObject;

    Box(bl.transform, 460, 8, 0, -60, new Color(0.5f, 0.58f, 0.78f));
    Box(bl.transform, 460, 8, 0, 0, new Color(0.5f, 0.58f, 0.78f));
    Box(bl.transform, 460, 8, 0, 60, new Color(0.5f, 0.58f, 0.78f));

    blanketBox.SetActive(false);

    linksRoot = MakeRect("Links", diagram, CENTER,
        Vector2.zero, new Vector2(718, 498));

    dotsRoot = MakeRect("Dots", diagram, CENTER,
        Vector2.zero, new Vector2(718, 498));
}
    Button MakeToolCard(Transform parent, string name,
        Vector2 pos, Vector2 sz,
        out TextMeshProUGUI label, out Image bg,
        out RectTransform iconRoot)
    {
        RectTransform rt = MakeRect(name, parent, CENTER, pos, sz);

        bg = rt.gameObject.AddComponent<Image>();
        bg.color = NavyLight;
        bg.sprite = GetRounded(16);
        bg.type = Image.Type.Sliced;

        Button b = rt.gameObject.AddComponent<Button>();
        b.targetGraphic = bg;

        ColorBlock cb = b.colors;
cb.normalColor = new Color(0.12f, 0.20f, 0.34f, 1f);
cb.highlightedColor = new Color(0.22f, 0.32f, 0.48f, 1f);
cb.pressedColor = new Color(0.65f, 0.12f, 0.16f, 1f);
cb.selectedColor = new Color(0.18f, 0.28f, 0.42f, 1f);
cb.fadeDuration = 0.1f;
b.colors = cb;

        iconRoot = MakeRect("Icon", rt, CENTER,
            new Vector2(-sz.x * 0.5f + 50f, 0),
            new Vector2(80, 80));

        label = CreateText("Label", rt, "", 26, Color.white,
            CENTER, new Vector2(40, 0),
            new Vector2(sz.x - 120, sz.y - 10),
            FontStyles.Bold, 0f, TextAlignmentOptions.MidlineLeft);

        return b;
    }

    void BuildFace(Transform parent, Vector2 pos, float s,
        Color skin, Color hair, float hairScale,
        bool beard, bool glasses, Color shirt, Color bg)
    {
        RectTransform root = MakeRect("Face", parent, CENTER,
            pos, new Vector2(s, s));

        Image bgI = root.gameObject.AddComponent<Image>();
        bgI.color = bg;
        bgI.raycastTarget = false;

        root.gameObject.AddComponent<RectMask2D>();

        Color skinDark = skin * 0.88f;
        skinDark.a = 1f;

        Color dark = new Color(0.08f, 0.07f, 0.07f);

        Dot(root, 0.95f * s, 0.8f * s, 0, -0.52f * s, shirt);
        Box(root, 0.2f * s, 0.24f * s, 0, -0.2f * s, skinDark);

        Dot(root, 0.62f * s * hairScale, 0.66f * s * hairScale,
            0, 0.1f * s, hair);

        Dot(root, 0.08f * s, 0.14f * s, -0.29f * s, 0.03f * s, skinDark);
        Dot(root, 0.08f * s, 0.14f * s, 0.29f * s, 0.03f * s, skinDark);

        Dot(root, 0.56f * s, 0.66f * s, 0, 0f, skin);

        if (beard)
            Dot(root, 0.5f * s, 0.34f * s, 0, -0.16f * s, hair);

        Box(root, 0.13f * s, 0.022f * s, -0.12f * s, 0.18f * s, hair);
        Box(root, 0.13f * s, 0.022f * s, 0.12f * s, 0.18f * s, hair);

        if (glasses)
        {
            Dot(root, 0.2f * s, 0.17f * s, -0.12f * s, 0.08f * s, dark);
            Dot(root, 0.2f * s, 0.17f * s, 0.12f * s, 0.08f * s, dark);
            Box(root, 0.06f * s, 0.015f * s, 0, 0.09f * s, dark);
        }

        Dot(root, 0.14f * s, 0.1f * s, -0.12f * s, 0.08f * s, Color.white);
        Dot(root, 0.14f * s, 0.1f * s, 0.12f * s, 0.08f * s, Color.white);

        Dot(root, 0.05f * s, 0.05f * s, -0.12f * s, 0.08f * s, dark);
        Dot(root, 0.05f * s, 0.05f * s, 0.12f * s, 0.08f * s, dark);

        Dot(root, 0.07f * s, 0.09f * s, 0, -0.03f * s, skinDark);
        Box(root, 0.17f * s, 0.025f * s, 0, -0.14f * s,
            new Color(0.55f, 0.15f, 0.15f));
    }

    Image Dot(Transform parent, float w, float h,
        float x, float y, Color col, float rot = 0f)
    {
        RectTransform rt = MakeRect("Dot", parent, CENTER,
            new Vector2(x, y), new Vector2(w, h));

        Image im = rt.gameObject.AddComponent<Image>();
        im.sprite = circleSprite;
        im.color = col;
        im.raycastTarget = false;

        rt.localRotation = Quaternion.Euler(0, 0, rot);
        return im;
    }

    Image Box(Transform parent, float w, float h,
        float x, float y, Color col, float rot = 0f)
    {
        RectTransform rt = MakeRect("Box", parent, CENTER,
            new Vector2(x, y), new Vector2(w, h));

        Image im = rt.gameObject.AddComponent<Image>();
        im.color = col;
        im.raycastTarget = false;

        rt.localRotation = Quaternion.Euler(0, 0, rot);
        return im;
    }

    // UI HELPERS

    Transform CreateCanvas()
    {
        GameObject go = new GameObject("Level2Canvas",
            typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));

        Canvas canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;

        CanvasScaler scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        canvasComp = canvas;
        return go.transform;
    }

    void EnsureEventSystem()
    {
        if (FindFirstObjectByType<EventSystem>() != null) return;

        GameObject es = new GameObject("EventSystem", typeof(EventSystem));

#if ENABLE_INPUT_SYSTEM
        es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
        es.AddComponent<StandaloneInputModule>();
#endif
    }

    GameObject CreateCard(string name, Transform parent,
        Vector2 size, Color border, Color fill, int radius,
        out Transform content, float borderWidth = 4f)
    {
        GameObject root = new GameObject(name,
            typeof(RectTransform), typeof(Image), typeof(CanvasGroup));

        root.transform.SetParent(parent, false);

        RectTransform rt = root.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = CENTER;
        rt.sizeDelta = size;
        rt.anchoredPosition = Vector2.zero;

        Image outer = root.GetComponent<Image>();
        outer.sprite = GetRounded(radius);
        outer.type = Image.Type.Sliced;
        outer.color = border;

        GameObject inner = new GameObject("Fill",
            typeof(RectTransform), typeof(Image));

        inner.transform.SetParent(root.transform, false);

        RectTransform irt = inner.GetComponent<RectTransform>();
        irt.anchorMin = Vector2.zero;
        irt.anchorMax = Vector2.one;
        irt.offsetMin = new Vector2(borderWidth, borderWidth);
        irt.offsetMax = new Vector2(-borderWidth, -borderWidth);

        Image img = inner.GetComponent<Image>();
        img.sprite = GetRounded(Mathf.Max(4, radius - (int)borderWidth));
        img.type = Image.Type.Sliced;
        img.color = fill;
        img.raycastTarget = false;

        content = inner.transform;
        return root;
    }

    Image CreateRounded(string name, Transform parent,
        Vector2 pos, Vector2 size, Color color, int radius)
    {
        GameObject go = new GameObject(name,
            typeof(RectTransform), typeof(Image));

        go.transform.SetParent(parent, false);

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = CENTER;
        rt.sizeDelta = size;
        rt.anchoredPosition = pos;

        Image img = go.GetComponent<Image>();
        img.sprite = GetRounded(radius);
        img.type = Image.Type.Sliced;
        img.color = color;
        img.raycastTarget = false;

        return img;
    }

    TextMeshProUGUI CreateText(string name, Transform parent,
        string text, int fontSize, Color color,
        Vector2 anchor, Vector2 pos, Vector2 size,
        FontStyles style, float spacing, TextAlignmentOptions align)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);

        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        t.text = text;
        t.fontSize = fontSize;
        t.color = color;
        t.fontStyle = style;
        t.characterSpacing = spacing;
        t.alignment = align;
        t.raycastTarget = false;

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = anchor;
        rt.sizeDelta = size;
        rt.anchoredPosition = pos;

        return t;
    }

    Button CreateButton(string name, Transform parent,
        string label, Vector2 anchor, Vector2 pos,
        Vector2 size, UnityAction onClick)
    {
        GameObject go = new GameObject(name,
            typeof(RectTransform), typeof(Image), typeof(Button));

        go.transform.SetParent(parent, false);

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = anchor;
        rt.sizeDelta = size;
        rt.anchoredPosition = pos;

        Image img = go.GetComponent<Image>();
        img.sprite = GetRounded(Mathf.RoundToInt(size.y / 2f));
        img.type = Image.Type.Sliced;
        img.color = Color.white;

        Button btn = go.GetComponent<Button>();
        btn.targetGraphic = img;

        ColorBlock cb = btn.colors;
cb.normalColor = new Color(0.12f, 0.20f, 0.34f, 1f);
cb.highlightedColor = new Color(0.22f, 0.32f, 0.48f, 1f);
cb.pressedColor = new Color(0.65f, 0.12f, 0.16f, 1f);
cb.selectedColor = new Color(0.18f, 0.28f, 0.42f, 1f);
cb.fadeDuration = 0.1f;
btn.colors = cb;

        if (onClick != null)
            btn.onClick.AddListener(onClick);

        CreateText("Label", go.transform, label, 28,
            Color.white, CENTER, Vector2.zero, size,
            FontStyles.Bold, 2f, TextAlignmentOptions.Center);

        return btn;
    }

    void CreateCloseButton(Transform parent, UnityAction onClick)
    {
        GameObject go = new GameObject("CloseButton",
            typeof(RectTransform), typeof(Image), typeof(Button));

        go.transform.SetParent(parent, false);

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
        rt.sizeDelta = new Vector2(50, 50);
        rt.anchoredPosition = new Vector2(-35, -35);

        Image img = go.GetComponent<Image>();
        img.sprite = GetRounded(25);
        img.type = Image.Type.Sliced;
        img.color = Color.white;

        Button btn = go.GetComponent<Button>();
        btn.targetGraphic = img;

        ColorBlock cb = btn.colors;
        cb.normalColor = new Color(0.20f, 0.25f, 0.40f, 1f);
        cb.highlightedColor = Red;
        cb.pressedColor = new Color(0.60f, 0.08f, 0.08f, 1f);
        cb.fadeDuration = 0.12f;
        btn.colors = cb;

        btn.onClick.AddListener(onClick);

        Image a = CreateRounded("CrossA", go.transform,
            Vector2.zero, new Vector2(22f, 5f), Color.white, 2);

        a.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);

        Image b = CreateRounded("CrossB", go.transform,
            Vector2.zero, new Vector2(22f, 5f), Color.white, 2);

        b.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -45f);
    }

    Sprite GetRounded(int radius)
    {
        if (spriteCache.TryGetValue(radius, out Sprite cached))
            return cached;

        int size = radius * 2 + 6;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);

        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;

        float half = size / 2f;
        float b = half - radius;
        Color[] pixels = new Color[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float px = Mathf.Abs(x + 0.5f - half);
                float py = Mathf.Abs(y + 0.5f - half);

                float dx = Mathf.Max(px - b, 0f);
                float dy = Mathf.Max(py - b, 0f);

                float d = Mathf.Sqrt(dx * dx + dy * dy) - radius;
                pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - d));
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();

        float border = radius + 2;

        Sprite s = Sprite.Create(tex,
            new Rect(0, 0, size, size),
            new Vector2(0.5f, 0.5f),
            100f, 0, SpriteMeshType.FullRect,
            new Vector4(border, border, border, border));

        spriteCache[radius] = s;
        return s;
    }

    RectTransform MakeRect(string name, Transform parent,
        Vector2 anchor, Vector2 pos, Vector2 size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        return rt;
    }

    RectTransform MakeBar(Transform parent, string name,
        Vector2 anchor, Vector2 pos, Vector2 size,
        Color fillColor, out RectTransform fill)
    {
        RectTransform bg = MakeRect(name, parent, anchor, pos, size);

        bg.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.65f);

        fill = MakeRect("Fill", bg, CENTER, Vector2.zero, size);
        fill.gameObject.AddComponent<Image>().color = fillColor;

        fill.anchorMin = new Vector2(0, 0);
        fill.anchorMax = new Vector2(1, 1);
        fill.pivot = new Vector2(0, 0.5f);
        fill.offsetMin = new Vector2(3, 3);
        fill.offsetMax = new Vector2(-3, -3);

        return bg;
    }

    void Open(GameObject g)
    {
        g.SetActive(true);

        CanvasGroup cg = g.GetComponent<CanvasGroup>();
        if (cg == null)
            cg = g.AddComponent<CanvasGroup>();

        StartCoroutine(PopIn(g, cg));
    }

    IEnumerator PopIn(GameObject g, CanvasGroup cg)
    {
        Transform tr = g.transform;
        float t = 0f;

        while (t < 0.22f)
        {
            t += Time.unscaledDeltaTime;

            float k = Mathf.Clamp01(t / 0.22f);
            float e = 1f - (1f - k) * (1f - k);

            tr.localScale = Vector3.one * Mathf.Lerp(0.88f, 1f, e);
            cg.alpha = e;

            yield return null;
        }

        tr.localScale = Vector3.one;
        cg.alpha = 1f;
    }

    Sprite MakeTriangleSprite()
    {
        int w = 128, h = 64;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        Color[] px = new Color[w * h];

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float half = (y + 0.5f) / h * (w * 0.5f);
                bool inside = Mathf.Abs(x + 0.5f - w * 0.5f) <= half;
                px[y * w + x] = inside ? Color.white : new Color(1, 1, 1, 0);
            }
        }

        tex.SetPixels(px);
        tex.Apply();
        tex.filterMode = FilterMode.Bilinear;

        return Sprite.Create(tex, new Rect(0, 0, w, h),
            new Vector2(0.5f, 0.5f), 100f);
    }

    Sprite MakeCircleSprite()
    {
        int s = 64;
        Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
        Color[] px = new Color[s * s];

        for (int y = 0; y < s; y++)
        {
            for (int x = 0; x < s; x++)
            {
                float dist = Vector2.Distance(
                    new Vector2(x + 0.5f, y + 0.5f),
                    new Vector2(s * 0.5f, s * 0.5f));

                px[y * s + x] = new Color(1, 1, 1,
                    Mathf.Clamp01(s * 0.5f - dist));
            }
        }

        tex.SetPixels(px);
        tex.Apply();
        tex.filterMode = FilterMode.Bilinear;

        return Sprite.Create(tex, new Rect(0, 0, s, s),
            new Vector2(0.5f, 0.5f), 100f);
    }

    void BuildMaps()
    {
        Color targetRed = new Color(1f, 0.15f, 0.15f);

        GameObject mc = new GameObject("MinimapCamera");
        miniCam = mc.AddComponent<Camera>();

        miniCam.orthographic = true;
        miniCam.orthographicSize = miniOrtho;
        miniCam.clearFlags = CameraClearFlags.SolidColor;
        miniCam.backgroundColor = Navy;
        miniCam.farClipPlane = 300f;
        miniCam.depth = -10f;

        mc.transform.rotation = Quaternion.Euler(90, 0, 0);

        miniRT = new RenderTexture(256, 256, 16);
        miniCam.targetTexture = miniRT;

        GameObject bc = new GameObject("BigMapCamera");
        bigCam = bc.AddComponent<Camera>();

        bigCam.orthographic = true;
        bigCam.orthographicSize = 60f;
        bigCam.clearFlags = CameraClearFlags.SolidColor;
        bigCam.backgroundColor = Navy;
        bigCam.farClipPlane = 300f;
        bigCam.depth = -11f;

        bc.transform.rotation = Quaternion.Euler(90, 0, 0);

        bigRT = new RenderTexture(1024, 1024, 16);
        bigCam.targetTexture = bigRT;
        bigCam.enabled = false;

        RectTransform mf = MakeRect("MiniMap", canvasT,
    new Vector2(1, 0), new Vector2(-30, 55),
    new Vector2(280, 280));

        mf.gameObject.AddComponent<Image>().color = Red;

        RectTransform mr = MakeRect("MapImage", mf, CENTER,
            Vector2.zero, new Vector2(miniSize, miniSize));

        RawImage raw = mr.gameObject.AddComponent<RawImage>();
        raw.texture = miniRT;
        raw.raycastTarget = false;

        miniTargetIcon = MakeIcon(mr, "Target",
            circleSprite, targetRed, new Vector2(22, 22));

        miniPlayerIcon = MakeIcon(mr, "You",
            triSprite, Color.white, new Vector2(20, 26));

        miniTargetIcon.gameObject.SetActive(false);

        CreateText("MapHint", canvasT, "M = BIG MAP", 20,
    Gold, new Vector2(1, 0), new Vector2(-180, 375),
    new Vector2(300, 30), FontStyles.Bold, 0f,
    TextAlignmentOptions.Center);

        RectTransform bf = MakeRect("BigMap", canvasT, CENTER,
            Vector2.zero, new Vector2(940, 940));

        bf.gameObject.AddComponent<Image>().color = Red;
        bigPanel = bf.gameObject;

        CreateText("BT", bf, "CITY MAP", 36, Red, CENTER,
            new Vector2(0, 435), new Vector2(600, 50),
            FontStyles.Bold, 0f, TextAlignmentOptions.Center);

        RectTransform br = MakeRect("BigImage", bf, CENTER,
            new Vector2(0, -5), new Vector2(bigSize, bigSize));

        RawImage braw = br.gameObject.AddComponent<RawImage>();
        braw.texture = bigRT;
        braw.raycastTarget = false;

        bigTargetIcon = MakeIcon(br, "Target",
            circleSprite, targetRed, new Vector2(34, 34));

        bigPlayerIcon = MakeIcon(br, "You",
            triSprite, Color.white, new Vector2(32, 40));

        bigPlayerLabel = CreateText("YouLabel", br, "YOU", 22,
            Color.white, CENTER, Vector2.zero,
            new Vector2(120, 30), FontStyles.Bold, 0f,
            TextAlignmentOptions.Center);

        bigTargetLabel = CreateText("TargetLabel", br, "TARGET", 22,
            Red, CENTER, Vector2.zero, new Vector2(160, 30),
            FontStyles.Bold, 0f, TextAlignmentOptions.Center);

        CreateText("Hint", bf, "Press M to close", 22,
            Color.white, CENTER, new Vector2(0, -445),
            new Vector2(600, 30), FontStyles.Bold, 0f,
            TextAlignmentOptions.Center);

        bigPanel.SetActive(false);
    }

    RectTransform MakeIcon(Transform parent, string name,
        Sprite sprite, Color color, Vector2 size)
    {
        RectTransform rt = MakeRect(name, parent, CENTER,
            Vector2.zero, size);

        Image im = rt.gameObject.AddComponent<Image>();
        im.sprite = sprite;
        im.color = color;
        im.raycastTarget = false;

        return rt;
    }
}

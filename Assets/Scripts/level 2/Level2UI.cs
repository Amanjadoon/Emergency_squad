using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;
public partial class Level2Manager
{
    public Sprite driverFaceSprite; 
    Sprite cachedDriverSprite;
    PatientPanelView patientView;

Sprite LoadDriverSprite()
{
    if (cachedDriverSprite != null)
        return cachedDriverSprite;

    // 1. Inspector slot, if you ever fill it
    Sprite s = driverFaceSprite;

    // 2. Assets/Resources/driver.png imported as a Sprite
    if (s == null)
        s = Resources.Load<Sprite>("driver");

    // 3. Assets/Resources/driver.png imported as a plain Texture
    if (s == null)
    {
        Texture2D t = Resources.Load<Texture2D>("driver");

        if (t != null)
            s = Sprite.Create(t, new Rect(0, 0, t.width, t.height),
                              new Vector2(0.5f, 0.5f), 100f);
    }

    if (s == null)
        Debug.LogWarning("Driver sprite not found. Put driver.png inside Assets/Resources.");

    cachedDriverSprite = s;
    return s;
}
    void RefreshChecklist()
    {
        int count = 0;
        foreach (CheckItem it in checklistItems)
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

    // ------------------------------------------------------------ MAPS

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
        if (has) miniTargetIcon.anchoredPosition = MapPos(tgt.position, pp, miniOrtho, miniSize);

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

        // minimap (bottom-right)
        Transform miniContent;
        GameObject miniCard = CreateCard("MiniMap", canvasT, new Vector2(312, 312), Red, Navy, 20, out miniContent);
        RectTransform mcRT = miniCard.GetComponent<RectTransform>();
        mcRT.anchorMin = mcRT.anchorMax = new Vector2(1, 0);
        mcRT.pivot = new Vector2(1, 0);
        mcRT.anchoredPosition = new Vector2(-30, 55);
        hudObjects.Add(miniCard);

        RectTransform mr = MakeRect("MapImage", miniContent, CENTER, Vector2.zero, new Vector2(miniSize, miniSize));
        RawImage raw = mr.gameObject.AddComponent<RawImage>();
        raw.texture = miniRT;
        raw.raycastTarget = false;

        miniTargetIcon = MakeIcon(mr, "Target", circleSprite, targetRed, new Vector2(22, 22));
        miniPlayerIcon = MakeIcon(mr, "You", triSprite, Color.white, new Vector2(20, 26));
        miniTargetIcon.gameObject.SetActive(false);

        TextMeshProUGUI hint = CreateText("MapHint", canvasT, "M = BIG MAP", 20, Gold,
            new Vector2(1, 0), new Vector2(-186, 385), new Vector2(300, 30),
            FontStyles.Bold, 0f, TextAlignmentOptions.Center);
        hudObjects.Add(hint.gameObject);

        // big map (press M)
        Transform bContent;
        bigPanel = CreateCard("BigMapPanel", canvasT, new Vector2(940, 940), Red, Navy, 30, out bContent);

        CreateText("BT", bContent, "CITY MAP", 36, Red, CENTER, new Vector2(0, 435),
            new Vector2(600, 50), FontStyles.Bold, 0f, TextAlignmentOptions.Center);

        RectTransform br = MakeRect("BigImage", bContent, CENTER, new Vector2(0, -15), new Vector2(bigSize, bigSize));
        RawImage braw = br.gameObject.AddComponent<RawImage>();
        braw.texture = bigRT;
        braw.raycastTarget = false;

        bigTargetIcon = MakeIcon(br, "Target", circleSprite, targetRed, new Vector2(34, 34));
        bigPlayerIcon = MakeIcon(br, "You", triSprite, Color.white, new Vector2(32, 40));

        bigPlayerLabel = CreateText("YouLabel", br, "YOU", 22, Color.white, CENTER, Vector2.zero,
            new Vector2(120, 30), FontStyles.Bold, 0f, TextAlignmentOptions.Center);

        bigTargetLabel = CreateText("TargetLabel", br, "TARGET", 22, Red, CENTER, Vector2.zero,
            new Vector2(160, 30), FontStyles.Bold, 0f, TextAlignmentOptions.Center);

        CreateText("Hint", bContent, "Press M to close", 22, Color.white, CENTER,
            new Vector2(0, -452), new Vector2(600, 28), FontStyles.Bold, 0f, TextAlignmentOptions.Center);

        bigPanel.SetActive(false);
    }

    // ------------------------------------------------------------ UI BUILDING

    void BuildUI()
    {
        BuildChecklist();
        BuildHud();
        BuildAlertPanel();
        BuildFirstAidPanel();
        BuildPhonePanel();
        phonePanel.SetActive(false);
        BuildQuestionPanel();
        BuildLicensePanel();
        BuildEndPanel();
        BuildOverlays();
    }

    void BuildChecklist()
    {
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

        CreateRounded("Divider", c, new Vector2(0, top - 68), new Vector2(width - 60, 3), Red, 1);

        for (int i = 0; i < labels.Length; i++)
        {
            float y = top - 100f - i * rowH;
            CheckItem it = new CheckItem();

            it.box = CreateRounded("Box" + i, c, new Vector2(-width / 2f + 46, y),
                new Vector2(30, 30), new Color(0.55f, 0.62f, 0.78f, 1f), 9);

            CreateRounded("BoxInner" + i, it.box.transform, Vector2.zero, new Vector2(24, 24), NavyLight, 7);

            it.tick = new GameObject("Tick" + i, typeof(RectTransform));
            it.tick.transform.SetParent(it.box.transform, false);

            RectTransform trt = it.tick.GetComponent<RectTransform>();
            trt.anchorMin = trt.anchorMax = CENTER;
            trt.sizeDelta = Vector2.zero;
            trt.anchoredPosition = Vector2.zero;

            CreateRounded("TickBg", it.tick.transform, Vector2.zero, new Vector2(24, 24), Green, 7);

            Image s = CreateRounded("TickShort", it.tick.transform, new Vector2(-5, -2), new Vector2(12, 5), Color.white, 2);
            s.rectTransform.localRotation = Quaternion.Euler(0, 0, -45);

            Image l = CreateRounded("TickLong", it.tick.transform, new Vector2(4, 2), new Vector2(22, 5), Color.white, 2);
            l.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);

            it.tick.SetActive(false);

            it.label = CreateText("Label" + i, c, labels[i], 20, Color.white, CENTER,
                new Vector2(16, y), new Vector2(width - 120, 40),
                FontStyles.Normal, 0f, TextAlignmentOptions.MidlineLeft);

            checklistItems.Add(it);
        }

        RefreshChecklist();
        hudObjects.Add(root);
    }

    void BuildHud()
    {
        Vector2 TC = new Vector2(0.5f, 1);
        Vector2 TR = new Vector2(1, 1);
        Vector2 BC = new Vector2(0.5f, 0);

        // patient condition + objective
        RectTransform pg = MakeRect("PatientGroup", canvasT, TC, new Vector2(0, -20), new Vector2(720, 150));
        patientGroup = pg.gameObject;

        patientText = CreateText("PText", pg, "PATIENT CONDITION  100%", 24, Color.white, TC,
            new Vector2(0, -20), new Vector2(580, 35), FontStyles.Bold, 0f, TextAlignmentOptions.Center);

        MakeBar(pg, "PBar", TC, new Vector2(0, -50), new Vector2(500, 24), Green, out patientFill);
        patientFillImg = patientFill.GetComponent<Image>();

        objectiveText = CreateText("Objective", pg, "", 22, Gold, TC,
            new Vector2(0, -106), new Vector2(700, 56), FontStyles.Bold, 0f, TextAlignmentOptions.Center);

        patientGroup.SetActive(false);

        // messages
        messageText = CreateText("Message", canvasT, "", 30, Gold, BC, new Vector2(0, 60),
            new Vector2(1200, 80), FontStyles.Bold, 0f, TextAlignmentOptions.Center);

        promptText = CreateText("Prompt", canvasT, "", 32, Color.white, BC, new Vector2(0, 150),
            new Vector2(1000, 60), FontStyles.Bold, 0f, TextAlignmentOptions.Center);

        // envelope button
        Transform envContent;
        envelopeButton = CreateCard("EnvelopeButton", canvasT, new Vector2(110, 80), Red,
            new Color(0.96f, 0.93f, 0.86f, 1f), 16, out envContent, 4f);

        RectTransform envRT = envelopeButton.GetComponent<RectTransform>();
        envRT.anchorMin = envRT.anchorMax = TR;
        envRT.pivot = CENTER;
        envRT.anchoredPosition = new Vector2(-85, -65);

        Image left = CreateRounded("FlapL", envContent, new Vector2(-15, 8), new Vector2(56, 5),
            new Color(0.55f, 0.08f, 0.08f, 1f), 2);
        left.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -28f);

        Image right = CreateRounded("FlapR", envContent, new Vector2(15, 8), new Vector2(56, 5),
            new Color(0.55f, 0.08f, 0.08f, 1f), 2);
        right.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 28f);

        CreateRounded("Dot", envelopeButton.transform, new Vector2(50, 32), new Vector2(26, 26), RedBright, 13);

        Button eb = envelopeButton.AddComponent<Button>();
        eb.targetGraphic = envelopeButton.GetComponent<Image>();
        ColorBlock ecb = eb.colors;
        ecb.normalColor = Color.white;
        ecb.highlightedColor = new Color(1f, 0.85f, 0.85f, 1f);
        ecb.pressedColor = new Color(0.75f, 0.75f, 0.75f, 1f);
        ecb.selectedColor = Color.white;
        ecb.fadeDuration = 0.1f;
        eb.colors = ecb;
        eb.onClick.AddListener(ShowAlert);
        envelopeButton.SetActive(false);

        // phone button
        phoneButton = MakeRect("PhoneButton", canvasT, TR, new Vector2(-220, -25), new Vector2(60, 100)).gameObject;

        Image pbody = phoneButton.AddComponent<Image>();
        pbody.color = NavyLight;

        RectTransform scr = MakeRect("Screen", phoneButton.transform, CENTER, new Vector2(0, 4), new Vector2(48, 74));
        Image si = scr.gameObject.AddComponent<Image>();
        si.color = new Color(0.15f, 0.5f, 0.95f);
        si.raycastTarget = false;

        CreateText("T", scr, "911", 22, Color.white, CENTER, Vector2.zero, new Vector2(48, 40),
            FontStyles.Bold, 0f, TextAlignmentOptions.Center);

        Image pb = CreateRounded("PBadge", phoneButton.transform, new Vector2(26, 46), new Vector2(30, 30), RedBright, 15);
        CreateText("BT", pb.transform, "!", 22, Color.white, CENTER, Vector2.zero, new Vector2(30, 30),
            FontStyles.Bold, 0f, TextAlignmentOptions.Center);
        phoneBadge = pb.gameObject;
        phoneBadge.SetActive(false);

        Button phb = phoneButton.AddComponent<Button>();
        phb.targetGraphic = pbody;
        phb.onClick.AddListener(ShowPhone);
        phoneButton.SetActive(false);
    }

    void BuildAlertPanel()
    {
        Transform aContent;
        alertPanel = CreateCard("AlertPanel", canvasT, new Vector2(960, 760), Red, Navy, 30, out aContent);

        Image badge = CreateRounded("AlertBadge", aContent, new Vector2(0, 305), new Vector2(300, 46),
            new Color(0.55f, 0.08f, 0.08f, 1f), 23);

        CreateText("BadgeText", badge.transform, "EMERGENCY CALL", 21, Color.white, CENTER, Vector2.zero,
            new Vector2(280, 42), FontStyles.Bold, 2f, TextAlignmentOptions.Center);

        CreateText("ATitle", aContent, "EMERGENCY ALERT", 48, Red, CENTER, new Vector2(0, 235),
            new Vector2(850, 65), FontStyles.Bold, 2f, TextAlignmentOptions.Center);

        CreateRounded("AlertDivider", aContent, new Vector2(0, 190), new Vector2(150, 5), Red, 2);

        CreateText("AWhere", aContent, "ROAD ACCIDENT - MAIN ROAD CROSSING", 24, Gold, CENTER,
            new Vector2(0, 145), new Vector2(860, 40), FontStyles.Bold, 0f, TextAlignmentOptions.Center);

        alertDist = CreateText("ADist", aContent, "", 23, new Color(0.6f, 0.85f, 1f), CENTER,
            new Vector2(0, 100), new Vector2(860, 35), FontStyles.Normal, 0f, TextAlignmentOptions.Center);

        CreateText("ABody", aContent,
            "A speeding car has hit a pedestrian.\nThe injured person is losing blood fast.\nEvery second counts!",
            26, SoftText, CENTER, new Vector2(0, 5), new Vector2(820, 120),
            FontStyles.Normal, 0f, TextAlignmentOptions.Center);

        CreateText("AAsk", aContent, "WHO DO YOU CALL FIRST?", 30, Color.white, CENTER,
            new Vector2(0, -105), new Vector2(820, 50), FontStyles.Bold, 1f, TextAlignmentOptions.Center);

        Vector2 bs = new Vector2(350, 72);

        CreateButton("AmbBtn", aContent, "Ambulance", CENTER, new Vector2(-190, -195), bs, () => OnDepartment("Ambulance"));
        CreateButton("PolBtn", aContent, "Police", CENTER, new Vector2(190, -195), bs, () => OnDepartment("Police"));
        CreateButton("FireBtn", aContent, "Fire Brigade", CENTER, new Vector2(-190, -285), bs, () => OnDepartment("Fire Brigade"));
        CreateButton("ResBtn", aContent, "Rescue Team", CENTER, new Vector2(190, -285), bs, () => OnDepartment("Rescue Team"));

        alertWarn = CreateText("AWarn", aContent, "", 21, RedBright, CENTER, new Vector2(0, -352),
            new Vector2(850, 45), FontStyles.Bold, 0f, TextAlignmentOptions.Center);

        CreateCloseButton(aContent, CloseAlert);
        alertPanel.SetActive(false);
    }

    



// ---- FIELDS (add next to your other fields, once) ----
GameObject collarOnPatient;   // SetActive(true) when the collar is applied
GameObject stethOnPatient;    // SetActive(true) when the stethoscope is used

// ---------------- small helpers ----------------
static Color Alpha(Color c, float a) { return new Color(c.r, c.g, c.b, a); }

static Color Shade(Color c, float k)
{
    return new Color(Mathf.Clamp01(c.r * k), Mathf.Clamp01(c.g * k),
                     Mathf.Clamp01(c.b * k), c.a);
}

// Rounded rectangle with optional rotation (degrees)
Image RBox(Transform p, float w, float h, float x, float y,
           Color col, int r, float rot = 0f)
{
    int rad = Mathf.Clamp(r, 1, Mathf.Max(1, (int)(Mathf.Min(w, h) * 0.5f)));
    Image im = CreateRounded("RB", p, new Vector2(x, y), new Vector2(w, h), col, rad);
    im.raycastTarget = false;
    if (rot != 0f) im.rectTransform.localEulerAngles = new Vector3(0, 0, rot);
    return im;
}

// Rotated container: everything drawn inside it is rotated together
RectTransform Group(Transform p, string n, float rot)
{
    RectTransform g = MakeRect(n, p, CENTER, Vector2.zero, new Vector2(80, 80));
    g.localEulerAngles = new Vector3(0, 0, rot);
    return g;
}
Sprite cachedPatientSprite;

Sprite LoadPatientSprite()
{
    if (cachedPatientSprite != null)
        return cachedPatientSprite;

    // Assets/Resources/patient.png imported as a Sprite
    Sprite s = Resources.Load<Sprite>("patient");

    // or imported as a plain Texture
    if (s == null)
    {
        Texture2D t = Resources.Load<Texture2D>("patient");

        if (t != null)
            s = Sprite.Create(t, new Rect(0, 0, t.width, t.height),
                              new Vector2(0.5f, 0.5f), 100f);
    }

    if (s == null)
        Debug.LogWarning("Patient sprite not found. Put patient.png inside Assets/Resources.");

    cachedPatientSprite = s;
    return s;
}
// Smooth curved tube drawn with small dots (quadratic bezier)
void Curve(Transform p, Vector2 a, Vector2 c, Vector2 b,
           float size, Color col, float t0 = 0f, float t1 = 1f)
{
    int n = Mathf.Max(10, (int)((b - a).magnitude / 2.5f));
    for (int i = 0; i <= n; i++)
    {
        float t = Mathf.Lerp(t0, t1, i / (float)n);
        float u = 1f - t;
        Vector2 pt = u * u * a + 2f * u * t * c + t * t * b;
        Dot(p, size, size, pt.x, pt.y, col);
    }
}

// ============================================================
//  MAIN PANEL  (Level 1 look)
// ============================================================
void BuildFirstAidPanel()
{
    Transform fContent;
    faPanel = CreateCard("FirstAidPanel", canvasT,
        new Vector2(1300, 820), Red, Navy, 30, out fContent);

    // ---------- HEADER (badge + step + title + red divider) ----------
    CreateRounded("FABadge", fContent, new Vector2(0, 374),
        new Vector2(430, 42), new Color(0.55f, 0.08f, 0.08f, 1f), 21).raycastTarget = false;

    CreateText("FASubtitle", fContent,
        "EMERGENCY MEDICAL RESPONSE",
        20, Color.white, CENTER, new Vector2(0, 374),
        new Vector2(430, 42), FontStyles.Bold, 5f,
        TextAlignmentOptions.Center);

    faStep = CreateText("FAStep", fContent, "", 20, Gold,
        CENTER, new Vector2(0, 336),
        new Vector2(500, 30), FontStyles.Bold, 4f,
        TextAlignmentOptions.Center);

    faTitle = CreateText("FATitle", fContent, "", 46, Color.white,
        CENTER, new Vector2(0, 290),
        new Vector2(1000, 66), FontStyles.Bold, 3f,
        TextAlignmentOptions.Center);

    CreateRounded("FAHeaderDivider", fContent,
        new Vector2(0, 240), new Vector2(140, 5), Red, 2).raycastTarget = false;

    // ---------- LEFT: EQUIPMENT ----------
    // section spans x -620..-190 , y 224..-386
    CreateRounded("EquipmentPanel", fContent,
        new Vector2(-405, -81), new Vector2(430, 610),
        NavyLight, 20).raycastTarget = false;

    CreateText("FAToolHeading", fContent,
        "MEDICAL EQUIPMENT",
        22, Gold, CENTER, new Vector2(-405, 194),
        new Vector2(380, 35), FontStyles.Bold, 4f,
        TextAlignmentOptions.Center);

    CreateRounded("FAToolDivider", fContent,
        new Vector2(-405, 170), new Vector2(90, 4),
        Red, 2).raycastTarget = false;

    // question card
    CreateRounded("FAQuestionBg", fContent,
        new Vector2(-405, 108), new Vector2(394, 92),
        Navy, 16).raycastTarget = false;

    faQuestion = CreateText("FAQuestion", fContent, "",
        22, Color.white, CENTER, new Vector2(-405, 108),
        new Vector2(360, 86), FontStyles.Normal, 0.3f,
        TextAlignmentOptions.Center);

    CreateText("FAChoose", fContent,
        "SELECT THE CORRECT ITEM",
        16, Gold, CENTER, new Vector2(-405, 33),
        new Vector2(380, 25), FontStyles.Bold, 4f,
        TextAlignmentOptions.Center);

    for (int b = 0; b < 3; b++)
    {
        int idx = b;
        Vector2 cardPos = new Vector2(-405, -35 - b * 108);

        // red border (same idea as the Level 1 vehicle cards)
        CreateRounded("ToolBorder" + b, fContent,
            cardPos, new Vector2(398, 96),
            Red, 20).raycastTarget = false;

        faButtons[b] = MakeToolCard(
            fContent,
            "Tool" + b,
            cardPos,
            new Vector2(390, 88),
            out faTexts[b],
            out faImgs[b],
            out faIcons[b]
        );

        faButtons[b].onClick.AddListener(
            () => SelectAidTool(idx)
        );
    }

    faHint = CreateText("FAHint", fContent, "",
        18, SoftText, CENTER, new Vector2(-405, -343),
        new Vector2(390, 58), FontStyles.Italic, 0f,
        TextAlignmentOptions.Center);

    // ---------- RIGHT: PATIENT ----------
    // section spans x -160..620 , y 224..-386
    CreateRounded("PatientPanel", fContent,
        new Vector2(230, -81), new Vector2(780, 610),
        NavyLight, 20).raycastTarget = false;

    CreateText("FAPatientHeading", fContent,
        "PATIENT TREATMENT VIEW",
        22, Gold, CENTER, new Vector2(230, 194),
        new Vector2(600, 35), FontStyles.Bold, 4f,
        TextAlignmentOptions.Center);

    CreateRounded("FAPatientDivider", fContent,
        new Vector2(230, 170), new Vector2(90, 4),
        Red, 2).raycastTarget = false;

    // progress chip
    CreateRounded("FAProgressChip", fContent,
        new Vector2(230, -322), new Vector2(440, 38),
        Navy, 19).raycastTarget = false;

    faProgress = CreateText("FAProgress", fContent, "",
        20, Gold, CENTER, new Vector2(230, -322),
        new Vector2(420, 34), FontStyles.Bold, 2f,
        TextAlignmentOptions.Center);

    BuildDiagram(fContent);

    faPanel.SetActive(false);
}

// ============================================================
//  TOOL BUTTON CARD
// ============================================================
Button MakeToolCard(Transform parent, string name, Vector2 pos,
    Vector2 sz, out TextMeshProUGUI label,
    out Image bg, out RectTransform iconRoot)
{
    RectTransform rt = MakeRect(name, parent, CENTER, pos, sz);

    bg = rt.gameObject.AddComponent<Image>();
    bg.sprite = GetRounded(16);
    bg.type = Image.Type.Sliced;
    bg.color = new Color(0.12f, 0.19f, 0.31f);

    Button b = rt.gameObject.AddComponent<Button>();
    b.targetGraphic = bg;
    ApplyButtonColors(b);

    float ix = -sz.x * 0.5f + 56f;

    // icon tile (plain, no ring / no accent line)
    CreateRounded("IconBackground", rt, new Vector2(ix, 0),
        new Vector2(76, 76), new Color(0.20f, 0.34f, 0.49f), 20).raycastTarget = false;

    iconRoot = MakeRect("Icon", rt, CENTER,
        new Vector2(ix, 0), new Vector2(76, 76));

    label = CreateText("Label", rt, "", 24,
        Color.white, CENTER,
        new Vector2(40, 0),
        new Vector2(sz.x - 130, sz.y - 10),
        FontStyles.Bold, 1.5f,
        TextAlignmentOptions.MidlineLeft);

    label.enableAutoSizing = true;
    label.fontSizeMin = 17;
    label.fontSizeMax = 24;

    return b;
}

// ============================================================
//  PATIENT DIAGRAM
//  (patient lies on his back, head on the LEFT, seen from above)
//  Body coordinates are unchanged, so your step logic still lines up.
// ============================================================
void BuildDiagram(Transform parent)
{
    RectTransform frame = MakeRect(
        "DiagramFrame", parent, CENTER,
        new Vector2(230, -52),
        new Vector2(756, 404)
    );

    // red border (Level 1 card style) instead of the old gold frame
    Image fi = frame.gameObject.AddComponent<Image>();
    fi.sprite = GetRounded(20);
    fi.type = Image.Type.Sliced;
    fi.color = Red;
    fi.raycastTarget = false;

    Vector2 dSize = new Vector2(744, 392);

    diagram = MakeRect("Diagram", frame, CENTER, Vector2.zero, dSize);

    Image bgI = diagram.gameObject.AddComponent<Image>();
    bgI.sprite = GetRounded(16);
    bgI.type = Image.Type.Sliced;
    bgI.color = Navy;
    bgI.raycastTarget = false;

    // ---------- ROOM ----------
    Dot(diagram, 640, 340, -10, 0, Alpha(Color.white, 0.020f));
    Dot(diagram, 500, 270, -10, 0, Alpha(Color.white, 0.030f));

    for (int g = -2; g <= 2; g++)
        Box(diagram, 700, 1, 0, g * 70, Alpha(Color.white, 0.025f));

    // ---------- STRETCHER ----------
    RBox(diagram, 710, 240, -4, 0, new Color(0.10f, 0.16f, 0.27f), 22);
    RBox(diagram, 696, 226, -4, 0, new Color(0.14f, 0.21f, 0.33f), 20);
    RBox(diagram, 680, 210, -4, 0, new Color(0.16f, 0.24f, 0.37f), 18);
    for (int i = 0; i < 30; i++)
    {
        Box(diagram, 8, 2, -330 + i * 22.5f, 103, Alpha(Color.white, 0.07f));
        Box(diagram, 8, 2, -330 + i * 22.5f, -103, Alpha(Color.white, 0.07f));
    }

    // ---------- COLORS ----------
    Color skin = new Color(0.95f, 0.70f, 0.55f);
    Color skinD = new Color(0.72f, 0.43f, 0.33f);
    Color skinL = new Color(1f, 0.82f, 0.69f);

    Color shirt = new Color(0.9f, 0.38f, 0.12f);
    Color shirtD = new Color(0.65f, 0.23f, 0.08f);
    Color shirtL = new Color(0.97f, 0.52f, 0.25f);

    Color pants = new Color(0.13f, 0.20f, 0.36f);
    Color pantsD = new Color(0.08f, 0.13f, 0.25f);
    Color pantsL = new Color(0.19f, 0.28f, 0.47f);

    Color hair = new Color(0.09f, 0.055f, 0.04f);
    Color hairL = new Color(0.22f, 0.14f, 0.10f);
    Color shoe = new Color(0.07f, 0.08f, 0.11f);
    
        // everything from here to the injury is the drawn patient; keep it in its own group
    RectTransform realDiagram = diagram;
    RectTransform drawnBody = MakeRect("DrawnBody", realDiagram, CENTER, Vector2.zero, dSize);
    diagram = drawnBody;
    // ---------- BODY SHADOW ----------
    RBox(diagram, 640, 214, -12, -7, Alpha(Color.black, 0.18f), 70);
    RBox(diagram, 610, 196, -12, -4, Alpha(Color.black, 0.18f), 66);
    CreateRounded("PatientShadow", diagram,
        new Vector2(-25, -112), new Vector2(580, 10),
        new Color(0f, 0f, 0f, 0.30f), 5);

    // ---------- LEGS ----------
    RBox(diagram, 262, 58, 114, 36, pants, 26);
    RBox(diagram, 262, 58, 114, -36, pants, 26);
    RBox(diagram, 244, 10, 114, 57, pantsL, 5);
    RBox(diagram, 244, 10, 114, -15, pantsL, 5);
    RBox(diagram, 244, 8, 114, 12, Alpha(pantsD, 0.8f), 4);
    RBox(diagram, 244, 8, 114, -60, Alpha(pantsD, 0.8f), 4);
    Box(diagram, 224, 2, 108, 61, pantsD);
    Box(diagram, 224, 2, 108, -11, pantsD);
    RBox(diagram, 3, 36, 176, 36, Alpha(pantsD, 0.8f), 1);
    RBox(diagram, 3, 36, 176, -36, Alpha(pantsD, 0.8f), 1);
    RBox(diagram, 12, 58, 232, 36, pantsD, 5);
    RBox(diagram, 12, 58, 232, -36, pantsD, 5);

    // ---------- SHOES ----------
    foreach (int s in new[] { 1, -1 })
    {
        float y = 36 * s;
        RBox(diagram, 60, 48, 262, y, new Color(0.80f, 0.82f, 0.86f), 22);
        RBox(diagram, 54, 42, 262, y, shoe, 19);
        RBox(diagram, 22, 28, 280, y, new Color(0.14f, 0.16f, 0.22f), 12);
        for (int l = 0; l < 3; l++)
            RBox(diagram, 3, 16, 246 + l * 8, y, Alpha(Color.white, 0.8f), 1);
        Dot(diagram, 10, 6, 272, y + 10 * s, Alpha(Color.white, 0.18f));
    }

    // ---------- WAIST / BELT (no gold) ----------
    RBox(diagram, 30, 126, -22, 0, pantsD, 10);
    RBox(diagram, 8, 118, -22, 0, new Color(0.16f, 0.10f, 0.07f), 3);
    RBox(diagram, 14, 18, -22, 0, new Color(0.78f, 0.85f, 0.92f), 4);
    RBox(diagram, 8, 10, -22, 0, pantsD, 2);

    // ---------- NECK ----------
    RBox(diagram, 44, 40, -250, 0, skinD, 16);
    RBox(diagram, 38, 34, -250, 0, skin, 14);
    RBox(diagram, 38, 8, -250, 12, skinL, 4);

    // ---------- TORSO ----------
    torsoRT = RBox(diagram, 200, 120, -130, 0, shirt, 32).rectTransform;

    RBox(diagram, 176, 34, -124, 38, Alpha(shirtL, 0.55f), 16);
    RBox(diagram, 176, 30, -124, -40, Alpha(shirtD, 0.45f), 14);
    RBox(diagram, 120, 2, -120, 8, Alpha(shirtD, 0.7f), 1);
    RBox(diagram, 90, 2, -130, -14, Alpha(shirtD, 0.6f), 1);
    RBox(diagram, 44, 3, -170, 28, Alpha(shirtD, 0.7f), 1, 18f);
    RBox(diagram, 44, 3, -90, -30, Alpha(shirtD, 0.7f), 1, -18f);
    RBox(diagram, 34, 30, -96, 30, Alpha(shirtD, 0.9f), 6);
    RBox(diagram, 30, 26, -96, 30, shirt, 5);
    RBox(diagram, 30, 4, -96, 40, shirtL, 2);
    RBox(diagram, 9, 108, -38, 0, shirtD, 4);
    Dot(diagram, 36, 58, -226, 0, shirtD);
    Dot(diagram, 28, 46, -229, 0, skinD);
    Dot(diagram, 24, 40, -230, 0, skin);

    // ---------- ARMS (long sleeves) ----------
    foreach (int s in new[] { 1, -1 })
    {
        float y = 84 * s;
        RBox(diagram, 172, 34, -138, y, shirt, 17);
        RBox(diagram, 158, 7, -138, y + 10 * s, shirtL, 3);
        RBox(diagram, 158, 6, -138, y - 11 * s, Alpha(shirtD, 0.8f), 3);
        RBox(diagram, 3, 24, -140, y, Alpha(shirtD, 0.8f), 1, 14f);
        RBox(diagram, 3, 20, -150, y, Alpha(shirtD, 0.6f), 1, -12f);
        RBox(diagram, 14, 34, -60, y, shirtD, 5);
        Dot(diagram, 42, 34, -38, y, skinD);
        Dot(diagram, 38, 30, -38, y, skin);
        Dot(diagram, 16, 10, -44, y + 6 * s, skinL);
        for (int f = -1; f <= 1; f++)
            Box(diagram, 14, 2, -26, y + f * 8, skinD);
    }

    // ---------- HEAD (face looks UP at the viewer) ----------
    Dot(diagram, 14, 24, -312, 37, skinD);
    Dot(diagram, 14, 24, -312, -37, skinD);
    Dot(diagram, 6, 13, -312, 37, skinL);
    Dot(diagram, 6, 13, -312, -37, skinL);
    Dot(diagram, 76, 70, -305, 0, skinD);
    Dot(diagram, 72, 66, -305, 0, skin);
    Dot(diagram, 30, 40, -285, 0, skinL);
    Dot(diagram, 58, 68, -324, 0, hair);
    Dot(diagram, 26, 12, -330, 16, hairL);
    Dot(diagram, 20, 8, -322, -16, hairL);
    for (int h = -2; h <= 2; h++)
        Box(diagram, 16, 2, -330, h * 12, Alpha(hairL, 0.6f));
    RBox(diagram, 3, 13, -296, 13, hair, 1);
    RBox(diagram, 3, 13, -296, -13, hair, 1);
    Dot(diagram, 8, 11, -289, 13, Color.white);
    Dot(diagram, 8, 11, -289, -13, Color.white);
    Dot(diagram, 5, 7, -288, 13, hair);
    Dot(diagram, 5, 7, -288, -13, hair);
    Dot(diagram, 2, 2, -289, 15, Color.white);
    Dot(diagram, 2, 2, -289, -11, Color.white);
    Dot(diagram, 10, 8, -279, 0, skinD);
    Dot(diagram, 6, 4, -280, 1, skinL);
    RBox(diagram, 3, 16, -272, 0, new Color(0.62f, 0.28f, 0.27f), 1);
    Dot(diagram, 12, 9, -284, 21, new Color(0.96f, 0.55f, 0.48f, 0.55f));
    Dot(diagram, 12, 9, -284, -21, new Color(0.96f, 0.55f, 0.48f, 0.55f));

    // ---------- INJURY (right leg) ----------
    Dot(diagram, 82, 62, 110, 36, new Color(0.70f, 0.05f, 0.05f, 0.18f));
    RBox(diagram, 56, 42, 110, 36, pantsD, 14);
    Dot(diagram, 46, 32, 110, 36, skinD);
    Dot(diagram, 36, 24, 110, 36, new Color(0.48f, 0.035f, 0.035f));
    Dot(diagram, 24, 15, 110, 36, new Color(0.82f, 0.08f, 0.08f));
    Dot(diagram, 7, 5, 104, 40, new Color(0.96f, 0.42f, 0.42f));
    RBox(diagram, 4, 14, 122, 18, new Color(0.62f, 0.04f, 0.04f), 2);
    diagram = realDiagram;
    RBox(diagram, 4, 14, 122, 18, new Color(0.62f, 0.04f, 0.04f), 2);

    diagram = realDiagram;

    // ---------- LIVE PATIENT (the real "Injured patient" model) ----------
    RectTransform pr = MakeRect(
        "PatientView",
        diagram,
        CENTER,
        new Vector2(-4, 0),
        new Vector2(672, 202)
    );

    RawImage pri = pr.gameObject.AddComponent<RawImage>();
    pri.raycastTarget = false;
    pri.enabled = false;

    PatientPanelView ppv = pr.gameObject.AddComponent<PatientPanelView>();
    patientView = ppv;
    ppv.image = pri;
    ppv.fallback = drawnBody.gameObject;
    ppv.getSource = () => injured;

    
    // ---------- KEEP ROOT ----------
    keepRoot = MakeRect("Keep", diagram, CENTER, Vector2.zero, dSize);

    // ====================================================
    //  REAL BANDAGE ON THE LEG (elastic wrap + gauze + tape)
    // ====================================================
    RectTransform pad = MakeRect(
    "Pad",
    diagram,
    CENTER,
    Vector2.zero,
    dSize * 0.3f
);
RectTransform bandageArt = MakeRect(
    "BandageArt",
    pad,
    CENTER,
    Vector2.zero,
    new Vector2(672, 202)
);

bandageArt.localScale = new Vector3(0.65f, 0.65f, 1f);
    Color wrap = new Color(0.95f, 0.92f, 0.84f);
    Color wrapD = new Color(0.80f, 0.76f, 0.67f);

    RBox(bandageArt, 65, 48, 112, 33, Alpha(Color.black, 0.30f), 18);

    for (int i = 0; i < 8; i++)
    {
        float x = 68f + i * 12.5f;
        RBox(pad, 12, 62, x - 7, 36, Alpha(Color.black, 0.16f), 3, 14f);
        RBox(pad, 22, 60, x, 36, wrap, 6, 14f);
        RBox(pad, 3, 56, x + 5, 36, Alpha(Color.white, 0.55f), 1, 14f);
        RBox(pad, 2, 52, x - 6, 36, wrapD, 1, 14f);
        RBox(pad, 1, 44, x, 36, Alpha(wrapD, 0.6f), 1, 14f);
    }

    RBox(pad, 98, 9, 112, 60, Alpha(Color.white, 0.28f), 4);
    RBox(pad, 98, 9, 112, 12, Alpha(Color.black, 0.20f), 4);

    RBox(pad, 44, 40, 110, 36, new Color(0.80f, 0.78f, 0.72f), 8);
    RBox(pad, 40, 36, 110, 36, new Color(0.99f, 0.98f, 0.94f), 6);
    for (int k = -1; k <= 1; k++)
    {
        Box(pad, 34, 1, 110, 36 + k * 9, new Color(0.88f, 0.86f, 0.80f));
        Box(pad, 1, 30, 110 + k * 9, 36, new Color(0.88f, 0.86f, 0.80f));
    }
    Dot(pad, 18, 14, 108, 36, new Color(0.80f, 0.10f, 0.10f, 0.35f));
    Dot(pad, 9, 7, 108, 36, new Color(0.78f, 0.08f, 0.08f, 0.55f));

    RBox(pad, 15, 70, 160, 36, new Color(0.92f, 0.82f, 0.64f), 3, 14f);
    RBox(pad, 15, 70, 160, 36, Alpha(Color.white, 0.12f), 3, 14f);
    RBox(pad, 2, 66, 154, 36, new Color(0.78f, 0.66f, 0.48f), 1, 14f);
    RBox(pad, 2, 66, 166, 36, new Color(0.78f, 0.66f, 0.48f), 1, 14f);
    RBox(pad, 52, 8, 110, 66, new Color(0.92f, 0.82f, 0.64f), 2);
    RBox(pad, 52, 8, 110, 6, new Color(0.92f, 0.82f, 0.64f), 2);

    bandagePad = pad.gameObject;
    bandagePad.SetActive(false);

    // ====================================================
    //  REAL BLANKET
    // ====================================================
    RectTransform blRoot = MakeRect("BlanketRoot", diagram, CENTER, Vector2.zero, dSize);
    blanketBox = blRoot.gameObject;

    Color blBase = new Color(0.65f, 0.75f, 0.91f);
    Color blDark = new Color(0.35f, 0.48f, 0.70f);
    Color blLight = new Color(0.80f, 0.88f, 0.98f);

    RBox(blRoot, 474, 216, 15, -7, Alpha(Color.black, 0.35f), 32);
    RBox(blRoot, 460, 200, 15, 0, blBase, 28);
    RBox(blRoot, 450, 30, 15, 82, Alpha(Color.white, 0.12f), 14);
    RBox(blRoot, 450, 30, 15, -82, Alpha(Color.black, 0.10f), 14);

    foreach (int sy in new[] { -60, 0, 60 })
    {
        RBox(blRoot, 440, 10, 15, sy, blDark, 4);
        Box(blRoot, 440, 2, 15, sy + 9, blLight);
        Box(blRoot, 440, 2, 15, sy - 9, Alpha(blDark, 0.6f));
    }
    foreach (int sy in new[] { -30, 30 })
        Box(blRoot, 440, 2, 15, sy, Alpha(blDark, 0.35f));

    RBox(blRoot, 26, 192, -198, 0, blLight, 12);
    RBox(blRoot, 4, 186, -186, 0, Alpha(blDark, 0.6f), 2);

    for (int i = 0; i < 18; i++)
    {
        Box(blRoot, 12, 2, -160 + i * 22f, 90, Alpha(Color.white, 0.55f));
        Box(blRoot, 12, 2, -160 + i * 22f, -90, Alpha(Color.white, 0.55f));
    }
    RBox(blRoot, 90, 4, -40, 40, Alpha(Color.white, 0.14f), 2, 12f);
    RBox(blRoot, 90, 4, -30, 44, Alpha(blDark, 0.20f), 2, 12f);
    RBox(blRoot, 110, 4, 110, -30, Alpha(Color.white, 0.14f), 2, -10f);
    RBox(blRoot, 110, 4, 120, -34, Alpha(blDark, 0.20f), 2, -10f);
    RBox(blRoot, 70, 4, 190, 50, Alpha(Color.white, 0.12f), 2, 18f);
    RBox(blRoot, 34, 16, 215, -80, Color.white, 3);
    Box(blRoot, 22, 2, 215, -80, blDark);

    blanketBox.SetActive(false);
    // ====================================================
// COLLAR FITTED AROUND THE PATIENT'S NECK
// ====================================================
RectTransform cRoot = MakeRect("CollarOnPatient", diagram, CENTER, Vector2.zero, dSize);
collarOnPatient = cRoot.gameObject;

RBox(cRoot, 48, 72, -250, -4, Alpha(Color.black, 0.25f), 22);
RBox(cRoot, 44, 64, -250, 0, new Color(0.82f, 0.74f, 0.59f), 18);
RBox(cRoot, 38, 56, -250, 0, new Color(0.97f, 0.91f, 0.76f), 16);

// Side support edges
RBox(cRoot, 4, 48, -267, 0, new Color(0.78f, 0.68f, 0.50f), 2);
RBox(cRoot, 4, 48, -233, 0, new Color(0.78f, 0.68f, 0.50f), 2);

// Front opening
RBox(cRoot, 28, 12, -250, -29, new Color(0.22f, 0.61f, 0.91f), 5);
RBox(cRoot, 12, 7, -250, -29, Color.white, 3);

// Top padding
RBox(cRoot, 34, 5, -250, 25, Alpha(Color.white, 0.65f), 2);

// Small fastening details
Dot(cRoot, 4, 4, -267, -18, new Color(0.62f, 0.52f, 0.38f));
Dot(cRoot, 4, 4, -233, -18, new Color(0.62f, 0.52f, 0.38f));

collarOnPatient.SetActive(false);

    // ====================================================
    //  STETHOSCOPE ON THE PATIENT'S CHEST
    // ====================================================
    RectTransform sRoot = MakeRect("StethOnPatient", diagram, CENTER, Vector2.zero, dSize);
    stethOnPatient = sRoot.gameObject;

    Color tubeC = new Color(0.10f, 0.14f, 0.21f);
    Color tubeHi = new Color(0.40f, 0.48f, 0.62f);
    Color silver = new Color(0.86f, 0.90f, 0.95f);
    Color steel = new Color(0.30f, 0.39f, 0.51f);

    Vector2 cp = new Vector2(-150, -18);
    Vector2 J = new Vector2(-62, -40);
    Vector2 e1 = new Vector2(-14, -38);
    Vector2 e2 = new Vector2(-30, -70);

    Curve(sRoot, cp + new Vector2(14, -4), new Vector2(-100, 38), J + new Vector2(2, -3), 8, Alpha(Color.black, 0.25f));
    Curve(sRoot, cp + new Vector2(14, -2), new Vector2(-100, 40), J, 6, tubeC);
    Curve(sRoot, cp + new Vector2(14, 0), new Vector2(-100, 42), J, 2, tubeHi);
    Curve(sRoot, J, new Vector2(-40, -28), e1, 5, steel);
    Curve(sRoot, J, new Vector2(-40, -28), e1, 3, silver);
    Curve(sRoot, J, new Vector2(-56, -66), e2, 5, steel);
    Curve(sRoot, J, new Vector2(-56, -66), e2, 3, silver);
    Dot(sRoot, 11, 11, J.x, J.y, steel);
    Dot(sRoot, 7, 7, J.x, J.y, silver);
    Dot(sRoot, 9, 9, e1.x, e1.y, tubeC);
    Dot(sRoot, 9, 9, e2.x, e2.y, tubeC);
    Dot(sRoot, 3, 3, e1.x - 1, e1.y + 1, tubeHi);
    Dot(sRoot, 3, 3, e2.x - 1, e2.y + 1, tubeHi);

    Dot(sRoot, 40, 40, cp.x + 1, cp.y - 3, Alpha(Color.black, 0.30f));
    Dot(sRoot, 38, 38, cp.x, cp.y, steel);
    Dot(sRoot, 32, 32, cp.x, cp.y, silver);
    Dot(sRoot, 25, 25, cp.x, cp.y, new Color(0.70f, 0.77f, 0.85f));
    Dot(sRoot, 15, 15, cp.x, cp.y, new Color(0.55f, 0.63f, 0.73f));
    Dot(sRoot, 6, 6, cp.x - 4, cp.y + 4, Alpha(Color.white, 0.85f));
    RBox(sRoot, 10, 9, cp.x + 18, cp.y + 1, silver, 3);

    stethOnPatient.SetActive(false);

    // ---------- ROOTS ----------
    linksRoot = MakeRect("Links", diagram, CENTER, Vector2.zero, dSize);
    dotsRoot = MakeRect("Dots", diagram, CENTER, Vector2.zero, dSize);
    // Connect treatment overlays to the real patient's body
// Connect treatment overlays to the real patient's body
ppv.legRoot = pad;
ppv.collarRoot = cRoot;
ppv.blanketRoot = blRoot;
ppv.chestRoot = sRoot;

// Rebuild after assigning all references
ppv.enabled = false;
ppv.enabled = true;
}
// ============================================================
//  TOOL ICONS  (drawn inside a ~76 x 76 tile)
// ============================================================
void BuildToolIcon(Transform p, string tool)
{
    Color metal = new Color(0.78f, 0.85f, 0.92f);
    Color darkMetal = new Color(0.30f, 0.39f, 0.51f);
    Color blue = new Color(0.22f, 0.61f, 0.91f);
    Color white = new Color(0.97f, 0.97f, 0.92f);
    Color tile = new Color(0.20f, 0.34f, 0.49f);   // same as icon tile (for holes)

    switch (tool)
    {
        // ------------------------------------------------
        case "Stethoscope":
        {
            Color silver = new Color(0.88f, 0.92f, 0.96f);
            Color tubeC = new Color(0.08f, 0.11f, 0.17f);
            Color tubeHi = new Color(0.42f, 0.50f, 0.64f);

            Vector2 E1 = new Vector2(-17, 33);
            Vector2 E2 = new Vector2(17, 33);
            Vector2 Jn = new Vector2(0, 0);

            Curve(p, E1, new Vector2(-22, 6), Jn, 6.5f, darkMetal);
            Curve(p, E2, new Vector2(22, 6), Jn, 6.5f, darkMetal);
            Curve(p, E1, new Vector2(-22, 6), Jn, 4.2f, silver);
            Curve(p, E2, new Vector2(22, 6), Jn, 4.2f, silver);

            Dot(p, 10, 10, E1.x, E1.y + 3, tubeC);
            Dot(p, 10, 10, E2.x, E2.y + 3, tubeC);
            Dot(p, 3, 3, E1.x - 1, E1.y + 5, tubeHi);
            Dot(p, 3, 3, E2.x - 1, E2.y + 5, tubeHi);

            Dot(p, 11, 11, 0, 0, darkMetal);
            Dot(p, 7, 7, 0, 0, silver);
            Curve(p, new Vector2(0, -3), new Vector2(8, -10), new Vector2(0, -15), 6, tubeC);
            Curve(p, new Vector2(-1, -3), new Vector2(7, -10), new Vector2(-1, -15), 2, tubeHi);

            Dot(p, 36, 36, 1, -26, Alpha(Color.black, 0.30f));
            Dot(p, 34, 34, 0, -25, darkMetal);
            Dot(p, 29, 29, 0, -25, silver);
            Dot(p, 22, 22, 0, -25, new Color(0.70f, 0.77f, 0.85f));
            Dot(p, 13, 13, 0, -25, new Color(0.52f, 0.60f, 0.71f));
            Dot(p, 5, 5, -4, -21, Alpha(Color.white, 0.9f));
            RBox(p, 8, 8, 0, -9, silver, 3);
            break;
        }

        // ------------------------------------------------
        case "Bandage":
        {
            RectTransform g = Group(p, "BandageG", 28f);
            Color strip = new Color(0.93f, 0.78f, 0.60f);

            RBox(g, 76, 30, 2, -3, Alpha(Color.black, 0.30f), 15);
            RBox(g, 74, 30, 0, 0, strip, 14);
            RBox(g, 66, 6, 0, 9, new Color(0.99f, 0.88f, 0.72f), 3);
            RBox(g, 66, 5, 0, -11, new Color(0.80f, 0.64f, 0.47f), 2);

            for (int hx = 0; hx < 3; hx++)
                for (int hy = -1; hy <= 1; hy++)
                {
                    Dot(g, 3, 3, -33 + hx * 6, hy * 7, new Color(0.60f, 0.45f, 0.33f));
                    Dot(g, 3, 3, 21 + hx * 6, hy * 7, new Color(0.60f, 0.45f, 0.33f));
                }

            RBox(g, 34, 26, 0, 0, new Color(0.80f, 0.78f, 0.72f), 6);
            RBox(g, 31, 23, 0, 0, new Color(0.99f, 0.98f, 0.94f), 5);
            for (int k = -1; k <= 1; k++)
            {
                Box(g, 27, 1, 0, k * 7, new Color(0.87f, 0.85f, 0.79f));
                Box(g, 1, 20, k * 8, 0, new Color(0.87f, 0.85f, 0.79f));
            }
            break;
        }

        // ------------------------------------------------
        case "Neck collar":
        {
            Color foam = new Color(0.93f, 0.85f, 0.68f);
            Color foamL = new Color(0.98f, 0.93f, 0.80f);
            Color foamD = new Color(0.72f, 0.62f, 0.46f);

            Dot(p, 82, 64, 2, -2, Alpha(Color.black, 0.30f));
            RBox(p, 36, 14, 0, 28, foamL, 6);
            Dot(p, 78, 60, 0, 3, foam);
            Dot(p, 70, 46, 0, 7, foamL);
            Dot(p, 50, 36, 0, 4, foamD);
            Dot(p, 44, 30, 0, 4, new Color(0.09f, 0.15f, 0.24f));

            RBox(p, 2, 10, -30, 12, foamD, 1, 25f);
            RBox(p, 2, 10, 30, 12, foamD, 1, -25f);
            RBox(p, 2, 10, -22, 20, foamD, 1, 15f);
            RBox(p, 2, 10, 22, 20, foamD, 1, -15f);

            RBox(p, 11, 26, -36, 4, blue, 4);
            RBox(p, 5, 15, -36, 4, white, 2);

            RBox(p, 56, 26, 0, -23, foamD, 12);
            RBox(p, 52, 22, 0, -23, new Color(0.99f, 0.95f, 0.84f), 10);
            Dot(p, 11, 10, 0, -23, foamD);
            Dot(p, 7, 6, 0, -23, new Color(0.09f, 0.15f, 0.24f));
            Dot(p, 3, 3, -18, -21, foamD);
            Dot(p, 3, 3, 18, -21, foamD);
            RBox(p, 30, 4, 0, -14, Alpha(Color.white, 0.55f), 2);
            break;
        }

        // ------------------------------------------------
        case "Blanket":
        {
            Color b1 = new Color(0.38f, 0.52f, 0.76f);
            Color b2 = new Color(0.52f, 0.66f, 0.88f);
            Color b3 = new Color(0.66f, 0.78f, 0.96f);
            Color dk = new Color(0.31f, 0.47f, 0.73f);
            Color lt = new Color(0.86f, 0.93f, 1f);

            RBox(p, 82, 62, 2, -4, Alpha(Color.black, 0.30f), 12);
            RBox(p, 78, 24, 0, -17, b1, 9);
            RBox(p, 78, 24, 0, -4, b2, 9);
            RBox(p, 78, 28, 0, 11, b3, 10);

            RBox(p, 70, 3, 0, -9, Alpha(lt, 0.6f), 1);
            RBox(p, 70, 3, 0, 4, Alpha(lt, 0.7f), 1);
            RBox(p, 70, 4, 0, 22, lt, 2);

            RBox(p, 64, 4, 0, 14, dk, 2);
            RBox(p, 64, 4, 0, 6, dk, 2);

            for (int i = 0; i < 6; i++)
                Box(p, 6, 1, -30 + i * 12, 19, Alpha(Color.white, 0.8f));

            for (int f = -3; f <= 2; f++)
                Box(p, 5, 2, 41, f * 8 + 3, lt);
            break;
        }

        // ------------------------------------------------
        case "Water bottle":
        {
            Color capD = new Color(0.12f, 0.30f, 0.52f);
            Color water = new Color(0.50f, 0.80f, 1f);

            RBox(p, 40, 70, 2, -2, Alpha(Color.black, 0.25f), 16);
            RBox(p, 22, 12, 0, 35, capD, 4);
            for (int r = -2; r <= 2; r++)
                Box(p, 1, 9, r * 4, 35, Alpha(Color.white, 0.25f));
            RBox(p, 16, 8, 0, 28, metal, 3);
            RBox(p, 36, 56, 0, -3, new Color(0.80f, 0.90f, 0.98f), 14);
            RBox(p, 30, 38, 0, -11, water, 11);
            RBox(p, 30, 5, 0, 8, Alpha(Color.white, 0.55f), 2);
            RBox(p, 36, 17, 0, -4, white, 2);
            RBox(p, 12, 3, 0, -4, blue, 1);
            RBox(p, 3, 11, 0, -4, blue, 1);
            for (int r = 0; r < 3; r++)
                Box(p, 30, 1, 0, 14 + r * 3, Alpha(Color.white, 0.35f));
            RBox(p, 4, 34, -11, 2, Alpha(Color.white, 0.75f), 2);
            break;
        }

        // ------------------------------------------------
        case "Pillow":
        {
            Color pw = new Color(0.97f, 0.97f, 0.94f);
            Color ps = new Color(0.82f, 0.84f, 0.82f);

            RBox(p, 82, 58, 2, -4, Alpha(Color.black, 0.30f), 26);
            RBox(p, 78, 54, 0, 0, pw, 24);
            RBox(p, 66, 42, 0, 0, new Color(0.93f, 0.94f, 0.91f), 20);
            Dot(p, 36, 16, 0, 0, Alpha(ps, 0.55f));

            RBox(p, 16, 2, -28, 16, ps, 1, -35f);
            RBox(p, 16, 2, 28, 16, ps, 1, 35f);
            RBox(p, 16, 2, -28, -16, ps, 1, 35f);
            RBox(p, 16, 2, 28, -16, ps, 1, -35f);

            Dot(p, 12, 12, -34, 21, new Color(0.88f, 0.89f, 0.86f));
            Dot(p, 12, 12, 34, 21, new Color(0.88f, 0.89f, 0.86f));
            Dot(p, 12, 12, -34, -21, ps);
            Dot(p, 12, 12, 34, -21, ps);

            for (int i = 0; i < 8; i++)
            {
                Box(p, 4, 1, -28 + i * 8, 25, Alpha(ps, 0.9f));
                Box(p, 4, 1, -28 + i * 8, -25, Alpha(ps, 0.9f));
            }
            RBox(p, 40, 5, -6, 15, Alpha(Color.white, 0.8f), 2);
            break;
        }

        // ------------------------------------------------
        case "Scissors":
        {
            Color shine = new Color(0.95f, 0.98f, 1f);

            RBox(p, 11, 54, 0, 11, darkMetal, 4, -30f);
            RBox(p, 11, 54, 0, 11, darkMetal, 4, 30f);
            RBox(p, 7, 52, 0, 11, metal, 3, -30f);
            RBox(p, 7, 52, 0, 11, metal, 3, 30f);
            RBox(p, 2, 40, -1, 13, shine, 1, -30f);
            RBox(p, 2, 40, 1, 13, shine, 1, 30f);
            Dot(p, 6, 6, 13, 34, shine);
            Dot(p, 6, 6, -13, 34, shine);

            foreach (int s in new[] { -1, 1 })
            {
                Dot(p, 30, 30, s * 17, -23, Alpha(Color.black, 0.25f));
                Dot(p, 28, 28, s * 17, -22, new Color(0.15f, 0.45f, 0.78f));
                Dot(p, 24, 24, s * 17, -22, blue);
                Dot(p, 14, 14, s * 17, -22, tile);
                Dot(p, 14, 6, s * 17 - 3 * s, -17, Alpha(Color.white, 0.35f));
            }

            Dot(p, 10, 10, 0, 12, darkMetal);
            Dot(p, 6, 6, 0, 12, metal);
            Box(p, 5, 1, 0, 12, darkMetal);
            break;
        }
    }
}

    void BuildPhonePanel()
    {
        Transform phContent;
        phonePanel = CreateCard("PhonePanel", canvasT, new Vector2(440, 750),
            new Color(0.6f, 0.62f, 0.68f, 1f), Navy, 30, out phContent);

        CreateText("PhTime", phContent, "9:41", 22, Color.white, CENTER, new Vector2(0, 330),
            new Vector2(200, 30), FontStyles.Bold, 0f, TextAlignmentOptions.Center);

        CreateText("PhTitle", phContent, "CONTACTS", 36, Gold, CENTER, new Vector2(0, 275),
            new Vector2(400, 50), FontStyles.Bold, 0f, TextAlignmentOptions.Center);

        phoneTask = CreateText("PhTask", phContent, "", 22, new Color(0.6f, 0.85f, 1f), CENTER,
            new Vector2(0, 215), new Vector2(400, 60), FontStyles.Normal, 0f, TextAlignmentOptions.Center);

        for (int i = 0; i < 5; i++)
        {
            int idx = i;
            contactBtns[i] = CreateButton("Contact" + i, phContent, "", CENTER,
                new Vector2(0, 130 - i * 78), new Vector2(380, 64), () => CallContact(idx), 24);
            contactTexts[i] = contactBtns[i].GetComponentInChildren<TextMeshProUGUI>();
        }

        phoneStatus = CreateText("PhStatus", phContent, "", 23, Gold, CENTER, new Vector2(0, -255),
            new Vector2(400, 70), FontStyles.Bold, 0f, TextAlignmentOptions.Center);

        CreateButton("Hang", phContent, "CLOSE", CENTER, new Vector2(0, -330), new Vector2(280, 50), ClosePhone, 22);
        CreateCloseButton(phContent, ClosePhone);

        phonePanel.SetActive(true);
    }




void BuildQuestionPanel()
{
    Transform qContent;

    qPanel = CreateCard(
        "QuestionPanel",
        canvasT,
        new Vector2(1100, 740),
        Red,
        Navy,
        30,
        out qContent,
        5f
    );

    // HEADER BADGE
    CreateRounded(
        "QuestionBadge",
        qContent,
        new Vector2(0, 320),
        new Vector2(280, 42),
        new Color(0.45f, 0.07f, 0.09f),
        21
    );

    CreateText(
        "BadgeText",
        qContent,
        "POLICE INTERROGATION",
        18,
        Color.white,
        CENTER,
        new Vector2(0, 320),
        new Vector2(270, 38),
        FontStyles.Bold,
        2f,
        TextAlignmentOptions.Center
    );

    // MAIN TITLE
    CreateText(
        "QTitle",
        qContent,
        "QUESTION THE DRIVER",
        42,
        Color.white,
        CENTER,
        new Vector2(0, 260),
        new Vector2(900, 65),
        FontStyles.Bold,
        2f,
        TextAlignmentOptions.Center
    );

    CreateRounded(
        "TitleDivider",
        qContent,
        new Vector2(0, 218),
        new Vector2(150, 5),
        Red,
        2
    );

    // LEFT QUESTION CARD
    CreateRounded(
        "QuestionListCard",
        qContent,
        new Vector2(-270, -5),
        new Vector2(520, 370),
        NavyLight,
        22
    );

    CreateText(
        "QuestionListTitle",
        qContent,
        "SELECT A QUESTION",
        19,
        Gold,
        CENTER,
        new Vector2(-270, 155),
        new Vector2(470, 35),
        FontStyles.Bold,
        2f,
        TextAlignmentOptions.Center
    );

    // SEVEN QUESTION BUTTONS
    for (int i = 0; i < 7; i++)
    {
        int idx = i;

        qButtons[i] = CreateButton(
            "Q" + i,
            qContent,
            qTexts[qOrder[i]],
            CENTER,
            new Vector2(-270, 115 - i * 46),
            new Vector2(475, 39),
            () => AnswerQuestion(idx),
            17
        );

        qImgs[i] = qButtons[i].GetComponent<Image>();

        qImgs[i].sprite = GetRounded(18);
        qImgs[i].type = Image.Type.Sliced;
        qImgs[i].color = new Color(0.12f, 0.25f, 0.43f, 1f);

        TextMeshProUGUI label =
            qButtons[i].GetComponentInChildren<TextMeshProUGUI>();

        label.fontSize = 17;
        label.fontStyle = FontStyles.Bold;
        label.color = Color.white;
        label.alignment = TextAlignmentOptions.Center;
        label.enableAutoSizing = true;
        label.fontSizeMin = 13;
        label.fontSizeMax = 17;
        label.margin = new Vector4(12, 3, 12, 3);
    }

    // RIGHT SIDE - DRIVER PORTRAIT
    CreateText(
        "DriverLabel",
        qContent,
        "DRIVER IDENTIFICATION",
        19,
        Gold,
        CENTER,
        new Vector2(270, 185),
        new Vector2(460, 35),
        FontStyles.Bold,
        2f,
        TextAlignmentOptions.Center
    );

    CreateRounded(
        "PortraitBackground",
        qContent,
        new Vector2(270, 65),
        new Vector2(220, 220),
        new Color(0.78f, 0.83f, 0.89f),
        24
    );

    BuildLicensePortrait(
        qContent,
        new Vector2(270, 65),
        210f,
        false
    );

    // ANSWER BUBBLE
    CreateText(
        "AnswerLabel",
        qContent,
        "DRIVER'S RESPONSE",
        18,
        Gold,
        CENTER,
        new Vector2(270, -80),
        new Vector2(450, 32),
        FontStyles.Bold,
        2f,
        TextAlignmentOptions.Center
    );

    RectTransform bubble = MakeRect(
        "Bubble",
        qContent,
        CENTER,
        new Vector2(270, -155),
        new Vector2(460, 115)
    );

    Image bubbleImage = bubble.gameObject.AddComponent<Image>();
    bubbleImage.sprite = GetRounded(20);
    bubbleImage.type = Image.Type.Sliced;
    bubbleImage.color = new Color(0.98f, 0.97f, 0.92f);

    qAnswerText = CreateText(
        "Answer",
        bubble,
        "",
        18,
        Navy,
        CENTER,
        Vector2.zero,
        new Vector2(430, 100),
        FontStyles.Bold,
        0f,
        TextAlignmentOptions.Center
    );

    qAnswerText.enableAutoSizing = true;
    qAnswerText.fontSizeMin = 13;
    qAnswerText.fontSizeMax = 18;
    qAnswerText.margin = new Vector4(12, 8, 12, 8);

    // BOTTOM DIVIDER
    CreateRounded(
        "FooterDivider",
        qContent,
        new Vector2(0, -265),
        new Vector2(950, 3),
        new Color(0.25f, 0.34f, 0.48f),
        2
    );

    // QUESTION PROGRESS
    qProgress = CreateText(
        "QProgress",
        qContent,
        "",
        19,
        Gold,
        CENTER,
        new Vector2(-270, -305),
        new Vector2(480, 40),
        FontStyles.Bold,
        1f,
        TextAlignmentOptions.Center
    );

    // CHECK LICENSE BUTTON
    Button chk = CreateButton(
        "CheckLic",
        qContent,
        "CHECK DRIVER'S LICENSE",
        CENTER,
        new Vector2(270, -305),
        new Vector2(390, 52),
        OnCheckLicense,
        18
    );

    checkLicBtn = chk.gameObject;
    checkLicBtn.SetActive(false);

    // CLOSE BUTTON
    CreateCloseButton(qContent, CloseQuestions);

    qPanel.SetActive(false);
}

void BuildLicensePanel()
{
    Transform lContent;

    licPanel = CreateCard(
        "LicensePanel",
        canvasT,
        new Vector2(1200, 850),
        Red,
        Navy,
        30,
        out lContent,
        5f
    );

    // HEADER
    CreateRounded(
        "LicenseBadge",
        lContent,
        new Vector2(0, 375),
        new Vector2(230, 38),
        new Color(0.45f, 0.07f, 0.09f),
        18
    );

    CreateText(
        "LicenseBadgeText",
        lContent,
        "DOCUMENT VERIFICATION",
        16,
        Gold,
        CENTER,
        new Vector2(0, 375),
        new Vector2(220, 34),
        FontStyles.Bold,
        1f,
        TextAlignmentOptions.Center
    );

    CreateText(
        "LTitle",
        lContent,
        "LICENSE CHECK",
        42,
        Color.white,
        CENTER,
        new Vector2(0, 320),
        new Vector2(800, 60),
        FontStyles.Bold,
        1f,
        TextAlignmentOptions.Center
    );

    CreateRounded(
        "LicenseDivider",
        lContent,
        new Vector2(0, 285),
        new Vector2(150, 4),
        Red,
        2
    );

    // LEFT - DRIVING LICENSE CARD
    RectTransform card = MakeRect(
        "DrivingLicenseCard",
        lContent,
        CENTER,
        new Vector2(-260, 35),
        new Vector2(610, 490)
    );

    Image cardBg = card.gameObject.AddComponent<Image>();
    cardBg.sprite = GetRounded(22);
    cardBg.type = Image.Type.Sliced;
    cardBg.color = new Color(0.91f, 0.91f, 0.84f);

    // LICENSE HEADER
    RectTransform head = MakeRect(
        "LicenseHeader",
        card,
        new Vector2(0.5f, 1f),
        new Vector2(0, -30),
        new Vector2(610, 60)
    );

    Image headImg = head.gameObject.AddComponent<Image>();
    headImg.color = new Color(0.08f, 0.22f, 0.48f);

    CreateText(
        "LicenseHeaderText",
        head,
        "PAKISTAN  |  DRIVING LICENSE",
        23,
        Color.white,
        CENTER,
        Vector2.zero,
        new Vector2(570, 50),
        FontStyles.Bold,
        1f,
        TextAlignmentOptions.Center
    );

    // LICENSE PHOTO
    BuildLicensePortrait(
        card,
        new Vector2(-205, 35),
        170f,
        true
    );

    // LICENSE DETAILS
    Color ink = new Color(0.08f, 0.12f, 0.22f);

    string[] lines =
    {
        "NAME: ADNAN QURESHI",
        "DOB: 03 NOV 1978",
        "LIC NO: LHR-48291-77",
        "EXPIRY: 14 AUG 2029",
        "CLASS: LTV"
    };

    for (int i = 0; i < lines.Length; i++)
    {
        CreateText(
            "LicenseInfo" + i,
            card,
            lines[i],
            18,
            ink,
            CENTER,
            new Vector2(145, 105 - i * 48),
            new Vector2(310, 38),
            FontStyles.Bold,
            0f,
            TextAlignmentOptions.MidlineLeft
        );
    }

    CreateText(
        "LicenseFooter",
        card,
        "OFFICIAL DRIVER IDENTIFICATION",
        14,
        new Color(0.2f, 0.3f, 0.45f),
        CENTER,
        new Vector2(0, -205),
        new Vector2(550, 30),
        FontStyles.Bold,
        1f,
        TextAlignmentOptions.Center
    );

    // RIGHT - ACTUAL DRIVER
    RectTransform driverCard = MakeRect(
        "ActualDriverCard",
        lContent,
        CENTER,
        new Vector2(350, 35),
        new Vector2(420, 490)
    );

    Image driverBg = driverCard.gameObject.AddComponent<Image>();
    driverBg.sprite = GetRounded(22);
    driverBg.type = Image.Type.Sliced;
    driverBg.color = new Color(0.10f, 0.17f, 0.29f);

    CreateText(
        "DriverHeading",
        driverCard,
        "PERSON IN FRONT OF YOU",
        21,
        Gold,
        CENTER,
        new Vector2(0, 205),
        new Vector2(380, 40),
        FontStyles.Bold,
        0f,
        TextAlignmentOptions.Center
    );

    BuildLicensePortrait(
        driverCard,
        new Vector2(0, 35),
        235f,
        false
    );

    CreateText(
        "DriverName",
        driverCard,
        "BILAL AHMED",
        24,
        Color.white,
        CENTER,
        new Vector2(0, -140),
        new Vector2(350, 40),
        FontStyles.Bold,
        1f,
        TextAlignmentOptions.Center
    );

    CreateText(
        "DriverDescription",
        driverCard,
        "Compare his face with the license photograph",
        17,
        SoftText,
        CENTER,
        new Vector2(0, -185),
        new Vector2(360, 45),
        FontStyles.Normal,
        0f,
        TextAlignmentOptions.Center
    );

    // COMPARISON QUESTION
    CreateText(
        "LAsk",
        lContent,
        "DOES THE LICENSE PHOTO MATCH THE DRIVER?",
        26,
        Color.white,
        CENTER,
        new Vector2(0, -250),
        new Vector2(1000, 45),
        FontStyles.Bold,
        0f,
        TextAlignmentOptions.Center
    );

    // ANSWER BUTTONS
    CreateButton(
        "LYes",
        lContent,
        "YES - IT MATCHES",
        CENTER,
        new Vector2(-240, -320),
        new Vector2(440, 65),
        () => OnLicenseChoice(true),
        22
    );

    CreateButton(
        "LNo",
        lContent,
        "NO - FAKE LICENSE",
        CENTER,
        new Vector2(240, -320),
        new Vector2(440, 65),
        () => OnLicenseChoice(false),
        22
    );

    licHint = CreateText(
        "LHint",
        lContent,
        "",
        20,
        RedBright,
        CENTER,
        new Vector2(0, -385),
        new Vector2(950, 40),
        FontStyles.Bold,
        0f,
        TextAlignmentOptions.Center
    );

    CreateCloseButton(lContent, CloseLicense);

    licPanel.SetActive(false);
}

void BuildLicensePortrait(
    Transform parent,
    Vector2 pos,
    float s,
    bool licensePhoto)
{
    RectTransform root = MakeRect(
        "DetailedPortrait",
        parent,
        CENTER,
        pos,
        new Vector2(s, s)
    );

    Image bg = root.gameObject.AddComponent<Image>();
    bg.sprite = GetRounded(18);
    bg.type = Image.Type.Sliced;
    bg.color = licensePhoto
        ? new Color(0.72f, 0.79f, 0.84f)
        : new Color(0.22f, 0.32f, 0.43f);
        bg.raycastTarget = false;

    root.gameObject.AddComponent<RectMask2D>();
        // DRIVER: use the sprite instead of the drawn face
      

        Sprite driverSprite = LoadDriverSprite();

    if (!licensePhoto && driverSprite != null)
    {
        RectTransform face = MakeRect(
            "DriverFace",
            root,
            CENTER,
            Vector2.zero,
            new Vector2(s, s)
        );

        Image faceImg = face.gameObject.AddComponent<Image>();
        faceImg.sprite = driverSprite;
        faceImg.preserveAspect = true;
        faceImg.raycastTarget = false;

        return;
    }
    Color skin = licensePhoto
        ? new Color(0.70f, 0.46f, 0.32f)
        : new Color(0.87f, 0.65f, 0.51f);

    Color skinLight = skin * 1.12f;
    Color skinDark = skin * 0.72f;

    Color hair = licensePhoto
        ? new Color(0.13f, 0.10f, 0.09f)
        : new Color(0.10f, 0.065f, 0.045f);

    Color shirt = licensePhoto
        ? new Color(0.16f, 0.24f, 0.35f)
        : new Color(0.12f, 0.19f, 0.31f);

    Color dark = new Color(0.10f, 0.07f, 0.06f);
    Color white = new Color(0.96f, 0.94f, 0.88f);

    // SHOULDERS AND CLOTHING
    Dot(root, s * 1.05f, s * 0.58f,
        0, -s * 0.49f, shirt);

    Dot(root, s * 0.42f, s * 0.36f,
        0, -s * 0.49f, skinDark);

    // NECK
    Box(root, s * 0.22f, s * 0.30f,
        0, -s * 0.34f, skinDark);

    Box(root, s * 0.19f, s * 0.27f,
        0, -s * 0.31f, skin);

    // EARS
    Dot(root, s * 0.14f, s * 0.22f,
        -s * 0.29f, 0, skinDark);

    Dot(root, s * 0.14f, s * 0.22f,
        s * 0.29f, 0, skinDark);

    // HAIR BACK
    Dot(root, s * 0.68f, s * 0.78f,
        0, s * 0.08f, hair);

    // FACE
    Dot(root, s * 0.56f, s * 0.72f,
        0, s * 0.02f, skinDark);

    Dot(root, s * 0.53f, s * 0.69f,
        0, s * 0.035f, skin);

    // FACE HIGHLIGHTS
    Dot(root, s * 0.10f, s * 0.25f,
        -s * 0.19f, -s * 0.04f, skinLight);

    // HAIR TOP
    Dot(root, s * 0.69f, s * 0.34f,
        0, s * 0.31f, hair);

    // FOREHEAD
    Dot(root, s * 0.43f, s * 0.13f,
        0, s * 0.26f, skin);

    // EYEBROWS
    Box(root, s * 0.19f, s * 0.035f,
        -s * 0.13f, s * 0.12f, hair, -7f);

    Box(root, s * 0.19f, s * 0.035f,
        s * 0.13f, s * 0.12f, hair, 7f);

    // EYES
    Dot(root, s * 0.16f, s * 0.095f,
        -s * 0.13f, s * 0.075f, white);

    Dot(root, s * 0.16f, s * 0.095f,
        s * 0.13f, s * 0.075f, white);

    Dot(root, s * 0.055f, s * 0.075f,
        -s * 0.13f, s * 0.075f, dark);

    Dot(root, s * 0.055f, s * 0.075f,
        s * 0.13f, s * 0.075f, dark);

    Dot(root, s * 0.025f, s * 0.03f,
        -s * 0.14f, s * 0.09f, Color.white);

    Dot(root, s * 0.025f, s * 0.03f,
        s * 0.12f, s * 0.09f, Color.white);

    // NOSE
    Dot(root, s * 0.09f, s * 0.18f,
        0, -s * 0.035f, skinDark);

    Dot(root, s * 0.055f, s * 0.055f,
        0, -s * 0.09f, skinLight);

    // MOUTH
    Box(root, s * 0.19f, s * 0.025f,
        0, -s * 0.17f, dark);

    Dot(root, s * 0.19f, s * 0.045f,
        0, -s * 0.185f, new Color(0.48f, 0.18f, 0.16f));

    // LICENSE PHOTO DETAILS
    if (licensePhoto)
    {
        // BEARD
        Dot(root, s * 0.46f, s * 0.24f,
            0, -s * 0.21f, hair);

        // GLASSES
        Box(root, s * 0.22f, s * 0.025f,
            -s * 0.13f, s * 0.075f, dark);

        Box(root, s * 0.22f, s * 0.025f,
            s * 0.13f, s * 0.075f, dark);

        Box(root, s * 0.06f, s * 0.025f,
            0, s * 0.075f, dark);

        Dot(root, s * 0.18f, s * 0.13f,
            -s * 0.13f, s * 0.075f,
            new Color(0.4f, 0.58f, 0.68f, 0.35f));

        Dot(root, s * 0.18f, s * 0.13f,
            s * 0.13f, s * 0.075f,
            new Color(0.4f, 0.58f, 0.68f, 0.35f));
    }
    else
    {
        // CLEAN-SHAVEN DRIVER
        Dot(root, s * 0.34f, s * 0.12f,
            0, -s * 0.23f, skin);
    }

    // CLOTHING COLLAR
    Box(root, s * 0.20f, s * 0.06f,
        -s * 0.08f, -s * 0.43f, white, -25f);

    Box(root, s * 0.20f, s * 0.06f,
        s * 0.08f, -s * 0.43f, white, 25f);
}

    void BuildEndPanel()
    {
        Transform eContent;
        endPanel = CreateCard("EndPanel", canvasT, new Vector2(780, 440), Red, Navy, 30, out eContent);

        endTitle = CreateText("EndTitle", eContent, "", 54, Color.white, CENTER, new Vector2(0, 120),
            new Vector2(700, 90), FontStyles.Bold, 0f, TextAlignmentOptions.Center);

        endBody = CreateText("EndBody", eContent, "", 28, SoftText, CENTER, new Vector2(0, 0),
            new Vector2(700, 160), FontStyles.Normal, 0f, TextAlignmentOptions.Center);

        endButton = CreateButton("EndButton", eContent, "OK", CENTER, new Vector2(0, -140),
            new Vector2(360, 80), () => { }, 28);

        endPanel.SetActive(false);
    }

    void BuildOverlays()
    {
        barTop = MakeStretchBar("BarTop", true);
        barBottom = MakeStretchBar("BarBottom", false);

        GameObject card = new GameObject("TitleCard", typeof(RectTransform), typeof(Image));
        card.transform.SetParent(canvasT, false);

        RectTransform cardRT = card.GetComponent<RectTransform>();
        cardRT.anchorMin = Vector2.zero;
        cardRT.anchorMax = Vector2.one;
        cardRT.offsetMin = Vector2.zero;
        cardRT.offsetMax = Vector2.zero;

        fadeImg = card.GetComponent<Image>();
        fadeImg.color = Color.black;
        fadeImg.raycastTarget = false;

        fadeSub = CreateText("Sub", card.transform, "EMERGENCY SQUAD  -  LEVEL 2", 34, Gold, CENTER,
            new Vector2(0, 60), new Vector2(1000, 50), FontStyles.Bold, 4f, TextAlignmentOptions.Center);

        fadeTitle = CreateText("Name", card.transform, "ROAD ACCIDENT", 90, RedBright, CENTER,
            new Vector2(0, -20), new Vector2(1400, 120), FontStyles.Bold, 4f, TextAlignmentOptions.Center);

        titleCard = card;
        fadeStart = Time.time;
    }

    GameObject MakeStretchBar(string name, bool top)
    {
        RectTransform rt = MakeRect(name, canvasT, new Vector2(0.5f, top ? 1f : 0f), Vector2.zero, new Vector2(0, 110));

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

    // ------------------------------------------------------------ FACE DRAWING

    void BuildFace(Transform parent, Vector2 pos, float s, Color skin, Color hair, float hairScale,
        bool beard, bool glasses, Color shirt, Color bg)
    {
        RectTransform root = MakeRect("Face", parent, CENTER, pos, new Vector2(s, s));

        Image bgI = root.gameObject.AddComponent<Image>();
        bgI.color = bg;
        bgI.raycastTarget = false;
        root.gameObject.AddComponent<RectMask2D>();
    

        Color skinDark = skin * 0.88f;
        skinDark.a = 1f;
        Color dark = new Color(0.08f, 0.07f, 0.07f);

        Dot(root, 0.95f * s, 0.8f * s, 0, -0.52f * s, shirt);
        Box(root, 0.2f * s, 0.24f * s, 0, -0.2f * s, skinDark);
        Dot(root, 0.62f * s * hairScale, 0.66f * s * hairScale, 0, 0.1f * s, hair);
        Dot(root, 0.08f * s, 0.14f * s, -0.29f * s, 0.03f * s, skinDark);
        Dot(root, 0.08f * s, 0.14f * s, 0.29f * s, 0.03f * s, skinDark);
        Dot(root, 0.56f * s, 0.66f * s, 0, 0f, skin);

        if (beard) Dot(root, 0.5f * s, 0.34f * s, 0, -0.16f * s, hair);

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
        Box(root, 0.17f * s, 0.025f * s, 0, -0.14f * s, new Color(0.55f, 0.15f, 0.15f));
    }

    Image Dot(Transform parent, float w, float h, float x, float y, Color col, float rot = 0f)
    {
        RectTransform rt = MakeRect("Dot", parent, CENTER, new Vector2(x, y), new Vector2(w, h));

        Image im = rt.gameObject.AddComponent<Image>();
        im.sprite = circleSprite;
        im.color = col;
        im.raycastTarget = false;

        rt.localRotation = Quaternion.Euler(0, 0, rot);
        return im;
    }

    Image Box(Transform parent, float w, float h, float x, float y, Color col, float rot = 0f)
    {
        RectTransform rt = MakeRect("Box", parent, CENTER, new Vector2(x, y), new Vector2(w, h));

        Image im = rt.gameObject.AddComponent<Image>();
        im.color = col;
        im.raycastTarget = false;

        rt.localRotation = Quaternion.Euler(0, 0, rot);
        return im;
    }

    // ------------------------------------------------------------ UI HELPERS

    Transform CreateCanvas()
    {
        GameObject go = new GameObject("Level2Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));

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

#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
        es.AddComponent<StandaloneInputModule>();
#endif
    }

    GameObject CreateCard(string name, Transform parent, Vector2 size, Color border, Color fill,
        int radius, out Transform content, float borderWidth = 4f)
    {
        GameObject root = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
        root.transform.SetParent(parent, false);

        RectTransform rt = root.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = CENTER;
        rt.sizeDelta = size;
        rt.anchoredPosition = Vector2.zero;

        Image outer = root.GetComponent<Image>();
        outer.sprite = GetRounded(radius);
        outer.type = Image.Type.Sliced;
        outer.color = border;

        GameObject inner = new GameObject("Fill", typeof(RectTransform), typeof(Image));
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

    Image CreateRounded(string name, Transform parent, Vector2 pos, Vector2 size, Color color, int radius)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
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

    TextMeshProUGUI CreateText(string name, Transform parent, string text, int fontSize, Color color,
        Vector2 anchor, Vector2 pos, Vector2 size, FontStyles style, float spacing, TextAlignmentOptions align)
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

    void ApplyButtonColors(Button b)
    {
        ColorBlock cb = b.colors;
        cb.normalColor = new Color(0.72f, 0.72f, 0.72f, 1f);
        cb.highlightedColor = Color.white;
        cb.pressedColor = new Color(0.5f, 0.5f, 0.5f, 1f);
        cb.selectedColor = new Color(0.72f, 0.72f, 0.72f, 1f);
        cb.disabledColor = new Color(0.4f, 0.4f, 0.4f, 1f);
        cb.fadeDuration = 0.1f;
        b.colors = cb;
    }

    Button CreateButton(string name, Transform parent, string label, Vector2 anchor, Vector2 pos,
        Vector2 size, UnityAction onClick, int fontSize = 26)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = anchor;
        rt.sizeDelta = size;
        rt.anchoredPosition = pos;

        Image img = go.GetComponent<Image>();
        img.sprite = GetRounded(Mathf.RoundToInt(size.y / 2f));
        img.type = Image.Type.Sliced;
        img.color = BtnBase;

        Button btn = go.GetComponent<Button>();
        btn.targetGraphic = img;
        ApplyButtonColors(btn);

        if (onClick != null) btn.onClick.AddListener(onClick);

        TextMeshProUGUI t = CreateText("Label", go.transform, label, fontSize, Color.white, CENTER,
            Vector2.zero, new Vector2(size.x - 30, size.y), FontStyles.Bold, 1f, TextAlignmentOptions.Center);
        t.enableAutoSizing = true;
        t.fontSizeMin = 14;
        t.fontSizeMax = fontSize;

        return btn;
    }

    void CreateCloseButton(Transform parent, UnityAction onClick)
    {
        GameObject go = new GameObject("CloseButton", typeof(RectTransform), typeof(Image), typeof(Button));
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
        cb.selectedColor = new Color(0.20f, 0.25f, 0.40f, 1f);
        cb.fadeDuration = 0.12f;
        btn.colors = cb;

        btn.onClick.AddListener(onClick);

        Image a = CreateRounded("CrossA", go.transform, Vector2.zero, new Vector2(22f, 5f), Color.white, 2);
        a.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);

        Image b = CreateRounded("CrossB", go.transform, Vector2.zero, new Vector2(22f, 5f), Color.white, 2);
        b.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -45f);
    }

    Sprite GetRounded(int radius)
    {
        if (spriteCache.TryGetValue(radius, out Sprite cached)) return cached;

        int size = radius * 2 + 6;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;

        float half = size / 2f;
        float bd = half - radius;
        Color[] pixels = new Color[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float px = Mathf.Abs(x + 0.5f - half);
                float py = Mathf.Abs(y + 0.5f - half);
                float dx = Mathf.Max(px - bd, 0f);
                float dy = Mathf.Max(py - bd, 0f);
                float d = Mathf.Sqrt(dx * dx + dy * dy) - radius;
                pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - d));
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();

        float border = radius + 2;

        Sprite s = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f),
            100f, 0, SpriteMeshType.FullRect, new Vector4(border, border, border, border));

        spriteCache[radius] = s;
        return s;
    }

    RectTransform MakeRect(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size)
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

    RectTransform MakeBar(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size,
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

    RectTransform MakeIcon(Transform parent, string name, Sprite sprite, Color color, Vector2 size)
    {
        RectTransform rt = MakeRect(name, parent, CENTER, Vector2.zero, size);

        Image im = rt.gameObject.AddComponent<Image>();
        im.sprite = sprite;
        im.color = color;
        im.raycastTarget = false;

        return rt;
    }

    void Open(GameObject g)
    {
        g.SetActive(true);

        CanvasGroup cg = g.GetComponent<CanvasGroup>();
        if (cg == null) cg = g.AddComponent<CanvasGroup>();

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

        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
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
                float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(s * 0.5f, s * 0.5f));
                px[y * s + x] = new Color(1, 1, 1, Mathf.Clamp01(s * 0.5f - dist));
            }
        }

        tex.SetPixels(px);
        tex.Apply();
        tex.filterMode = FilterMode.Bilinear;

        return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
    }
}
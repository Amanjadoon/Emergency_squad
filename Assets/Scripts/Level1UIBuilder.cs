using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using TMPro;

public class Level1UIBuilder : MonoBehaviour
{
    // Seconds after pressing Play before the Fire Alert appears
    public float introDelay = 10f;

    // ---------- Colors ----------
    static readonly Color Navy      = new Color(0.04f, 0.07f, 0.16f, 1f);
    static readonly Color NavyLight = new Color(0.09f, 0.14f, 0.28f, 1f);
    static readonly Color Red       = new Color(0.90f, 0.15f, 0.15f, 1f);
    static readonly Color RedBright = new Color(1.00f, 0.32f, 0.25f, 1f);
    static readonly Color Gold      = new Color(1.00f, 0.78f, 0.25f, 1f);
    static readonly Color SoftText  = new Color(0.80f, 0.86f, 0.95f, 1f);

    GameObject introPanel;
    GameObject vehiclePanel;
    GameObject lastPanel;
    GameObject dimOverlay;
    GameObject bigCross;
    GameObject envelope;
    Coroutine crossRoutine;
    TextMeshProUGUI pulseTitle;
    Dictionary<int, Sprite> spriteCache = new Dictionary<int, Sprite>();

    void Start()
    {
        EnsureEventSystem();
        Transform canvas = CreateCanvas();
        CreateDimOverlay(canvas);
        BuildIntroPanel(canvas);
        BuildVehiclePanel(canvas);
        BuildEnvelope(canvas);
        BuildBigCross(canvas);   // after the panels so it shows on top

        // everything starts hidden; the alert arrives after a delay
        introPanel.SetActive(false);
        vehiclePanel.SetActive(false);
        dimOverlay.SetActive(false);
        envelope.SetActive(false);
        lastPanel = introPanel;

        StartCoroutine(ShowIntroAfterDelay());
    }

    void Update()
    {
        if (pulseTitle != null && pulseTitle.gameObject.activeInHierarchy)
        {
            float t = Mathf.PingPong(Time.unscaledTime * 1.2f, 1f);
            pulseTitle.color = Color.Lerp(Red, RedBright, t);
        }

        // envelope gently pulses so the player notices it
        if (envelope != null && envelope.activeInHierarchy)
        {
            float s = 1f + 0.08f * Mathf.Sin(Time.unscaledTime * 4f);
            envelope.transform.localScale = Vector3.one * s;
        }
    }

    IEnumerator ShowIntroAfterDelay()
    {
        yield return new WaitForSeconds(introDelay);
        ShowIntro();
    }

    // =====================================================
    //  PANELS
    // =====================================================

    void BuildIntroPanel(Transform parent)
    {
        Transform content;
        introPanel = CreateCard("IntroPanel", parent, new Vector2(960, 560), Red, Navy, 30, out content);

        // Badge
        Image badge = CreateRounded("Badge", content, new Vector2(0, 215), new Vector2(280, 42),
                                    new Color(0.55f, 0.08f, 0.08f, 1f), 21);
        CreateText("BadgeText", badge.transform, "EMERGENCY CALL", 20, Color.white,
                   Vector2.zero, new Vector2(280, 42), FontStyles.Bold, 5f);

        // Title
        pulseTitle = CreateText("Title", content, "FIRE ALERT!", 78, Red,
                                new Vector2(0, 135), new Vector2(860, 110), FontStyles.Bold, 4f);

        // Divider
        CreateRounded("Divider", content, new Vector2(0, 75), new Vector2(140, 5), Red, 2);

        // Description
        CreateText("Description", content,
                   "A fire has broken out in a building.\nReach the location quickly and save lives.",
                   30, SoftText, new Vector2(0, 0), new Vector2(780, 110), FontStyles.Normal, 0f);

        // Info chips
        CreateChip(content, new Vector2(-200, -100), new Vector2(340, 90), "LOCATION", "Residential Area");
        CreateChip(content, new Vector2(200, -100), new Vector2(340, 90), "DISTANCE", "450 m");

        // Continue button
        CreateButton("ContinueButton", content, "CONTINUE >", new Vector2(0, -215),
                     new Vector2(320, 72), ShowVehicleChoice);

        // Corner X -> shrinks into the envelope
        CreateCloseButton(content, CloseToEnvelope);
    }

    void BuildVehiclePanel(Transform parent)
    {
        Transform content;
        vehiclePanel = CreateCard("VehiclePanel", parent, new Vector2(1120, 620), Red, Navy, 30, out content);

        CreateText("Title", content, "CHOOSE YOUR VEHICLE", 54, Color.white,
                   new Vector2(0, 240), new Vector2(900, 80), FontStyles.Bold, 4f);
        CreateText("Subtitle", content, "Pick the right vehicle for this emergency", 26, SoftText,
                   new Vector2(0, 185), new Vector2(900, 40), FontStyles.Italic, 0f);
        CreateRounded("Divider", content, new Vector2(0, 150), new Vector2(140, 5), Red, 2);

        // Fire Brigade = correct -> spawns the truck. The other two = wrong -> big cross.
        CreateVehicleCard(content, new Vector2(-350, -35), "FB", "Fire Brigade",
                          "Water tanker with hoses and ladders", new Color(0.90f, 0.20f, 0.15f), OnFireBrigadeChosen);
        CreateVehicleCard(content, new Vector2(0, -35), "AMB", "Ambulance",
                          "Medical team and emergency care", new Color(0.20f, 0.75f, 0.45f), ShowWrongCross);
        CreateVehicleCard(content, new Vector2(350, -35), "PD", "Police Car",
                          "Patrol unit for law and order", new Color(0.25f, 0.55f, 0.95f), ShowWrongCross);

        CreateButton("BackButton", content, "< BACK", new Vector2(0, -260),
                     new Vector2(200, 56), ShowIntro);

        // Corner X -> shrinks into the envelope
        CreateCloseButton(content, CloseToEnvelope);
    }

    void CreateVehicleCard(Transform parent, Vector2 pos, string initials, string vehicleName,
                           string description, Color accent, UnityAction onClick)
    {
        Transform content;
        GameObject card = CreateCard(vehicleName + "Card", parent, new Vector2(300, 330),
                                     accent, NavyLight, 24, out content, 3f);
        card.GetComponent<RectTransform>().anchoredPosition = pos;

        // Whole card is a button with a hover tint
        Button btn = card.AddComponent<Button>();
        btn.targetGraphic = card.GetComponent<Image>();
        ColorBlock cb = btn.colors;
        cb.normalColor      = new Color(0.65f, 0.65f, 0.65f, 1f);
        cb.highlightedColor = Color.white;
        cb.pressedColor     = new Color(0.45f, 0.45f, 0.45f, 1f);
        cb.selectedColor    = new Color(0.65f, 0.65f, 0.65f, 1f);
        cb.fadeDuration     = 0.12f;
        btn.colors = cb;
        if (onClick != null) btn.onClick.AddListener(onClick);

        // Icon circle
        Image circle = CreateRounded("Icon", content, new Vector2(0, 75), new Vector2(120, 120), accent, 60);
        CreateText("Initials", circle.transform, initials, 42, Color.white,
                   Vector2.zero, new Vector2(120, 120), FontStyles.Bold, 0f);

        CreateText("Name", content, vehicleName, 34, Color.white,
                   new Vector2(0, -25), new Vector2(270, 50), FontStyles.Bold, 0f);
        CreateText("Desc", content, description, 21, SoftText,
                   new Vector2(0, -90), new Vector2(250, 90), FontStyles.Normal, 0f);
    }

    void CreateChip(Transform parent, Vector2 pos, Vector2 size, string label, string value)
    {
        Image chip = CreateRounded(label + "Chip", parent, pos, size, NavyLight, 18);
        CreateText("Label", chip.transform, label, 18, Gold,
                   new Vector2(0, 20), new Vector2(size.x, 30), FontStyles.Bold, 4f);
        CreateText("Value", chip.transform, value, 32, Color.white,
                   new Vector2(0, -14), new Vector2(size.x, 44), FontStyles.Bold, 0f);
    }

    // =====================================================
    //  ENVELOPE (top-right corner)
    // =====================================================

    void BuildEnvelope(Transform parent)
    {
        Transform content;
        envelope = CreateCard("EnvelopeButton", parent, new Vector2(124, 88),
                              Red, new Color(0.96f, 0.93f, 0.86f, 1f), 16, out content, 4f);

        RectTransform rt = envelope.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(-95, -75);

        // flap (two bars forming a "V")
        Image left = CreateRounded("FlapL", content, new Vector2(-17, 10), new Vector2(66, 5),
                                   new Color(0.55f, 0.08f, 0.08f, 1f), 2);
        left.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -28f);
        Image right = CreateRounded("FlapR", content, new Vector2(17, 10), new Vector2(66, 5),
                                    new Color(0.55f, 0.08f, 0.08f, 1f), 2);
        right.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 28f);

        // red "new message" dot
        Image dot = CreateRounded("Dot", envelope.transform, new Vector2(58, 38), new Vector2(30, 30),
                                  RedBright, 15);
        CreateText("DotText", dot.transform, "!", 22, Color.white, Vector2.zero,
                   new Vector2(30, 30), FontStyles.Bold, 0f);

        // make it clickable
        Button btn = envelope.AddComponent<Button>();
        btn.targetGraphic = envelope.GetComponent<Image>();
        ColorBlock cb = btn.colors;
        cb.normalColor      = Color.white;
        cb.highlightedColor = new Color(1f, 0.85f, 0.85f, 1f);
        cb.pressedColor     = new Color(0.75f, 0.75f, 0.75f, 1f);
        cb.selectedColor    = Color.white;
        cb.fadeDuration     = 0.1f;
        btn.colors = cb;
        btn.onClick.AddListener(OpenFromEnvelope);
    }

    void CloseToEnvelope()
    {
        StopAllCoroutines();
        introPanel.SetActive(false);
        vehiclePanel.SetActive(false);
        bigCross.SetActive(false);
        dimOverlay.SetActive(false);
        envelope.SetActive(true);
    }

    void OpenFromEnvelope()
    {
        if (lastPanel == vehiclePanel) ShowVehicleChoice();
        else ShowIntro();
    }

    // =====================================================
    //  FIRE BRIGADE CHOSEN
    // =====================================================

    void OnFireBrigadeChosen()
    {
        ClosePanels();
        FireTruckSpawner.Spawn();
    }

    // =====================================================
    //  SHOW / HIDE (with animation)
    // =====================================================

    void ShowIntro()
    {
        StopAllCoroutines();
        envelope.SetActive(false);
        dimOverlay.SetActive(true);
        vehiclePanel.SetActive(false);
        introPanel.SetActive(true);
        bigCross.SetActive(false);
        lastPanel = introPanel;
        StartCoroutine(AnimateIn(introPanel));
    }

    void ShowVehicleChoice()
    {
        StopAllCoroutines();
        envelope.SetActive(false);
        dimOverlay.SetActive(true);
        introPanel.SetActive(false);
        vehiclePanel.SetActive(true);
        bigCross.SetActive(false);
        lastPanel = vehiclePanel;
        StartCoroutine(AnimateIn(vehiclePanel));
    }

    // closes everything for good (mission started)
    void ClosePanels()
    {
        StopAllCoroutines();
        introPanel.SetActive(false);
        vehiclePanel.SetActive(false);
        bigCross.SetActive(false);
        dimOverlay.SetActive(false);
        envelope.SetActive(false);
    }

    IEnumerator AnimateIn(GameObject panel)
    {
        CanvasGroup cg = panel.GetComponent<CanvasGroup>();
        RectTransform rt = panel.GetComponent<RectTransform>();
        float duration = 0.35f;
        float t = 0f;

        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.SmoothStep(0f, 1f, t / duration);
            cg.alpha = k;
            rt.localScale = Vector3.one * Mathf.Lerp(0.88f, 1f, k);
            yield return null;
        }
        cg.alpha = 1f;
        rt.localScale = Vector3.one;
    }

    // =====================================================
    //  BIG WRONG-CHOICE CROSS
    // =====================================================

    void BuildBigCross(Transform parent)
    {
        bigCross = new GameObject("WrongCross", typeof(RectTransform), typeof(CanvasGroup));
        bigCross.transform.SetParent(parent, false);

        RectTransform rt = bigCross.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(500, 500);
        rt.anchoredPosition = Vector2.zero;

        CreateRounded("Glow", bigCross.transform, Vector2.zero, new Vector2(340, 340),
                      new Color(0.9f, 0.15f, 0.15f, 0.25f), 170);
        CreateRounded("Circle", bigCross.transform, Vector2.zero, new Vector2(260, 260), Red, 130);
        CreateCrossIcon(bigCross.transform, Vector2.zero, 150f, 34f, Color.white);

        CreateText("WrongText", bigCross.transform, "WRONG CHOICE", 40, Color.white,
                   new Vector2(0, -190), new Vector2(600, 60), FontStyles.Bold, 4f);
        CreateText("Hint", bigCross.transform, "Think again - which vehicle puts out fires?", 24, SoftText,
                   new Vector2(0, -238), new Vector2(700, 40), FontStyles.Italic, 0f);

        bigCross.SetActive(false);
    }

    void ShowWrongCross()
    {
        bigCross.SetActive(true);
        bigCross.transform.SetAsLastSibling();
        if (crossRoutine != null) StopCoroutine(crossRoutine);
        crossRoutine = StartCoroutine(AnimateCross());
    }

    IEnumerator AnimateCross()
    {
        CanvasGroup cg = bigCross.GetComponent<CanvasGroup>();
        RectTransform rt = bigCross.GetComponent<RectTransform>();
        cg.alpha = 1f;

        // pop in (grows a bit too big)
        float t = 0f, d = 0.25f;
        while (t < d)
        {
            t += Time.unscaledDeltaTime;
            rt.localScale = Vector3.one * Mathf.Lerp(0.3f, 1.12f, Mathf.SmoothStep(0f, 1f, t / d));
            yield return null;
        }
        // settle back to normal size
        t = 0f; d = 0.1f;
        while (t < d)
        {
            t += Time.unscaledDeltaTime;
            rt.localScale = Vector3.one * Mathf.Lerp(1.12f, 1f, t / d);
            yield return null;
        }

        yield return new WaitForSecondsRealtime(0.9f);

        // fade out
        t = 0f; d = 0.4f;
        while (t < d)
        {
            t += Time.unscaledDeltaTime;
            cg.alpha = 1f - (t / d);
            yield return null;
        }
        bigCross.SetActive(false);
    }

    // =====================================================
    //  BUILDING BLOCKS
    // =====================================================

    Transform CreateCanvas()
    {
        GameObject go = new GameObject("Level1UI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;

        CanvasScaler scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        return go.transform;
    }

    void CreateDimOverlay(Transform parent)
    {
        GameObject go = new GameObject("DimOverlay", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        dimOverlay = go;

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        go.GetComponent<Image>().color = new Color(0f, 0f, 0.03f, 0.65f);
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

    // Card = colored border (outer) + filled inner area. Returns the outer object.
    GameObject CreateCard(string name, Transform parent, Vector2 size, Color border, Color fill,
                          int radius, out Transform content, float borderWidth = 4f)
    {
        GameObject root = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
        root.transform.SetParent(parent, false);
        RectTransform rt = root.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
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
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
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
                               Vector2 pos, Vector2 size, FontStyles style, float spacing)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);

        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        t.text = text;
        t.fontSize = fontSize;
        t.color = color;
        t.fontStyle = style;
        t.characterSpacing = spacing;
        t.alignment = TextAlignmentOptions.Center;
        t.raycastTarget = false;

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size;
        rt.anchoredPosition = pos;
        return t;
    }

    Button CreateButton(string name, Transform parent, string label, Vector2 pos, Vector2 size,
                        UnityAction onClick)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size;
        rt.anchoredPosition = pos;

        Image img = go.GetComponent<Image>();
        img.sprite = GetRounded(Mathf.RoundToInt(size.y / 2f));
        img.type = Image.Type.Sliced;
        img.color = Color.white;

        Button btn = go.GetComponent<Button>();
        btn.targetGraphic = img;
        ColorBlock cb = btn.colors;
        cb.normalColor      = Red;
        cb.highlightedColor = RedBright;
        cb.pressedColor     = new Color(0.60f, 0.08f, 0.08f, 1f);
        cb.selectedColor    = Red;
        cb.fadeDuration     = 0.12f;
        btn.colors = cb;
        if (onClick != null) btn.onClick.AddListener(onClick);

        CreateText("Label", go.transform, label, 30, Color.white, Vector2.zero, size,
                   FontStyles.Bold, 3f);
        return btn;
    }

    // Cross icon made from two rotated bars
    void CreateCrossIcon(Transform parent, Vector2 pos, float length, float thickness, Color color)
    {
        int r = Mathf.Max(2, Mathf.RoundToInt(thickness / 2f));
        Image a = CreateRounded("CrossA", parent, pos, new Vector2(length, thickness), color, r);
        a.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        Image b = CreateRounded("CrossB", parent, pos, new Vector2(length, thickness), color, r);
        b.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -45f);
    }

    // Small round X button in the top-right corner of a panel
    void CreateCloseButton(Transform parent, UnityAction onClick)
    {
        GameObject go = new GameObject("CloseButton", typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
        rt.sizeDelta = new Vector2(54, 54);
        rt.anchoredPosition = new Vector2(-40, -40);

        Image img = go.GetComponent<Image>();
        img.sprite = GetRounded(27);
        img.type = Image.Type.Sliced;
        img.color = Color.white;

        Button btn = go.GetComponent<Button>();
        btn.targetGraphic = img;
        ColorBlock cb = btn.colors;
        cb.normalColor      = new Color(0.20f, 0.25f, 0.40f, 1f);
        cb.highlightedColor = Red;
        cb.pressedColor     = new Color(0.60f, 0.08f, 0.08f, 1f);
        cb.selectedColor    = new Color(0.20f, 0.25f, 0.40f, 1f);
        cb.fadeDuration     = 0.12f;
        btn.colors = cb;
        btn.onClick.AddListener(onClick);

        CreateCrossIcon(go.transform, Vector2.zero, 24f, 5f, Color.white);
    }

    // Draws a rounded-rectangle sprite in code (no image files needed)
    Sprite GetRounded(int radius)
    {
        if (spriteCache.TryGetValue(radius, out Sprite cached)) return cached;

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
                float a = Mathf.Clamp01(0.5f - d);
                pixels[y * size + x] = new Color(1f, 1f, 1f, a);
            }
        }

        tex.SetPixels(pixels);
        tex.Apply();

        float border = radius + 2;
        Sprite s = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f),
                                 100f, 0, SpriteMeshType.FullRect,
                                 new Vector4(border, border, border, border));
        spriteCache[radius] = s;
        return s;
    }
}
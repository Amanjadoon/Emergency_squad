using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class MissionChecklistUI : MonoBehaviour
{
    // ----- Edit your missions here -----
    public string[] missions = new string[]
    {
        "Choose the correct vehicle",
        "Drive to the fire location",
        "Pick the right equipment",
        "Extinguish the fire"
    };

    // ----- Colors -----
    static readonly Color Navy      = new Color(0.04f, 0.07f, 0.16f, 1f);
    static readonly Color NavyLight = new Color(0.09f, 0.14f, 0.28f, 1f);
    static readonly Color Red       = new Color(0.90f, 0.15f, 0.15f, 1f);
    static readonly Color Green     = new Color(0.20f, 0.78f, 0.40f, 1f);
    static readonly Color Gold      = new Color(1.00f, 0.78f, 0.25f, 1f);
    static readonly Color SoftText  = new Color(0.80f, 0.86f, 0.95f, 1f);

    class Item
    {
        public Image box;
        public GameObject tick;
        public TextMeshProUGUI label;
        public bool done;
    }

    List<Item> items = new List<Item>();
    TextMeshProUGUI counter;
    Dictionary<int, Sprite> spriteCache = new Dictionary<int, Sprite>();

    void Start()
    {
        EnsureEventSystem();
        Transform canvas = CreateCanvas();
        BuildPanel(canvas);
        Refresh();
    }

    void Update()
    {
        // Preview only: press 1-4 to tick / untick a mission
#if ENABLE_INPUT_SYSTEM
        Keyboard kb = Keyboard.current;
        if (kb == null) return;
        if (kb.digit1Key.wasPressedThisFrame) Toggle(0);
        if (kb.digit2Key.wasPressedThisFrame) Toggle(1);
        if (kb.digit3Key.wasPressedThisFrame) Toggle(2);
        if (kb.digit4Key.wasPressedThisFrame) Toggle(3);
#else
        if (Input.GetKeyDown(KeyCode.Alpha1)) Toggle(0);
        if (Input.GetKeyDown(KeyCode.Alpha2)) Toggle(1);
        if (Input.GetKeyDown(KeyCode.Alpha3)) Toggle(2);
        if (Input.GetKeyDown(KeyCode.Alpha4)) Toggle(3);
#endif
    }

    // Other scripts can call this later: checklist.SetDone(0, true);
    public void SetDone(int index, bool value)
    {
        if (index < 0 || index >= items.Count) return;
        items[index].done = value;
        Refresh();
    }

    void Toggle(int index)
    {
        if (index < 0 || index >= items.Count) return;
        items[index].done = !items[index].done;
        Refresh();
    }

    void Refresh()
    {
        int count = 0;
        foreach (Item it in items)
        {
            it.tick.SetActive(it.done);
            it.box.color = it.done ? Green : new Color(0.55f, 0.62f, 0.78f, 1f);
            it.label.fontStyle = it.done ? FontStyles.Strikethrough : FontStyles.Normal;
            it.label.color = it.done ? new Color(0.5f, 0.58f, 0.7f, 1f) : Color.white;
            if (it.done) count++;
        }
        counter.text = count + " / " + items.Count;
        counter.color = (count == items.Count) ? Green : Gold;
    }

    // =====================================================
    //  BUILD
    // =====================================================

    void BuildPanel(Transform parent)
    {
        float rowH = 48f;
        float width = 560f;
        float height = 120f + rowH * missions.Length;

        // outer red border
        GameObject root = new GameObject("MissionPanel", typeof(RectTransform), typeof(Image));
        root.transform.SetParent(parent, false);
        RectTransform rt = root.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.sizeDelta = new Vector2(width, height);
        rt.anchoredPosition = new Vector2(0, -25);

        Image outer = root.GetComponent<Image>();
        outer.sprite = GetRounded(24);
        outer.type = Image.Type.Sliced;
        outer.color = Red;
        outer.raycastTarget = false;

        // inner navy fill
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

        // header
        CreateText("Header", c, "MISSIONS", 30, Color.white, new Vector2(-width / 2f + 150, top - 38),
                   new Vector2(260, 44), FontStyles.Bold, 5f, TextAlignmentOptions.Left);
        counter = CreateText("Counter", c, "0 / 0", 28, Gold, new Vector2(width / 2f - 110, top - 38),
                   new Vector2(140, 44), FontStyles.Bold, 2f, TextAlignmentOptions.Right);
        CreateRounded("Divider", c, new Vector2(0, top - 72), new Vector2(width - 60, 3), Red, 1);

        // rows
        for (int i = 0; i < missions.Length; i++)
        {
            float y = top - 105f - i * rowH;
            Item it = new Item();

            // checkbox
            it.box = CreateRounded("Box" + i, c, new Vector2(-width / 2f + 50, y), new Vector2(32, 32),
                                   new Color(0.55f, 0.62f, 0.78f, 1f), 9);
            CreateRounded("BoxInner" + i, it.box.transform, Vector2.zero, new Vector2(26, 26), NavyLight, 7);

            // tick (two small rotated bars)
            it.tick = new GameObject("Tick" + i, typeof(RectTransform));
            it.tick.transform.SetParent(it.box.transform, false);
            RectTransform trt = it.tick.GetComponent<RectTransform>();
            trt.anchorMin = trt.anchorMax = new Vector2(0.5f, 0.5f);
            trt.sizeDelta = Vector2.zero;
            trt.anchoredPosition = Vector2.zero;

            // box turns green when done, so the inner dark square is hidden by drawing a green square on top
            CreateRounded("TickBg", it.tick.transform, Vector2.zero, new Vector2(26, 26), Green, 7);
            Image s = CreateRounded("TickShort", it.tick.transform, new Vector2(-5, -2), new Vector2(12, 5), Color.white, 2);
            s.rectTransform.localRotation = Quaternion.Euler(0, 0, -45);
            Image l = CreateRounded("TickLong", it.tick.transform, new Vector2(4, 2), new Vector2(22, 5), Color.white, 2);
            l.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);

            // label
            it.label = CreateText("Label" + i, c, missions[i], 26, Color.white,
                                  new Vector2(20, y), new Vector2(width - 140, 40),
                                  FontStyles.Normal, 0f, TextAlignmentOptions.Left);

            items.Add(it);
        }
    }

    // =====================================================
    //  HELPERS
    // =====================================================

    Transform CreateCanvas()
    {
        GameObject go = new GameObject("MissionHUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 40;

        CanvasScaler scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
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
                               Vector2 pos, Vector2 size, FontStyles style, float spacing,
                               TextAlignmentOptions align)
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
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size;
        rt.anchoredPosition = pos;
        return t;
    }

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
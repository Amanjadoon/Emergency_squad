using UnityEngine;
using UnityEngine.UI;
using TMPro;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class MapSystem : MonoBehaviour
{
    public float miniHalfSize = 60f;     // minimap shows 120 m across

    static readonly Color Navy    = new Color(0.04f, 0.07f, 0.16f, 1f);
    static readonly Color Red     = new Color(0.90f, 0.15f, 0.15f, 1f);
    static readonly Color Blue    = new Color(0.25f, 0.60f, 1.00f, 1f);
    static readonly Color Gold    = new Color(1.00f, 0.78f, 0.25f, 1f);

    class View
    {
        public RectTransform root;
        public Camera cam;
        public RectTransform fire, me;
        public float w, h;
    }

    View mini, big;
    GameObject bigRoot;
    bool bigOpen;
    GameObject player;
    Transform truck;
    Transform fireTf;
    float nextFind;
    Sprite roundSprite;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (FindFirstObjectByType<Level1UIBuilder>() == null) return;
        new GameObject("MapSystem").AddComponent<MapSystem>();
    }

    void Start()
    {
        GameObject cv = new GameObject("MapCanvas", typeof(Canvas), typeof(CanvasScaler));
        Canvas canvas = cv.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 45;
        CanvasScaler sc = cv.GetComponent<CanvasScaler>();
        sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sc.referenceResolution = new Vector2(1920, 1080);
        sc.matchWidthOrHeight = 0.5f;

        mini = BuildView(cv.transform, "Mini", new Vector2(300, 300), 512, 512, 24, 22f, 26f);
        RectTransform mr = mini.root.parent.parent as RectTransform;   // outer border object
        mr.anchorMin = mr.anchorMax = new Vector2(1f, 0f);
        mr.pivot = new Vector2(1f, 0f);
        mr.anchoredPosition = new Vector2(-30, 55);
        Label(mr, "MAP  (M = big map)", 20, new Vector2(0, -22), new Vector2(300, 30), true);

        // big map (hidden until M is pressed)
        bigRoot = new GameObject("BigMap", typeof(RectTransform));
        bigRoot.transform.SetParent(cv.transform, false);
        RectTransform brt = bigRoot.GetComponent<RectTransform>();
        brt.anchorMin = Vector2.zero; brt.anchorMax = Vector2.one;
        brt.offsetMin = brt.offsetMax = Vector2.zero;

        GameObject dim = new GameObject("Dim", typeof(RectTransform), typeof(Image));
        dim.transform.SetParent(bigRoot.transform, false);
        RectTransform drt = dim.GetComponent<RectTransform>();
        drt.anchorMin = Vector2.zero; drt.anchorMax = Vector2.one;
        drt.offsetMin = drt.offsetMax = Vector2.zero;
        dim.GetComponent<Image>().color = new Color(0f, 0f, 0.03f, 0.6f);
        dim.GetComponent<Image>().raycastTarget = false;

        big = BuildView(bigRoot.transform, "Big", new Vector2(1100, 760), 1100, 760, 30, 30f, 36f);
        Label(big.root.parent.parent as RectTransform, "CITY MAP", 40, new Vector2(0, 410), new Vector2(600, 60), false);
        Label(big.root.parent.parent as RectTransform, "Press M to close", 24, new Vector2(0, -410), new Vector2(600, 40), true);

        big.cam.enabled = false;
        bigRoot.SetActive(false);
    }

    View BuildView(Transform parent, string name, Vector2 size, int rtW, int rtH,
                   int radius, float meSize, float fireSize)
    {
        View v = new View { w = size.x, h = size.y };

        // red border
        GameObject border = new GameObject(name + "Border", typeof(RectTransform), typeof(Image));
        border.transform.SetParent(parent, false);
        RectTransform brt = border.GetComponent<RectTransform>();
        brt.anchorMin = brt.anchorMax = new Vector2(0.5f, 0.5f);
        brt.sizeDelta = size + new Vector2(10, 10);
        brt.anchoredPosition = Vector2.zero;
        Image bi = border.GetComponent<Image>();
        bi.sprite = Rounded(radius);
        bi.type = Image.Type.Sliced;
        bi.color = Red;
        bi.raycastTarget = false;

        // clipping area
        GameObject clip = new GameObject(name + "Clip", typeof(RectTransform), typeof(Image), typeof(Mask));
        clip.transform.SetParent(border.transform, false);
        RectTransform crt = clip.GetComponent<RectTransform>();
        crt.anchorMin = crt.anchorMax = new Vector2(0.5f, 0.5f);
        crt.sizeDelta = size;
        crt.anchoredPosition = Vector2.zero;
        Image ci = clip.GetComponent<Image>();
        ci.sprite = Rounded(radius - 3);
        ci.type = Image.Type.Sliced;
        ci.color = Navy;
        ci.raycastTarget = false;
        clip.GetComponent<Mask>().showMaskGraphic = false;

        // the map picture
        GameObject pic = new GameObject(name + "Picture", typeof(RectTransform), typeof(RawImage));
        pic.transform.SetParent(clip.transform, false);
        RectTransform prt = pic.GetComponent<RectTransform>();
        prt.anchorMin = Vector2.zero; prt.anchorMax = Vector2.one;
        prt.offsetMin = prt.offsetMax = Vector2.zero;
        RenderTexture rtex = new RenderTexture(rtW, rtH, 16);
        RawImage raw = pic.GetComponent<RawImage>();
        raw.texture = rtex;
        raw.raycastTarget = false;
        v.root = prt;

        // top-down camera
        GameObject cg = new GameObject(name + "MapCam");
        cg.transform.SetParent(transform, false);
        Camera cam = cg.AddComponent<Camera>();
        cam.orthographic = true;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Navy;
        cam.nearClipPlane = 1f;
        cam.farClipPlane = 1500f;
        cam.targetTexture = rtex;
        cam.depth = -20;
        cam.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        v.cam = cam;

        // markers
        v.fire = Marker(pic.transform, "Fire", fireSize, Red, "!");
        v.me = Marker(pic.transform, "Me", meSize, Blue, "");
        GameObject nub = new GameObject("Nose", typeof(RectTransform), typeof(Image));
        nub.transform.SetParent(v.me, false);
        RectTransform nrt = nub.GetComponent<RectTransform>();
        nrt.anchorMin = nrt.anchorMax = new Vector2(0.5f, 0.5f);
        nrt.sizeDelta = new Vector2(meSize * 0.45f, meSize * 0.45f);
        nrt.anchoredPosition = new Vector2(0, meSize * 0.62f);
        Image ni = nub.GetComponent<Image>();
        ni.sprite = Rounded(8);
        ni.type = Image.Type.Sliced;
        ni.color = Color.white;
        ni.raycastTarget = false;
        return v;
    }

    RectTransform Marker(Transform parent, string name, float size, Color color, string text)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(size, size);
        Image img = go.GetComponent<Image>();
        img.sprite = Rounded(Mathf.RoundToInt(size / 2f));
        img.type = Image.Type.Sliced;
        img.color = color;
        img.raycastTarget = false;

        // white ring
        GameObject ring = new GameObject("Core", typeof(RectTransform), typeof(Image));
        ring.transform.SetParent(go.transform, false);
        RectTransform rr = ring.GetComponent<RectTransform>();
        rr.anchorMin = rr.anchorMax = new Vector2(0.5f, 0.5f);
        rr.sizeDelta = new Vector2(size - 8, size - 8);
        Image ri = ring.GetComponent<Image>();
        ri.sprite = Rounded(Mathf.RoundToInt((size - 8) / 2f));
        ri.type = Image.Type.Sliced;
        ri.color = color;
        ri.raycastTarget = false;

        if (text != "")
        {
            GameObject tg = new GameObject("T", typeof(RectTransform));
            tg.transform.SetParent(go.transform, false);
            TextMeshProUGUI t = tg.AddComponent<TextMeshProUGUI>();
            t.text = text;
            t.fontSize = size * 0.8f;
            t.fontStyle = FontStyles.Bold;
            t.alignment = TextAlignmentOptions.Center;
            t.color = Color.white;
            t.raycastTarget = false;
            RectTransform trt = tg.GetComponent<RectTransform>();
            trt.anchorMin = trt.anchorMax = new Vector2(0.5f, 0.5f);
            trt.sizeDelta = new Vector2(size, size);
            trt.anchoredPosition = Vector2.zero;
        }
        return rt;
    }

    void Label(RectTransform parent, string text, int fontSize, Vector2 pos, Vector2 size, bool small)
    {
        GameObject go = new GameObject("Label", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        t.text = text;
        t.fontSize = fontSize;
        t.fontStyle = FontStyles.Bold;
        t.alignment = TextAlignmentOptions.Center;
        t.color = small ? Color.white : Gold;
        t.raycastTarget = false;
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size;
        rt.anchoredPosition = pos;
    }

    // =====================================================
    //  UPDATE
    // =====================================================

    void Update()
    {
        bool mPressed = false;
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null) mPressed = Keyboard.current.mKey.wasPressedThisFrame;
#else
        mPressed = Input.GetKeyDown(KeyCode.M);
#endif
        if (mPressed) SetBig(!bigOpen);

        FindThings();
        Transform target = GetTarget();
        if (target == null) return;

        Vector3 t = target.position;
        bool haveFire = fireTf != null;
        Vector3 f = haveFire ? fireTf.position : t;
        float yaw = target.eulerAngles.y;

        // minimap follows the player / truck
        PlaceCam(mini.cam, t, miniHalfSize);
        UpdateMarkers(mini, t, miniHalfSize, f, haveFire, t, yaw, true);

        // big map shows both the player and the fire
        if (bigOpen)
        {
            Vector3 c = haveFire ? (t + f) * 0.5f : t;
            float aspect = big.w / big.h;
            float ex = haveFire ? Mathf.Abs(t.x - f.x) * 0.5f : 0f;
            float ez = haveFire ? Mathf.Abs(t.z - f.z) * 0.5f : 0f;
            float half = Mathf.Max(100f, Mathf.Max(ez, ex / aspect) * 1.4f + 40f);
            PlaceCam(big.cam, c, half);
            UpdateMarkers(big, c, half, f, haveFire, t, yaw, false);
        }
    }

    void SetBig(bool open)
    {
        bigOpen = open;
        bigRoot.SetActive(open);
        big.cam.enabled = open;
    }

    void PlaceCam(Camera cam, Vector3 center, float half)
    {
        cam.orthographicSize = half;
        cam.transform.position = new Vector3(center.x, 400f, center.z);
        cam.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
    }

    void UpdateMarkers(View v, Vector3 center, float half, Vector3 firePos, bool haveFire,
                       Vector3 mePos, float yaw, bool clampToEdge)
    {
        float halfW = half * (v.w / v.h);

        // me
        v.me.anchoredPosition = ToMap(v, mePos, center, halfW, half, false);
        v.me.localRotation = Quaternion.Euler(0f, 0f, -yaw);

        // fire
        v.fire.gameObject.SetActive(haveFire);
        if (haveFire)
        {
            v.fire.anchoredPosition = ToMap(v, firePos, center, halfW, half, clampToEdge);
            float pulse = 1f + 0.15f * Mathf.Sin(Time.unscaledTime * 5f);
            v.fire.localScale = Vector3.one * pulse;
        }
    }

    Vector2 ToMap(View v, Vector3 world, Vector3 center, float halfW, float halfH, bool clampToEdge)
    {
        float nx = (world.x - center.x) / halfW;
        float ny = (world.z - center.z) / halfH;
        if (clampToEdge)
        {
            float m = Mathf.Max(Mathf.Abs(nx), Mathf.Abs(ny));
            if (m > 0.88f) { nx *= 0.88f / m; ny *= 0.88f / m; }
        }
        return new Vector2(nx * v.w * 0.5f, ny * v.h * 0.5f);
    }

    void FindThings()
    {
        if (Time.unscaledTime < nextFind) return;
        nextFind = Time.unscaledTime + 0.5f;

        if (player == null)
        {
            CharacterController cc = FindFirstObjectByType<CharacterController>();
            if (cc != null) player = cc.gameObject;
        }
        if (truck == null)
        {
            GameObject t = GameObject.Find("FireTruck");
            if (t != null) truck = t.transform;
        }
        if (fireTf == null)
        {
            GameObject f = GameObject.Find("FireSite");
            if (f == null) f = GameObject.Find("HouseFire");
            if (f != null) fireTf = f.transform;
        }
    }

    Transform GetTarget()
    {
        if (player != null && player.activeInHierarchy) return player.transform;
        if (truck != null) return truck;
        return player != null ? player.transform : null;
    }

    // =====================================================
    //  ROUNDED SPRITE
    // =====================================================

    Sprite Rounded(int radius)
    {
        radius = Mathf.Max(4, radius);
        int size = radius * 2 + 6;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        float half = size / 2f;
        float b = half - radius;
        Color[] px = new Color[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float ax = Mathf.Abs(x + 0.5f - half);
                float ay = Mathf.Abs(y + 0.5f - half);
                float dx = Mathf.Max(ax - b, 0f);
                float dy = Mathf.Max(ay - b, 0f);
                float d = Mathf.Sqrt(dx * dx + dy * dy) - radius;
                px[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - d));
            }
        tex.SetPixels(px);
        tex.Apply();
        float border = radius + 2;
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                             SpriteMeshType.FullRect, new Vector4(border, border, border, border));
    }
}
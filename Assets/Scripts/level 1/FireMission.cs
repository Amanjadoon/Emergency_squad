using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class FireMission : MonoBehaviour
{
    public float arriveDistance = 22f;

    Vector3 firePos;
    float arriveRadius;
    Transform truck;
    bool arrived;
    bool truckArrived;
    public float walkDistance = 14f;
    Light fireLight;
    MissionChecklistUI checklist;
    GameObject uiRoot;
    TextMeshProUGUI hintText;
    Dictionary<int, Sprite> spriteCache = new Dictionary<int, Sprite>();

    static readonly Color Navy      = new Color(0.04f, 0.07f, 0.16f, 1f);
    static readonly Color NavyLight = new Color(0.09f, 0.14f, 0.28f, 1f);
    static readonly Color Red       = new Color(0.90f, 0.15f, 0.15f, 1f);
    static readonly Color Gold      = new Color(1.00f, 0.78f, 0.25f, 1f);
    static readonly Color SoftText  = new Color(0.80f, 0.86f, 0.95f, 1f);

    // Starts itself, but only in the Level 1 scene
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (FindFirstObjectByType<Level1UIBuilder>() == null) return;
        new GameObject("FireMission").AddComponent<FireMission>();
    }

    void Start()
    {
        Time.timeScale = 1f;
        checklist = FindFirstObjectByType<MissionChecklistUI>();

        float radius = 6f;
        GameObject site = GameObject.Find("FireSite");
        if (site != null)
        {
            // use your own fire object, don't create another one
            firePos = site.transform.position;
            Debug.Log("FireMission: using FireSite at " + firePos);
        }
        else
        {
            firePos = FindFireSpot(out radius);
            BuildFire(firePos, radius);
        }
        arriveRadius = Mathf.Max(arriveDistance, radius + 12f);
    }

        void Update()
    {
        if (fireLight != null)
            fireLight.intensity = 3f + Mathf.PerlinNoise(Time.time * 6f, 0f) * 2.5f;

        if (arrived) return;

        if (truck == null)
        {
            GameObject t = GameObject.Find("FireTruck");
            if (t != null) truck = t.transform;
        }
        if (truck == null) return;   // only after the truck has been chosen

        // Stage 1: the truck reaches the fire -> tick the second mission
        if (!truckArrived)
        {
            Vector3 d = truck.position - firePos;
            d.y = 0f;
            if (d.magnitude < arriveRadius)
            {
                truckArrived = true;
                if (checklist == null) checklist = FindFirstObjectByType<MissionChecklistUI>();
                if (checklist != null) checklist.SetDone(1, true);   // "Drive to the fire location"
            }
        }

        // Stage 2: the player is out of the truck and walks near the house -> equipment list
        if (truckArrived)
        {
            GameObject p = GameObject.FindWithTag("Player");
            if (p != null && p.activeInHierarchy)
            {
                Vector3 dp = p.transform.position - firePos;
                dp.y = 0f;
                if (dp.magnitude < walkDistance) OnArrive();
            }
        }
    }

    void OnGUI()
    {
        if (arrived) return;

        GameObject p = GameObject.FindWithTag("Player");
        bool onFoot = p != null && p.activeInHierarchy;
        Transform from = onFoot ? p.transform : truck;
        if (from == null) return;

        Vector3 d = from.position - firePos;
        d.y = 0f;
        string text = "FIRE: " + Mathf.RoundToInt(d.magnitude) + " m";

        GUIStyle s = new GUIStyle(GUI.skin.label);
        s.fontSize = 28;
        s.fontStyle = FontStyle.Bold;
        s.normal.textColor = Color.black;
        GUI.Label(new Rect(22, 22, 700, 40), text, s);
        s.normal.textColor = new Color(1f, 0.55f, 0.15f);
        GUI.Label(new Rect(20, 20, 700, 40), text, s);

        if (truckArrived)
        {
            string msg = onFoot ? "Go near the house" : "You arrived! Slow down and press F to get out, then walk to the house";
            s.normal.textColor = Color.black;
            GUI.Label(new Rect(22, 62, 1200, 40), msg, s);
            s.normal.textColor = Color.white;
            GUI.Label(new Rect(20, 60, 1200, 40), msg, s);
        }
    }

    // =====================================================
    //  PLAYER NEAR THE HOUSE -> NEXT LIST
    // =====================================================

    void OnArrive()
    {
        arrived = true;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Time.timeScale = 0f;
        BuildEquipmentPanel();
    }

    void OnPick(bool correct)
    {
        if (correct)
        {
            hintText.text = "Correct! The fire hose is the right tool.";
            hintText.color = new Color(0.3f, 0.9f, 0.5f);
            StartCoroutine(FinishEquipment());
        }
        else
        {
            hintText.text = "Wrong choice! Hint: this fire needs something that sprays water.";
            hintText.color = new Color(1f, 0.4f, 0.35f);
        }
    }

    IEnumerator FinishEquipment()
    {
        yield return new WaitForSecondsRealtime(1.0f);
        if (checklist != null) checklist.SetDone(2, true);   // "Pick the right equipment"
        Destroy(uiRoot);
        Time.timeScale = 1f;
    }

    // =====================================================
    //  FIND THE HOUSE (only used if there is no FireSite object)
    // =====================================================

    Vector3 FindFireSpot(out float radius)
    {
        radius = 6f;

        // Your chosen house at X 100, Z 182
        Renderer chosen = null;
        float bestDist = float.MaxValue;
        foreach (Renderer r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            if (r is ParticleSystemRenderer) continue;
            if (!r.name.ToLower().Contains("house")) continue;
            Vector2 a = new Vector2(r.transform.position.x, r.transform.position.z);
            float dist = Vector2.Distance(a, new Vector2(100f, 182f));
            if (dist < bestDist) { bestDist = dist; chosen = r; }
        }
        if (chosen != null && bestDist < 6f)
        {
            Bounds hb = chosen.bounds;
            radius = new Vector2(hb.extents.x, hb.extents.z).magnitude;
            Debug.Log("FireMission: fire placed on " + chosen.name + " at " + hb.center);
            return new Vector3(hb.center.x, hb.max.y, hb.center.z);
        }
        radius = 6f;
        return new Vector3(100f, 5f, 182f);
    }

    // =====================================================
    //  FIRE (flames + smoke + light) - only used if there is no FireSite object
    // =====================================================

    void BuildFire(Vector3 pos, float houseRadius)
    {
        GameObject root = new GameObject("HouseFire");
        root.transform.position = pos;

        float w = Mathf.Clamp(houseRadius * 1.1f, 2.5f, 8f);

        MakeParticles("Flames", root.transform, new Vector3(0, 0.3f, 0), w,
                      new Color(1f, 0.55f, 0.1f, 0.9f), new Color(1f, 0.9f, 0.3f, 0.9f),
                      new Color(1f, 0.2f, 0.05f, 0f), 90, 2.5f, 4.5f, 1.0f, 2.0f, 4f, 6f, -0.05f);
        MakeParticles("Smoke", root.transform, new Vector3(0, 2.5f, 0), w * 0.7f,
                      new Color(0.25f, 0.25f, 0.25f, 0.55f), new Color(0.35f, 0.35f, 0.35f, 0.55f),
                      new Color(0.2f, 0.2f, 0.2f, 0f), 25, 5f, 8f, 3.5f, 5f, 3f, 5f, -0.03f);

        GameObject lg = new GameObject("FireLight");
        lg.transform.SetParent(root.transform, false);
        lg.transform.localPosition = new Vector3(0, 3f, 0);
        fireLight = lg.AddComponent<Light>();
        fireLight.type = LightType.Point;
        fireLight.color = new Color(1f, 0.55f, 0.2f);
        fireLight.range = 35f;
        fireLight.intensity = 4f;
    }

    void MakeParticles(string name, Transform parent, Vector3 localPos, float width,
                       Color c1, Color c2, Color end, float rate, float lifeMin, float lifeMax,
                       float sizeMin, float sizeMax, float speedMin, float speedMax, float gravity)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);   // emit upwards

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(lifeMin * 0.4f, lifeMax * 0.4f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speedMin * 0.4f, speedMax * 0.4f);
        main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
        main.startColor = new ParticleSystem.MinMaxGradient(c1, c2);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.gravityModifier = gravity;
        main.maxParticles = 400;

        var emission = ps.emission;
        emission.rateOverTime = rate;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(width, width, 0.5f);

        var col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(new GradientColorKey[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(end, 1f) },
                  new GradientAlphaKey[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
        col.color = g;

        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0.6f), new Keyframe(0.3f, 1f), new Keyframe(1f, 0.2f)));

        ParticleSystemRenderer pr = go.GetComponent<ParticleSystemRenderer>();
        Shader sh = Shader.Find("Sprites/Default");
        Material m = new Material(sh);
        m.mainTexture = SoftCircle();
        pr.material = m;

        ps.Play();
    }

    Texture2D soft;
    Texture2D SoftCircle()
    {
        if (soft != null) return soft;
        int n = 64;
        soft = new Texture2D(n, n, TextureFormat.RGBA32, false);
        soft.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2f - 1f;
                float dy = (y + 0.5f) / n * 2f - 1f;
                float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                soft.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
            }
        soft.Apply();
        return soft;
    }

    // =====================================================
    //  EQUIPMENT PANEL (the "next list")
    // =====================================================

    void BuildEquipmentPanel()
    {
        uiRoot = new GameObject("EquipmentUI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = uiRoot.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 60;
        CanvasScaler sc = uiRoot.GetComponent<CanvasScaler>();
        sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sc.referenceResolution = new Vector2(1920, 1080);
        sc.matchWidthOrHeight = 0.5f;

        Transform root = uiRoot.transform;
        Img("Dim", root, Vector2.zero, new Vector2(4000, 3000), new Color(0f, 0f, 0.03f, 0.65f), 0);
        Img("Border", root, Vector2.zero, new Vector2(1060, 600), Red, 30);
        Transform c = Img("Panel", root, Vector2.zero, new Vector2(1052, 592), Navy, 27).transform;

        Txt("Title", c, "YOU HAVE ARRIVED!", 60, Gold, new Vector2(0, 225), new Vector2(900, 80), FontStyles.Bold);
        Txt("Sub", c, "Pick the right equipment to fight this fire", 28, SoftText,
            new Vector2(0, 165), new Vector2(900, 40), FontStyles.Italic);
        Img("Divider", c, new Vector2(0, 130), new Vector2(140, 5), Red, 2);

        EquipCard(c, new Vector2(-330, -35), "Fire Hose", "Sprays water\nat the flames", new Color(0.25f, 0.55f, 0.95f), true);
        EquipCard(c, new Vector2(0, -35), "Shovel", "Digs and\nmoves soil", new Color(0.65f, 0.5f, 0.3f), false);
        EquipCard(c, new Vector2(330, -35), "Medical Kit", "Treats injured\npeople", new Color(0.2f, 0.75f, 0.45f), false);

        hintText = Txt("Hint", c, "", 28, Color.white, new Vector2(0, -235), new Vector2(980, 60), FontStyles.Bold);
    }

    void EquipCard(Transform parent, Vector2 pos, string title, string desc, Color accent, bool correct)
    {
        Image outer = Img(title + "Card", parent, pos, new Vector2(290, 300), accent, 24);
        outer.raycastTarget = true;
        Transform inner = Img("Fill", outer.transform, Vector2.zero, new Vector2(282, 292), NavyLight, 21).transform;

        Button b = outer.gameObject.AddComponent<Button>();
        b.targetGraphic = outer;
        ColorBlock cb = b.colors;
        cb.normalColor = new Color(0.7f, 0.7f, 0.7f, 1f);
        cb.highlightedColor = Color.white;
        cb.pressedColor = new Color(0.5f, 0.5f, 0.5f, 1f);
        cb.selectedColor = new Color(0.7f, 0.7f, 0.7f, 1f);
        b.colors = cb;
        b.onClick.AddListener(() => OnPick(correct));

        Image circle = Img("Icon", inner, new Vector2(0, 70), new Vector2(110, 110), accent, 55);
        Txt("Letter", circle.transform, title.Substring(0, 1), 56, Color.white, Vector2.zero,
            new Vector2(110, 110), FontStyles.Bold);
        Txt("Name", inner, title, 36, Color.white, new Vector2(0, -35), new Vector2(270, 50), FontStyles.Bold);
        Txt("Desc", inner, desc, 24, SoftText, new Vector2(0, -95), new Vector2(260, 80), FontStyles.Normal);
    }

    // ---------- tiny UI helpers ----------

    Image Img(string name, Transform parent, Vector2 pos, Vector2 size, Color color, int radius)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size;
        rt.anchoredPosition = pos;
        Image img = go.GetComponent<Image>();
        if (radius > 0)
        {
            img.sprite = GetRounded(radius);
            img.type = Image.Type.Sliced;
        }
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    TextMeshProUGUI Txt(string name, Transform parent, string text, int fontSize, Color color,
                        Vector2 pos, Vector2 size, FontStyles style)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        t.text = text;
        t.fontSize = fontSize;
        t.color = color;
        t.fontStyle = style;
        t.alignment = TextAlignmentOptions.Center;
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
            for (int x = 0; x < size; x++)
            {
                float px = Mathf.Abs(x + 0.5f - half);
                float py = Mathf.Abs(y + 0.5f - half);
                float dx = Mathf.Max(px - b, 0f);
                float dy = Mathf.Max(py - b, 0f);
                float d = Mathf.Sqrt(dx * dx + dy * dy) - radius;
                pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - d));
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
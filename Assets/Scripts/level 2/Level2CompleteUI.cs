using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class Level2CompleteUI : MonoBehaviour
{
    public int thisLevel = 2;
    public float delayAfterMission = 5.5f;
    public int mainMenuSceneIndex = 0;
    public float threeStarSeconds = 300f;
    public float twoStarSeconds = 480f;

    static readonly string[] LevelNames =
    {
        "", "Small Fire", "Road Accident", "Theft", "Multi-Vehicle Accident",
        "Building Fire", "Earthquake", "Flood", "Gas Leak",
        "Missing Person", "Major City Emergency"
    };

    static readonly Color Navy = new Color(0.04f, 0.07f, 0.16f, 1f);
    static readonly Color NavyLight = new Color(0.09f, 0.14f, 0.28f, 1f);
    static readonly Color Red = new Color(0.90f, 0.15f, 0.15f, 1f);
    static readonly Color RedBright = new Color(1.00f, 0.32f, 0.25f, 1f);
    static readonly Color Gold = new Color(1.00f, 0.78f, 0.25f, 1f);
    static readonly Color Green = new Color(0.20f, 0.78f, 0.40f, 1f);
    static readonly Color SoftText = new Color(0.80f, 0.86f, 0.95f, 1f);

    class Piece
    {
        public RectTransform rt;
        public float speed, rot, x0, amp, freq, phase;
    }

    bool shown, armed;
    float armedAt, nextCheck;

    CanvasGroup panelGroup;
    RectTransform panelRT;

    List<Image> stars = new List<Image>();
    List<Piece> confetti = new List<Piece>();
    Dictionary<int, Sprite> spriteCache = new Dictionary<int, Sprite>();

    Sprite starSprite;
    int starsEarned;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (FindFirstObjectByType<Level2Manager>() == null)
            return;

        new GameObject("Level2CompleteUI").AddComponent<Level2CompleteUI>();
    }

    // ------------------------------------------------------------
    // CHECK LEVEL 2 CHECKLIST
    // ------------------------------------------------------------

    void Update()
    {
        if (shown)
        {
            AnimateConfetti();
            return;
        }

        if (Time.unscaledTime >= nextCheck)
        {
            nextCheck = Time.unscaledTime + 0.3f;

            if (!armed && ChecklistComplete())
            {
                armed = true;
                armedAt = Time.unscaledTime;
            }
        }

        if (armed && Time.unscaledTime - armedAt >= delayAfterMission)
        {
            Show();
        }
    }

    bool ChecklistComplete()
    {
        Level2Manager manager = FindFirstObjectByType<Level2Manager>();

        if (manager == null)
            return false;

        return manager.IsLevel2ChecklistComplete();
    }

    // ------------------------------------------------------------
    // SHOW COMPLETION SCREEN
    // ------------------------------------------------------------

    public void CompleteLevel()
{
    if (shown) return;

    Show();
}
    void Show()
    {
        if (shown) return;

        shown = true;

        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        float t = Time.timeSinceLevelLoad;

        starsEarned = t <= threeStarSeconds ? 3 :
                      (t <= twoStarSeconds ? 2 : 1);

        UnlockNextLevel();

        BuildUI(t);
        PlayFanfare();

        StartCoroutine(Intro());
    }

    // ------------------------------------------------------------
    // UNLOCK LEVEL 3
    // ------------------------------------------------------------

    void UnlockNextLevel()
    {
        int next = thisLevel + 1;

        try
        {
            if (GameProgress.Unlocked >= next)
                return;

            const BindingFlags F =
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;

            Type gp = typeof(GameProgress);

            PropertyInfo p = gp.GetProperty("Unlocked", F);
            FieldInfo f = gp.GetField("Unlocked", F);

            if (p != null && p.CanWrite)
            {
                p.SetValue(null, next);
            }
            else if (f != null && !f.IsInitOnly && !f.IsLiteral)
            {
                f.SetValue(null, next);
            }
            else
            {
                string[] names =
                {
                    "Unlock", "UnlockLevel", "UnlockNext",
                    "SetUnlocked", "CompleteLevel",
                    "LevelCompleted", "Complete"
                };

                foreach (string n in names)
                {
                    MethodInfo m = gp.GetMethod(
                        n, F, null, new Type[] { typeof(int) }, null
                    );

                    if (m != null)
                    {
                        m.Invoke(null, new object[] { next });
                        break;
                    }
                }
            }

            MethodInfo save = gp.GetMethod("Save", F, null, Type.EmptyTypes, null);

            if (save != null)
                save.Invoke(null, null);

            if (GameProgress.Unlocked < next)
            {
                Debug.LogWarning(
                    "Level2CompleteUI: Could not unlock Level 3. Check GameProgress."
                );
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning("Level2CompleteUI unlock failed: " + e.Message);
        }
    }

    // ------------------------------------------------------------
    // BUILD UI
    // ------------------------------------------------------------

    void BuildUI(float seconds)
    {
        GameObject cv = new GameObject(
            "Level2CompleteCanvas",
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster)
        );

        Canvas canvas = cv.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 70;

        CanvasScaler sc = cv.GetComponent<CanvasScaler>();
        sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sc.referenceResolution = new Vector2(1920, 1080);
        sc.matchWidthOrHeight = 0.5f;

        Transform root = cv.transform;

        Img(
            "Dim", root, Vector2.zero,
            new Vector2(4000, 3000),
            new Color(0f, 0f, 0.03f, 0.78f), 0
        );

        // PANEL

        GameObject group = new GameObject(
            "PanelGroup",
            typeof(RectTransform),
            typeof(CanvasGroup)
        );

        group.transform.SetParent(root, false);

        panelRT = group.GetComponent<RectTransform>();
        panelRT.anchorMin = panelRT.anchorMax = new Vector2(0.5f, 0.5f);
        panelRT.sizeDelta = new Vector2(1100, 740);
        panelRT.anchoredPosition = Vector2.zero;

        panelGroup = group.GetComponent<CanvasGroup>();

        Transform g = group.transform;

        Img("Border", g, Vector2.zero, new Vector2(1100, 740), Red, 32);
        Img("Panel", g, Vector2.zero, new Vector2(1092, 732), Navy, 29);

        // BADGE AND TITLE

        Image badge = Img(
            "Badge", g,
            new Vector2(0, 320),
            new Vector2(460, 46),
            new Color(0.55f, 0.08f, 0.08f, 1f), 23
        );

        Txt(
            "BadgeText", badge.transform,
            "MISSION ACCOMPLISHED",
            22, Color.white,
            Vector2.zero, new Vector2(460, 46),
            FontStyles.Bold, 5f
        );

        Txt(
            "Title", g,
            "LEVEL 2 COMPLETE!",
            84, Gold,
            new Vector2(0, 245),
            new Vector2(1000, 110),
            FontStyles.Bold, 3f
        );

        // STARS

        starSprite = MakeStar();

        float[] sx = { -180f, 0f, 180f };

        for (int i = 0; i < 3; i++)
        {
            Image st = Img(
                "Star" + i, g,
                new Vector2(sx[i], 135),
                new Vector2(150, 150),
                Color.white, 0
            );

            st.sprite = starSprite;
            st.type = Image.Type.Simple;

            bool earned = i < starsEarned;

            st.color = earned
                ? Gold
                : new Color(0.25f, 0.30f, 0.42f, 1f);

            st.rectTransform.localScale = earned
                ? Vector3.zero
                : Vector3.one;

            stars.Add(st);
        }

        // PRAISE

        string praise =
            starsEarned == 3 ? "PERFECT RESCUE, COMMANDER!" :
            starsEarned == 2 ? "GREAT JOB, COMMANDER!" :
            "WELL DONE, COMMANDER!";

        Txt(
            "Praise", g, praise,
            48, Color.white,
            new Vector2(0, 20),
            new Vector2(1000, 70),
            FontStyles.Bold, 2f
        );

        Txt(
            "Sub", g,
            "You saved the injured person and helped arrest the driver.\nThe accident scene is now secure!",
            28, SoftText,
            new Vector2(0, -50),
            new Vector2(900, 90),
            FontStyles.Italic, 0f
        );

        // STATS

        int mins = Mathf.FloorToInt(seconds / 60f);
        int secs = Mathf.FloorToInt(seconds % 60f);

        Chip(
            g, new Vector2(-170, -140),
            "TIME", mins.ToString("00") + ":" + secs.ToString("00")
        );

        Chip(
            g, new Vector2(170, -140),
            "MISSIONS", "ALL DONE"
        );

        // LEVEL 3 UNLOCK BANNER

        int next = thisLevel + 1;
        bool hasNext = next < LevelNames.Length;

        if (hasNext)
        {
            Image banner = Img(
                "UnlockBanner", g,
                new Vector2(0, -225),
                new Vector2(780, 66),
                new Color(0.12f, 0.45f, 0.25f, 1f), 33
            );

            Txt(
                "UnlockText", banner.transform,
                "LEVEL " + next + " UNLOCKED  -  " + LevelNames[next],
                32, Color.white,
                Vector2.zero, new Vector2(780, 66),
                FontStyles.Bold, 2f
            );
        }
        else
        {
            Txt(
                "AllDone", g,
                "ALL LEVELS COMPLETE!",
                36, Gold,
                new Vector2(0, -225),
                new Vector2(780, 66),
                FontStyles.Bold, 2f
            );
        }

        // BUTTONS

        Btn(
            g, "REPLAY",
            new Vector2(-340, -305),
            new Vector2(270, 72),
            NavyLight,
            new Color(0.2f, 0.28f, 0.5f),
            () =>
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene(
                    SceneManager.GetActiveScene().buildIndex
                );
            }
        );

        if (hasNext)
        {
            Btn(
                g, "NEXT LEVEL  >",
                new Vector2(0, -305),
                new Vector2(340, 80),
                Red, RedBright,
                () =>
                {
                    Time.timeScale = 1f;
                    GameProgress.LoadLevel(next);
                }
            );
        }

        Btn(
            g, "MAIN MENU",
            new Vector2(340, -305),
            new Vector2(270, 72),
            NavyLight,
            new Color(0.2f, 0.28f, 0.5f),
            () =>
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene(mainMenuSceneIndex);
            }
        );

        // CONFETTI

        Color[] cols =
        {
            Gold, Red, RedBright, Green,
            new Color(0.3f, 0.6f, 1f), Color.white
        };

        for (int i = 0; i < 70; i++)
        {
            Image c = Img(
                "Confetti" + i,
                root,
                Vector2.zero,
                new Vector2(
                    UnityEngine.Random.Range(10f, 16f),
                    UnityEngine.Random.Range(16f, 26f)
                ),
                cols[UnityEngine.Random.Range(0, cols.Length)],
                0
            );

            Piece p = new Piece();

            p.rt = c.rectTransform;
            p.speed = UnityEngine.Random.Range(180f, 420f);
            p.rot = UnityEngine.Random.Range(-240f, 240f);
            p.x0 = UnityEngine.Random.Range(-950f, 950f);
            p.amp = UnityEngine.Random.Range(10f, 50f);
            p.freq = UnityEngine.Random.Range(1f, 3f);
            p.phase = UnityEngine.Random.Range(0f, 6.28f);

            p.rt.anchoredPosition = new Vector2(
                p.x0,
                UnityEngine.Random.Range(-500f, 1100f)
            );

            confetti.Add(p);
        }
    }

    // ------------------------------------------------------------
    // CHIPS
    // ------------------------------------------------------------

    void Chip(Transform parent, Vector2 pos, string label, string value)
    {
        Image chip = Img(
            label + "Chip", parent, pos,
            new Vector2(300, 84), NavyLight, 20
        );

        Txt(
            "Label", chip.transform,
            label, 18, Gold,
            new Vector2(0, 22),
            new Vector2(300, 28),
            FontStyles.Bold, 4f
        );

        Txt(
            "Value", chip.transform,
            value, 34, Color.white,
            new Vector2(0, -13),
            new Vector2(300, 44),
            FontStyles.Bold, 0f
        );
    }

    // ------------------------------------------------------------
    // BUTTONS
    // ------------------------------------------------------------

    void Btn(
        Transform parent,
        string label,
        Vector2 pos,
        Vector2 size,
        Color normal,
        Color hover,
        UnityAction onClick
    )
    {
        Image img = Img(
            label + "Btn", parent,
            pos, size, Color.white,
            Mathf.RoundToInt(size.y / 2f)
        );

        img.raycastTarget = true;

        Button b = img.gameObject.AddComponent<Button>();
        b.targetGraphic = img;

        ColorBlock cb = b.colors;
        cb.normalColor = normal;
        cb.highlightedColor = hover;
        cb.pressedColor = normal * 0.7f;
        cb.selectedColor = normal;
        cb.fadeDuration = 0.1f;

        b.colors = cb;
        b.onClick.AddListener(onClick);

        Txt(
            "Label", img.transform,
            label, 30, Color.white,
            Vector2.zero, size,
            FontStyles.Bold, 3f
        );
    }

    // ------------------------------------------------------------
    // INTRO ANIMATION
    // ------------------------------------------------------------

    IEnumerator Intro()
    {
        panelGroup.alpha = 0f;
        panelRT.localScale = Vector3.one * 0.8f;

        float t = 0f;
        float d = 0.45f;

        while (t < d)
        {
            t += Time.unscaledDeltaTime;

            float k = Mathf.SmoothStep(0f, 1f, t / d);

            panelGroup.alpha = k;
            panelRT.localScale = Vector3.one * Mathf.Lerp(0.8f, 1f, k);

            yield return null;
        }

        panelGroup.alpha = 1f;
        panelRT.localScale = Vector3.one;

        for (int i = 0; i < starsEarned; i++)
        {
            StartCoroutine(PopStar(stars[i].rectTransform));

            float w = 0.35f;

            while (w > 0f)
            {
                w -= Time.unscaledDeltaTime;
                yield return null;
            }
        }
    }

    IEnumerator PopStar(RectTransform rt)
    {
        float t = 0f;
        float d = 0.4f;

        while (t < d)
        {
            t += Time.unscaledDeltaTime;

            float k = t / d;

            float s = 1f
                + 2.70158f * Mathf.Pow(k - 1f, 3f)
                + 1.70158f * Mathf.Pow(k - 1f, 2f);

            rt.localScale = Vector3.one * Mathf.Max(0f, s);

            yield return null;
        }

        rt.localScale = Vector3.one;
    }

    // ------------------------------------------------------------
    // CONFETTI ANIMATION
    // ------------------------------------------------------------

    void AnimateConfetti()
    {
        float dt = Time.unscaledDeltaTime;

        foreach (Piece p in confetti)
        {
            Vector2 pos = p.rt.anchoredPosition;

            pos.y -= p.speed * dt;

            if (pos.y < -620f)
            {
                pos.y = 620f + UnityEngine.Random.Range(0f, 300f);
            }

            pos.x = p.x0
                + Mathf.Sin(Time.unscaledTime * p.freq + p.phase) * p.amp;

            p.rt.anchoredPosition = pos;
            p.rt.Rotate(0f, 0f, p.rot * dt);
        }
    }

    // ------------------------------------------------------------
    // FANFARE SOUND
    // ------------------------------------------------------------

    void PlayFanfare()
    {
        int rate = 22050;

        float[] notes =
        {
            523.25f, 659.25f, 783.99f, 1046.5f
        };

        float noteLen = 0.18f;
        int per = (int)(rate * noteLen);
        int len = per * notes.Length + rate / 2;

        float[] data = new float[len];

        for (int n = 0; n < notes.Length; n++)
        {
            int start = n * per;

            int dur = (n == notes.Length - 1)
                ? per + rate / 2
                : per;

            for (int i = 0; i < dur && start + i < len; i++)
            {
                float t = i / (float)rate;
                float env = Mathf.Clamp01(1f - i / (float)dur);

                float v =
                    Mathf.Sin(2f * Mathf.PI * notes[n] * t) * 0.6f
                    + Mathf.Sin(4f * Mathf.PI * notes[n] * t) * 0.2f;

                data[start + i] += v * env * 0.5f;
            }
        }

        AudioClip clip = AudioClip.Create(
            "Fanfare", len, 1, rate, false
        );

        clip.SetData(data, 0);

        AudioSource a = gameObject.AddComponent<AudioSource>();
        a.spatialBlend = 0f;
        a.volume = 0.6f;
        a.PlayOneShot(clip);
    }

    // ------------------------------------------------------------
    // IMAGE HELPER
    // ------------------------------------------------------------

    Image Img(
        string name,
        Transform parent,
        Vector2 pos,
        Vector2 size,
        Color color,
        int radius
    )
    {
        GameObject go = new GameObject(
            name,
            typeof(RectTransform),
            typeof(Image)
        );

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

    // ------------------------------------------------------------
    // TEXT HELPER
    // ------------------------------------------------------------

    TextMeshProUGUI Txt(
        string name,
        Transform parent,
        string text,
        int fontSize,
        Color color,
        Vector2 pos,
        Vector2 size,
        FontStyles style,
        float spacing
    )
    {
        GameObject go = new GameObject(
            name,
            typeof(RectTransform)
        );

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

    // ------------------------------------------------------------
    // ROUNDED SPRITE
    // ------------------------------------------------------------

    Sprite GetRounded(int radius)
    {
        radius = Mathf.Max(4, radius);

        if (spriteCache.TryGetValue(radius, out Sprite cached))
            return cached;

        int size = radius * 2 + 6;

        Texture2D tex = new Texture2D(
            size, size, TextureFormat.RGBA32, false
        );

        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;

        float half = size / 2f;
        float b = half - radius;

        Color[] px = new Color[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float ax = Mathf.Abs(x + 0.5f - half);
                float ay = Mathf.Abs(y + 0.5f - half);

                float dx = Mathf.Max(ax - b, 0f);
                float dy = Mathf.Max(ay - b, 0f);

                float d = Mathf.Sqrt(dx * dx + dy * dy) - radius;

                px[y * size + x] =
                    new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - d));
            }
        }

        tex.SetPixels(px);
        tex.Apply();

        float border = radius + 2;

        Sprite s = Sprite.Create(
            tex,
            new Rect(0, 0, size, size),
            new Vector2(0.5f, 0.5f),
            100f,
            0,
            SpriteMeshType.FullRect,
            new Vector4(border, border, border, border)
        );

        spriteCache[radius] = s;

        return s;
    }

    // ------------------------------------------------------------
    // STAR SPRITE
    // ------------------------------------------------------------

    Sprite MakeStar()
    {
        int n = 128;

        Texture2D tex = new Texture2D(
            n, n, TextureFormat.RGBA32, false
        );

        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;

        Vector2 c = new Vector2(n / 2f, n / 2f + 3f);

        float outer = n * 0.48f;
        float inner = outer * 0.4f;

        Vector2[] poly = new Vector2[10];

        for (int i = 0; i < 10; i++)
        {
            float ang = (90f + i * 36f) * Mathf.Deg2Rad;

            float r = (i % 2 == 0) ? outer : inner;

            poly[i] = c + new Vector2(
                Mathf.Cos(ang),
                Mathf.Sin(ang)
            ) * r;
        }

        Color[] px = new Color[n * n];

        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                int hits = 0;

                for (int sy = 0; sy < 3; sy++)
                {
                    for (int sx = 0; sx < 3; sx++)
                    {
                        if (Inside(
                            poly,
                            new Vector2(
                                x + (sx + 0.5f) / 3f,
                                y + (sy + 0.5f) / 3f
                            )
                        ))
                        {
                            hits++;
                        }
                    }
                }

                px[y * n + x] =
                    new Color(1f, 1f, 1f, hits / 9f);
            }
        }

        tex.SetPixels(px);
        tex.Apply();

        return Sprite.Create(
            tex,
            new Rect(0, 0, n, n),
            new Vector2(0.5f, 0.5f),
            100f
        );
    }

    static bool Inside(Vector2[] poly, Vector2 p)
    {
        bool inside = false;

        for (int i = 0, j = poly.Length - 1;
             i < poly.Length;
             j = i++)
        {
            if (
                ((poly[i].y > p.y) != (poly[j].y > p.y)) &&
                (p.x < (poly[j].x - poly[i].x)
                * (p.y - poly[i].y)
                / (poly[j].y - poly[i].y)
                + poly[i].x)
            )
            {
                inside = !inside;
            }
        }

        return inside;
    }
}
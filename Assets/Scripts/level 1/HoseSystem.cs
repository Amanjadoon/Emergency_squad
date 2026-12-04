using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class HoseSystem : MonoBehaviour
{
    public float secondsToPutOut = 9f;   // how long water must hit the fire
    public float waterSpeed = 18f;
    const float GravityMod = 0.6f;

    GameObject player;
    Transform truck;
    Transform fireRoot;
    Animator anim;
    Vector3 fireCenter;
    float fireRadius, fireHalfHeight;

    bool active, seenPanel, finished, hidden;
    float health = 1f;
    float nextCheck, doneTimer;
    bool spraying;

    Transform nozzle, hoseStart;
    ParticleSystem core, spray, mist, splash, steam;
    Light splashLight;
    AudioSource hiss;
    LineRenderer hose;
    MissionChecklistUI checklist;

    List<ParticleSystem> firePS = new List<ParticleSystem>();
    List<float> psSize = new List<float>();
    List<float> psRate = new List<float>();
    List<Light> fireLights = new List<Light>();
    List<float> lightInt = new List<float>();
    List<AudioSource> fireAudio = new List<AudioSource>();
    List<float> audioVol = new List<float>();

    Material baseMat;
    Texture2D soft;

    static readonly Color Brass = new Color(0.86f, 0.66f, 0.22f);

    // Starts itself, but only in the Level 1 scene
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (FindFirstObjectByType<Level1UIBuilder>() == null) return;
        new GameObject("HoseSystem").AddComponent<HoseSystem>();
    }

    // =====================================================
    //  WAIT FOR "FIRE HOSE" TO BE CHOSEN
    // =====================================================

    void Update()
    {
        if (active) return;
        if (Time.unscaledTime < nextCheck) return;
        nextCheck = Time.unscaledTime + 0.2f;

        // the equipment panel exists until the correct pick is confirmed
        bool panel = GameObject.Find("EquipmentUI") != null;
        if (panel) seenPanel = true;
        else if (seenPanel) Activate();
    }

    void Activate()
    {
        player = GameObject.FindWithTag("Player");
        if (player == null)
        {
            CharacterController cc = FindFirstObjectByType<CharacterController>();
            if (cc != null) player = cc.gameObject;
        }

        GameObject site = GameObject.Find("FireSite");
        if (site == null) site = GameObject.Find("HouseFire");

        if (player == null || site == null)
        {
            Debug.LogWarning("HoseSystem: could not find the player or the FireSite object.");
            enabled = false;
            return;
        }

        fireRoot = site.transform;
        checklist = FindFirstObjectByType<MissionChecklistUI>();
        anim = player.GetComponentInChildren<Animator>();

        // remember the original fire so it can shrink smoothly
        foreach (ParticleSystem ps in site.GetComponentsInChildren<ParticleSystem>(true))
        {
            firePS.Add(ps);
            psSize.Add(ps.main.startSizeMultiplier);
            psRate.Add(ps.emission.rateOverTimeMultiplier);
        }
        foreach (Light l in site.GetComponentsInChildren<Light>(true))
        {
            fireLights.Add(l);
            lightInt.Add(l.intensity);
        }
        foreach (AudioSource a in site.GetComponentsInChildren<AudioSource>(true))
        {
            fireAudio.Add(a);
            audioVol.Add(a.volume);
        }

        // where the fire is
        Bounds b = new Bounds(fireRoot.position, Vector3.zero);
        bool first = true;
        foreach (ParticleSystemRenderer r in site.GetComponentsInChildren<ParticleSystemRenderer>())
        {
            if (first) { b = r.bounds; first = false; }
            else b.Encapsulate(r.bounds);
        }
        if (first || b.extents.magnitude < 0.5f)
            b = new Bounds(fireRoot.position + Vector3.up * 2f, new Vector3(5f, 4f, 5f));
        fireCenter = b.center;
        fireRadius = Mathf.Max(b.extents.x, b.extents.z) + 3f;
        fireHalfHeight = b.extents.y;

        BuildNozzle();
        BuildHose();
        BuildWater();

        active = true;
    }

    // =====================================================
    //  EVERY FRAME (after the character animation)
    // =====================================================

    void LateUpdate()
    {
        if (!active) return;

        if (finished)
        {
            doneTimer -= Time.deltaTime;
            if (doneTimer <= 0f && !hidden) HideAll();
        }
        if (hidden) return;

        bool onFoot = player != null && player.activeInHierarchy;
        nozzle.gameObject.SetActive(onFoot);
        hoseStart.gameObject.SetActive(onFoot);
        hose.enabled = onFoot;
        if (!onFoot)
        {
            SetSpray(false, false);
            FadeHiss(false);
            return;
        }

        Vector3 handPos = HandPos();
        Vector3 fwd = player.transform.forward;
        fwd.y = 0f;
        if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
        fwd.Normalize();

        // aim: forward and a bit up
        Vector3 dir = Quaternion.AngleAxis(-12f, player.transform.right) * fwd;
        Vector3 tip = handPos + dir * 0.5f;

        // aim assist: if you face the fire, the stream bends toward it
        Vector3 flatTo = fireCenter - tip;
        flatTo.y = 0f;
        if (!finished && flatTo.magnitude < 40f && Vector3.Angle(fwd, flatTo) < 50f)
        {
            Vector3 desired = fireCenter - tip;
            desired.y += flatTo.magnitude * 0.0095f;   // makes up for gravity
            dir = Vector3.Slerp(dir, desired.normalized, 0.8f).normalized;
        }
        tip = handPos + dir * 0.5f;

        nozzle.position = handPos;
        nozzle.rotation = Quaternion.LookRotation(dir);
        UpdateHose(nozzle.TransformPoint(new Vector3(0f, 0f, -0.2f)));

        spraying = !finished && EnterHeld();

        bool hitFire = false;
        bool anyImpact = false;
        Vector3 impact = tip;
        if (spraying) anyImpact = Trace(tip, dir, out impact, out hitFire);

        SetSpray(spraying, spraying && anyImpact);
        FadeHiss(spraying);

        Quaternion look = Quaternion.LookRotation(dir);
        core.transform.SetPositionAndRotation(tip, look);
        spray.transform.SetPositionAndRotation(tip, look);
        mist.transform.SetPositionAndRotation(tip, look);

        if (spraying && anyImpact)
        {
            Vector3 sp = hitFire
                ? new Vector3(fireCenter.x, fireCenter.y - fireHalfHeight * 0.5f, fireCenter.z)
                : impact;
            splash.transform.position = sp;
            splashLight.transform.position = sp + Vector3.up * 0.6f;
        }
        splashLight.intensity = Mathf.MoveTowards(splashLight.intensity,
                                                  (spraying && anyImpact) ? 1.6f : 0f, Time.deltaTime * 8f);

        if (hitFire)
        {
            health -= Time.deltaTime / secondsToPutOut;
            ApplyHealth();
            if (health <= 0f) Finish();
        }
        var sem = steam.emission;
        sem.enabled = hitFire && !finished;
    }

    // =====================================================
    //  FOLLOW THE WATER ARC: WHAT DOES IT HIT?
    // =====================================================

    bool Trace(Vector3 tip, Vector3 dir, out Vector3 impact, out bool hitFire)
    {
        float g = 9.81f * GravityMod;
        Vector3 prev = tip;
        impact = tip;
        hitFire = false;

        for (float t = 0.05f; t <= 2f; t += 0.05f)
        {
            Vector3 p = tip + dir * waterSpeed * t + Vector3.down * 0.5f * g * t * t;

            // inside the fire zone?
            Vector3 d = p - fireCenter;
            d.y = 0f;
            if (!finished && d.magnitude < fireRadius && Mathf.Abs(p.y - fireCenter.y) < fireHalfHeight + 8f)
            {
                hitFire = true;
                impact = fireCenter;
                return true;
            }

            // something solid in the way (ground, wall, ...)?
            Vector3 seg = p - prev;
            float len = seg.magnitude;
            if (len > 0.001f)
            {
                RaycastHit[] hs = Physics.RaycastAll(prev, seg / len, len, ~0, QueryTriggerInteraction.Ignore);
                float bestDist = float.MaxValue;
                bool found = false;
                foreach (RaycastHit h in hs)
                {
                    if (h.collider.transform.IsChildOf(player.transform)) continue;
                    if (truck != null && h.collider.transform.IsChildOf(truck)) continue;
                    if (h.distance < bestDist) { bestDist = h.distance; impact = h.point; found = true; }
                }
                if (found) return true;
            }
            prev = p;
        }
        return false;
    }

    void ApplyHealth()
    {
        float h = Mathf.Clamp01(health);
        for (int i = 0; i < firePS.Count; i++)
        {
            if (firePS[i] == null) continue;
            var main = firePS[i].main;
            main.startSizeMultiplier = psSize[i] * Mathf.Max(0.05f, h);
            var em = firePS[i].emission;
            em.rateOverTimeMultiplier = psRate[i] * h;
        }
        for (int i = 0; i < fireLights.Count; i++)
            if (fireLights[i] != null) fireLights[i].intensity = lightInt[i] * h;
        for (int i = 0; i < fireAudio.Count; i++)
            if (fireAudio[i] != null) fireAudio[i].volume = audioVol[i] * h;
    }

    void Finish()
    {
        finished = true;
        doneTimer = 5f;
        health = 0f;

        foreach (ParticleSystem ps in firePS)
            if (ps != null) ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        foreach (Light l in fireLights)
            if (l != null) l.enabled = false;
        foreach (AudioSource a in fireAudio)
            if (a != null) a.Stop();

        if (checklist == null) checklist = FindFirstObjectByType<MissionChecklistUI>();
        if (checklist != null) checklist.SetDone(3, true);   // "Extinguish the fire"
    }

    void HideAll()
    {
        hidden = true;
        nozzle.gameObject.SetActive(false);
        hoseStart.gameObject.SetActive(false);
        hose.enabled = false;
        SetSpray(false, false);
        hiss.volume = 0f;
        splashLight.intensity = 0f;
    }

    void SetSpray(bool streamOn, bool splashOn)
    {
        var e1 = core.emission; e1.enabled = streamOn;
        var e2 = spray.emission; e2.enabled = streamOn;
        var e3 = mist.emission; e3.enabled = streamOn;
        var e4 = splash.emission; e4.enabled = splashOn;
    }

    void FadeHiss(bool on)
    {
        hiss.volume = Mathf.MoveTowards(hiss.volume, on ? 0.45f : 0f, Time.deltaTime * 3f);
    }

    bool EnterHeld()
    {
#if ENABLE_INPUT_SYSTEM
        Keyboard kb = Keyboard.current;
        return kb != null && (kb.enterKey.isPressed || kb.numpadEnterKey.isPressed);
#else
        return Input.GetKey(KeyCode.Return) || Input.GetKey(KeyCode.KeypadEnter);
#endif
    }

    // =====================================================
    //  HAND, NOZZLE, HOSE PIPE
    // =====================================================

    Vector3 HandPos()
    {
        if (anim != null && anim.isHuman)
        {
            Transform h = anim.GetBoneTransform(HumanBodyBones.RightHand);
            if (h != null) return h.position;
        }
        return player.transform.TransformPoint(new Vector3(0.3f, 1.1f, 0.35f));
    }

    // The nozzle points along +Z. The hand holds it at the origin (the grip).
    void BuildNozzle()
    {
        nozzle = new GameObject("HoseNozzle").transform;
        Quaternion along = Quaternion.Euler(90f, 0f, 0f);   // cylinders lie along Z

        Prim(nozzle, PrimitiveType.Cylinder, new Vector3(0, 0, -0.18f), along, new Vector3(0.12f, 0.04f, 0.12f), Brass, 0.9f, 0.8f);   // back coupling
        Prim(nozzle, PrimitiveType.Cylinder, new Vector3(0, 0, -0.12f), along, new Vector3(0.14f, 0.015f, 0.14f), Brass, 0.9f, 0.8f);  // coupling ring
        Prim(nozzle, PrimitiveType.Cylinder, new Vector3(0, 0, 0.10f), along, new Vector3(0.10f, 0.20f, 0.10f), new Color(0.85f, 0.08f, 0.08f), 0.3f, 0.8f); // body
        Prim(nozzle, PrimitiveType.Cylinder, new Vector3(0, 0, 0.32f), along, new Vector3(0.08f, 0.08f, 0.08f), new Color(0.80f, 0.82f, 0.86f), 1f, 0.9f);   // silver neck
        Prim(nozzle, PrimitiveType.Cylinder, new Vector3(0, 0, 0.43f), along, new Vector3(0.11f, 0.03f, 0.11f), new Color(0.10f, 0.10f, 0.12f), 0.5f, 0.6f); // tip ring
        Prim(nozzle, PrimitiveType.Cube, new Vector3(0, -0.10f, -0.01f), Quaternion.Euler(-12f, 0f, 0f), new Vector3(0.05f, 0.16f, 0.06f), new Color(0.10f, 0.10f, 0.12f), 0.2f, 0.4f); // pistol grip
        Prim(nozzle, PrimitiveType.Cube, new Vector3(0, 0.07f, 0.05f), Quaternion.Euler(10f, 0f, 0f), new Vector3(0.025f, 0.02f, 0.2f), Brass, 0.9f, 0.7f);  // lever
    }

    void Prim(Transform parent, PrimitiveType type, Vector3 pos, Quaternion rot, Vector3 scale, Color c,
              float metal = 0.1f, float smooth = 0.5f)
    {
        GameObject g = GameObject.CreatePrimitive(type);
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        g.transform.localRotation = rot;
        g.transform.localScale = scale;
        DestroyImmediate(g.GetComponent<Collider>());

        if (baseMat == null) baseMat = g.GetComponent<Renderer>().sharedMaterial;
        Material m = new Material(baseMat);
        m.color = c;
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
        else if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
        g.GetComponent<Renderer>().material = m;
    }

    void BuildHose()
    {
        GameObject go = new GameObject("HosePipe");
        hose = go.AddComponent<LineRenderer>();
        hose.positionCount = 40;
        hose.useWorldSpace = true;
        hose.widthMultiplier = 0.14f;
        hose.numCapVertices = 5;
        hose.numCornerVertices = 4;
        hose.textureMode = LineTextureMode.Tile;
        hose.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        Shader sh = Shader.Find("Sprites/Default");
        if (sh == null) sh = Shader.Find("Universal Render Pipeline/Unlit");
        Material m = new Material(sh);
        m.mainTexture = HoseTexture();
        m.mainTextureScale = new Vector2(4f, 1f);   // one rib every 25 cm
        hose.material = m;
        hose.startColor = hose.endColor = Color.white;

        // brass connector where the hose leaves the truck
        hoseStart = new GameObject("HoseConnector").transform;
        Prim(hoseStart, PrimitiveType.Sphere, Vector3.zero, Quaternion.identity, new Vector3(0.26f, 0.26f, 0.26f), Brass, 0.9f, 0.8f);
    }

    // yellow hose with dark ribs and a shaded round look
    Texture2D HoseTexture()
    {
        int n = 16;
        Texture2D t = new Texture2D(n, n, TextureFormat.RGBA32, false);
        t.wrapMode = TextureWrapMode.Repeat;
        t.filterMode = FilterMode.Bilinear;
        Color yellow = new Color(0.98f, 0.78f, 0.10f);
        Color dark = new Color(0.70f, 0.45f, 0.04f);
        for (int y = 0; y < n; y++)
        {
            float across = Mathf.Abs((y + 0.5f) / n * 2f - 1f);
            float shade = Mathf.Lerp(1.15f, 0.5f, across * across);
            for (int x = 0; x < n; x++)
            {
                Color c = (x >= 12) ? dark : yellow;
                t.SetPixel(x, y, new Color(Mathf.Clamp01(c.r * shade), Mathf.Clamp01(c.g * shade), Mathf.Clamp01(c.b * shade), 1f));
            }
        }
        t.Apply();
        return t;
    }

    void UpdateHose(Vector3 end)
    {
        if (truck == null)
        {
            GameObject t = GameObject.Find("FireTruck");
            if (t != null) truck = t.transform;
        }
        Vector3 a = truck != null
            ? truck.position - truck.forward * 4.2f + Vector3.up * 0.9f
            : player.transform.position - player.transform.forward * 2f + Vector3.up * 0.6f;

        hoseStart.position = a;

        float dist = Vector3.Distance(a, end);
        float sag = Mathf.Min(2f, dist * 0.12f);
        float floorY = player.transform.position.y + 0.08f;
        int n = hose.positionCount;
        for (int i = 0; i < n; i++)
        {
            float s = i / (n - 1f);
            Vector3 p = Vector3.Lerp(a, end, s);
            p.y -= sag * 4f * s * (1f - s);
            if (i > 0 && i < n - 1) p.y = Mathf.Max(p.y, floorY);
            hose.SetPosition(i, p);
        }
    }

    // =====================================================
    //  WATER (stream + droplets + mist + splash + hiss)
    // =====================================================

    void BuildWater()
    {
        // long bright stream
        core = MakePS("WaterCore", new Color(0.62f, 0.86f, 1f, 0.95f), new Color(0.92f, 0.98f, 1f, 0.95f),
                      420f, 1.5f, 1.8f, 0.10f, 0.16f, waterSpeed - 0.4f, waterSpeed + 0.4f, GravityMod, 0.8f, 0.012f,
                      ParticleSystemRenderMode.Stretch, 1.5f, 0.035f);

        // fine droplets around it
        spray = MakePS("WaterSpray", new Color(0.7f, 0.9f, 1f, 0.8f), new Color(1f, 1f, 1f, 0.8f),
                       160f, 1.2f, 1.7f, 0.04f, 0.09f, waterSpeed - 2f, waterSpeed + 1f, GravityMod * 1.1f, 4.5f, 0.03f,
                       ParticleSystemRenderMode.Billboard, 1f, 0f);

        // soft mist at the nozzle
        mist = MakePS("WaterMist", new Color(0.85f, 0.95f, 1f, 0.28f), new Color(1f, 1f, 1f, 0.28f),
                      50f, 0.5f, 0.9f, 0.35f, 0.6f, 2f, 5f, -0.05f, 18f, 0.03f,
                      ParticleSystemRenderMode.Billboard, 1f, 0f);

        // splash where the water lands
        splash = MakePS("WaterSplash", new Color(0.75f, 0.92f, 1f, 0.85f), new Color(1f, 1f, 1f, 0.85f),
                        140f, 0.5f, 0.9f, 0.08f, 0.18f, 2.5f, 6f, 1.3f, 55f, 0.3f,
                        ParticleSystemRenderMode.Billboard, 1f, 0f);
        splash.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);

        // steam rising from the fire while it is hit
        steam = MakePS("Steam", new Color(0.85f, 0.85f, 0.9f, 0.5f), new Color(0.7f, 0.7f, 0.75f, 0.5f),
                       45f, 1.5f, 2.5f, 1.5f, 3.0f, 1.5f, 3f, -0.08f, 25f, 1.5f,
                       ParticleSystemRenderMode.Billboard, 1f, 0f);
        steam.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);
        steam.transform.position = fireCenter;

        SetSpray(false, false);
        var sem = steam.emission; sem.enabled = false;

        // faint blue glow at the splash
        GameObject lg = new GameObject("SplashLight");
        splashLight = lg.AddComponent<Light>();
        splashLight.type = LightType.Point;
        splashLight.color = new Color(0.5f, 0.8f, 1f);
        splashLight.range = 7f;
        splashLight.intensity = 0f;

        // water hiss
        hiss = gameObject.AddComponent<AudioSource>();
        hiss.clip = MakeHissClip();
        hiss.loop = true;
        hiss.spatialBlend = 0f;
        hiss.volume = 0f;
        hiss.Play();
    }

    static AudioClip MakeHissClip()
    {
        int rate = 22050;
        float[] d = new float[rate];
        float lp = 0f;
        for (int i = 0; i < d.Length; i++)
        {
            float n = Random.value * 2f - 1f;
            lp += (n - lp) * 0.35f;      // softens the noise into a "shhh"
            d[i] = lp * 0.9f;
        }
        AudioClip clip = AudioClip.Create("WaterHiss", d.Length, 1, rate, false);
        clip.SetData(d, 0);
        return clip;
    }

    ParticleSystem MakePS(string name, Color c1, Color c2, float rate, float life1, float life2,
                          float size1, float size2, float speed1, float speed2,
                          float gravity, float coneAngle, float coneRadius,
                          ParticleSystemRenderMode mode, float lengthScale, float velScale)
    {
        GameObject go = new GameObject(name);
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.loop = true;
        main.playOnAwake = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(life1, life2);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed1, speed2);
        main.startSize = new ParticleSystem.MinMaxCurve(size1, size2);
        main.startColor = new ParticleSystem.MinMaxGradient(c1, c2);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.gravityModifier = gravity;
        main.maxParticles = 2500;

        var emission = ps.emission;
        emission.rateOverTime = rate;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = coneAngle;
        shape.radius = coneRadius;

        var col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(new GradientColorKey[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new GradientAlphaKey[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.1f),
                                           new GradientAlphaKey(0.7f, 0.7f), new GradientAlphaKey(0f, 1f) });
        col.color = g;

        ParticleSystemRenderer pr = go.GetComponent<ParticleSystemRenderer>();
        Shader sh = Shader.Find("Sprites/Default");
        Material m = new Material(sh);
        m.mainTexture = SoftCircle();
        pr.material = m;
        pr.renderMode = mode;
        if (mode == ParticleSystemRenderMode.Stretch)
        {
            pr.lengthScale = lengthScale;
            pr.velocityScale = velScale;
            pr.cameraVelocityScale = 0f;
        }

        ps.Play();
        return ps;
    }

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
    //  ON-SCREEN TEXT
    // =====================================================

    void OnGUI()
    {
        if (!active) return;

        GUIStyle s = new GUIStyle(GUI.skin.label);
        s.fontStyle = FontStyle.Bold;

        if (finished)
        {
            if (hidden) return;   // the level-complete screen takes over
            s.fontSize = 70;
            s.alignment = TextAnchor.MiddleCenter;
            s.normal.textColor = Color.black;
            GUI.Label(new Rect(3, Screen.height * 0.3f + 3, Screen.width, 100), "FIRE EXTINGUISHED!", s);
            s.normal.textColor = new Color(0.3f, 0.95f, 0.5f);
            GUI.Label(new Rect(0, Screen.height * 0.3f, Screen.width, 100), "FIRE EXTINGUISHED!", s);
            return;
        }

        // fire strength
        s.fontSize = 28;
        s.normal.textColor = Color.black;
        GUI.Label(new Rect(22, 102, 600, 40), "FIRE: " + Mathf.CeilToInt(health * 100f) + "%", s);
        s.normal.textColor = new Color(1f, 0.55f, 0.15f);
        GUI.Label(new Rect(20, 100, 600, 40), "FIRE: " + Mathf.CeilToInt(health * 100f) + "%", s);

        // hint
        bool onFoot = player != null && player.activeInHierarchy;
        string msg = onFoot ? "Face the house and hold ENTER to spray water"
                            : "Press F to get out of the truck and use the hose";
        s.fontSize = 30;
        s.alignment = TextAnchor.MiddleCenter;
        s.normal.textColor = Color.black;
        GUI.Label(new Rect(2, Screen.height - 78, Screen.width, 40), msg, s);
        s.normal.textColor = Color.white;
        GUI.Label(new Rect(0, Screen.height - 80, Screen.width, 40), msg, s);
    }
}
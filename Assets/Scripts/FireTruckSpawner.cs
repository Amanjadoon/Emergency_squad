using System.Collections.Generic;
using TMPro;
using UnityEngine;

public static class FireTruckSpawner
{
    // Optional: put your own truck prefab in Assets/Resources and name it "FireTruck"
    public static void Spawn()
    {
        try
        {
            GameObject player = FindPlayer();
            if (player == null)
            {
                Debug.LogError("FireTruckSpawner: could not find the player. Select your character and set its Tag to 'Player'.");
                return;
            }

            // 10 m ahead of the player, in the direction the camera looks (so it is on screen)
            Transform viewer = Camera.main != null ? Camera.main.transform : player.transform;
            Vector3 flatForward = viewer.forward;
            flatForward.y = 0f;
            if (flatForward.sqrMagnitude < 0.01f) flatForward = player.transform.forward;
            flatForward.y = 0f;
            if (flatForward.sqrMagnitude < 0.01f) flatForward = Vector3.forward;
            flatForward.Normalize();

            Vector3 pos = player.transform.position + flatForward * 10f;

            // snap to the ground close to the player's height (ignores the player itself)
            float groundY = player.transform.position.y;
            RaycastHit[] hits = Physics.RaycastAll(pos + Vector3.up * 3f, Vector3.down, 8f,
                                                   ~0, QueryTriggerInteraction.Ignore);
            float best = float.NegativeInfinity;
            foreach (RaycastHit h in hits)
            {
                if (h.collider.transform.IsChildOf(player.transform)) continue;
                if (h.point.y > best) best = h.point.y;
            }
            if (best > float.NegativeInfinity) groundY = best;
            pos.y = groundY + 0.6f;

            Quaternion rot = Quaternion.LookRotation(flatForward);

            // 1) build the truck at the world origin (no physics yet)
            GameObject root = new GameObject("FireTruck");
            root.transform.position = Vector3.zero;
            root.transform.rotation = Quaternion.identity;

            TruckEffects fx = root.AddComponent<TruckEffects>();

            GameObject prefab = Resources.Load<GameObject>("FireTruck");
            GameObject model = prefab != null ? Object.Instantiate(prefab, root.transform)
                                              : BuildNiceTruck(root.transform, fx);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;

            foreach (Collider c in model.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);

            Bounds b = new Bounds(Vector3.zero, Vector3.zero);
            bool first = true;
            foreach (Renderer r in model.GetComponentsInChildren<Renderer>())
            {
                if (r.GetComponent<TMP_Text>() != null) continue;
                if (first) { b = r.bounds; first = false; }
                else b.Encapsulate(r.bounds);
            }

            // 2) collider (root is still at the origin, so world bounds = local bounds)
            BoxCollider box = root.AddComponent<BoxCollider>();
            // lift the collider bottom by 0.2 m so the truck rolls over small bumps and road lines
            box.center = b.center + new Vector3(0f, 0.1f, 0f);
            box.size = b.size - new Vector3(0f, 0.2f, 0f);

            PhysicsMaterial slick = new PhysicsMaterial("Slick");
            slick.dynamicFriction = 0f;
            slick.staticFriction = 0f;
            slick.frictionCombine = PhysicsMaterialCombine.Minimum;
            slick.bounciness = 0f;
            box.material = slick;

            // small props and parked cars never block the truck (they get knocked away)
            PropKnock.RegisterTruck(box);

            // 3) MOVE FIRST, before any Rigidbody exists
            root.transform.SetPositionAndRotation(pos, rot);
            Physics.SyncTransforms();

            // 4) now add the Rigidbody
            Rigidbody rb = root.AddComponent<Rigidbody>();
            rb.mass = 6000f;
            rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
            rb.linearDamping = 0f;
            rb.angularDamping = 2f;
            rb.centerOfMass = new Vector3(0f, b.center.y - b.extents.y * 0.5f, 0f);
            rb.position = pos;
            rb.rotation = rot;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;

            TruckDriver driver = root.AddComponent<TruckDriver>();
            driver.player = player;

            Debug.Log("FireTruckSpawner: truck spawned at " + pos + " next to player '" + player.name + "'");

            MissionChecklistUI checklist = Object.FindFirstObjectByType<MissionChecklistUI>();
            if (checklist != null) checklist.SetDone(0, true);
        }
        catch (System.Exception e)
        {
            Debug.LogError("FireTruckSpawner FAILED: " + e);
        }
    }

    static GameObject FindPlayer()
    {
        CharacterController cc = Object.FindFirstObjectByType<CharacterController>();
        if (cc != null) return cc.gameObject;

        try
        {
            GameObject tagged = GameObject.FindWithTag("Player");
            if (tagged != null) return tagged;
        }
        catch { }

        Animator anim = Object.FindFirstObjectByType<Animator>();
        if (anim != null) return anim.gameObject;

        return null;
    }

    // =====================================================
    //  THE TRUCK MODEL (built from simple shapes)
    // =====================================================

    static readonly Color RedBody   = new Color(0.80f, 0.06f, 0.06f);
    static readonly Color RedDark   = new Color(0.62f, 0.04f, 0.04f);
    static readonly Color Chrome    = new Color(0.85f, 0.87f, 0.90f);
    static readonly Color Steel     = new Color(0.62f, 0.65f, 0.70f);
    static readonly Color DarkGray  = new Color(0.12f, 0.12f, 0.14f);
    static readonly Color Glass     = new Color(0.45f, 0.70f, 0.90f);

    static GameObject BuildNiceTruck(Transform parent, TruckEffects fx)
    {
        GameObject t = new GameObject("Model");
        t.transform.SetParent(parent, false);
        Transform m = t.transform;

        // ----- chassis, body, cab -----
        Part(m, "Chassis", new Vector3(0, 0.7f, 0), new Vector3(2.5f, 0.4f, 8.2f), DarkGray, 0.3f, 0.3f);
        Part(m, "Body", new Vector3(0, 1.75f, -1.2f), new Vector3(2.6f, 1.9f, 5.4f), RedBody, 0.5f, 0.8f);
        Part(m, "BodyTopTrim", new Vector3(0, 2.72f, -1.2f), new Vector3(2.7f, 0.08f, 5.5f), Chrome, 0.9f, 0.9f);
        Part(m, "Cab", new Vector3(0, 1.85f, 2.7f), new Vector3(2.6f, 2.3f, 2.0f), RedBody, 0.5f, 0.8f);
        Part(m, "CabRoofTrim", new Vector3(0, 3.02f, 2.7f), new Vector3(2.7f, 0.08f, 2.1f), Chrome, 0.9f, 0.9f);

        // ----- glass -----
        Part(m, "Windshield", new Vector3(0, 2.45f, 3.71f), new Vector3(2.3f, 0.9f, 0.05f), Glass, 0.9f, 0.95f);
        Part(m, "WindowL", new Vector3(-1.31f, 2.45f, 2.8f), new Vector3(0.05f, 0.85f, 1.5f), Glass, 0.9f, 0.95f);
        Part(m, "WindowR", new Vector3(1.31f, 2.45f, 2.8f), new Vector3(0.05f, 0.85f, 1.5f), Glass, 0.9f, 0.95f);

        // ----- front: grille, bumper, headlights -----
        Part(m, "Grille", new Vector3(0, 1.15f, 3.74f), new Vector3(2.0f, 0.7f, 0.08f), DarkGray, 0.6f, 0.4f);
        for (int i = 0; i < 4; i++)
            Part(m, "GrilleBar" + i, new Vector3(0, 0.95f + i * 0.16f, 3.79f), new Vector3(1.9f, 0.04f, 0.03f), Chrome, 1f, 0.9f);
        Part(m, "Bumper", new Vector3(0, 0.62f, 3.95f), new Vector3(2.75f, 0.35f, 0.35f), Chrome, 1f, 0.9f);
        Part(m, "BumperStripe", new Vector3(0, 0.62f, 4.13f), new Vector3(2.4f, 0.12f, 0.02f), RedDark, 0.3f, 0.5f);
        foreach (float x in new float[] { -0.95f, 0.95f })
        {
            Part(m, "Headlight", new Vector3(x, 1.2f, 3.78f), new Vector3(0.4f, 0.28f, 0.06f), Color.white, 0f, 0.9f, 2.0f);
            GameObject sl = new GameObject("HeadlightBeam");
            sl.transform.SetParent(m, false);
            sl.transform.localPosition = new Vector3(x, 1.2f, 3.9f);
            sl.transform.localRotation = Quaternion.Euler(8f, 0f, 0f);
            Light l = sl.AddComponent<Light>();
            l.type = LightType.Spot;
            l.range = 35f;
            l.spotAngle = 55f;
            l.intensity = 6f;
            l.color = new Color(1f, 0.97f, 0.85f);
        }

        // ----- stripes, doors, lettering -----
        foreach (float s in new float[] { -1, 1 })
        {
            float x = s * 1.31f;
            Part(m, "BodyStripe", new Vector3(x, 2.42f, -1.2f), new Vector3(0.04f, 0.2f, 5.4f), Color.white, 0f, 0.5f);
            Part(m, "CabStripe", new Vector3(x, 1.35f, 2.7f), new Vector3(0.04f, 0.2f, 2.0f), Color.white, 0f, 0.5f);

            float[] dz = { -3.0f, -1.2f, 0.6f };
            for (int i = 0; i < dz.Length; i++)
            {
                Part(m, "RollerDoor", new Vector3(x, 1.45f, dz[i]), new Vector3(0.05f, 1.1f, 1.55f), Steel, 0.9f, 0.7f);
                for (int k = 0; k < 4; k++)
                    Part(m, "DoorGroove", new Vector3(s * 1.34f, 1.1f + k * 0.25f, dz[i]), new Vector3(0.02f, 0.025f, 1.45f), DarkGray, 0.2f, 0.3f);
                Part(m, "DoorHandle", new Vector3(s * 1.35f, 1.0f, dz[i] + 0.55f), new Vector3(0.04f, 0.08f, 0.25f), Chrome, 1f, 0.9f);
            }
            Part(m, "CabDoorHandle", new Vector3(s * 1.34f, 1.9f, 2.0f), new Vector3(0.05f, 0.08f, 0.3f), Chrome, 1f, 0.9f);

            Text(m, "FIRE DEPT", new Vector3(s * 1.34f, 2.2f, -1.2f), s > 0 ? -90f : 90f);
        }

        // ----- roof ladder -----
        foreach (float x in new float[] { -0.45f, 0.45f })
        {
            Part(m, "LadderRail", new Vector3(x, 2.88f, -1.2f), new Vector3(0.08f, 0.08f, 5.0f), Steel, 0.9f, 0.7f);
            foreach (float z in new float[] { -3.2f, -1.2f, 0.8f })
                Part(m, "LadderPost", new Vector3(x, 2.79f, z), new Vector3(0.1f, 0.14f, 0.1f), DarkGray, 0.3f, 0.3f);
        }
        for (int i = 0; i < 13; i++)
            Part(m, "LadderRung", new Vector3(0, 2.88f, -3.6f + i * 0.4f), new Vector3(0.9f, 0.05f, 0.06f), Steel, 0.9f, 0.7f);

        // ----- roof light bar (flashing) -----
        Part(m, "LightBar", new Vector3(0, 3.12f, 2.9f), new Vector3(1.9f, 0.1f, 0.5f), DarkGray, 0.5f, 0.5f);
        GameObject redLamp = Part(m, "RedLamp", new Vector3(-0.5f, 3.24f, 2.9f), new Vector3(0.8f, 0.16f, 0.4f), new Color(1f, 0.1f, 0.1f), 0f, 0.9f, 0f);
        GameObject blueLamp = Part(m, "BlueLamp", new Vector3(0.5f, 3.24f, 2.9f), new Vector3(0.8f, 0.16f, 0.4f), new Color(0.15f, 0.35f, 1f), 0f, 0.9f, 0f);
        fx.redLamp = redLamp.GetComponent<Renderer>();
        fx.blueLamp = blueLamp.GetComponent<Renderer>();
        fx.redLight = MakeLight(m, new Vector3(-0.5f, 3.6f, 2.9f), new Color(1f, 0.1f, 0.1f));
        fx.blueLight = MakeLight(m, new Vector3(0.5f, 3.6f, 2.9f), new Color(0.2f, 0.4f, 1f));

        // ----- rear: lights, chevrons, step -----
        foreach (float x in new float[] { -1.1f, 1.1f })
            Part(m, "TailLight", new Vector3(x, 1.0f, -3.92f), new Vector3(0.3f, 0.2f, 0.05f), new Color(1f, 0.05f, 0.05f), 0f, 0.8f, 1.5f);
        for (int i = 0; i < 6; i++)
            Part(m, "Chevron", new Vector3(-1.0f + i * 0.4f, 0.8f, -3.92f), new Vector3(0.35f, 0.25f, 0.03f),
                 i % 2 == 0 ? Color.white : RedDark, 0f, 0.5f);
        Part(m, "RearStep", new Vector3(0, 0.55f, -4.1f), new Vector3(2.2f, 0.12f, 0.4f), Steel, 0.9f, 0.6f);

        // ----- fenders and wheels -----
        float[] wz = { 2.7f, -1.6f, -3.0f };
        foreach (float z in wz)
        {
            foreach (float s in new float[] { -1, 1 })
            {
                Part(m, "Fender", new Vector3(s * 1.3f, 1.2f, z), new Vector3(0.45f, 0.1f, 1.3f), DarkGray, 0.3f, 0.4f);
                fx.wheels.Add(MakeWheel(m, new Vector3(s * 1.2f, 0.55f, z), s));
            }
        }

        return t;
    }

    static Light MakeLight(Transform parent, Vector3 pos, Color c)
    {
        GameObject g = new GameObject("FlashLight");
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        Light l = g.AddComponent<Light>();
        l.type = LightType.Point;
        l.range = 18f;
        l.intensity = 0f;
        l.color = c;
        return l;
    }

    static Transform MakeWheel(Transform parent, Vector3 pos, float side)
    {
        GameObject pivot = new GameObject("Wheel");
        pivot.transform.SetParent(parent, false);
        pivot.transform.localPosition = pos;

        Cyl(pivot.transform, "Tire", Vector3.zero, 1.1f, 0.42f, new Color(0.05f, 0.05f, 0.05f), 0f, 0.2f);
        Cyl(pivot.transform, "Rim", new Vector3(side * 0.02f, 0, 0), 0.66f, 0.44f, Chrome, 1f, 0.9f);
        Cyl(pivot.transform, "Hub", new Vector3(side * 0.04f, 0, 0), 0.22f, 0.46f, RedDark, 0.3f, 0.5f);

        // spokes (so you can see the wheel turning)
        Part(pivot.transform, "SpokeA", new Vector3(side * 0.23f, 0, 0), new Vector3(0.03f, 0.58f, 0.07f), DarkGray, 0.3f, 0.3f);
        Part(pivot.transform, "SpokeB", new Vector3(side * 0.23f, 0, 0), new Vector3(0.03f, 0.07f, 0.58f), DarkGray, 0.3f, 0.3f);
        return pivot.transform;
    }

    static void Cyl(Transform parent, string name, Vector3 pos, float diameter, float width, Color c, float metal, float smooth)
    {
        GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        g.name = name;
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        g.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        g.transform.localScale = new Vector3(diameter, width * 0.5f, diameter);
        Object.DestroyImmediate(g.GetComponent<Collider>());
        g.GetComponent<Renderer>().material = MakeMat(c, metal, smooth, 0f);
    }

    static GameObject Part(Transform parent, string name, Vector3 pos, Vector3 scale, Color color,
                           float metal = 0.1f, float smooth = 0.5f, float emission = 0f)
    {
        GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name = name;
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        g.transform.localScale = scale;
        Object.DestroyImmediate(g.GetComponent<Collider>());
        g.GetComponent<Renderer>().material = MakeMat(color, metal, smooth, emission);
        return g;
    }

    static Material baseMat;
    static Material MakeMat(Color c, float metallic, float smooth, float emission)
    {
        if (baseMat == null)
        {
            GameObject tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            baseMat = tmp.GetComponent<Renderer>().sharedMaterial;
            Object.DestroyImmediate(tmp);
        }
        Material m = new Material(baseMat);
        m.color = c;
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
        else if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
        if (emission > 0f)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", c * emission);
        }
        return m;
    }

    static void Text(Transform parent, string text, Vector3 pos, float yRot)
    {
        try
        {
            GameObject g = new GameObject("Lettering");
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            g.transform.localRotation = Quaternion.Euler(0f, yRot, 0f);
            TextMeshPro t = g.AddComponent<TextMeshPro>();
            t.text = text;
            t.fontSize = 3.2f;
            t.fontStyle = FontStyles.Bold;
            t.alignment = TextAlignmentOptions.Center;
            t.color = Color.white;
            t.rectTransform.sizeDelta = new Vector2(4f, 0.6f);
        }
        catch { }
    }
}

// =====================================================
//  Flashing lights, siren sound and spinning wheels
// =====================================================
public class TruckEffects : MonoBehaviour
{
    public Renderer redLamp, blueLamp;
    public Light redLight, blueLight;
    public List<Transform> wheels = new List<Transform>();
    public float wheelRadius = 0.55f;

    Rigidbody rb;
    TruckDriver driver;
    AudioSource siren;
    Material redMat, blueMat;
    Color redOn = new Color(1f, 0.1f, 0.1f) * 4f;
    Color blueOn = new Color(0.15f, 0.35f, 1f) * 4f;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        driver = GetComponent<TruckDriver>();

        if (redLamp != null) { redMat = redLamp.material; redMat.EnableKeyword("_EMISSION"); }
        if (blueLamp != null) { blueMat = blueLamp.material; blueMat.EnableKeyword("_EMISSION"); }

        siren = gameObject.AddComponent<AudioSource>();
        siren.clip = MakeSirenClip();
        siren.loop = true;
        siren.spatialBlend = 1f;
        siren.minDistance = 10f;
        siren.maxDistance = 150f;
        siren.volume = 0.35f;
        siren.playOnAwake = false;
    }

    bool Driving()
    {
        if (driver == null) driver = GetComponent<TruckDriver>();
        return driver != null && driver.player != null && !driver.player.activeInHierarchy;
    }

    void Update()
    {
        // alternate red / blue
        bool phase = ((int)(Time.time * 5f)) % 2 == 0;
        SetLamp(redMat, redLight, redOn, phase);
        SetLamp(blueMat, blueLight, blueOn, !phase);

        // siren only while someone is driving
        if (siren != null)
        {
            bool drive = Driving();
            if (drive && !siren.isPlaying) siren.Play();
            if (!drive && siren.isPlaying) siren.Stop();
        }
    }

    void SetLamp(Material mat, Light l, Color on, bool lit)
    {
        if (mat != null) mat.SetColor("_EmissionColor", lit ? on : on * 0.04f);
        if (l != null) l.intensity = lit ? 8f : 0f;
    }

    void LateUpdate()
    {
        if (rb == null) return;
        float speed = Vector3.Dot(rb.linearVelocity, transform.forward);
        float angle = speed / wheelRadius * Mathf.Rad2Deg * Time.deltaTime;
        foreach (Transform w in wheels)
            if (w != null) w.Rotate(angle, 0f, 0f, Space.Self);
    }

    static AudioClip MakeSirenClip()
    {
        int rate = 22050;
        float seconds = 3f;
        int len = (int)(rate * seconds);
        float[] data = new float[len];
        float phase = 0f;
        for (int i = 0; i < len; i++)
        {
            float t = i / (float)rate;
            float freq = 950f + 350f * Mathf.Sin(2f * Mathf.PI * t / seconds);   // up and down wail
            phase += 2f * Mathf.PI * freq / rate;
            data[i] = (Mathf.Sin(phase) * 0.6f + Mathf.Sin(phase * 2f) * 0.2f) * 0.6f;
        }
        AudioClip clip = AudioClip.Create("Siren", len, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
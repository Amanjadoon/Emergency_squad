using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AccidentAutoCutscene : MonoBehaviour
{
    [Header("Found automatically if empty")]
    public Transform player;

    [Header("Settings")]
    public float startDelay = 0.5f;
    public float approachTime = 3.5f;
    public float heightOffset = 0f;
    public float playerDistance = 12f;

    class Person
    {
        public Transform root, model, legL, legR, armL, armR;
    }

    Level2Manager mgr;
    Vector3 c, axis, side;
    Transform hitCar, ambulance, police, policeB, beacon, marker, kit;
    Person victim, driverP, officerA, officerB1, officerB2;
    Camera cutCam, playerCam;
    List<Renderer> redLights = new List<Renderer>();
    List<Renderer> blueLights = new List<Renderer>();
    List<Bounds> tallBounds = new List<Bounds>();
    List<Bounds> flatBounds = new List<Bounds>();
    float flashTimer;
    bool flip;

    // ------------------------------------------------------------ SETUP

    void Awake()
    {
        if (player == null)
        {
            CharacterController cc = FindFirstObjectByType<CharacterController>();
            if (cc != null) player = cc.transform;
        }

        CollectBounds();

        axis = transform.right; axis.y = 0f; axis.Normalize();     // road direction (red arrow)
        side = transform.forward; side.y = 0f; side.Normalize();   // crossing direction (blue arrow)
        c = transform.position;
        c.y = SurfaceY(c, c.y) + heightOffset;

        hitCar = BuildCar("HitCar", new Color(0.78f, 0.05f, 0.08f), false).transform;
        hitCar.gameObject.SetActive(false);
        ambulance = BuildAmbulance().transform;
        ambulance.gameObject.SetActive(false);
        police = BuildCar("PoliceCar", new Color(0.95f, 0.95f, 0.97f), true).transform;
        police.gameObject.SetActive(false);
        policeB = BuildCar("PoliceCarB", new Color(0.95f, 0.95f, 0.97f), true).transform;
        policeB.gameObject.SetActive(false);

        victim = BuildPerson(new Color(0.9f, 0.55f, 0.1f), new Color(0.15f, 0.2f, 0.4f));
        victim.root.position = c - side * 7f;
        victim.root.rotation = Quaternion.LookRotation(side);

        driverP = BuildPerson(new Color(0.2f, 0.45f, 0.8f), new Color(0.2f, 0.2f, 0.22f));
        driverP.root.gameObject.SetActive(false);

        officerA = BuildOfficer();
        officerA.root.gameObject.SetActive(false);
        officerB1 = BuildOfficer();
        officerB1.root.gameObject.SetActive(false);
        officerB2 = BuildOfficer();
        officerB2.root.gameObject.SetActive(false);

        GameObject b = new GameObject("Beacon");
        beacon = b.transform;
        Part(beacon, PrimitiveType.Cylinder, new Vector3(0, 12f, 0), new Vector3(0.5f, 12f, 0.5f), new Color(1f, 0.1f, 0.1f));
        marker = Part(beacon, PrimitiveType.Cube, new Vector3(0, 3.4f, 0), new Vector3(0.6f, 0.6f, 0.6f), new Color(1f, 0.2f, 0.2f)).transform;
        marker.localRotation = Quaternion.Euler(45, 0, 45);
        b.SetActive(false);

        Vector3 focus = c + axis * 1.5f + Vector3.up;
        GameObject camGO = new GameObject("CutsceneCamera");
        cutCam = camGO.AddComponent<Camera>();
        cutCam.fieldOfView = 65f;
        cutCam.depth = 10f;
        camGO.transform.position = PickCameraPos(focus);
        camGO.transform.LookAt(focus);
        cutCam.enabled = false;

        mgr = FindFirstObjectByType<Level2Manager>();
        if (mgr != null)
        {
            mgr.scene = this;
            mgr.injured = victim.root;
            mgr.driver = driverP.root;
            if (mgr.player == null) mgr.player = player;
        }
        else Debug.LogWarning("No Level2Manager in scene. Create an empty object and add the Level2Manager script.");
    }

    void Start()
    {
        // the player is NOT in the accident scene: hide him, show the cutscene camera
        playerCam = Camera.main;
        if (playerCam != null) playerCam.enabled = false;
        cutCam.enabled = true;
        if (player != null) player.gameObject.SetActive(false);
        StartCoroutine(Play());
    }

    void CollectBounds()
    {
        Renderer[] all = FindObjectsByType<Renderer>(FindObjectsSortMode.None);
        foreach (Renderer r in all)
        {
            if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
            if (player != null && r.transform.IsChildOf(player)) continue;
            Bounds b = r.bounds;
            if (b.size.y >= 3.5f && b.size.x < 80f && b.size.z < 80f) tallBounds.Add(b);
            else if (b.size.y < 1.5f) flatBounds.Add(b);
        }
    }

    float SurfaceY(Vector3 p, float fallback)
    {
        float best = float.NegativeInfinity;
        foreach (Bounds b in flatBounds)
        {
            if (p.x < b.min.x || p.x > b.max.x || p.z < b.min.z || p.z > b.max.z) continue;
            if (Mathf.Abs(b.max.y - fallback) > 3f) continue;
            if (b.max.y > best) best = b.max.y;
        }
        return best == float.NegativeInfinity ? fallback : best;
    }

    bool Blocked(Vector3 from, Vector3 to)
    {
        Vector3 d = to - from;
        float len = d.magnitude;
        Ray ray = new Ray(from, d / len);
        foreach (Bounds b in tallBounds)
        {
            if (b.Contains(from)) continue;
            if (b.Contains(to)) return true;
            float dist;
            if (b.IntersectRay(ray, out dist) && dist < len) return true;
        }
        return false;
    }

    Vector3 PickCameraPos(Vector3 focus)
    {
        float[] angles = { 0, 30, -30, 60, -60, 90, -90, 120, -120, 150, -150, 180 };
        float[] dists = { 15f, 22f };
        float[] heights = { 6f, 11f };
        foreach (float h in heights)
            foreach (float d in dists)
                foreach (float a in angles)
                {
                    Vector3 dir = Quaternion.AngleAxis(a, Vector3.up) * (-side);
                    Vector3 pos = focus + dir * d;
                    pos.y = c.y + h;
                    if (!Blocked(focus, pos)) return pos;
                }
        return c + Vector3.up * 28f - axis * 4f;   // aerial view if everything is blocked
    }

    // ------------------------------------------------------------ CUTSCENE

    IEnumerator Play()
    {
        yield return new WaitForSeconds(startDelay);

        hitCar.gameObject.SetActive(true);
        Vector3 carStart = c - axis * 32f;
        Vector3 carStop = c + axis * 10f;
        hitCar.rotation = Quaternion.LookRotation(axis);
        hitCar.position = carStart;

        // 1) pedestrian crosses the road, car speeds up
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / approachTime;
            float tc = Mathf.Clamp01(t);
            float e = 0.35f * tc + 0.65f * tc * tc;
            hitCar.position = Vector3.Lerp(carStart, c, e);
            victim.root.position = Vector3.Lerp(c - side * 7f, c, tc);
            Swing(victim, true);
            yield return null;
        }

        // 2) impact: pedestrian is thrown, car brakes and skids
        StartCoroutine(Shake(0.6f, 0.35f));
        victim.legL.localRotation = Quaternion.identity;
        victim.legR.localRotation = Quaternion.identity;
        victim.armL.localRotation = Quaternion.Euler(0, 0, 25);
        victim.armR.localRotation = Quaternion.Euler(0, 0, -25);

        Quaternion lie = Quaternion.Euler(-90, 0, 0);
        Quaternion carRot0 = hitCar.rotation;
        Quaternion carRot1 = carRot0 * Quaternion.Euler(0, 12, 0);
        Vector3 flyEnd = c + axis * 5.5f + side * 0.8f;
        float el = 0f;
        while (el < 1.6f)
        {
            el += Time.deltaTime;
            float tc = Mathf.Clamp01(el / 1.6f);
            float ec = 1f - (1f - tc) * (1f - tc);
            hitCar.position = Vector3.Lerp(c, carStop, ec);
            hitCar.rotation = Quaternion.Slerp(carRot0, carRot1, ec);

            float tp = Mathf.Clamp01(el / 0.8f);
            Vector3 pp = Vector3.Lerp(c, flyEnd, tp);
            pp.y = c.y + Mathf.Sin(tp * Mathf.PI) * 2.2f;
            victim.root.position = pp;
            victim.model.localRotation = Quaternion.Slerp(Quaternion.identity, lie, tp);
            victim.model.localPosition = new Vector3(0, 0.2f * tp, 0);
            yield return null;
        }

        // 3) driver gets out, beacon shows where the patient is
        yield return new WaitForSeconds(0.8f);
        driverP.root.position = hitCar.position - side * 2.7f - axis * 0.4f;
        Vector3 look = victim.root.position - driverP.root.position;
        look.y = 0f;
        driverP.root.rotation = Quaternion.LookRotation(look);
        driverP.root.gameObject.SetActive(true);
        beacon.position = victim.root.position;
        beacon.gameObject.SetActive(true);
        yield return new WaitForSeconds(1.8f);

        // 4) NOW the player appears near the accident
        PlacePlayer();
        cutCam.enabled = false;
        if (playerCam != null) playerCam.enabled = true;
        if (mgr != null) mgr.BeginMission();
    }

    void PlacePlayer()
    {
        if (player == null) return;
        Vector3 p = c + side * playerDistance - axis * 3f;
        p.y = c.y + 0.1f;
        CharacterController cc = player.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;
        player.position = p;
        Vector3 look = c + axis * 4f - p;
        look.y = 0f;
        player.rotation = Quaternion.LookRotation(look);
        player.gameObject.SetActive(true);
        if (cc != null) cc.enabled = true;
    }

    IEnumerator Shake(float duration, float strength)
    {
        Vector3 original = cutCam.transform.position;
        float time = 0f;
        while (time < duration)
        {
            time += Time.deltaTime;
            cutCam.transform.position = original + Random.insideUnitSphere * strength;
            yield return null;
        }
        cutCam.transform.position = original;
    }

    // ------------------------------------------------------------ CALLED BY Level2Manager

    public Vector3 KneelPoint()
    {
        return victim.root.position - side * 0.9f + victim.root.right * 1.0f;
    }

    public Vector3 PatientCenter()
    {
        return victim.root.position - side * 0.9f;
    }

    public void ShowFirstAidKit()
    {
        if (kit != null) return;
        GameObject k = new GameObject("FirstAidKit");
        kit = k.transform;
        Vector3 pos = KneelPoint() + victim.root.right * 0.8f - side * 0.2f;
        pos.y = c.y;
        kit.position = pos;
        Part(kit, PrimitiveType.Cube, new Vector3(0, 0.15f, 0), new Vector3(0.5f, 0.3f, 0.35f), new Color(0.85f, 0.08f, 0.08f));
        Part(kit, PrimitiveType.Cube, new Vector3(0, 0.15f, 0.18f), new Vector3(0.06f, 0.18f, 0.02f), Color.white);
        Part(kit, PrimitiveType.Cube, new Vector3(0, 0.15f, 0.18f), new Vector3(0.18f, 0.06f, 0.02f), Color.white);
        Part(kit, PrimitiveType.Cube, new Vector3(0, 0.32f, 0), new Vector3(0.2f, 0.04f, 0.06f), Color.white);
    }

    public void ShowBandage()
    {
        Transform m = victim.model;
        Part(m, PrimitiveType.Cube, new Vector3(-0.12f, 0.5f, 0f), new Vector3(0.24f, 0.24f, 0.24f), Color.white);
        Part(m, PrimitiveType.Cube, new Vector3(-0.12f, 0.5f, 0f), new Vector3(0.25f, 0.05f, 0.25f), new Color(0.85f, 0.1f, 0.1f));
    }

    public void ShowBlanket()
    {
        Part(victim.model, PrimitiveType.Cube, new Vector3(0, 1.15f, 0.2f), new Vector3(0.75f, 0.85f, 0.14f), new Color(0.78f, 0.82f, 0.88f));
    }

    public void CallAmbulance()
    {
        Vector3 to = c - axis * 1f - side * 4.2f;
        StartCoroutine(DriveIn(ambulance, to - axis * 70f, to, Quaternion.LookRotation(axis), 4f));
    }

    public void TakePatient()
    {
        victim.root.gameObject.SetActive(false);
        beacon.gameObject.SetActive(false);
        if (kit != null) kit.gameObject.SetActive(false);
        StartCoroutine(AmbulanceLeaves());
    }

    public void CallPolice()
    {
        StartCoroutine(PoliceArrives());
    }

    IEnumerator PoliceArrives()
    {
        Vector3 to = c + axis * 18f - side * 2.5f;
        yield return StartCoroutine(DriveIn(police, to + axis * 70f, to, Quaternion.LookRotation(-axis) * Quaternion.Euler(0, 10, 0), 4f));
        officerA.root.position = to + side * 2.2f;
        Vector3 look = hitCar.position - officerA.root.position;
        look.y = 0f;
        officerA.root.rotation = Quaternion.LookRotation(look);
        officerA.root.gameObject.SetActive(true);
    }

    // second police unit: arrives, handcuffs the driver, drives away
    public IEnumerator ArrestSequence()
    {
        Vector3 to = c + axis * 2f - side * 6f;
        yield return StartCoroutine(DriveIn(policeB, to - axis * 70f, to, Quaternion.LookRotation(axis), 4f));

        officerB1.root.position = to + side * 2.0f + axis * 0.8f;
        officerB2.root.position = to + side * 2.0f - axis * 0.8f;
        officerB1.root.gameObject.SetActive(true);
        officerB2.root.gameObject.SetActive(true);

        // officers walk to the driver
        Vector3 dPos = driverP.root.position;
        yield return StartCoroutine(WalkGroup(new Person[] { officerB1, officerB2 },
                                              new Vector3[] { dPos - axis * 1.1f, dPos + axis * 1.1f }, 3.5f));
        Vector3 faceDir = officerB1.root.position - dPos;
        faceDir.y = 0f;
        driverP.root.rotation = Quaternion.LookRotation(faceDir);

        // handcuffs
        if (mgr != null) mgr.Say("\"You are under arrest!\"");
        driverP.armL.localRotation = Quaternion.Euler(0, 0, 150);
        driverP.armR.localRotation = Quaternion.Euler(0, 0, -150);
        yield return new WaitForSeconds(1.5f);
        driverP.armL.localRotation = Quaternion.Euler(-70, 0, 0);
        driverP.armR.localRotation = Quaternion.Euler(-70, 0, 0);

        // walk the driver to the police car
        Vector3 dEnd = to + side * 1.9f + axis * 0.3f;
        yield return StartCoroutine(WalkGroup(new Person[] { officerB1, officerB2, driverP },
                                              new Vector3[] { dEnd - axis * 1.1f, dEnd + axis * 1.1f, dEnd }, 3.5f));

        // everybody gets in and the car drives away
        driverP.root.gameObject.SetActive(false);
        yield return new WaitForSeconds(0.5f);
        officerB1.root.gameObject.SetActive(false);
        officerB2.root.gameObject.SetActive(false);
        yield return new WaitForSeconds(0.6f);

        Vector3 from = policeB.position;
        Vector3 away = from + axis * 90f;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / 6f;
            float tc = Mathf.Clamp01(t);
            policeB.position = Vector3.Lerp(from, away, tc * tc);
            yield return null;
        }
        policeB.gameObject.SetActive(false);
    }

    IEnumerator WalkGroup(Person[] ps, Vector3[] targets, float time)
    {
        int n = ps.Length;
        Vector3[] starts = new Vector3[n];
        for (int i = 0; i < n; i++)
        {
            starts[i] = ps[i].root.position;
            Vector3 dir = targets[i] - starts[i];
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.01f) ps[i].root.rotation = Quaternion.LookRotation(dir);
        }
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / time;
            float tc = Mathf.Clamp01(t);
            for (int i = 0; i < n; i++)
            {
                ps[i].root.position = Vector3.Lerp(starts[i], targets[i], tc);
                Swing(ps[i], ps[i] != driverP);
            }
            yield return null;
        }
        for (int i = 0; i < n; i++) StopSwing(ps[i], ps[i] != driverP);
    }

    void Swing(Person p, bool arms)
    {
        float sw = Mathf.Sin(Time.time * 9f) * 30f;
        p.legL.localRotation = Quaternion.Euler(sw, 0, 0);
        p.legR.localRotation = Quaternion.Euler(-sw, 0, 0);
        if (arms)
        {
            p.armL.localRotation = Quaternion.Euler(-sw * 0.8f, 0, 0);
            p.armR.localRotation = Quaternion.Euler(sw * 0.8f, 0, 0);
        }
    }

    void StopSwing(Person p, bool arms)
    {
        p.legL.localRotation = Quaternion.identity;
        p.legR.localRotation = Quaternion.identity;
        if (arms)
        {
            p.armL.localRotation = Quaternion.identity;
            p.armR.localRotation = Quaternion.identity;
        }
    }

    IEnumerator DriveIn(Transform v, Vector3 from, Vector3 to, Quaternion rot, float time)
    {
        v.gameObject.SetActive(true);
        v.rotation = rot;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / time;
            float tc = Mathf.Clamp01(t);
            float e = 1f - (1f - tc) * (1f - tc);
            v.position = Vector3.Lerp(from, to, e);
            yield return null;
        }
    }

    IEnumerator AmbulanceLeaves()
    {
        yield return new WaitForSeconds(1.5f);
        Vector3 from = ambulance.position;
        Vector3 to = from + axis * 90f;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / 6f;
            float tc = Mathf.Clamp01(t);
            ambulance.position = Vector3.Lerp(from, to, tc * tc);
            yield return null;
        }
        ambulance.gameObject.SetActive(false);
    }

    // ------------------------------------------------------------ UPDATE (spin marker, flash lights)

    void Update()
    {
        if (marker != null && marker.gameObject.activeInHierarchy)
        {
            marker.Rotate(0, 120f * Time.deltaTime, 0, Space.World);
            Vector3 p = marker.localPosition;
            p.y = 3.4f + Mathf.Sin(Time.time * 3f) * 0.3f;
            marker.localPosition = p;
        }

        if (ambulance.gameObject.activeSelf || police.gameObject.activeSelf || policeB.gameObject.activeSelf)
        {
            flashTimer += Time.deltaTime;
            if (flashTimer > 0.2f)
            {
                flashTimer = 0f;
                flip = !flip;
                foreach (Renderer r in redLights)
                    r.material.color = flip ? new Color(1f, 0.1f, 0.1f) : new Color(0.35f, 0.02f, 0.02f);
                foreach (Renderer r in blueLights)
                    r.material.color = flip ? new Color(0.05f, 0.1f, 0.45f) : new Color(0.2f, 0.45f, 1f);
            }
        }
    }

    // ------------------------------------------------------------ BUILDERS

    GameObject BuildCar(string n, Color body, bool isPolice)
    {
        GameObject r = new GameObject(n);
        Transform t = r.transform;
        Color dark = new Color(0.07f, 0.07f, 0.09f);
        Color glass = new Color(0.1f, 0.18f, 0.28f);

        Part(t, PrimitiveType.Cube, new Vector3(0, 0.55f, 0), new Vector3(1.9f, 0.55f, 4.4f), body);        // lower body
        Part(t, PrimitiveType.Cube, new Vector3(0, 0.9f, 1.35f), new Vector3(1.8f, 0.2f, 1.5f), body);      // hood
        Part(t, PrimitiveType.Cube, new Vector3(0, 0.9f, -1.6f), new Vector3(1.8f, 0.2f, 1.0f), body);      // trunk
        Part(t, PrimitiveType.Cube, new Vector3(0, 1.2f, -0.15f), new Vector3(1.7f, 0.5f, 2.2f), glass);    // windows
        Part(t, PrimitiveType.Cube, new Vector3(0, 1.52f, -0.15f), new Vector3(1.6f, 0.1f, 2.0f), body);    // roof
        Part(t, PrimitiveType.Cube, new Vector3(0, 0.4f, 2.25f), new Vector3(1.9f, 0.22f, 0.15f), dark);    // front bumper
        Part(t, PrimitiveType.Cube, new Vector3(0, 0.4f, -2.25f), new Vector3(1.9f, 0.22f, 0.15f), dark);   // rear bumper
        Part(t, PrimitiveType.Cube, new Vector3(0, 0.58f, 2.21f), new Vector3(0.7f, 0.2f, 0.05f), dark);    // grille
        foreach (float sx in new float[] { -0.65f, 0.65f })
        {
            Part(t, PrimitiveType.Cube, new Vector3(sx, 0.68f, 2.21f), new Vector3(0.4f, 0.18f, 0.06f), new Color(1f, 0.95f, 0.7f));   // headlights
            Part(t, PrimitiveType.Cube, new Vector3(sx, 0.7f, -2.21f), new Vector3(0.4f, 0.16f, 0.06f), new Color(0.9f, 0.05f, 0.05f)); // tail lights
        }
        foreach (float sx in new float[] { -1.0f, 1.0f })
            Part(t, PrimitiveType.Cube, new Vector3(sx, 1.0f, 0.55f), new Vector3(0.15f, 0.1f, 0.22f), body);                          // mirrors

        AddWheel(t, -0.95f, 1.4f, 0.7f);
        AddWheel(t, 0.95f, 1.4f, 0.7f);
        AddWheel(t, -0.95f, -1.4f, 0.7f);
        AddWheel(t, 0.95f, -1.4f, 0.7f);

        if (isPolice)
        {
            foreach (float sx in new float[] { -0.96f, 0.96f })
                Part(t, PrimitiveType.Cube, new Vector3(sx, 0.6f, 0f), new Vector3(0.03f, 0.28f, 2.6f), new Color(0.05f, 0.1f, 0.45f));
            Part(t, PrimitiveType.Cube, new Vector3(0, 1.62f, -0.15f), new Vector3(1.0f, 0.1f, 0.3f), dark);
            redLights.Add(Part(t, PrimitiveType.Cube, new Vector3(-0.28f, 1.72f, -0.15f), new Vector3(0.45f, 0.14f, 0.26f), new Color(1f, 0.1f, 0.1f)).GetComponent<Renderer>());
            blueLights.Add(Part(t, PrimitiveType.Cube, new Vector3(0.28f, 1.72f, -0.15f), new Vector3(0.45f, 0.14f, 0.26f), new Color(0.2f, 0.45f, 1f)).GetComponent<Renderer>());
        }
        return r;
    }

    GameObject BuildAmbulance()
    {
        GameObject r = new GameObject("Ambulance");
        Transform t = r.transform;
        Color white = new Color(0.97f, 0.97f, 0.98f);
        Color dark = new Color(0.07f, 0.07f, 0.09f);
        Color red = new Color(0.85f, 0.08f, 0.08f);
        Color glass = new Color(0.1f, 0.18f, 0.28f);

        Part(t, PrimitiveType.Cube, new Vector3(0, 0.55f, 0), new Vector3(1.95f, 0.4f, 5.0f), dark);            // chassis
        Part(t, PrimitiveType.Cube, new Vector3(0, 1.45f, -0.9f), new Vector3(2.0f, 1.8f, 3.2f), white);        // box
        Part(t, PrimitiveType.Cube, new Vector3(0, 1.05f, 1.5f), new Vector3(1.95f, 1.0f, 1.8f), white);        // cab
        Part(t, PrimitiveType.Cube, new Vector3(0, 1.35f, 2.41f), new Vector3(1.7f, 0.5f, 0.06f), glass);       // windshield
        Part(t, PrimitiveType.Cube, new Vector3(0, 1.4f, 1.5f), new Vector3(1.97f, 0.4f, 1.0f), glass);         // cab windows
        Part(t, PrimitiveType.Cube, new Vector3(0, 1.2f, -0.9f), new Vector3(2.04f, 0.25f, 3.2f), red);         // red stripe
        foreach (float sx in new float[] { -1.02f, 1.02f })
        {
            Part(t, PrimitiveType.Cube, new Vector3(sx, 1.75f, -0.9f), new Vector3(0.04f, 0.8f, 0.22f), red);   // cross
            Part(t, PrimitiveType.Cube, new Vector3(sx, 1.75f, -0.9f), new Vector3(0.04f, 0.22f, 0.8f), red);
        }
        Part(t, PrimitiveType.Cube, new Vector3(-0.6f, 0.7f, 2.41f), new Vector3(0.4f, 0.18f, 0.06f), new Color(1f, 0.95f, 0.7f));
        Part(t, PrimitiveType.Cube, new Vector3(0.6f, 0.7f, 2.41f), new Vector3(0.4f, 0.18f, 0.06f), new Color(1f, 0.95f, 0.7f));
        redLights.Add(Part(t, PrimitiveType.Cube, new Vector3(-0.45f, 2.42f, 0.4f), new Vector3(0.7f, 0.14f, 0.3f), red).GetComponent<Renderer>());
        blueLights.Add(Part(t, PrimitiveType.Cube, new Vector3(0.45f, 2.42f, 0.4f), new Vector3(0.7f, 0.14f, 0.3f), new Color(0.2f, 0.45f, 1f)).GetComponent<Renderer>());

        AddWheel(t, -1.0f, 1.6f, 0.9f);
        AddWheel(t, 1.0f, 1.6f, 0.9f);
        AddWheel(t, -1.0f, -1.6f, 0.9f);
        AddWheel(t, 1.0f, -1.6f, 0.9f);
        return r;
    }

    void AddWheel(Transform t, float x, float z, float dia)
    {
        GameObject w = Part(t, PrimitiveType.Cylinder, new Vector3(x, dia * 0.5f, z), new Vector3(dia, 0.13f, dia), new Color(0.04f, 0.04f, 0.04f));
        w.transform.localRotation = Quaternion.Euler(0, 0, 90);
        GameObject rim = Part(t, PrimitiveType.Cylinder, new Vector3(x + Mathf.Sign(x) * 0.05f, dia * 0.5f, z), new Vector3(dia * 0.55f, 0.135f, dia * 0.55f), new Color(0.75f, 0.75f, 0.78f));
        rim.transform.localRotation = Quaternion.Euler(0, 0, 90);
    }

    Person BuildPerson(Color shirt, Color pants)
    {
        Person p = new Person();
        GameObject root = new GameObject("Person");
        GameObject model = new GameObject("Model");
        model.transform.SetParent(root.transform, false);
        Transform m = model.transform;
        Color skin = new Color(0.9f, 0.72f, 0.57f);

        Part(m, PrimitiveType.Capsule, new Vector3(0, 1.2f, 0), new Vector3(0.5f, 0.3f, 0.3f), shirt);          // torso
        Part(m, PrimitiveType.Sphere, new Vector3(0, 1.68f, 0), new Vector3(0.28f, 0.3f, 0.28f), skin);         // head
        Part(m, PrimitiveType.Sphere, new Vector3(0, 1.78f, -0.02f), new Vector3(0.3f, 0.16f, 0.3f), new Color(0.1f, 0.07f, 0.05f)); // hair

        p.legL = Pivot(m, new Vector3(-0.12f, 0.88f, 0));
        p.legR = Pivot(m, new Vector3(0.12f, 0.88f, 0));
        p.armL = Pivot(m, new Vector3(-0.33f, 1.42f, 0));
        p.armR = Pivot(m, new Vector3(0.33f, 1.42f, 0));
        Part(p.legL, PrimitiveType.Capsule, new Vector3(0, -0.4f, 0), new Vector3(0.2f, 0.4f, 0.2f), pants);
        Part(p.legR, PrimitiveType.Capsule, new Vector3(0, -0.4f, 0), new Vector3(0.2f, 0.4f, 0.2f), pants);
        Part(p.legL, PrimitiveType.Cube, new Vector3(0, -0.82f, 0.05f), new Vector3(0.2f, 0.08f, 0.3f), new Color(0.05f, 0.05f, 0.05f));
        Part(p.legR, PrimitiveType.Cube, new Vector3(0, -0.82f, 0.05f), new Vector3(0.2f, 0.08f, 0.3f), new Color(0.05f, 0.05f, 0.05f));
        Part(p.armL, PrimitiveType.Capsule, new Vector3(0, -0.3f, 0), new Vector3(0.14f, 0.3f, 0.14f), shirt);
        Part(p.armR, PrimitiveType.Capsule, new Vector3(0, -0.3f, 0), new Vector3(0.14f, 0.3f, 0.14f), shirt);

        p.root = root.transform;
        p.model = m;
        return p;
    }

    Person BuildOfficer()
    {
        Person p = BuildPerson(new Color(0.1f, 0.15f, 0.35f), new Color(0.08f, 0.1f, 0.25f));
        Color capCol = new Color(0.06f, 0.08f, 0.2f);
        Part(p.model, PrimitiveType.Cylinder, new Vector3(0, 1.86f, 0), new Vector3(0.34f, 0.05f, 0.34f), capCol);
        Part(p.model, PrimitiveType.Cube, new Vector3(0, 1.82f, 0.16f), new Vector3(0.3f, 0.03f, 0.15f), capCol);
        Part(p.model, PrimitiveType.Cube, new Vector3(0.14f, 1.3f, 0.16f), new Vector3(0.1f, 0.1f, 0.03f), new Color(1f, 0.85f, 0.2f));
        return p;
    }

    Transform Pivot(Transform parent, Vector3 pos)
    {
        GameObject g = new GameObject("Pivot");
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        return g.transform;
    }

    GameObject Part(Transform parent, PrimitiveType type, Vector3 pos, Vector3 scale, Color color)
    {
        GameObject g = GameObject.CreatePrimitive(type);
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        g.transform.localScale = scale;
        Renderer r = g.GetComponent<Renderer>();
        r.material.color = color;
        r.material.SetFloat("_Smoothness", 0.6f);
        r.material.SetFloat("_Glossiness", 0.6f);
        Destroy(g.GetComponent<Collider>());
        return g;
    }
}
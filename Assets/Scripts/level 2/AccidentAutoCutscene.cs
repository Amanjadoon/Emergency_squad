using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AccidentAutoCutscene : MonoBehaviour
{
    [Header("Character References")]
    public Transform player;
    public Transform patientCharacter;
    public Transform driverCharacter;
    public Transform policeCharacter;

    [Header("Settings")]
    public float startDelay = 1.5f;
    public float approachTime = 3.5f;
    public float heightOffset = 0f;
    public float playerDistance = 12f;

    class Person
    {
        public Transform root, model;
        public Animator animator;

        public Transform leftArm, rightArm;
        public Transform leftLeg, rightLeg;

        public Transform leftLowerArm, rightLowerArm;
        public Transform leftLowerLeg, rightLowerLeg;

        // each bone's rotation relative to the model, captured at rest
        public Quaternion leftArmRel, rightArmRel;
        public Quaternion leftLowerArmRel, rightLowerArmRel;
        public Quaternion leftLegRel, rightLegRel;
        public Quaternion leftLowerLegRel, rightLowerLegRel;

        public bool hasBones;
        public bool flail;
        public int walkFrame = -1;

        public Vector3 baseModelPos;
    }

    Level2Manager mgr;
    Vector3 c, axis, side;

    Transform hitCar, ambulance, police, policeB, kit;

    Person victim, driverP, officerA, officerB1, officerB2;

    Camera cutCam, playerCam;

    List<Renderer> redLights = new List<Renderer>();
    List<Renderer> blueLights = new List<Renderer>();
    List<Bounds> tallBounds = new List<Bounds>();
    List<Bounds> flatBounds = new List<Bounds>();

    float flashTimer;
    bool flip;

    // true while the victim is being thrown by the car (don't snap to ground then)
    bool victimInAir;

    // ------------------------------------------------------------
    // SETUP
    // ------------------------------------------------------------

    void Awake()
    {
        if (player == null)
        {
            CharacterController cc = FindFirstObjectByType<CharacterController>();
            if (cc != null) player = cc.transform;
        }

        if (patientCharacter == null ||
            driverCharacter == null ||
            policeCharacter == null)
        {
            Debug.LogError(
                "Missing references on " + gameObject.name +
                " | Patient: " + (patientCharacter != null) +
                " | Driver: " + (driverCharacter != null) +
                " | Police: " + (policeCharacter != null)
            );

            enabled = false;
            return;
        }

        CollectBounds();

        axis = transform.right;
        axis.y = 0f;
        axis.Normalize();

        side = transform.forward;
        side.y = 0f;
        side.Normalize();

        c = transform.position;
        c.y = FindGroundY(c) + heightOffset;

        // Remove this line once everything sits correctly
        Debug.Log("AccidentAutoCutscene ground Y = " + c.y);

        // Vehicles
        hitCar = BuildCar("HitCar",
            new Color(0.78f, 0.05f, 0.08f), false).transform;
        hitCar.gameObject.SetActive(false);

        ambulance = BuildAmbulance().transform;
        ambulance.gameObject.SetActive(false);

        police = BuildCar("PoliceCar",
            new Color(0.95f, 0.95f, 0.97f), true).transform;
        police.gameObject.SetActive(false);

        policeB = BuildCar("PoliceCarB",
            new Color(0.95f, 0.95f, 0.97f), true).transform;
        policeB.gameObject.SetActive(false);

        // Real characters
        victim = PreparePerson(patientCharacter, "Patient");
        victim.root.position = c - side * 7f;
        victim.root.rotation = Quaternion.LookRotation(side);

        driverP = PreparePerson(driverCharacter, "Driver");
        driverP.root.gameObject.SetActive(false);

        officerA = PreparePerson(policeCharacter, "PoliceOfficer");
        officerA.root.gameObject.SetActive(false);

        officerB1 = BuildOfficer("PoliceOfficer2");
        officerB1.root.gameObject.SetActive(false);

        officerB2 = BuildOfficer("PoliceOfficer3");
        officerB2.root.gameObject.SetActive(false);

        // Cutscene camera
        Vector3 focus = c + axis * 1.5f + Vector3.up;

        GameObject camGO = new GameObject("CutsceneCamera");

        cutCam = camGO.AddComponent<Camera>();
        cutCam.fieldOfView = 65f;
        cutCam.depth = 10f;

        camGO.transform.position = PickCameraPos(focus);
        camGO.transform.LookAt(focus);

        cutCam.enabled = false;

        // Mission manager
        mgr = FindFirstObjectByType<Level2Manager>();

        if (mgr != null)
        {
            mgr.scene = this;
            mgr.injured = victim.root;
            mgr.driver = driverP.root;

            if (mgr.player == null)
                mgr.player = player;
        }
        else
        {
            Debug.LogWarning("No Level2Manager found in the scene.");
        }
    }

    Person PreparePerson(Transform character, string rootName)
    {
        Person p = new Person();

        Vector3 position = character.position;
        Quaternion rotation = character.rotation;

        GameObject wrapper = new GameObject(rootName);
        wrapper.transform.SetPositionAndRotation(position, rotation);

        character.SetParent(wrapper.transform, true);
        character.localPosition = Vector3.zero;
        character.localRotation = Quaternion.identity;

        p.root = wrapper.transform;
        p.model = character;

        // Make skinned mesh bounds accurate so ground snapping is reliable
        foreach (SkinnedMeshRenderer smr in
                 character.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            smr.updateWhenOffscreen = true;
        }

        // Lift the model inside the wrapper so its feet sit at the wrapper origin
        Renderer[] characterRenderers =
            character.GetComponentsInChildren<Renderer>();

        if (characterRenderers.Length > 0)
        {
            Bounds bounds = characterRenderers[0].bounds;

            foreach (Renderer r in characterRenderers)
                bounds.Encapsulate(r.bounds);

            float lift = wrapper.transform.position.y - bounds.min.y;
            character.localPosition = new Vector3(0f, lift, 0f);
        }

        p.baseModelPos = character.localPosition;

        CapsuleCollider col = wrapper.AddComponent<CapsuleCollider>();
        col.center = new Vector3(0f, 0.9f, 0f);
        col.radius = 0.35f;
        col.height = 1.8f;

        p.animator = character.GetComponent<Animator>();

        if (p.animator == null)
            p.animator = character.GetComponentInChildren<Animator>();

        if (p.animator != null && p.animator.isHuman)
        {
            p.leftArm = p.animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            p.rightArm = p.animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            p.leftLowerArm = p.animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            p.rightLowerArm = p.animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
            p.leftLeg = p.animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
            p.rightLeg = p.animator.GetBoneTransform(HumanBodyBones.RightUpperLeg);
            p.leftLowerLeg = p.animator.GetBoneTransform(HumanBodyBones.LeftLowerLeg);
            p.rightLowerLeg = p.animator.GetBoneTransform(HumanBodyBones.RightLowerLeg);

            // If the rig rests in a T-pose, bring the arms down first
            LowerArm(p, p.leftArm, p.leftLowerArm);
            LowerArm(p, p.rightArm, p.rightLowerArm);

            Quaternion mr = p.model.rotation;

            p.leftArmRel = RelRot(mr, p.leftArm);
            p.rightArmRel = RelRot(mr, p.rightArm);
            p.leftLowerArmRel = RelRot(mr, p.leftLowerArm);
            p.rightLowerArmRel = RelRot(mr, p.rightLowerArm);
            p.leftLegRel = RelRot(mr, p.leftLeg);
            p.rightLegRel = RelRot(mr, p.rightLeg);
            p.leftLowerLegRel = RelRot(mr, p.leftLowerLeg);
            p.rightLowerLegRel = RelRot(mr, p.rightLowerLeg);

            p.hasBones = p.leftArm != null && p.rightArm != null &&
                         p.leftLeg != null && p.rightLeg != null;

            // All animation is done from code, so the Animator must not
            // overwrite the bones every frame. Disabling it keeps the pose.
            p.animator.applyRootMotion = false;
            p.animator.enabled = false;
        }

        return p;
    }

    Person BuildOfficer(string officerName)
    {
        GameObject copy = Instantiate(policeCharacter.gameObject);
        copy.name = officerName;

        return PreparePerson(copy.transform, officerName);
    }

    void Start()
    {
        playerCam = Camera.main;

        if (playerCam != null)
            playerCam.enabled = false;

        cutCam.enabled = true;

        if (player != null)
            player.gameObject.SetActive(false);

        StartCoroutine(Play());
    }

    void CollectBounds()
    {
        Renderer[] all = FindObjectsByType<Renderer>(
            FindObjectsSortMode.None);

        foreach (Renderer r in all)
        {
            if (!r.enabled || !r.gameObject.activeInHierarchy)
                continue;

            if (player != null && r.transform.IsChildOf(player))
                continue;

            Bounds b = r.bounds;

            if (b.size.y >= 3.5f && b.size.x < 80f && b.size.z < 80f)
                tallBounds.Add(b);
            else if (b.size.y < 1.5f)
                flatBounds.Add(b);
        }
    }

    // Finds the real ground height under a point using physics colliders.
    // Falls back to renderer bounds, then to the point's own Y.
    float FindGroundY(Vector3 p)
    {
        Vector3 start = new Vector3(p.x, p.y + 50f, p.z);

        RaycastHit[] hits = Physics.RaycastAll(
            start, Vector3.down, 150f,
            ~0, QueryTriggerInteraction.Ignore);

        bool found = false;
        float best = p.y;
        float bestDiff = float.MaxValue;

        foreach (RaycastHit h in hits)
        {
            if (player != null && h.collider.transform.IsChildOf(player))
                continue;

            if (h.normal.y < 0.7f)
                continue;

            // pick the surface closest to where this object was placed
            float diff = Mathf.Abs(h.point.y - p.y);

            if (diff < bestDiff)
            {
                bestDiff = diff;
                best = h.point.y;
                found = true;
            }
        }

        if (found)
            return best;

        return SurfaceY(p, p.y);
    }

    float SurfaceY(Vector3 p, float fallback)
    {
        float best = float.NegativeInfinity;

        foreach (Bounds b in flatBounds)
        {
            if (p.x < b.min.x || p.x > b.max.x ||
                p.z < b.min.z || p.z > b.max.z)
                continue;

            if (Mathf.Abs(b.max.y - fallback) > 3f)
                continue;

            if (b.max.y > best)
                best = b.max.y;
        }

        return best == float.NegativeInfinity ? fallback : best;
    }

    bool Blocked(Vector3 from, Vector3 to)
    {
        Vector3 d = to - from;
        float len = d.magnitude;

        if (len < 0.01f)
            return false;

        Ray ray = new Ray(from, d / len);

        foreach (Bounds b in tallBounds)
        {
            if (b.Contains(from))
                continue;

            if (b.Contains(to))
                return true;

            float dist;

            if (b.IntersectRay(ray, out dist) && dist < len)
                return true;
        }

        return false;
    }

    Vector3 PickCameraPos(Vector3 focus)
    {
        float[] angles = { 0, 30, -30, 60, -60, 90, -90, 120, -120, 150, -150, 180 };
        float[] dists = { 15f, 22f };
        float[] heights = { 6f, 11f };

        foreach (float h in heights)
        {
            foreach (float d in dists)
            {
                foreach (float a in angles)
                {
                    Vector3 dir = Quaternion.AngleAxis(a, Vector3.up) * (-side);
                    Vector3 pos = focus + dir * d;

                    pos.y = c.y + h;

                    if (!Blocked(focus, pos))
                        return pos;
                }
            }
        }

        return c + Vector3.up * 28f - axis * 4f;
    }

    // ------------------------------------------------------------
    // GROUND SNAPPING
    // ------------------------------------------------------------

    void LateUpdate()
    {
        ApplyPose(victim);
        ApplyPose(driverP);
        ApplyPose(officerA);
        ApplyPose(officerB1);
        ApplyPose(officerB2);

        Ground(driverP);
        Ground(officerA);
        Ground(officerB1);
        Ground(officerB2);

        if (!victimInAir)
            Ground(victim);
    }

    // Moves the character's root vertically so the lowest point of its
    // visible mesh touches the ground surface beneath it.
    void Ground(Person p)
    {
        if (p == null || p.root == null || !p.root.gameObject.activeInHierarchy)
            return;

        Renderer[] rs = p.root.GetComponentsInChildren<Renderer>();

        if (rs.Length == 0)
            return;

        Bounds b = rs[0].bounds;

        foreach (Renderer r in rs)
            b.Encapsulate(r.bounds);

        Vector3 start = new Vector3(b.center.x, b.max.y + 50f, b.center.z);

        RaycastHit[] hits = Physics.RaycastAll(
            start, Vector3.down, 100f,
            ~0, QueryTriggerInteraction.Ignore);

        float best = float.NegativeInfinity;

        foreach (RaycastHit h in hits)
        {
            if (h.collider.transform.IsChildOf(p.root))
                continue;

            if (h.normal.y < 0.7f)
                continue;

            // ignore roofs, awnings and anything well above the character
            if (h.point.y > b.max.y + 0.5f)
                continue;

            if (h.point.y > best)
                best = h.point.y;
        }

        if (best == float.NegativeInfinity)
            return;

        p.root.position += Vector3.up * (best - b.min.y);
    }

    // ------------------------------------------------------------
    // CUTSCENE
    // ------------------------------------------------------------

    IEnumerator Play()
    {
        yield return new WaitForSeconds(startDelay);

        hitCar.gameObject.SetActive(true);

        Vector3 carStart = c - axis * 32f;
        Vector3 carStop = c + axis * 10f;

        hitCar.rotation = Quaternion.LookRotation(axis);
        hitCar.position = carStart;

        // Pedestrian crosses the road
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

        // Impact
        StartCoroutine(Shake(0.6f, 0.35f));

        victimInAir = true;
        victim.flail = true;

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
            victim.model.localRotation = Quaternion.Slerp(
                Quaternion.identity, lie, tp);

            victim.model.localPosition =
                victim.baseModelPos + new Vector3(0, 0.2f * tp, 0);

            yield return null;
        }

        // Victim has landed, snap to the ground from now on
        victimInAir = false;
        victim.flail = false;

        // Driver gets out
        yield return new WaitForSeconds(0.8f);

        driverP.root.position =
            hitCar.position - side * 2.7f - axis * 0.4f;

        Vector3 look = victim.root.position - driverP.root.position;
        look.y = 0f;

        driverP.root.rotation = Quaternion.LookRotation(look);
        driverP.root.gameObject.SetActive(true);

        yield return new WaitForSeconds(1.8f);

        // Player appears
        PlacePlayer();

        cutCam.enabled = false;

        if (playerCam != null)
            playerCam.enabled = true;

        if (mgr != null)
            mgr.BeginMission();
    }

    void PlacePlayer()
    {
        if (player == null)
            return;

        Vector3 p = c + side * (playerDistance + 2f) - axis * 6f;
        p.y = c.y + 0.1f;

        CharacterController cc = player.GetComponent<CharacterController>();

        if (cc != null)
            cc.enabled = false;

        player.position = p;

        Vector3 look = c + axis * 4f - p;
        look.y = 0f;

        player.rotation = Quaternion.LookRotation(look);
        player.gameObject.SetActive(true);

        if (cc != null)
            cc.enabled = true;
    }

    IEnumerator Shake(float duration, float strength)
    {
        Vector3 original = cutCam.transform.position;

        float time = 0f;

        while (time < duration)
        {
            time += Time.deltaTime;

            cutCam.transform.position =
                original + Random.insideUnitSphere * strength;

            yield return null;
        }

        cutCam.transform.position = original;
    }

    // ------------------------------------------------------------
    // LEVEL 2 MANAGER METHODS
    // ------------------------------------------------------------

    public Vector3 KneelPoint()
    {
        return victim.root.position - side * 0.9f +
               victim.root.right * 1.0f;
    }

    public Vector3 PatientCenter()
    {
        return victim.root.position - side * 0.9f;
    }

    public void ShowFirstAidKit()
    {
        if (kit != null)
            return;

        GameObject k = new GameObject("FirstAidKit");
        kit = k.transform;

        Vector3 pos = KneelPoint() +
                      victim.root.right * 0.8f - side * 0.2f;

        pos.y = c.y;

        kit.position = pos;

        Part(kit, PrimitiveType.Cube,
            new Vector3(0, 0.15f, 0),
            new Vector3(0.5f, 0.3f, 0.35f),
            new Color(0.85f, 0.08f, 0.08f));

        Part(kit, PrimitiveType.Cube,
            new Vector3(0, 0.15f, 0.18f),
            new Vector3(0.06f, 0.18f, 0.02f),
            Color.white);

        Part(kit, PrimitiveType.Cube,
            new Vector3(0, 0.15f, 0.18f),
            new Vector3(0.18f, 0.06f, 0.02f),
            Color.white);

        Part(kit, PrimitiveType.Cube,
            new Vector3(0, 0.32f, 0),
            new Vector3(0.2f, 0.04f, 0.06f),
            Color.white);
    }

    public void ShowBandage()
    {
        Transform m = victim.model;

        Part(m, PrimitiveType.Cube,
            new Vector3(-0.12f, 0.5f, 0f),
            new Vector3(0.24f, 0.24f, 0.24f),
            Color.white);

        Part(m, PrimitiveType.Cube,
            new Vector3(-0.12f, 0.5f, 0f),
            new Vector3(0.25f, 0.05f, 0.25f),
            new Color(0.85f, 0.1f, 0.1f));
    }

    public void ShowCollar()
    {
        Part(victim.model, PrimitiveType.Cylinder,
            new Vector3(0, 1.5f, 0),
            new Vector3(0.26f, 0.06f, 0.26f),
            new Color(0.95f, 0.85f, 0.65f));
    }

    public void ShowBlanket()
    {
        Part(victim.model, PrimitiveType.Cube,
            new Vector3(0, 1.15f, 0.2f),
            new Vector3(0.75f, 0.85f, 0.14f),
            new Color(0.78f, 0.82f, 0.88f));
    }

    public void CallAmbulance()
    {
        Vector3 to = c - axis * 1f - side * 4.2f;

        StartCoroutine(DriveIn(
            ambulance,
            to - axis * 70f,
            to,
            Quaternion.LookRotation(axis),
            4f));
    }

    public void TakePatient()
    {
        victim.root.gameObject.SetActive(false);

        if (kit != null)
            kit.gameObject.SetActive(false);

        StartCoroutine(AmbulanceLeaves());
    }

    public void CallPolice()
    {
        StartCoroutine(PoliceArrives());
    }

    IEnumerator PoliceArrives()
    {
        Vector3 to = c + axis * 18f - side * 2.5f;

        yield return StartCoroutine(DriveIn(
            police,
            to + axis * 70f,
            to,
            Quaternion.LookRotation(-axis) * Quaternion.Euler(0, 10, 0),
            4f));

        officerA.root.position = to + side * 2.2f;

        Vector3 look = hitCar.position - officerA.root.position;
        look.y = 0f;

        officerA.root.rotation = Quaternion.LookRotation(look);
        officerA.root.gameObject.SetActive(true);
    }

    // ------------------------------------------------------------
    // ARREST
    // ------------------------------------------------------------

    public IEnumerator ArrestSequence()
    {
        Vector3 to = c + axis * 2f - side * 6f;

        yield return StartCoroutine(DriveIn(
            policeB,
            to - axis * 70f,
            to,
            Quaternion.LookRotation(axis),
            4f));

        officerB1.root.position =
            to + side * 2.0f + axis * 0.8f;

        officerB2.root.position =
            to + side * 2.0f - axis * 0.8f;

        officerB1.root.gameObject.SetActive(true);
        officerB2.root.gameObject.SetActive(true);

        // Officers walk to driver
        Vector3 dPos = driverP.root.position;

        yield return StartCoroutine(WalkGroup(
            new Person[] { officerB1, officerB2 },
            new Vector3[] {
                dPos - axis * 1.1f,
                dPos + axis * 1.1f
            },
            3.5f));

        Vector3 faceDir = officerB1.root.position - dPos;
        faceDir.y = 0f;

        driverP.root.rotation = Quaternion.LookRotation(faceDir);

        // Arrest dialogue
        if (mgr != null)
            mgr.Say("\"You are under arrest!\"");

        yield return new WaitForSeconds(1.5f);

        // Walk driver to police car
        Vector3 dEnd = to + side * 1.9f + axis * 0.3f;

        yield return StartCoroutine(WalkGroup(
            new Person[] { officerB1, officerB2, driverP },
            new Vector3[] {
                dEnd - axis * 1.1f,
                dEnd + axis * 1.1f,
                dEnd
            },
            3.5f));

        // Everyone gets in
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

            if (dir.sqrMagnitude > 0.01f)
                ps[i].root.rotation = Quaternion.LookRotation(dir);
        }

        float t = 0f;

        while (t < 1f)
        {
            t += Time.deltaTime / time;

            float tc = Mathf.Clamp01(t);

            for (int i = 0; i < n; i++)
            {
                ps[i].root.position =
                    Vector3.Lerp(starts[i], targets[i], tc);

                Swing(ps[i], ps[i] != driverP);
            }

            yield return null;
        }

        for (int i = 0; i < n; i++)
            StopSwing(ps[i], ps[i] != driverP);
    }

    // ------------------------------------------------------------
    // CODE ANIMATION
    // ------------------------------------------------------------

    Quaternion RelRot(Quaternion modelRot, Transform bone)
    {
        if (bone == null)
            return Quaternion.identity;

        return Quaternion.Inverse(modelRot) * bone.rotation;
    }

    // Rotates an arm so it hangs down if the rig's rest pose has it out to the side
    void LowerArm(Person p, Transform upper, Transform lower)
    {
        if (upper == null || lower == null)
            return;

        Vector3 down = -p.model.up;
        Vector3 dir = (lower.position - upper.position).normalized;

        if (Vector3.Angle(dir, down) < 20f)
            return;

        Vector3 outward = Vector3.ProjectOnPlane(dir, p.model.up).normalized;
        Vector3 target = (down + outward * 0.15f).normalized;

        upper.rotation = Quaternion.FromToRotation(dir, target) * upper.rotation;
    }

    // Called every frame a character is walking
    void Swing(Person p, bool arms)
    {
        if (p != null)
            p.walkFrame = Time.frameCount;
    }

    void StopSwing(Person p, bool arms)
    {
        if (p != null)
            p.walkFrame = -1;
    }

    // Sets bone rotations from code. Runs in LateUpdate.
    // Angles are degrees around the model's right axis:
    // negative = limb swings forward, positive = backward.
    void ApplyPose(Person p)
    {
        if (p == null || !p.hasBones || !p.root.gameObject.activeInHierarchy)
            return;

        float la = 0f, ra = 0f, ll = 0f, rl = 0f;   // upper arm / upper leg
        float le = 0f, re = 0f, lk = 0f, rk = 0f;   // elbow / knee bend

        if (p.flail)
        {
            // thrown by the car: arms up and waving, legs kicking
            float f = Mathf.Sin(Time.time * 18f);

            la = -110f + f * 25f;
            ra = -110f - f * 25f;
            ll = 15f * f;
            rl = -15f * f;
            lk = 25f;
            rk = 25f;
        }
        else if (p.walkFrame == Time.frameCount)
        {
            float ph = Time.time * 8f;
            float m = Mathf.Sin(ph);

            la = m * 35f;
            ra = -m * 35f;
            ll = -m * 30f;
            rl = m * 30f;

            lk = Mathf.Max(0f, Mathf.Cos(ph)) * 40f;
            rk = Mathf.Max(0f, -Mathf.Cos(ph)) * 40f;

            le = -25f;
            re = -25f;
        }

        Quaternion mr = p.model.rotation;

        // parents first, then children
        SetBone(p.leftArm, mr, la, p.leftArmRel);
        SetBone(p.leftLowerArm, mr, la + le, p.leftLowerArmRel);
        SetBone(p.rightArm, mr, ra, p.rightArmRel);
        SetBone(p.rightLowerArm, mr, ra + re, p.rightLowerArmRel);

        SetBone(p.leftLeg, mr, ll, p.leftLegRel);
        SetBone(p.leftLowerLeg, mr, ll + lk, p.leftLowerLegRel);
        SetBone(p.rightLeg, mr, rl, p.rightLegRel);
        SetBone(p.rightLowerLeg, mr, rl + rk, p.rightLowerLegRel);
    }

    void SetBone(Transform bone, Quaternion modelRot, float angle, Quaternion rel)
    {
        if (bone == null)
            return;

        bone.rotation = modelRot *
                        Quaternion.AngleAxis(angle, Vector3.right) *
                        rel;
    }

    // ------------------------------------------------------------
    // VEHICLE MOVEMENT
    // ------------------------------------------------------------

    IEnumerator DriveIn(
        Transform v,
        Vector3 from,
        Vector3 to,
        Quaternion rot,
        float time)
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

            ambulance.position =
                Vector3.Lerp(from, to, tc * tc);

            yield return null;
        }

        ambulance.gameObject.SetActive(false);
    }

    // ------------------------------------------------------------
    // EMERGENCY LIGHTS
    // ------------------------------------------------------------

    void Update()
    {
        if (ambulance.gameObject.activeSelf ||
            police.gameObject.activeSelf ||
            policeB.gameObject.activeSelf)
        {
            flashTimer += Time.deltaTime;

            if (flashTimer > 0.2f)
            {
                flashTimer = 0f;
                flip = !flip;

                foreach (Renderer r in redLights)
                {
                    r.material.color = flip
                        ? new Color(1f, 0.1f, 0.1f)
                        : new Color(0.35f, 0.02f, 0.02f);
                }

                foreach (Renderer r in blueLights)
                {
                    r.material.color = flip
                        ? new Color(0.05f, 0.1f, 0.45f)
                        : new Color(0.2f, 0.45f, 1f);
                }
            }
        }
    }

    // ------------------------------------------------------------
    // CAR BUILDER
    // ------------------------------------------------------------

    GameObject BuildCar(string n, Color body, bool isPolice)
    {
        GameObject r = new GameObject(n);
        Transform t = r.transform;

        Color dark = new Color(0.07f, 0.07f, 0.09f);
        Color glass = new Color(0.1f, 0.18f, 0.28f);

        Part(t, PrimitiveType.Cube,
            new Vector3(0, 0.55f, 0),
            new Vector3(1.9f, 0.55f, 4.4f), body);

        Part(t, PrimitiveType.Cube,
            new Vector3(0, 0.9f, 1.35f),
            new Vector3(1.8f, 0.2f, 1.5f), body);

        Part(t, PrimitiveType.Cube,
            new Vector3(0, 0.9f, -1.6f),
            new Vector3(1.8f, 0.2f, 1.0f), body);

        Part(t, PrimitiveType.Cube,
            new Vector3(0, 1.2f, -0.15f),
            new Vector3(1.7f, 0.5f, 2.2f), glass);

        Part(t, PrimitiveType.Cube,
            new Vector3(0, 1.52f, -0.15f),
            new Vector3(1.6f, 0.1f, 2.0f), body);

        Part(t, PrimitiveType.Cube,
            new Vector3(0, 0.4f, 2.25f),
            new Vector3(1.9f, 0.22f, 0.15f), dark);

        Part(t, PrimitiveType.Cube,
            new Vector3(0, 0.4f, -2.25f),
            new Vector3(1.9f, 0.22f, 0.15f), dark);

        Part(t, PrimitiveType.Cube,
            new Vector3(0, 0.58f, 2.21f),
            new Vector3(0.7f, 0.2f, 0.05f), dark);

        foreach (float sx in new float[] { -0.65f, 0.65f })
        {
            Part(t, PrimitiveType.Cube,
                new Vector3(sx, 0.68f, 2.21f),
                new Vector3(0.4f, 0.18f, 0.06f),
                new Color(1f, 0.95f, 0.7f));

            Part(t, PrimitiveType.Cube,
                new Vector3(sx, 0.7f, -2.21f),
                new Vector3(0.4f, 0.16f, 0.06f),
                new Color(0.9f, 0.05f, 0.05f));
        }

        foreach (float sx in new float[] { -1.0f, 1.0f })
        {
            Part(t, PrimitiveType.Cube,
                new Vector3(sx, 1.0f, 0.55f),
                new Vector3(0.15f, 0.1f, 0.22f), body);
        }

        AddWheel(t, -0.95f, 1.4f, 0.7f);
        AddWheel(t, 0.95f, 1.4f, 0.7f);
        AddWheel(t, -0.95f, -1.4f, 0.7f);
        AddWheel(t, 0.95f, -1.4f, 0.7f);

        if (isPolice)
        {
            foreach (float sx in new float[] { -0.96f, 0.96f })
            {
                Part(t, PrimitiveType.Cube,
                    new Vector3(sx, 0.6f, 0f),
                    new Vector3(0.03f, 0.28f, 2.6f),
                    new Color(0.05f, 0.1f, 0.45f));
            }

            Part(t, PrimitiveType.Cube,
                new Vector3(0, 1.62f, -0.15f),
                new Vector3(1.0f, 0.1f, 0.3f), dark);

            redLights.Add(Part(t, PrimitiveType.Cube,
                new Vector3(-0.28f, 1.72f, -0.15f),
                new Vector3(0.45f, 0.14f, 0.26f),
                new Color(1f, 0.1f, 0.1f)).GetComponent<Renderer>());

            blueLights.Add(Part(t, PrimitiveType.Cube,
                new Vector3(0.28f, 1.72f, -0.15f),
                new Vector3(0.45f, 0.14f, 0.26f),
                new Color(0.2f, 0.45f, 1f)).GetComponent<Renderer>());
        }

        return r;
    }

    // ------------------------------------------------------------
    // AMBULANCE BUILDER
    // ------------------------------------------------------------

    GameObject BuildAmbulance()
    {
        GameObject r = new GameObject("Ambulance");
        Transform t = r.transform;

        Color white = new Color(0.97f, 0.97f, 0.98f);
        Color dark = new Color(0.07f, 0.07f, 0.09f);
        Color red = new Color(0.85f, 0.08f, 0.08f);
        Color glass = new Color(0.1f, 0.18f, 0.28f);

        Part(t, PrimitiveType.Cube,
            new Vector3(0, 0.55f, 0),
            new Vector3(1.95f, 0.4f, 5.0f), dark);

        Part(t, PrimitiveType.Cube,
            new Vector3(0, 1.45f, -0.9f),
            new Vector3(2.0f, 1.8f, 3.2f), white);

        Part(t, PrimitiveType.Cube,
            new Vector3(0, 1.05f, 1.5f),
            new Vector3(1.95f, 1.0f, 1.8f), white);

        Part(t, PrimitiveType.Cube,
            new Vector3(0, 1.35f, 2.41f),
            new Vector3(1.7f, 0.5f, 0.06f), glass);

        Part(t, PrimitiveType.Cube,
            new Vector3(0, 1.4f, 1.5f),
            new Vector3(1.97f, 0.4f, 1.0f), glass);

        Part(t, PrimitiveType.Cube,
            new Vector3(0, 1.2f, -0.9f),
            new Vector3(2.04f, 0.25f, 3.2f), red);

        foreach (float sx in new float[] { -1.02f, 1.02f })
        {
            Part(t, PrimitiveType.Cube,
                new Vector3(sx, 1.75f, -0.9f),
                new Vector3(0.04f, 0.8f, 0.22f), red);

            Part(t, PrimitiveType.Cube,
                new Vector3(sx, 1.75f, -0.9f),
                new Vector3(0.04f, 0.22f, 0.8f), red);
        }

        Part(t, PrimitiveType.Cube,
            new Vector3(-0.6f, 0.7f, 2.41f),
            new Vector3(0.4f, 0.18f, 0.06f),
            new Color(1f, 0.95f, 0.7f));

        Part(t, PrimitiveType.Cube,
            new Vector3(0.6f, 0.7f, 2.41f),
            new Vector3(0.4f, 0.18f, 0.06f),
            new Color(1f, 0.95f, 0.7f));

        redLights.Add(Part(t, PrimitiveType.Cube,
            new Vector3(-0.45f, 2.42f, 0.4f),
            new Vector3(0.7f, 0.14f, 0.3f), red).GetComponent<Renderer>());

        blueLights.Add(Part(t, PrimitiveType.Cube,
            new Vector3(0.45f, 2.42f, 0.4f),
            new Vector3(0.7f, 0.14f, 0.3f),
            new Color(0.2f, 0.45f, 1f)).GetComponent<Renderer>());

        AddWheel(t, -1.0f, 1.6f, 0.9f);
        AddWheel(t, 1.0f, 1.6f, 0.9f);
        AddWheel(t, -1.0f, -1.6f, 0.9f);
        AddWheel(t, 1.0f, -1.6f, 0.9f);

        return r;
    }

    // ------------------------------------------------------------
    // WHEELS AND PARTS
    // ------------------------------------------------------------

    void AddWheel(Transform t, float x, float z, float dia)
    {
        GameObject w = Part(t, PrimitiveType.Cylinder,
            new Vector3(x, dia * 0.5f, z),
            new Vector3(dia, 0.13f, dia),
            new Color(0.04f, 0.04f, 0.04f));

        w.transform.localRotation = Quaternion.Euler(0, 0, 90);

        GameObject rim = Part(t, PrimitiveType.Cylinder,
            new Vector3(x + Mathf.Sign(x) * 0.05f, dia * 0.5f, z),
            new Vector3(dia * 0.55f, 0.135f, dia * 0.55f),
            new Color(0.75f, 0.75f, 0.78f));

        rim.transform.localRotation = Quaternion.Euler(0, 0, 90);
    }

    GameObject Part(
        Transform parent,
        PrimitiveType type,
        Vector3 pos,
        Vector3 scale,
        Color color)
    {
        GameObject g = GameObject.CreatePrimitive(type);

        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        g.transform.localScale = scale;

        Renderer r = g.GetComponent<Renderer>();

        r.material.color = color;
        r.material.SetFloat("_Smoothness", 0.6f);
        r.material.SetFloat("_Glossiness", 0.6f);

        return g;
    }
}
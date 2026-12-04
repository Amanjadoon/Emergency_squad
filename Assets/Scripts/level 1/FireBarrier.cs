using System.Collections.Generic;
using UnityEngine;

public class FireBarrier : MonoBehaviour
{
    public float minRadius = 2.5f;   // smallest wall size around the flames
    public float maxRadius = 5f;     // biggest wall size around the flames
    public float warnDistance = 3.5f; // how close you must get to see the warning

    List<ParticleSystem> flames = new List<ParticleSystem>();
    GameObject wall;
    Vector3 center;
    float radius;
    bool built, wasBurning, gone;
    float nextCheck;
    GameObject player;

    // Starts itself, but only in the Level 1 scene
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (FindFirstObjectByType<Level1UIBuilder>() == null) return;
        new GameObject("FireBarrier").AddComponent<FireBarrier>();
    }

    void Update()
    {
        if (gone) return;
        if (Time.time < nextCheck) return;
        nextCheck = Time.time + 0.4f;

        if (!built) { TryBuild(); return; }

        // is any flame still burning?
        bool burning = false;
        foreach (ParticleSystem ps in flames)
            if (ps != null && ps.isEmitting) { burning = true; break; }

        if (burning) wasBurning = true;
        else if (wasBurning)
        {
            // the fire is out: open the way
            gone = true;
            Destroy(wall);
        }
    }

    void TryBuild()
    {
        GameObject site = GameObject.Find("FireSite");
        if (site == null) site = GameObject.Find("HouseFire");
        if (site == null) return;

        flames.Clear();
        foreach (ParticleSystem ps in site.GetComponentsInChildren<ParticleSystem>())
            flames.Add(ps);
        if (flames.Count == 0) return;

        // size of the flames
        Bounds b = new Bounds(site.transform.position, Vector3.zero);
        bool first = true;
        foreach (ParticleSystemRenderer r in site.GetComponentsInChildren<ParticleSystemRenderer>())
        {
            if (first) { b = r.bounds; first = false; }
            else b.Encapsulate(r.bounds);
        }
        if (first || b.extents.magnitude < 0.5f)
            b = new Bounds(site.transform.position + Vector3.up * 2f, new Vector3(5f, 4f, 5f));

        radius = Mathf.Clamp(Mathf.Max(b.extents.x, b.extents.z), minRadius, maxRadius);
        center = new Vector3(b.center.x, 0f, b.center.z);

        float bottom = Mathf.Min(b.min.y, site.transform.position.y) - 1f;
        float top = Mathf.Max(b.max.y, bottom + 3f) + 1f;

        wall = new GameObject("FireWall");
        wall.transform.position = new Vector3(center.x, (bottom + top) * 0.5f, center.z);
        BoxCollider box = wall.AddComponent<BoxCollider>();
        box.size = new Vector3(radius * 2f, top - bottom, radius * 2f);

        built = true;
    }

    void OnGUI()
    {
        if (!built || gone || !wasBurning) return;

        if (player == null) player = GameObject.FindWithTag("Player");
        if (player == null || !player.activeInHierarchy) return;

        Vector3 d = player.transform.position - center;
        d.y = 0f;
        if (d.magnitude > radius + warnDistance) return;

        GUIStyle s = new GUIStyle(GUI.skin.label);
        s.fontSize = 40;
        s.fontStyle = FontStyle.Bold;
        s.alignment = TextAnchor.MiddleCenter;
        string msg = "TOO HOT! Put out the fire with the hose";
        s.normal.textColor = Color.black;
        GUI.Label(new Rect(2, Screen.height * 0.18f + 2, Screen.width, 60), msg, s);
        s.normal.textColor = new Color(1f, 0.55f, 0.15f);
        GUI.Label(new Rect(0, Screen.height * 0.18f, Screen.width, 60), msg, s);
    }
}
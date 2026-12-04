using System.Collections.Generic;
using UnityEngine;

public static class AutoColliders
{
    // Painted things on the road: never solid
    static readonly string[] flatSkip = { "line", "marking", "stripe", "crosswalk", "zebra", "arrow", "decal", "lane" };
    // Other walk-through things
    static readonly string[] skipWords = { "grass", "flower", "bush", "cloud", "particle", "fire", "flame", "smoke" };
    // Ground pieces: always solid, never knocked over
    static readonly string[] groundWords = { "road", "street", "ground", "floor", "sidewalk", "pavement", "tile", "path", "terrain" };
    // Big things: always solid, never knocked over
    static readonly string[] bigWords = { "building", "house", "wall", "tree", "bridge", "tower" };
    // Vehicles: heavy, but the fire truck still knocks them away
    static readonly string[] carWords = { "car", "vehicle", "bus", "taxi", "van", "pickup", "ambulance", "police", "sedan", "suv" };

    const float minSize = 0.25f;       // ignore tiny objects
    const float flatHeight = 0.3f;     // thinner than this = a flat decal
    const float propFootprint = 3.5f;  // small props are narrower than this
    const float propHeight = 8f;
    const float carFootprint = 14f;    // cars and buses are knocked away up to this size

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AddCollidersToScene()
    {
        int solid = 0, props = 0, removed = 0;
        MeshFilter[] filters = Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None);

        foreach (MeshFilter mf in filters)
        {
            if (mf == null || mf.sharedMesh == null) continue;
            GameObject go = mf.gameObject;

            if (go.GetComponentInParent<CharacterController>() != null) continue;
            if (go.GetComponentInParent<Rigidbody>() != null) continue;
            if (go.GetComponentInParent<Canvas>() != null) continue;

            string n = go.name.ToLower();
            Vector3 size = Vector3.Scale(mf.sharedMesh.bounds.size, go.transform.lossyScale);
            size = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z));
            bool isGround = Has(n, groundWords);

            // painted lines and flat decals: remove any collider they came with
            bool isFlatDecal = Has(n, flatSkip) || (!isGround && size.y < flatHeight);
            if (isFlatDecal)
            {
                Collider old = go.GetComponent<Collider>();
                if (old != null) { Object.Destroy(old); removed++; }
                continue;
            }

            if (go.GetComponent<Collider>() != null) continue;
            if (size.magnitude < minSize) continue;
            if (Has(n, skipWords)) continue;

            bool isBig = Has(n, bigWords);
            bool isCar = !isGround && !isBig && Has(n, carWords);
            float footprint = Mathf.Max(size.x, size.z);

            bool smallProp = !isGround && !isBig && footprint < propFootprint && size.y < propHeight;
            bool carProp = isCar && footprint < carFootprint && size.y < 6f;

            if (smallProp || carProp) { MakeProp(go, mf, carProp ? 1200f : 30f); props++; }
            else { go.AddComponent<MeshCollider>(); solid++; }
        }

        Debug.Log("AutoColliders: " + solid + " solid, " + props + " knock-away props and cars, " + removed + " line colliders removed");
    }

    static void MakeProp(GameObject go, MeshFilter mf, float mass)
    {
        Bounds mb = mf.sharedMesh.bounds;

        // solid box: blocks the player
        BoxCollider solid = go.AddComponent<BoxCollider>();
        solid.center = mb.center;
        solid.size = mb.size;

        // slightly bigger trigger: notices the truck
        BoxCollider trig = go.AddComponent<BoxCollider>();
        trig.center = mb.center;
        trig.size = mb.size * 1.2f;
        trig.isTrigger = true;

        Rigidbody rb = go.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.mass = mass;

        PropKnock pk = go.AddComponent<PropKnock>();
        pk.Setup(solid, trig, rb);
    }

    static bool Has(string n, string[] words)
    {
        foreach (string w in words) if (n.Contains(w)) return true;
        return false;
    }
}

// Small props and cars: the truck passes through them and they get knocked away
public class PropKnock : MonoBehaviour
{
    static List<PropKnock> all = new List<PropKnock>();

    Collider solid, trigger;
    Rigidbody rb;
    bool down;

    public void Setup(Collider s, Collider t, Rigidbody r)
    {
        solid = s; trigger = t; rb = r;
        all.Add(this);
    }

    // called by the truck spawner: the truck never gets blocked by these
    public static void RegisterTruck(Collider truckCollider)
    {
        foreach (PropKnock p in all)
            if (p != null && p.solid != null)
                Physics.IgnoreCollision(p.solid, truckCollider);
    }

    void OnDestroy() { all.Remove(this); }

    void OnTriggerEnter(Collider other) { TryKnock(other); }
    void OnTriggerStay(Collider other) { TryKnock(other); }

    void TryKnock(Collider other)
    {
        if (down) return;
        TruckDriver truck = other.GetComponentInParent<TruckDriver>();
        if (truck == null) return;

        Rigidbody truckRb = truck.GetComponent<Rigidbody>();
        float speed = truckRb != null ? truckRb.linearVelocity.magnitude : 5f;
        if (speed < 1.5f) return;   // creeping up to it does nothing

        down = true;
        trigger.enabled = false;
        rb.isKinematic = false;

        Vector3 dir = transform.position - truck.transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.01f) dir = truck.transform.forward;
        dir.Normalize();

        // velocity change is the same for light props and heavy cars (force scales with mass)
        rb.AddForce((dir * Mathf.Max(speed, 3f) * 0.8f + Vector3.up * 2.5f) * rb.mass, ForceMode.Impulse);
        rb.AddTorque(Random.insideUnitSphere * rb.mass * 1.5f, ForceMode.Impulse);
    }
}
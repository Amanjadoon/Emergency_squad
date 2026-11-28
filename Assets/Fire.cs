
using UnityEngine;

public class Fire : MonoBehaviour
{
    public Transform player;
    public Transform flames;
    public ParticleSystem waterSpray;

    public Vector3 firePosition = new Vector3(206.7f, 0f, 87.3f);
    public float health = 100f;
    public float extinguishRate = 20f;
    public float reachDistance = 8f;

    [Header("Fire Size")]
    public float fireWidth = 12f;
    public float fireHeight = 5f;
    public float fireDepth = 8f;

    private float maxHealth;
    private bool spraying;
    private bool isOut;

    private ParticleSystem[] flameSystems;
    private float[] originalRates;
    private float[] originalSizes;
    private Vector3[] originalScales;

    void Start()
    {
        maxHealth = Mathf.Max(health, 1f);

        if (flames != null)
        {
            flames.position = firePosition;
            flameSystems =
                flames.GetComponentsInChildren<ParticleSystem>(true);
        }

        if (flameSystems == null || flameSystems.Length == 0)
        {
            flameSystems =
                GetComponentsInChildren<ParticleSystem>(true);
        }

        originalRates = new float[flameSystems.Length];
        originalSizes = new float[flameSystems.Length];
        originalScales = new Vector3[flameSystems.Length];

        for (int i = 0; i < flameSystems.Length; i++)
        {
            ParticleSystem ps = flameSystems[i];

            var emission = ps.emission;
            var main = ps.main;

            originalRates[i] = emission.rateOverTimeMultiplier;
            originalSizes[i] = main.startSizeMultiplier;
            originalScales[i] = ps.transform.localScale;

            var shape = ps.shape;

            if (shape.enabled && shape.shapeType == ParticleSystemShapeType.Box)
            {
                shape.scale = new Vector3(
                    fireWidth, fireHeight, fireDepth);
            }
        }

        if (waterSpray != null)
            waterSpray.Stop();
    }

    void Update()
    {
        MissionManager mm = MissionManager.Instance;

        bool active = !isOut &&
                      mm != null &&
                      mm.state == MissionManager.State.GoToFire;

        bool near = active &&
                    player != null &&
                    Vector3.Distance(player.position, firePosition)
                    <= reachDistance;

        spraying = near && MissionManager.EnterHeld();

        if (waterSpray != null)
        {
            if (spraying)
            {
                Vector3 target = flames != null
                    ? flames.position + Vector3.up * 2f
                    : firePosition + Vector3.up * 2f;

                waterSpray.transform.LookAt(target);

                if (!waterSpray.isPlaying)
                    waterSpray.Play();
            }
            else if (waterSpray.isPlaying)
            {
                waterSpray.Stop();
            }
        }

        if (!spraying)
            return;

        health = Mathf.Max(
            0f, health - extinguishRate * Time.deltaTime);

        float remaining = health / maxHealth;

        for (int i = 0; i < flameSystems.Length; i++)
        {
            ParticleSystem ps = flameSystems[i];

            if (ps == null)
                continue;

            var emission = ps.emission;
            var main = ps.main;

            emission.rateOverTimeMultiplier =
                originalRates[i] * remaining;

            main.startSizeMultiplier =
                originalSizes[i] * Mathf.Lerp(0.2f, 1f, remaining);

            ps.transform.localScale =
                originalScales[i] * Mathf.Lerp(0.2f, 1f, remaining);
        }

        if (health <= 0f)
        {
            isOut = true;
            spraying = false;

            foreach (ParticleSystem ps in flameSystems)
            {
                if (ps != null)
                    ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }

            if (waterSpray != null)
                waterSpray.Stop();

            Collider[] colliders = GetComponents<Collider>();

            foreach (Collider col in colliders)
                col.enabled = false;

            mm.FireOut();
        }
    }

    void OnGUI()
    {
        if (spraying)
        {
            GUI.Box(
                new Rect(Screen.width / 2f - 100f,
                         Screen.height - 80f, 200f, 30f),
                "Fire: " + Mathf.CeilToInt(health) + "%");
        }
    }
}

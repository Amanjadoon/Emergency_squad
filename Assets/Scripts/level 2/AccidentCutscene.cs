using System.Collections;
using UnityEngine;

public class AccidentCutscene : MonoBehaviour
{
    [Header("Drag these in")]
    public Transform carA;
    public Transform carB;
    public Transform crashPoint;
    public Camera cutsceneCamera;
    public GameObject injuredOnStretcher;

    [Header("Optional")]
    public ParticleSystem smoke;
    public AudioSource crashSound;
    public MonoBehaviour[] freezeDuringCutscene;

    [Header("Settings")]
    public float startDelay = 1f;
    public float driveTime = 2.5f;
    public float impactGap = 1.5f;
    public bool playOnStart = true;

    Camera playerCamera;

    void Start()
    {
        if (cutsceneCamera != null) cutsceneCamera.enabled = false;
        if (injuredOnStretcher != null) injuredOnStretcher.SetActive(false);
        if (playOnStart) Play();
    }

    public void Play()
    {
        StartCoroutine(PlayRoutine());
    }

    IEnumerator PlayRoutine()
    {
        yield return new WaitForSeconds(startDelay);

        // switch to cutscene camera and freeze the player
        playerCamera = Camera.main;
        if (playerCamera != null) playerCamera.enabled = false;
        cutsceneCamera.enabled = true;
        foreach (MonoBehaviour s in freezeDuringCutscene)
            if (s != null) s.enabled = false;

        Vector3 center = crashPoint.position;
        Vector3 startA = carA.position;
        Vector3 startB = carB.position;
        Vector3 dirA = new Vector3(center.x - startA.x, 0, center.z - startA.z).normalized;
        Vector3 dirB = new Vector3(center.x - startB.x, 0, center.z - startB.z).normalized;
        Vector3 endA = new Vector3(center.x, startA.y, center.z) - dirA * impactGap;
        Vector3 endB = new Vector3(center.x, startB.y, center.z) - dirB * impactGap;

        // 1) both cars speed up toward each other
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / driveTime;
            float e = t * t;
            carA.position = Vector3.Lerp(startA, endA, e);
            carB.position = Vector3.Lerp(startB, endB, e);
            yield return null;
        }

        // 2) impact
        if (crashSound != null) crashSound.Play();
        if (smoke != null) smoke.Play();
        StartCoroutine(ShakeCamera(0.5f, 0.3f));

        // 3) bounce back and spin
        Vector3 bounceA = endA - dirA * 1.2f;
        Vector3 bounceB = endB - dirB * 1.2f;
        Quaternion rotA0 = carA.rotation;
        Quaternion rotB0 = carB.rotation;
        Quaternion rotA1 = rotA0 * Quaternion.Euler(0, 25, 0);
        Quaternion rotB1 = rotB0 * Quaternion.Euler(0, -30, 0);
        t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / 0.6f;
            float e = 1f - (1f - t) * (1f - t);
            carA.position = Vector3.Lerp(endA, bounceA, e);
            carB.position = Vector3.Lerp(endB, bounceB, e);
            carA.rotation = Quaternion.Slerp(rotA0, rotA1, e);
            carB.rotation = Quaternion.Slerp(rotB0, rotB1, e);
            yield return null;
        }

        // 4) injured person on stretcher appears
        yield return new WaitForSeconds(1f);
        if (injuredOnStretcher != null) injuredOnStretcher.SetActive(true);
        yield return new WaitForSeconds(3f);

        // 5) back to the player
        cutsceneCamera.enabled = false;
        if (playerCamera != null) playerCamera.enabled = true;
        foreach (MonoBehaviour s in freezeDuringCutscene)
            if (s != null) s.enabled = true;
    }

    IEnumerator ShakeCamera(float duration, float strength)
    {
        Vector3 original = cutsceneCamera.transform.localPosition;
        float time = 0f;
        while (time < duration)
        {
            time += Time.deltaTime;
            cutsceneCamera.transform.localPosition = original + Random.insideUnitSphere * strength;
            yield return null;
        }
        cutsceneCamera.transform.localPosition = original;
    }
}
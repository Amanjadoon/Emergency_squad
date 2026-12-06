
using System;
using UnityEngine;
using UnityEngine.UI;

public class PatientPanelView : MonoBehaviour
{
    public RawImage image;
    public GameObject fallback;
    public Func<Transform> getSource;

    public RectTransform collarRoot;
    public RectTransform chestRoot;
    public RectTransform legRoot;
    public RectTransform blanketRoot;

    public Vector2 panelSize = new Vector2(672f, 202f);
    public int pixelScale = 2;
    public float padding = 0.12f;

    Vector2 collarOrig = new Vector2(-250f, 0f);
    Vector2 chestOrig = new Vector2(-150f, 0f);
    Vector2 legOrig = new Vector2(110f, 36f);
    Vector2 blanketOrig = new Vector2(15f, 0f);

    float drawnBodyLength = 620f;

    // Real tracing positions
    public Vector2 neckTraceCenter;
    public Vector2 chestTraceCenter;
    public Vector2 legTraceCenter;
    public bool tracePositionsReady;

    GameObject clone;
    GameObject camGO;
    RenderTexture rt;

    void OnEnable()
    {
        bool ok = false;

        try
        {
            ok = Build();
        }
        catch (Exception e)
        {
            Debug.LogWarning("PatientPanelView: " + e.Message);
        }

        if (!ok)
        {
            Cleanup();
            ResetOverlays();
        }

        if (fallback != null)
            fallback.SetActive(!ok);

        if (image != null)
            image.enabled = ok;
    }

    void OnDisable()
    {
        Cleanup();
    }

    bool Build()
    {
        Cleanup();

        tracePositionsReady = false;

        Transform src = getSource != null ? getSource() : null;

        if (src == null || image == null)
            return false;

        Vector3 origin = new Vector3(0f, -2000f, 0f);

        clone = Instantiate(src.gameObject);
        clone.name = "PatientPanelModel";
        clone.SetActive(true);
        clone.transform.position = origin;

        foreach (Collider col in clone.GetComponentsInChildren<Collider>())
            Destroy(col);

        Animator an = clone.GetComponentInChildren<Animator>();
        bool human = an != null && an.isHuman;

        Vector3 h = Vector3.zero;

        if (human)
        {
            Transform th = an.GetBoneTransform(HumanBodyBones.Head);
            Transform tl = an.GetBoneTransform(HumanBodyBones.LeftFoot);
            Transform tr = an.GetBoneTransform(HumanBodyBones.RightFoot);

            if (th != null && tl != null && tr != null)
            {
                Vector3 d = th.position - (tl.position + tr.position) * 0.5f;
                d.y = 0f;

                if (d.magnitude > 0.5f)
                    h = d.normalized;
            }
        }

        if (h == Vector3.zero)
        {
            h = -clone.transform.forward;
            h.y = 0f;
            h.Normalize();
        }

        Vector3 right = -h;
        Vector3 up = Vector3.Cross(Vector3.down, right);

        float uMin = float.MaxValue;
        float uMax = float.MinValue;
        float vMin = float.MaxValue;
        float vMax = float.MinValue;

        foreach (Transform t in clone.GetComponentsInChildren<Transform>())
        {
            Vector3 d = t.position - origin;

            float u = Vector3.Dot(d, right);
            float v = Vector3.Dot(d, up);

            uMin = Mathf.Min(uMin, u);
            uMax = Mathf.Max(uMax, u);
            vMin = Mathf.Min(vMin, v);
            vMax = Mathf.Max(vMax, v);
        }

        float lengthM = Mathf.Max(uMax - uMin, 1f);
        float widthM = Mathf.Max(vMax - vMin, 0.5f);

        float ppm = Mathf.Min(
            panelSize.x / (lengthM + 2f * padding),
            panelSize.y / (widthM + 2f * padding)
        );

        float cu = (uMin + uMax) * 0.5f;
        float cv = (vMin + vMax) * 0.5f;

        Vector3 camCentre = origin + right * cu + up * cv;

        camGO = new GameObject("PatientPanelCamera");

        Camera cam = camGO.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = panelSize.y * 0.5f / ppm;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.16f, 0.24f, 0.37f, 1f);
        cam.nearClipPlane = 0.3f;
        cam.farClipPlane = 30f;
        cam.depth = -20f;

        camGO.transform.position =
            new Vector3(camCentre.x, origin.y + 8f, camCentre.z);

        camGO.transform.rotation =
            Quaternion.LookRotation(Vector3.down, up);

        rt = new RenderTexture(
            Mathf.RoundToInt(panelSize.x * pixelScale),
            Mathf.RoundToInt(panelSize.y * pixelScale),
            24,
            RenderTextureFormat.ARGB32
        );

        rt.antiAliasing = 4;

        cam.targetTexture = rt;

        image.texture = rt;
        image.color = Color.white;

        Vector2 imgC = image.rectTransform.anchoredPosition;

        Func<Vector3, Vector2> toPanel = p =>
        {
            Vector3 d = p - origin;

            return imgC + new Vector2(
                (Vector3.Dot(d, right) - cu) * ppm,
                (Vector3.Dot(d, up) - cv) * ppm
            );
        };

        ResetOverlays();

        if (human)
        {
            Transform neck = an.GetBoneTransform(HumanBodyBones.Neck);

            if (neck == null)
                neck = an.GetBoneTransform(HumanBodyBones.Head);

            Transform chest = an.GetBoneTransform(HumanBodyBones.UpperChest);

            if (chest == null)
                chest = an.GetBoneTransform(HumanBodyBones.Chest);

            if (chest == null)
                chest = an.GetBoneTransform(HumanBodyBones.Spine);

            if (neck != null)
            {
                neckTraceCenter = toPanel(neck.position);

                if (collarRoot != null)
                    collarRoot.anchoredPosition =
                        neckTraceCenter - collarOrig;
            }

            if (chest != null)
            {
                chestTraceCenter = toPanel(chest.position);

                if (chestRoot != null)
                    chestRoot.anchoredPosition =
                        chestTraceCenter - chestOrig;
            }

            if (legRoot != null)
            {
                Vector2 best = Vector2.zero;
                bool found = false;

                for (int i = 0; i < 2; i++)
                {
                    Transform upper = an.GetBoneTransform(
                        i == 0
                            ? HumanBodyBones.LeftUpperLeg
                            : HumanBodyBones.RightUpperLeg
                    );

                    Transform lower = an.GetBoneTransform(
                        i == 0
                            ? HumanBodyBones.LeftLowerLeg
                            : HumanBodyBones.RightLowerLeg
                    );

                    if (upper == null || lower == null)
                        continue;

                    Vector2 pt = toPanel(
                        Vector3.Lerp(upper.position, lower.position, 0.9f)
                    );

                    if (!found || pt.y > best.y)
                    {
                        best = pt;
                        found = true;
                    }
                }

                if (found)
                {
                    legTraceCenter = best;
                    legRoot.anchoredPosition = best - legOrig;
                }
            }

            tracePositionsReady =
                neck != null && chest != null &&
                legRoot != null;
        }

        if (blanketRoot != null)
        {
            float s = Mathf.Clamp(
                lengthM * ppm / drawnBodyLength,
                0.3f,
                1.2f
            );

            Vector2 centre = new Vector2(
                imgC.x + (Mathf.Lerp(uMin, uMax, 0.56f) - cu) * ppm,
                imgC.y
            );

            blanketRoot.localScale = new Vector3(s, s, 1f);
            blanketRoot.anchoredPosition = centre - blanketOrig * s;
        }

        return true;
    }

    void ResetOverlays()
    {
        ResetRoot(collarRoot);
        ResetRoot(chestRoot);
        ResetRoot(legRoot);
        ResetRoot(blanketRoot);
    }

    void ResetRoot(RectTransform r)
    {
        if (r == null)
            return;

        r.anchoredPosition = Vector2.zero;
        r.localScale = Vector3.one;
    }

    void Cleanup()
    {
        if (clone != null)
            Destroy(clone);

        if (camGO != null)
            Destroy(camGO);

        if (rt != null)
        {
            rt.Release();
            Destroy(rt);
        }

        if (image != null)
            image.texture = null;

        clone = null;
        camGO = null;
        rt = null;
    }
}

using UnityEngine;

[DisallowMultipleComponent]
public class PlayerCircleIndicator : MonoBehaviour
{
    [Header("Circle")]
    [Min(0.01f)] public float radius = 1.5f;
    [Min(8)] public int segments = 64;
    public float yOffset = 0.05f;
    public float lineWidth = 0.05f;
    public Color color = new Color(0.2f, 0.8f, 1f, 0.9f);

    [Header("Behavior")]
    public bool alignToGround = true;
    public LayerMask groundMask = ~0;
    public float groundCheckDistance = 5f;

    private LineRenderer line;

    void Awake()
    {
        EnsureLine();
        BuildCircle();
    }

    void LateUpdate()
    {
        if (line == null) return;

        Vector3 pos = transform.position + Vector3.up * yOffset;

        if (alignToGround)
        {
            Vector3 origin = transform.position + Vector3.up * 0.5f;
            if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, groundCheckDistance, groundMask, QueryTriggerInteraction.Ignore))
            {
                pos = hit.point + Vector3.up * yOffset;
            }
        }

        line.transform.position = pos;
        line.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
    }

    void OnValidate()
    {
        if (segments < 8) segments = 8;
        if (radius < 0.01f) radius = 0.01f;
        if (lineWidth < 0.001f) lineWidth = 0.001f;

        if (line == null)
            line = GetComponentInChildren<LineRenderer>();

        if (line != null)
        {
            ApplyStyle();
            BuildCircle();
        }
    }

    private void EnsureLine()
    {
        line = GetComponentInChildren<LineRenderer>();
        if (line != null)
        {
            ApplyStyle();
            return;
        }

        var go = new GameObject("PlayerCircle");
        go.transform.SetParent(transform, false);

        line = go.AddComponent<LineRenderer>();
        line.useWorldSpace = false;
        line.loop = true;

        var shader = Shader.Find("Sprites/Default");
        if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null) shader = Shader.Find("Unlit/Color");

        var mat = new Material(shader);
        line.material = mat;

        ApplyStyle();
    }

    private void ApplyStyle()
    {
        if (line == null) return;
        line.startWidth = lineWidth;
        line.endWidth = lineWidth;
        line.startColor = color;
        line.endColor = color;
        if (line.material != null)
            line.material.color = color;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.receiveShadows = false;
    }

    private void BuildCircle()
    {
        if (line == null) return;

        line.positionCount = segments;
        float step = Mathf.PI * 2f / segments;

        for (int i = 0; i < segments; i++)
        {
            float a = i * step;
            float x = Mathf.Cos(a) * radius;
            float z = Mathf.Sin(a) * radius;
            line.SetPosition(i, new Vector3(x, 0f, z));
        }
    }
}

using UnityEngine;

public class InjuredOnStretcher : MonoBehaviour
{
    void Awake()
    {
        // Stretcher (white)
        GameObject stretcher = GameObject.CreatePrimitive(PrimitiveType.Cube);
        stretcher.name = "Stretcher";
        stretcher.transform.SetParent(transform, false);
        stretcher.transform.localPosition = new Vector3(0f, 0.15f, 0f);
        stretcher.transform.localScale = new Vector3(0.8f, 0.15f, 2f);
        stretcher.GetComponent<Renderer>().material.color = Color.white;
        Destroy(stretcher.GetComponent<Collider>());

        // Person body
        GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        body.name = "Person";
        body.transform.SetParent(transform, false);
        body.transform.localPosition = new Vector3(0f, 0.43f, 0f);
        body.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        body.transform.localScale = new Vector3(0.4f, 0.85f, 0.4f);
        body.GetComponent<Renderer>().material.color = new Color(0.2f, 0.4f, 0.8f);
        Destroy(body.GetComponent<Collider>());

        // Head
        GameObject head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        head.name = "Head";
        head.transform.SetParent(transform, false);
        head.transform.localPosition = new Vector3(0f, 0.45f, 0.95f);
        head.transform.localScale = new Vector3(0.3f, 0.3f, 0.3f);
        head.GetComponent<Renderer>().material.color = new Color(0.9f, 0.7f, 0.55f);
        Destroy(head.GetComponent<Collider>());

        // Red blanket
        GameObject blanket = GameObject.CreatePrimitive(PrimitiveType.Cube);
        blanket.name = "Blanket";
        blanket.transform.SetParent(transform, false);
        blanket.transform.localPosition = new Vector3(0f, 0.65f, -0.35f);
        blanket.transform.localScale = new Vector3(0.7f, 0.1f, 1f);
        blanket.GetComponent<Renderer>().material.color = new Color(0.8f, 0.1f, 0.1f);
        Destroy(blanket.GetComponent<Collider>());
    }
}
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class CardHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    Image frame;

    static readonly Color normal = new Color32(150, 35, 40, 255);   // dull red
    static readonly Color hover = new Color32(255, 60, 60, 255);    // bright red

    void Awake()
    {
        frame = transform.parent.GetComponent<Image>();
    }

    void OnEnable()
    {
        if (frame != null) frame.color = normal;
    }

    public void OnPointerEnter(PointerEventData e)
    {
        if (frame != null) frame.color = hover;
    }

    public void OnPointerExit(PointerEventData e)
    {
        if (frame != null) frame.color = normal;
    }
}
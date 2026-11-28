using System.Collections;
using UnityEngine;

[RequireComponent(typeof(CanvasGroup))]
public class PanelFade : MonoBehaviour
{
    void OnEnable() { StartCoroutine(Fade()); }
    IEnumerator Fade()
    {
        var cg = GetComponent<CanvasGroup>();
        float t = 0; cg.alpha = 0;
        while (t < 1) { t += Time.unscaledDeltaTime * 3f; cg.alpha = t; yield return null; }
        cg.alpha = 1;
    }
}
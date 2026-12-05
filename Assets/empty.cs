using UnityEngine;

public class FindUIScripts : MonoBehaviour
{
    void Start()
    {
        foreach (MonoBehaviour m in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
        {
            string ns = m.GetType().Namespace;
            if (ns != null && ns.StartsWith("UnityEngine")) continue; // skip Unity's own
            Debug.Log("SCRIPT: " + m.GetType().Name + "  ON OBJECT: " + m.gameObject.name, m.gameObject);
        }
    }
}
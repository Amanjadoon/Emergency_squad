
using UnityEngine;
using UnityEditor;

public class EnableRoadPrebake
{
    [MenuItem("Tools/Enable Road Prebake")]
    static void EnablePrebake()
    {
        int count = 0;

        foreach (MeshCollider mc in
                 Object.FindObjectsByType<MeshCollider>(
                     FindObjectsSortMode.None))
        {
            if (mc.gameObject.name.Contains("Road Lane"))
            {
                SerializedObject so = new SerializedObject(mc);
                SerializedProperty prop =
                    so.FindProperty("m_PreBakeCollisionMesh");

                if (prop != null && prop.boolValue == false)
                {
                    prop.boolValue = true;
                    so.ApplyModifiedProperties();
                    count++;
                }
            }
        }

        Debug.Log("Updated road colliders: " + count);
    }
}

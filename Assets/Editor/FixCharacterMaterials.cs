
using UnityEngine;
using UnityEditor;

public class FixCharacterMaterials
{
    [MenuItem("Tools/Fix Character Materials")]
    static void FixMaterials()
    {
        string[] folders =
        {
            "Assets/Police_officer",
            "Assets/Gang members - characters pack"
        };

        int count = 0;

        foreach (string folder in folders)
        {
            string[] guids =
                AssetDatabase.FindAssets("t:Material", new[] { folder });

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);

                if (mat == null) continue;

                Shader standard = Shader.Find("Standard");

                if (standard == null) continue;

                Texture baseMap = null;
                Color baseColor = Color.white;

                if (mat.HasProperty("_BaseMap"))
                    baseMap = mat.GetTexture("_BaseMap");

                if (mat.HasProperty("_MainTex"))
                    baseMap = mat.GetTexture("_MainTex");

                if (mat.HasProperty("_BaseColor"))
                    baseColor = mat.GetColor("_BaseColor");

                if (mat.HasProperty("_Color"))
                    baseColor = mat.GetColor("_Color");

                Texture normal = null;
                if (mat.HasProperty("_BumpMap"))
                    normal = mat.GetTexture("_BumpMap");

                Texture metallic = null;
                if (mat.HasProperty("_MetallicGlossMap"))
                    metallic = mat.GetTexture("_MetallicGlossMap");

                Texture emission = null;
                if (mat.HasProperty("_EmissionMap"))
                    emission = mat.GetTexture("_EmissionMap");

                Undo.RecordObject(mat, "Fix Character Material");

                mat.shader = standard;
                mat.SetColor("_Color", baseColor);

                if (baseMap != null)
                    mat.SetTexture("_MainTex", baseMap);

                if (normal != null)
                {
                    mat.SetTexture("_BumpMap", normal);
                    mat.EnableKeyword("_NORMALMAP");
                }

                if (metallic != null)
                {
                    mat.SetTexture("_MetallicGlossMap", metallic);
                    mat.EnableKeyword("_METALLICGLOSSMAP");
                }

                if (emission != null)
                {
                    mat.SetTexture("_EmissionMap", emission);
                    mat.EnableKeyword("_EMISSION");
                }

                EditorUtility.SetDirty(mat);
                count++;
            }
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("Fixed " + count + " character materials.");
    }
}

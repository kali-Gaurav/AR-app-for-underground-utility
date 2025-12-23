using UnityEditor;
using UnityEngine;

namespace GeospatialTesting.Editor
{
    public class CreateXRayMaterial
    {
        [MenuItem("Assets/Create/X-Ray Material")]
        public static void CreateMaterial()
        {
            var shader = Shader.Find("Custom/XRay");
            if (shader == null)
            {
                Debug.LogError("Could not find XRay shader");
                return;
            }

            var material = new Material(shader);
            AssetDatabase.CreateAsset(material, "Assets/Materials/XRayMaterial.mat");
        }
    }
}

using UnityEditor;
using UnityEngine;


/// <summary>
/// Provides an editor tool to automatically clean up missing script references from a selected prefab.
/// </summary>
public class PrefabScriptFixer
{
    /// <summary>
    /// Adds a menu item to automatically remove all missing script components from the currently selected prefab asset.
    /// </summary>
    [MenuItem("Tools/BIM/Remove Missing Scripts From Selected Prefab")]
    private static void CleanMissingScriptsFromSelectedPrefab()
    {
        // Get the currently selected GameObject in the Project view.
        GameObject selectedObject = Selection.activeGameObject;

        // Ensure an object is selected.
        if (selectedObject == null)
        {
            EditorUtility.DisplayDialog("No Prefab Selected", "Please select a Prefab in the Project view.", "OK");
            return;
        }

        // Get the path of the selected asset.
        string assetPath = AssetDatabase.GetAssetPath(selectedObject);
        if (string.IsNullOrEmpty(assetPath) || !assetPath.EndsWith(".prefab"))
        {
            EditorUtility.DisplayDialog("Invalid Selection", "The selected object is not a Prefab. Please select a Prefab asset from the Project view.", "OK");
            return;
        }

        // Use the modern, safer method to load prefab contents into a temporary scene.
        GameObject prefabRoot = PrefabUtility.LoadPrefabContents(assetPath);
        if (prefabRoot == null)
        {
            Debug.LogError($"Failed to load prefab contents from '{assetPath}'.");
            return;
        }

        int removedCount = 0;

        // Iterate through all GameObjects in the prefab hierarchy, including inactive ones.
        foreach (Transform childTransform in prefabRoot.GetComponentsInChildren<Transform>(true))
        {
            GameObject currentGo = childTransform.gameObject;

            // This UnityEditor utility function finds and removes all components with missing scripts.
            int scriptsRemovedOnObject = GameObjectUtility.RemoveMonoBehavioursWithMissingScript(currentGo);

            if (scriptsRemovedOnObject > 0)
            {
                Debug.Log($"Removed {scriptsRemovedOnObject} missing script(s) from '{currentGo.name}'.", currentGo);
                removedCount += scriptsRemovedOnObject;
            }
        }

        if (removedCount > 0)
        {
            Debug.Log($"Successfully removed a total of {removedCount} missing script(s) from the prefab '{prefabRoot.name}'. Saving changes.");
            // Save the changes back to the prefab asset on disk.
            PrefabUtility.SaveAsPrefabAsset(prefabRoot, assetPath);
            EditorUtility.DisplayDialog("Success", $"Removed {removedCount} missing script(s) from '{prefabRoot.name}'. The prefab has been saved.", "OK");
        }
        else
        {
            EditorUtility.DisplayDialog("No Missing Scripts", $"No missing scripts were found in the prefab '{prefabRoot.name}'.", "OK");
        }

        // Unload the temporary prefab scene.
        PrefabUtility.UnloadPrefabContents(prefabRoot);
    }
}
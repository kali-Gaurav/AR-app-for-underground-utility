using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using System.Collections.Generic;

namespace GeospatialTesting
{
    /// <summary>
    /// This class adds custom menu items to the Unity Editor to help with development and testing.
    /// </summary>
    public class AlignmentTools
    {
        /// <summary>
        /// This method is called when the user clicks the "Tools/BTPFinal Tools/Clear All Saved Data" menu item.
        /// It deletes all PlayerPrefs, which is useful for resetting the saved scale and alignment of models.
        /// </summary>
        [MenuItem("Tools/BTPFinal Tools/Clear All Saved Data")]
        private static void ClearAllSavedData()
        {
            if (EditorUtility.DisplayDialog("Clear All Saved Data?",
                                            "Are you sure you want to delete all saved data, including model scales and alignments? This cannot be undone.",
                                            "Yes, Clear Data",
                                            "No, Cancel"))
            {
                PlayerPrefs.DeleteAll();
                Debug.Log("All saved PlayerPrefs data has been cleared.");
            }
        }

        /// <summary>
        /// Fixes script references and component issues in the hierarchy.
        /// Enables disabled MonoBehaviours that should be active and removes missing script components.
        /// </summary>
        [MenuItem("Tools/BTPFinal Tools/Fix Hierarchy Scripts")]
        private static void FixHierarchyScripts()
        {
            GameObject selectedObject = Selection.activeGameObject;
            if (selectedObject == null)
            {
                EditorUtility.DisplayDialog("No GameObject Selected", "Please select a GameObject in the hierarchy.", "OK");
                return;
            }

            int enabledCount = 0;
            int removedCount = 0;

            // Process the selected GameObject and all its children
            foreach (Transform childTransform in selectedObject.GetComponentsInChildren<Transform>(true))
            {
                GameObject currentGo = childTransform.gameObject;

                // Enable all disabled MonoBehaviour components that aren't explicitly disabled
                MonoBehaviour[] monoBehaviours = currentGo.GetComponents<MonoBehaviour>();
                foreach (MonoBehaviour mono in monoBehaviours)
                {
                    if (mono != null && !mono.enabled)
                    {
                        // Check if this is a missing script (null)
                        if (mono.GetType().Name != "MonoBehaviour")
                        {
                            mono.enabled = true;
                            enabledCount++;
                            Debug.Log($"Enabled MonoBehaviour '{mono.GetType().Name}' on '{currentGo.name}'", currentGo);
                        }
                    }
                }

                // Remove missing script components
                int scriptsRemoved = GameObjectUtility.RemoveMonoBehavioursWithMissingScript(currentGo);
                if (scriptsRemoved > 0)
                {
                    removedCount += scriptsRemoved;
                    Debug.LogWarning($"Removed {scriptsRemoved} missing script(s) from '{currentGo.name}'", currentGo);
                }

                // Ensure the GameObject itself is active if it has important components
                if (!currentGo.activeSelf && HasImportantComponents(currentGo))
                {
                    currentGo.SetActive(true);
                    Debug.Log($"Activated GameObject '{currentGo.name}'", currentGo);
                }
            }

            // Mark scene as dirty to save changes
            EditorSceneManager.MarkSceneDirty(selectedObject.scene);

            string message = $"Script Fix Complete!\n\nEnabled: {enabledCount} components\nRemoved: {removedCount} missing scripts";
            EditorUtility.DisplayDialog("Scripts Fixed", message, "OK");
            Debug.Log(message);
        }

        /// <summary>
        /// Enables all MonoBehaviour scripts in the selected GameObject and its children.
        /// </summary>
        [MenuItem("Tools/BTPFinal Tools/Enable All Scripts in Hierarchy")]
        private static void EnableAllScriptsInHierarchy()
        {
            GameObject selectedObject = Selection.activeGameObject;
            if (selectedObject == null)
            {
                EditorUtility.DisplayDialog("No GameObject Selected", "Please select a GameObject in the hierarchy.", "OK");
                return;
            }

            int enabledCount = 0;

            foreach (Transform childTransform in selectedObject.GetComponentsInChildren<Transform>(true))
            {
                GameObject currentGo = childTransform.gameObject;
                MonoBehaviour[] monoBehaviours = currentGo.GetComponents<MonoBehaviour>();

                foreach (MonoBehaviour mono in monoBehaviours)
                {
                    if (mono != null && !mono.enabled)
                    {
                        mono.enabled = true;
                        enabledCount++;
                    }
                }

                // Also activate the GameObject itself
                if (!currentGo.activeSelf)
                {
                    currentGo.SetActive(true);
                }
            }

            EditorSceneManager.MarkSceneDirty(selectedObject.scene);
            EditorUtility.DisplayDialog("Scripts Enabled", $"Enabled {enabledCount} MonoBehaviour scripts in hierarchy.", "OK");
            Debug.Log($"Enabled {enabledCount} MonoBehaviour scripts");
        }

        /// <summary>
        /// Checks if a GameObject has important components that should be active.
        /// </summary>
        private static bool HasImportantComponents(GameObject go)
        {
            // Check for common important component types using reflection to avoid UI assembly dependency
            var components = go.GetComponents<Component>();
            foreach (var component in components)
            {
                if (component == null) continue;
                
                string typeName = component.GetType().Name;
                // Check for common important component types
                if (typeName == "MonoBehaviour" || typeName == "Collider" || typeName == "Rigidbody" ||
                    typeName == "Canvas" || typeName == "Image" || typeName == "Button" ||
                    typeName == "RectTransform" || typeName == "BoxCollider" || typeName == "SphereCollider")
                {
                    return true;
                }
            }
            return false;
        }
    }
}

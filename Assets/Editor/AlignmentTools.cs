using UnityEditor;
using UnityEngine;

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
    }
}

using UnityEngine;
using UnityEditor;

[CustomEditor(typeof(Joystick), true)]
[CanEditMultipleObjects]
public class JoystickEditor : Editor
{
    private SerializedProperty handleRange;
    private SerializedProperty deadZone;
    private SerializedProperty axisOptions;
    private SerializedProperty snapX;
    private SerializedProperty snapY;
    protected SerializedProperty background;
    private SerializedProperty handle;

    protected Vector2 center = new Vector2(0.5f, 0.5f);

    protected virtual void OnEnable()
    {
        if (target == null) return;

        handleRange = serializedObject.FindProperty("handleRange");
        deadZone = serializedObject.FindProperty("deadZone");
        axisOptions = serializedObject.FindProperty("axisOptions");
        snapX = serializedObject.FindProperty("snapX");
        snapY = serializedObject.FindProperty("snapY");
        background = serializedObject.FindProperty("background");
        handle = serializedObject.FindProperty("handle");

        // Add null checks to prevent errors if properties are not found
        if (handleRange == null || deadZone == null || axisOptions == null || snapX == null || snapY == null || background == null || handle == null)
        {
            Debug.LogError("JoystickEditor: Could not find one or more serialized properties. Please ensure the Joystick script has all the required fields.");
        }
    }

    public override void OnInspectorGUI()
    {
        if (target == null || handle == null) return;

        serializedObject.Update();

        // Store the old handle reference to check for changes
        var oldHandle = handle.objectReferenceValue;

        DrawValues();
        EditorGUILayout.Space();
        DrawComponents();

        serializedObject.ApplyModifiedProperties();

        // Check if the handle has been changed
        if (handle.objectReferenceValue != oldHandle)
        {
            UpdateHandleRect();
        }
    }

    protected virtual void DrawValues()
    {
        if (handleRange == null || deadZone == null || axisOptions == null || snapX == null || snapY == null) return;

        EditorGUILayout.PropertyField(handleRange, new GUIContent("Handle Range", "The distance the visual handle can move from the center of the joystick."));
        EditorGUILayout.PropertyField(deadZone, new GUIContent("Dead Zone", "The distance away from the center input has to be before registering."));
        EditorGUILayout.PropertyField(axisOptions, new GUIContent("Axis Options", "Which axes the joystick uses."));
        EditorGUILayout.PropertyField(snapX, new GUIContent("Snap X", "Snap the horizontal input to a whole value."));
        EditorGUILayout.PropertyField(snapY, new GUIContent("Snap Y", "Snap the vertical input to a whole value."));
    }

    protected virtual void DrawComponents()
    {
        if (background == null || handle == null) return;

        EditorGUILayout.ObjectField(background, new GUIContent("Background", "The background's RectTransform component."));
        EditorGUILayout.ObjectField(handle, new GUIContent("Handle", "The handle's RectTransform component."));
    }

    /// <summary>
    /// Updates the handle's RectTransform properties.
    /// This should be called when the handle is assigned or changed.
    /// </summary>
    private void UpdateHandleRect()
    {
        if (handle != null && handle.objectReferenceValue != null)
        {
            RectTransform handleRect = (RectTransform)handle.objectReferenceValue;
            handleRect.anchorMax = center;
            handleRect.anchorMin = center;
            handleRect.pivot = center;
            handleRect.anchoredPosition = Vector2.zero;
        }
    }
}
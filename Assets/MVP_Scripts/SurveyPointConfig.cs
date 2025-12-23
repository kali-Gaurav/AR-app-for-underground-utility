// In file: Assets/MVP_Scripts/SurveyPointConfig.cs
using UnityEngine;
using System;
using System.Collections.Generic;

// Defines a pair of points: one in the digital 3D model's local space,
// and one in the real world's UTM coordinate system.
[Serializable]
public struct SurveyPointPair
{
    [Tooltip("A name for this point, e.g., 'Building-Corner-1'.")]
    public string PointName;
    [Tooltip("The position of the survey point in the 3D model's local space.")]
    public Vector3 DigitalPoint;
    [Tooltip("The real-world UTM coordinates for the survey point.")]
    public Vector3 RealWorldUTM; // Using Vector3 for convenience: X=Easting, Y=Elevation, Z=Northing
}

[CreateAssetMenu(fileName = "SurveyPointConfig_MVP", menuName = "MVP_Config/Survey Point Config")]
public class SurveyPointConfig : ScriptableObject
{
    [Tooltip("The list of survey points used for alignment. We need exactly 3.")]
    public List<SurveyPointPair> SurveyPoints = new List<SurveyPointPair>(3);
}

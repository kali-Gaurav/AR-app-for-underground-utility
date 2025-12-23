// In file: Assets/MVP_Scripts/Alignment_Manager.cs
using UnityEngine;
using System.Collections.Generic;

public class Alignment_Manager : MonoBehaviour
{
    [Header("Configuration")]
    public SurveyPointConfig surveyConfig;

    [Header("Scene References")]
    [Tooltip("The parent GameObject of your 3D building model.")]
    public GameObject modelToAlign;

    private List<Vector3> _capturedRealPoints = new List<Vector3>();
    private GNSSData _lastReceivedData;
    private bool _hasNewData = false;

    // Simple state machine to track our progress.
    public enum AlignmentState { WaitingForPoint1, WaitingForPoint2, WaitingForPoint3, Aligned }
    public AlignmentState CurrentState { get; private set; } = AlignmentState.WaitingForPoint1;

    private void OnEnable()
    {
        FLX100_Manager.OnGNSSDataReceived += HandleGNSSData;
    }

    private void OnDisable()
    {
        FLX100_Manager.OnGNSSDataReceived -= HandleGNSSData;
    }

    private void HandleGNSSData(GNSSData data)
    {
        _lastReceivedData = data;
        _hasNewData = true;
    }

    // This method will be called by the UI_Manager's button.
    public string CapturePoint()
    {
        if (!_hasNewData || !_lastReceivedData.IsValid)
        {
            return "No valid GNSS data received yet!";
        }
        if (CurrentState > AlignmentState.WaitingForPoint3)
        {
            return "Already aligned!";
        }

        Vector3 capturedPoint = new Vector3(
            (float)_lastReceivedData.Easting,
            (float)_lastReceivedData.Elevation,
            (float)_lastReceivedData.Northing
        );
        _capturedRealPoints.Add(capturedPoint);
        _hasNewData = false;
        
        string message = $"Captured Point {(int)CurrentState + 1}: {capturedPoint.ToString("F3")}";
        CurrentState++;

        if (CurrentState == AlignmentState.Aligned)
        {
            PerformAlignment();
            message += "\nAlignment Complete!";
        }
        
        return message;
    }

    private void PerformAlignment()
    {
        if (_capturedRealPoints.Count != 3 || surveyConfig.SurveyPoints.Count != 3)
        {
            Debug.LogError("Alignment requires exactly 3 survey points and 3 captured points!");
            return;
        }

        // Get the points from our configuration asset.
        Vector3 d1 = surveyConfig.SurveyPoints[0].DigitalPoint;
        Vector3 d2 = surveyConfig.SurveyPoints[1].DigitalPoint;
        Vector3 d3 = surveyConfig.SurveyPoints[2].DigitalPoint;

        // The real-world points we just captured.
        Vector3 r1 = _capturedRealPoints[0];
        Vector3 r2 = _capturedRealPoints[1];
        Vector3 r3 = _capturedRealPoints[2];

        // --- Core Alignment Math ---
        // Create a transformation matrix from the digital points and one from the real-world points.
        // The transformation that rotates the digital basis to the real basis is what we need.
        
        // 1. Create basis matrices for both systems
        Matrix4x4 digitalBasis = CreateBasis(d1, d2, d3);
        Matrix4x4 realWorldBasis = CreateBasis(r1, r2, r3);

        // 2. The transformation matrix is realBasis * inverse(digitalBasis)
        Matrix4x4 transformationMatrix = realWorldBasis * digitalBasis.inverse;

        // 3. Apply this transformation to our model's parent GameObject
        Vector3 position = transformationMatrix.GetColumn(3);
        Quaternion rotation = transformationMatrix.rotation;

        modelToAlign.transform.position = position;
        modelToAlign.transform.rotation = rotation;
        
        Debug.Log("[Alignment_MVP] Model aligned!");
    }

    // Helper function to create a coordinate system from 3 points.
    private Matrix4x4 CreateBasis(Vector3 p1, Vector3 p2, Vector3 p3)
    {
        Vector3 forward = (p2 - p1).normalized;
        Vector3 up = Vector3.Cross(forward, (p3 - p1).normalized).normalized;
        Vector3 right = Vector3.Cross(up, forward); // Ensure it's orthonormal

        Matrix4x4 basis = Matrix4x4.identity;
        basis.SetColumn(0, right);
        basis.SetColumn(1, up);
        basis.SetColumn(2, forward);
        basis.SetColumn(3, new Vector4(p1.x, p1.y, p1.z, 1));
        return basis;
    }
}

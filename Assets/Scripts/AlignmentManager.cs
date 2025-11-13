using System.Collections.Generic;
using UnityEngine;
using System.Linq;
using CoordinateConversion; // Add this to use the converter

public class AlignmentManager : MonoBehaviour
{
    public static AlignmentManager Instance { get; private set; }

    [Header("References")]
    [Tooltip("The parent object of your building model that will be moved/rotated.")]
    public Transform modelParent;

    [Tooltip("Drag your 3 ControlPoint GameObjects here.")]
    public List<ControlPoint> controlPoints;

    [Header("Verification")]
    [Tooltip("A parent object for the verification cubes. If null, one will be created.")]
    public Transform verificationCubesParent;

    [Header("UTM Settings (if used)")]
    [Tooltip("The single UTM Zone for the entire project (e.g., 43).")]
    public int projectUtmZone;

    [Tooltip("Check if the project location is in the Northern Hemisphere.")]
    public bool projectIsNorthHemisphere;


    [Header("Settings")]
    [Tooltip("Check this if your model is not 1:1 scale (e.g. drawn in mm instead of meters).")]
    public bool solveScale = false;

    [Header("Debug")]
    [SerializeField] private Vector3 calculatedPosition;
    [SerializeField] private Vector3 calculatedRotation;
    [Tooltip("The average error (in meters) of the last successful alignment calculation.")]
    [ReadOnly]
    public float lastAlignmentError = -1f;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
        }
        else
        {
            Instance = this;
        }
    }

    // Constants for GPS to Meters conversion
    private const double EarthRadius = 6378137.0; // In meters

    /// <summary>
    /// Call this via a UI Button or Context Menu to perform the alignment
    /// </summary>
    [ContextMenu("Align Model")]
    public bool AlignModel()
    {
        // Find points that have valid, non-zero real-world coordinates.
        // A point is valid if it's Lat/Lon OR if it's UTM.
        var validPoints = controlPoints.Where(cp => 
            (cp.inputSystem == ControlPoint.CoordinateSystem.LatitudeLongitude && cp.RealWorldPose.Latitude != 0) ||
            (cp.inputSystem == ControlPoint.CoordinateSystem.UTM && cp.SurveyPose.Easting != 0)).ToList();

        if (validPoints.Count < 3)
        {
            Debug.LogError($"Alignment failed: Requires at least 3 valid control points with real-world coordinates. Found only {validPoints.Count}.");
            return false;
        }

        // 1. Prepare the Lists
        List<Vector3> modelVectors = new List<Vector3>(); // Where points are NOW (Local)
        List<Vector3> worldVectors = new List<Vector3>(); // Where points SHOULD BE (Real World)

        // 2. Use the first valid point as the reference origin for the accurate GPS-to-meters conversion.
        var originPoint = validPoints[0];
        if (originPoint.inputSystem == ControlPoint.CoordinateSystem.UTM)
        {
            AssetManager.GeoReferenceManager.Instance.SetReferenceUTM(originPoint.SurveyPose.Easting, originPoint.SurveyPose.Northing, originPoint.SurveyPose.Height);
        }
        else
        {
            AssetManager.GeoReferenceManager.Instance.SetReference(originPoint.RealWorldPose.Latitude, originPoint.RealWorldPose.Longitude, originPoint.RealWorldPose.Altitude);
        }

        foreach (var cp in validPoints)
        {
            // A. Get the control point's world position and convert it to the
            //    local coordinate space of the model parent.
            Vector3 localPos = modelParent.InverseTransformPoint(cp.transform.position);
            modelVectors.Add(localPos);

            // B. Convert Real-World coordinates (either Lat/Lon or UTM) to local Cartesian Meters (ENU) relative to the origin.
            Vector3d enu;
            if (originPoint.inputSystem == ControlPoint.CoordinateSystem.UTM)
            {
                // The reference is UTM, so all points must be converted to ENU relative to that UTM origin.
                if (cp.inputSystem == ControlPoint.CoordinateSystem.UTM)
                {
                    enu = AssetManager.GeoReferenceManager.Instance.UtmToEnu(cp.SurveyPose.Easting, cp.SurveyPose.Northing, cp.SurveyPose.Height);
                }
                else // The point is Lat/Lon, but the origin is UTM. We must convert it.
                {
                    var (lat, lon) = UTMConverter.ToLatLon(originPoint.SurveyPose.Easting, originPoint.SurveyPose.Northing, projectUtmZone, projectIsNorthHemisphere);
                    AssetManager.GeoReferenceManager.Instance.SetReference(lat, lon, originPoint.SurveyPose.Height);
                    enu = AssetManager.GeoReferenceManager.Instance.Wgs84ToEnu(cp.RealWorldPose.Latitude, cp.RealWorldPose.Longitude, cp.RealWorldPose.Altitude);
                }
            }
            else // The reference is Lat/Lon
            {
                if (cp.inputSystem == ControlPoint.CoordinateSystem.LatitudeLongitude)
                {
                    enu = AssetManager.GeoReferenceManager.Instance.Wgs84ToEnu(cp.RealWorldPose.Latitude, cp.RealWorldPose.Longitude, cp.RealWorldPose.Altitude);
                }
                else // The point is UTM, but the origin is Lat/Lon. We must convert it.
                {
                    var (lat, lon) = UTMConverter.ToLatLon(cp.SurveyPose.Easting, cp.SurveyPose.Northing, projectUtmZone, projectIsNorthHemisphere);
                    enu = AssetManager.GeoReferenceManager.Instance.Wgs84ToEnu(lat, lon, cp.SurveyPose.Height);
                }
            }

            Vector3 worldPos = new Vector3((float)enu.x, (float)enu.z, (float)enu.y); // Convert ENU (East, North, Up) to Unity's coordinate system (X, Y, Z) -> (East, Up, North)
            worldVectors.Add(worldPos);
        }

        // 3. Run Kabsch Algorithm
        Matrix4x4 resultMatrix = KabschSolver.SolveKabsch(modelVectors, worldVectors, solveScale);

        // 4. Apply the result to the Model Parent
        ApplyMatrixToTransform(modelParent, resultMatrix);

        // 5. (Calibration) Calculate and store the residual error
        float totalError = 0f;
        for (int i = 0; i < modelVectors.Count; i++)
        {
            // Transform the original model point to its new aligned world position
            Vector3 transformedPoint = resultMatrix.MultiplyPoint3x4(modelVectors[i]);
            // Compare it to the target real-world position
            totalError += Vector3.Distance(transformedPoint, worldVectors[i]);
        }
        lastAlignmentError = totalError / modelVectors.Count;

        Debug.Log($"Alignment Successful! Average residual error: {lastAlignmentError:F4} meters.");

        // 6. Create visual verification cubes at the target world positions.
        CreateVerificationCubes(worldVectors);

        Debug.Log("Alignment Successful!");
        return true;
    }

    private void ApplyMatrixToTransform(Transform t, Matrix4x4 m)
    {
        // Extract position
        Vector3 position = m.GetColumn(3);
        
        // Extract rotation
        Quaternion rotation = m.rotation;
        
        // Extract scale
        Vector3 scale = m.lossyScale;

        // Apply
        t.position = position;
        t.rotation = rotation;
        if(solveScale) t.localScale = scale;

        calculatedPosition = position;
        calculatedRotation = rotation.eulerAngles;
    }

    /// <summary>
    /// Creates simple cube GameObjects at the target world-space locations for visual verification.
    /// </summary>
    /// <param name="worldPositions">The list of target positions in Unity world space.</param>
    private void CreateVerificationCubes(List<Vector3> worldPositions)
    {
        // Find or create a parent for the cubes to keep the hierarchy clean.
        if (verificationCubesParent == null)
        {
            GameObject parentObj = new GameObject("VerificationCubes");
            verificationCubesParent = parentObj.transform;
        }

        // Clear any old verification cubes.
        foreach (Transform child in verificationCubesParent)
        {
            Destroy(child.gameObject);
        }

        // Create a semi-transparent material for the cubes.
        Material verificationMaterial = new Material(Shader.Find("Standard"));
        verificationMaterial.SetOverrideTag("RenderType", "Transparent");
        verificationMaterial.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        verificationMaterial.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        verificationMaterial.SetInt("_ZWrite", 0);
        verificationMaterial.DisableKeyword("_ALPHATEST_ON");
        verificationMaterial.EnableKeyword("_ALPHABLEND_ON");
        verificationMaterial.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        verificationMaterial.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        verificationMaterial.color = new Color(1.0f, 0.0f, 0.0f, 0.5f); // Semi-transparent red

        for (int i = 0; i < worldPositions.Count; i++)
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = $"Verification_Point_{i + 1}";
            cube.transform.position = worldPositions[i]; // The cube's center will be at the target coordinate.
            cube.transform.localScale = Vector3.one * 0.35f; // Make cubes slightly larger than the spheres.
            cube.transform.SetParent(verificationCubesParent);
            cube.GetComponent<Renderer>().material = verificationMaterial;
        }
    }
}
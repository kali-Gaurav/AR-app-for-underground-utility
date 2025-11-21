using UnityEngine;
using UnityEditor;
using NUnit.Framework;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.TestTools;
using GeospatialTesting;
using UnityEngine.UI;
using TMPro;
using UnityEngine.XR.ARFoundation;
using Google.XR.ARCoreExtensions;

// --- Mock Components ---
public class MockARAnchorManager : MonoBehaviour, IAnchorManager
{
    public List<ARGeospatialAnchor> anchors = new List<ARGeospatialAnchor>();
    public List<GameObject> anchorGameObjects = new List<GameObject>();

    public ARGeospatialAnchor AddAnchor(double latitude, double longitude, double altitude, Quaternion rotation)
    {
        var go = new GameObject($"MockAnchor_{latitude}_{longitude}");
        // Use a simple conversion for test purposes
        go.transform.position = new Vector3((float)longitude, (float)altitude, (float)latitude);
        var anchor = go.AddComponent<ARGeospatialAnchor>();
        anchorGameObjects.Add(go);
        anchors.Add(anchor);
        return anchor;
    }
}

[TestFixture]
public class GeospatialAdvancedTest
{
    // --- Mocks and Setup ---
    private AlignController alignController;
    private MockARAnchorManager mockAnchorManager;
    private GameObject modelToAlign;
    private TextMeshProUGUI statusText;
    private List<GameObject> _testGameObjects = new List<GameObject>();

    [SetUp]
    public void Setup()
    {
        // --- GameObjects ---
        var alignControllerGo = new GameObject("AlignController");
        _testGameObjects.Add(alignControllerGo);
        alignController = alignControllerGo.AddComponent<AlignController>();

        var anchorManagerGo = new GameObject("AnchorManager");
        _testGameObjects.Add(anchorManagerGo);
        mockAnchorManager = anchorManagerGo.AddComponent<MockARAnchorManager>();

        modelToAlign = new GameObject("ModelToAlign");
        _testGameObjects.Add(modelToAlign);

        // --- UI Mocks ---
        var statusTextGo = new GameObject("StatusText");
        _testGameObjects.Add(statusTextGo);
        statusText = statusTextGo.AddComponent<TextMeshProUGUI>();
        
        // --- AlignController Setup ---
        alignController.anchorManagerProvider = anchorManagerGo;
        alignController.SendMessage("Awake"); 
        alignController.modelToAlign = modelToAlign.transform;
        alignController.statusText = statusText;
        var alignButtonGo = new GameObject("AlignButton");
        _testGameObjects.Add(alignButtonGo);
        alignController.alignButton = alignButtonGo.AddComponent<Button>();
    }

    [TearDown]
    public void Teardown()
    {
        foreach (var go in _testGameObjects)
        {
            if (go != null) Object.DestroyImmediate(go);
        }
        _testGameObjects.Clear();
    }

    // --- Tests ---

    [Test]
    public void Test_AbsoluteOrientation_CalculatesCorrectly()
    {
        var modelPoints = new List<Vector3> { new Vector3(0, 0, 0), new Vector3(1, 0, 0), new Vector3(0, 1, 0) };
        float scale = 10.0f;
        Quaternion rotation = Quaternion.Euler(0, 90, 0);
        Vector3 translation = new Vector3(5, 10, 15);
        var worldPoints = modelPoints.Select(p => (rotation * (p * scale)) + translation).ToList();

        var (calcScale, calcRotation, calcTranslation) = AlignController.FindAbsoluteOrientation(modelPoints, worldPoints);
        
        Assert.AreEqual(scale, calcScale, 1e-5f, "Scale was not calculated correctly.");
        Assert.AreEqual(0, Quaternion.Angle(rotation, calcRotation), 1e-5f, "Rotation was not calculated correctly.");
        Assert.AreEqual(0, Vector3.Distance(translation, calcTranslation), 1e-5f, "Translation was not calculated correctly.");
    }
    
    [Test]
    public void Test_AbsoluteOrientation_FailsWithCollinearPoints()
    {
        var modelPoints = new List<Vector3> { new Vector3(0, 0, 0), new Vector3(1, 0, 0), new Vector3(2, 0, 0) };
        var worldPoints = new List<Vector3> { new Vector3(10, 20, 30), new Vector3(12, 20, 30), new Vector3(14, 20, 30) };
        
        var (scale, _, _) = AlignController.FindAbsoluteOrientation(modelPoints, worldPoints);
        Assert.AreEqual(0, scale, "Method should return a scale of 0 to indicate failure for collinear points.");
    }
    
    [UnityTest]
    public IEnumerator Test_AlignController_FullProcess()
    {
        // 1. Configure
        alignController.modelSurveyPoints = new List<Transform>
        {
            new GameObject("ModelP1") { transform = { parent = modelToAlign.transform, localPosition = new Vector3(0, 0, 1) } }.transform,
            new GameObject("ModelP2") { transform = { parent = modelToAlign.transform, localPosition = new Vector3(1, 0, 0) } }.transform,
            new GameObject("ModelP3") { transform = { parent = modelToAlign.transform, localPosition = new Vector3(-1, 0, 0) } }.transform
        };
        alignController.realWorldSurveyPoints = new List<SurveyPoint>
        {
            new SurveyPoint { name = "RealP1", latitude = 10, longitude = 10, altitude = 0 },
            new SurveyPoint { name = "RealP2", latitude = 20, longitude = 10, altitude = 0 },
            new SurveyPoint { name = "RealP3", latitude = 10, longitude = 20, altitude = 0 }
        };
        alignController.SendMessage("Start");
        
        // 2. Execute
        alignController.OnAlignButtonPressed();
        yield return null; 
        
        // 3. Assert
        Assert.AreEqual(3, mockAnchorManager.anchors.Count, "Should have created 3 anchors.");
        StringAssert.Contains("Model alignment complete", statusText.text);
        Assert.Greater(modelToAlign.transform.localScale.x, 1.0f, "Scale should have been calculated.");
    }
}

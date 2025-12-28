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

        var statusTextGo = new GameObject("StatusText");
        _testGameObjects.Add(statusTextGo);
        statusText = statusTextGo.AddComponent<TextMeshProUGUI>();
        
        var arSessionOriginGo = new GameObject("ARSessionOrigin");
        _testGameObjects.Add(arSessionOriginGo);
        var arSessionOrigin = arSessionOriginGo.AddComponent<Unity.XR.CoreUtils.XROrigin>();

        var arInputManagerGo = new GameObject("ARInputManager");
        _testGameObjects.Add(arInputManagerGo);
        var arInputManager = arInputManagerGo.AddComponent<ARInputManager>();

        var arEarthManagerGo = new GameObject("AREarthManager");
        _testGameObjects.Add(arEarthManagerGo);
        var arEarthManager = arEarthManagerGo.AddComponent<AREarthManager>();

        var configService = new GeospatialTesting.Configuration.ConfigurationService();

        var gnssManagerGo = new GameObject("GNSSManager");
        _testGameObjects.Add(gnssManagerGo);
        var gnssManager = gnssManagerGo.AddComponent<GeospatialTesting.Geospatial.MockGNSSManager>();

        var flx100DeviceGo = new GameObject("FLX100Device");
        _testGameObjects.Add(flx100DeviceGo);
        var flx100Device = flx100DeviceGo.AddComponent<GeospatialTesting.Devices.MockFLX100Device>();

        alignController.Construct(mockAnchorManager, arSessionOrigin, arInputManager, arEarthManager, configService, gnssManager, flx100Device);
        alignController.modelToAlign = modelToAlign.transform;
        alignController.SendMessage("Awake"); 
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
        var surveyPoints = new List<SurveyPoint>();

        AlignController.FindAbsoluteOrientation(modelPoints, worldPoints, surveyPoints, out float calcScale, out Quaternion calcRotation, out Vector3 calcTranslation);
        
        Assert.AreEqual(scale, calcScale, 1e-5f, "Scale was not calculated correctly.");
        Assert.AreEqual(0, Quaternion.Angle(rotation, calcRotation), 1e-5f, "Rotation was not calculated correctly.");
        Assert.AreEqual(0, Vector3.Distance(translation, calcTranslation), 1e-5f, "Translation was not calculated correctly.");
    }
    
    [Test]
    public void Test_AbsoluteOrientation_FailsWithCollinearPoints()
    {
        var modelPoints = new List<Vector3> { new Vector3(0, 0, 0), new Vector3(1, 0, 0), new Vector3(2, 0, 0) };
        var worldPoints = new List<Vector3> { new Vector3(10, 20, 30), new Vector3(12, 20, 30), new Vector3(14, 20, 30) };
        var surveyPoints = new List<SurveyPoint>();
        
        AlignController.FindAbsoluteOrientation(modelPoints, worldPoints, surveyPoints, out float scale, out var _, out var _);
        Assert.AreEqual(0, scale, "Method should return a scale of 0 to indicate failure for collinear points.");
    }
    
    [UnityTest]
    public IEnumerator Test_AlignController_FullProcess_UsesFallbackPoints()
    {
        // 1. Configure
        // Create model survey point GameObjects with names matching the fallback list
        var sp1 = new GameObject("SurveyPoint01");
        sp1.transform.parent = modelToAlign.transform;
        sp1.transform.localPosition = new Vector3(1, 0, 0);
        _testGameObjects.Add(sp1);

        var sp2 = new GameObject("SurveyPoint02");
        sp2.transform.parent = modelToAlign.transform;
        sp2.transform.localPosition = new Vector3(0, 1, 0);
        _testGameObjects.Add(sp2);

        var sp3 = new GameObject("SurveyPoint03");
        sp3.transform.parent = modelToAlign.transform;
        sp3.transform.localPosition = new Vector3(0, 0, 1);
        _testGameObjects.Add(sp3);
        
        // 2. Execute
        alignController.SendMessage("Start");
        
        // 3. Assert
        Assert.AreEqual(3, alignController.modelSurveyPoints.Count, "Should have found 3 fallback model points.");
        Assert.AreEqual(3, alignController.realWorldSurveyPoints.Count, "Should have created 3 real-world survey points from fallback data.");
        Assert.IsTrue(alignController.modelSurveyPoints.Any(t => t.name == "SurveyPoint01"));
        Assert.IsTrue(alignController.modelSurveyPoints.Any(t => t.name == "SurveyPoint02"));
        Assert.IsTrue(alignController.modelSurveyPoints.Any(t => t.name == "SurveyPoint03"));

        // Also test the alignment button press
        alignController.OnAlignButtonPressed();
        yield return null; 

        Assert.AreEqual(3, mockAnchorManager.anchors.Count, "Should have created 3 anchors after alignment.");

    }
}
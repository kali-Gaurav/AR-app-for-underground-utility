using UnityEngine;
using UnityEditor;
using NUnit.Framework;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.TestTools;
using GeospatialTesting;
using UnityEngine.UI;
using TMPro;
using UnityEngine.XR.ARFoundation;
using Google.XR.ARCoreExtensions;

// --- Mock Components ---

public class MockARGeospatialAnchor : MonoBehaviour
{
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public double Altitude { get; set; }
}

public class MockARAnchorManager : MonoBehaviour
{
    public List<ARGeospatialAnchor> anchors = new List<ARGeospatialAnchor>();

    public ARGeospatialAnchor AddAnchor(double latitude, double longitude, double altitude, Quaternion rotation)
    {
        var go = new GameObject($"MockAnchor_{latitude}_{longitude}");
        // A simplified mapping of Lat/Lon to Unity's coordinate system for testing
        go.transform.position = new Vector3((float)(longitude * 1000), (float)altitude, (float)(latitude * 1000));
        var anchor = go.AddComponent<ARGeospatialAnchor>();
        go.AddComponent<MockARGeospatialAnchor>();
        anchors.Add(anchor);
        return anchor;
    }
}

[TestFixture]
public class GeospatialAdvancedTest
{
    // --- Mocks and Setup ---
    private GeospatialTestManager testManager;
    private AlignController alignController;
    private GeospatialUIManager uiManager;
    private LiveDataStreamer liveDataStreamer;
    private DroneController droneController;
    private MockARAnchorManager mockAnchorManager;
    private GameObject modelToAlign;
    private TextMeshProUGUI statusText, guideText, coordinateText;
    private List<GameObject> _testGameObjects = new List<GameObject>();

    [SetUp]
    public void Setup()
    {
        // --- GameObjects ---
        var testManagerGo = new GameObject("TestManager");
        _testGameObjects.Add(testManagerGo);
        testManager = testManagerGo.AddComponent<GeospatialTestManager>();

        var alignControllerGo = new GameObject("AlignController");
        _testGameObjects.Add(alignControllerGo);
        alignController = alignControllerGo.AddComponent<AlignController>();

        var uiManagerGo = new GameObject("UIManager");
        _testGameObjects.Add(uiManagerGo);
        uiManager = uiManagerGo.AddComponent<GeospatialUIManager>();
        // Instance is set in Awake, no need to assign manually

        var liveDataStreamerGo = new GameObject("LiveDataStreamer");
        _testGameObjects.Add(liveDataStreamerGo);
        liveDataStreamer = liveDataStreamerGo.AddComponent<LiveDataStreamer>();

        var droneControllerGo = new GameObject("DroneController");
        _testGameObjects.Add(droneControllerGo);
        droneController = droneControllerGo.AddComponent<DroneController>();

        var anchorManagerGo = new GameObject("AnchorManager");
        _testGameObjects.Add(anchorManagerGo);
        mockAnchorManager = anchorManagerGo.AddComponent<MockARAnchorManager>();

        modelToAlign = new GameObject("ModelToAlign");
        _testGameObjects.Add(modelToAlign);

        // --- UI Mocks ---
        var statusTextGo = new GameObject("StatusText");
        _testGameObjects.Add(statusTextGo);
        statusText = statusTextGo.AddComponent<TextMeshProUGUI>();

        var guideTextGo = new GameObject("GuideText");
        _testGameObjects.Add(guideTextGo);
        guideText = guideTextGo.AddComponent<TextMeshProUGUI>();

        var coordinateTextGo = new GameObject("CoordinateText");
        _testGameObjects.Add(coordinateTextGo);
        coordinateText = coordinateTextGo.AddComponent<TextMeshProUGUI>();

        uiManager.GetType().GetField("statusText", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(uiManager, statusText);
        uiManager.GetType().GetField("guideText", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(uiManager, guideText);
        uiManager.GetType().GetField("coordinateText", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(uiManager, coordinateText);

        // --- AlignController Setup ---
        // Use reflection to set the private field since MockARAnchorManager is not a subclass of ARAnchorManager
        alignController.GetType().GetField("anchorManager", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance).SetValue(alignController, mockAnchorManager);
        alignController.modelToAlign = modelToAlign.transform;
        alignController.droneController = droneController;
        alignController.liveDataStreamer = liveDataStreamer;
        var alignButtonGo = new GameObject("AlignButton");
        _testGameObjects.Add(alignButtonGo);
        alignController.alignButton = alignButtonGo.AddComponent<Button>();
        alignController.statusText = statusText;
        var goBackButtonGo = new GameObject("GoBackButton");
        _testGameObjects.Add(goBackButtonGo);
        alignController.goBackButton = goBackButtonGo.AddComponent<Button>();

        // --- TestManager Setup ---
        var modelToPlaceGo = new GameObject("ModelToPlace");
        _testGameObjects.Add(modelToPlaceGo);
        testManager.availableModels = new List<ModelConfiguration>
        {
            new ModelConfiguration { modelName = "Test Model", modelPrefab = modelToPlaceGo }
        };
        var raycastManagerGo = new GameObject("RaycastManager");
        _testGameObjects.Add(raycastManagerGo);
        testManager.arRaycastManager = raycastManagerGo.AddComponent<ARRaycastManager>();
        var arCameraGo = new GameObject("ARCamera");
        _testGameObjects.Add(arCameraGo);
        testManager.arCamera = arCameraGo.AddComponent<Camera>();
        testManager.alignButton = alignController.alignButton;
        var joystickGo = new GameObject("Joystick");
        _testGameObjects.Add(joystickGo);
        testManager.joystickControls = joystickGo;
        var infoTextGo = new GameObject("InfoText");
        _testGameObjects.Add(infoTextGo);
        testManager.infoText = infoTextGo.AddComponent<TextMeshProUGUI>();
    }

    [TearDown]
    public void Teardown()
    {
        foreach (var go in _testGameObjects)
        {
            Object.DestroyImmediate(go);
        }
        _testGameObjects.Clear();
    }

    // --- Tests ---

    [Test]
    public void Test_CoordinateConverter_UTMtoWGS84()
    {
        // Test case for a known UTM to WGS84 conversion
        // Using a sample from New York City, UTM Zone 18T
        double easting = 583123;
        double northing = 4506724;
        int zone = 18;
        bool isNorthernHemisphere = true;

        var (lat, lon) = CoordinateConverter.ConvertUtmToWgs84(easting, northing, zone, isNorthernHemisphere);

        // Assert with a tolerance
        Assert.AreEqual(40.7143, lat, 0.001);
        Assert.AreEqual(-74.0060, lon, 0.001);
    }

    [UnityTest]
    public IEnumerator Test_AlignController_FullProcessWithLiveCorrection()
    {
        // --- 1. Configure Survey Points ---
        alignController.modelSurveyPoints = new List<Transform>
        {
            new GameObject("ModelP1") { transform = { parent = modelToAlign.transform } }.transform,
            new GameObject("ModelP2") { transform = { parent = modelToAlign.transform } }.transform,
            new GameObject("ModelP3") { transform = { parent = modelToAlign.transform } }.transform
        };
        alignController.modelSurveyPoints[0].localPosition = new Vector3(0, 0, 1);
        alignController.modelSurveyPoints[1].localPosition = new Vector3(1, 0, 0);
        alignController.modelSurveyPoints[2].localPosition = new Vector3(-1, 0, 0);

        alignController.realWorldSurveyPoints = new List<SurveyPoint>
        {
            new SurveyPoint { name = "RealP1", latitude = 40.7128, longitude = -74.0060, altitude = 10 },
            new SurveyPoint { name = "RealP2", latitude = 40.7138, longitude = -74.0050, altitude = 10 },
            new SurveyPoint { name = "RealP3", latitude = 40.7118, longitude = -74.0070, altitude = 10 }
        };

        // --- 2. Simulate Button Press and Initial Alignment ---
        alignController.alignButton.onClick.Invoke();
        yield return null;

        // Verify UI updates for "FLX100" and anchor placement
        Assert.AreEqual("Configuring FLX100 system for high accuracy signals...", statusText.text);
        yield return new WaitForSeconds(1);
        Assert.AreEqual("Processing survey coordinates...", statusText.text);
        yield return new WaitForSeconds(1);
        Assert.AreEqual("Starting alignment... Placing 3 geospatial anchors.", statusText.text);
        yield return null; // Let the alignment happen
        Assert.AreEqual(3, mockAnchorManager.anchors.Count);
        Assert.AreEqual("Alignment complete! Model is now placed with live correction active.", statusText.text);

        // Store the initial aligned position
        Vector3 initialAlignedPosition = modelToAlign.transform.position;
        Assert.AreNotEqual(Vector3.zero, initialAlignedPosition);

        // --- 3. Simulate Live Data Stream for Correction ---
        alignController.enableLiveCorrection = true;
        alignController.realignmentThreshold = 0.01f; // Lower threshold for testing
        liveDataStreamer.SendMessage("SetHighAccuracyStatus", true); // Force high accuracy

        // Simulate a new coordinate arriving from the live stream
        var liveUpdate = new LiveCoordinateData
        {
            easting = 583123, // Slightly different from the original survey point
            northing = 4506724,
            height = 10.5,
            utmZone = 18,
            isNorthernHemisphere = true,
            horizontalAccuracy = 0.01f,
            verticalAccuracy = 0.02f,
            timestamp = 1234567890
        };
        liveDataStreamer.SendMessage("ReceiveData", JsonUtility.ToJson(liveUpdate));
        yield return new WaitForSeconds(alignController.correctionUpdateInterval + 0.1f); // Wait for the correction to process

        // --- 4. Verify Output ---
        // Check that the model has moved from its initial aligned position
        Vector3 correctedPosition = modelToAlign.transform.position;
        Assert.AreNotEqual(initialAlignedPosition, correctedPosition);

        // Check the UI for the correction message
        StringAssert.Contains("Applied live correction", statusText.text);
    }

    [UnityTest]
    public IEnumerator Test_GeospatialTestManager_FullWorkflow()
    {
        // --- 1. Initial State ---
        testManager.SendMessage("Start");
        yield return null;
        Assert.IsFalse(alignController.enabled);
        Assert.IsFalse(droneController.enabled);
        Assert.AreEqual("Testing Mode: Tap to place model.", testManager.infoText.text);

        // --- 2. Simulate Model Placement ---
        // This part is hard to test without a mock ARRaycastManager, but we can call the method directly
        testManager.SendMessage("PlaceModelOnSurface", new Vector2(100, 100));
        yield return null;
        // Assertions would go here if we had a mock ARRaycastManager

        // --- 3. Switch to Alignment Mode ---
        testManager.alignButton.onClick.Invoke();
        yield return null;
        Assert.IsTrue(alignController.enabled);
        Assert.AreEqual("Alignment Mode: Align the model.", testManager.infoText.text);
    }
}
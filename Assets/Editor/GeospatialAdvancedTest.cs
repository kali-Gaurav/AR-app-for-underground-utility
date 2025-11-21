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

public class MockARGeospatialAnchor : MonoBehaviour
{
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public double Altitude { get; set; }
}

public class MockARAnchorManager : MonoBehaviour, IAnchorManager
{
    public List<ARGeospatialAnchor> anchors = new List<ARGeospatialAnchor>();
    public List<GameObject> anchorGameObjects = new List<GameObject>();

    public ARGeospatialAnchor AddAnchor(double latitude, double longitude, double altitude, Quaternion rotation)
    {
        var go = new GameObject($"MockAnchor_{latitude}_{longitude}");
        go.transform.position = new Vector3((float)(longitude * 100), (float)altitude, (float)(latitude * 100));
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
    private GeospatialTestManager testManager;
    private AlignController alignController;
    private GeospatialUIManager uiManager;
    private MockARAnchorManager mockAnchorManager;
    private GameObject modelToAlign;
    private TextMeshProUGUI statusText;
    private TextMeshProUGUI objectInfoText;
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
        
        var anchorManagerGo = new GameObject("AnchorManager");
        _testGameObjects.Add(anchorManagerGo);
        mockAnchorManager = anchorManagerGo.AddComponent<MockARAnchorManager>();

        modelToAlign = new GameObject("ModelToAlign");
        _testGameObjects.Add(modelToAlign);

        // --- UI Mocks ---
        var statusTextGo = new GameObject("StatusText");
        _testGameObjects.Add(statusTextGo);
        statusText = statusTextGo.AddComponent<TextMeshProUGUI>();

        var objectInfoTextGo = new GameObject("ObjectInfoText");
        _testGameObjects.Add(objectInfoTextGo);
        objectInfoText = objectInfoTextGo.AddComponent<TextMeshProUGUI>();
        
        // Use reflection to set the private fields on the UIManager
        typeof(GeospatialUIManager).GetField("statusText", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(uiManager, statusText);
        typeof(GeospatialUIManager).GetField("objectInfoText", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(uiManager, objectInfoText);

        // --- AlignController Setup (with correct mocking via interface) ---
        alignController.anchorManagerProvider = anchorManagerGo; // Provide the GameObject with the mock script
        alignController.SendMessage("Awake"); // Manually call Awake to initialize the _anchorManager field
        alignController.modelToAlign = modelToAlign.transform;
        alignController.statusText = statusText;
        var alignButtonGo = new GameObject("AlignButton");
        _testGameObjects.Add(alignButtonGo);
        alignController.alignButton = alignButtonGo.AddComponent<Button>();

        // --- TestManager Setup ---
        var arCameraGo = new GameObject("ARCamera");
        _testGameObjects.Add(arCameraGo);
        testManager.arCamera = arCameraGo.AddComponent<Camera>();
        var dropdownGo = new GameObject("Dropdown");
        _testGameObjects.Add(dropdownGo);
        var sliderGo = new GameObject("Slider");
        _testGameObjects.Add(sliderGo);
        testManager.modelSelectionDropdown = dropdownGo.AddComponent<TMP_Dropdown>();
        testManager.scaleSlider = sliderGo.AddComponent<Slider>();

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
    public void Test_AbsoluteOrientation_ScaleRotationTranslation()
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
    public void Test_AbsoluteOrientation_HandlesCollinearPoints()
    {
        var modelPoints = new List<Vector3> { new Vector3(0, 0, 0), new Vector3(1, 0, 0), new Vector3(2, 0, 0) };
        var worldPoints = new List<Vector3> { new Vector3(10, 20, 30), new Vector3(12, 20, 30), new Vector3(14, 20, 30) };
        
        var (scale, _, _) = AlignController.FindAbsoluteOrientation(modelPoints, worldPoints);
        Assert.AreEqual(0, scale, "Method should return a scale of 0 to indicate failure for collinear points.");
    }

    [UnityTest]
    public IEnumerator Test_BimInteraction_FullWorkflow()
    {
        var bimManagerGo = new GameObject("BimDataManager");
        _testGameObjects.Add(bimManagerGo);
        var bimDataManager = bimManagerGo.AddComponent<BimDataManager>();
        
        var interactionManagerGo = new GameObject("ObjectInteractionManager");
        _testGameObjects.Add(interactionManagerGo);
        var interactionManager = interactionManagerGo.AddComponent<ObjectInteractionManager>();
        interactionManager.arCamera = testManager.arCamera;

        var bimDict = new Dictionary<string, BimData>();
        var testData = new BimData { ComponentName = "Pipe_Test.001", Category = "Pipes", Type = "TestPipe" };
        bimDict.Add("Pipe_Test.001", testData);
        typeof(BimDataManager).GetField("_bimDataDictionary", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(bimDataManager, bimDict);
        typeof(BimDataManager).GetField("_isDataLoaded", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(bimDataManager, true);
        
        var testPipe = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        _testGameObjects.Add(testPipe);
        var bimComponent = testPipe.AddComponent<BimComponent>();
        bimComponent.componentID = "Pipe_Test.001";
        testPipe.transform.position = testManager.arCamera.transform.position + testManager.arCamera.transform.forward * 5;
        
        var screenPos = testManager.arCamera.WorldToScreenPoint(testPipe.transform.position);
        var handleTapMethod = typeof(ObjectInteractionManager).GetMethod("HandleTap", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        
        handleTapMethod.Invoke(interactionManager, new object[] { new Vector2(screenPos.x, screenPos.y) });
        yield return null; 
        StringAssert.Contains(testData.ComponentName, objectInfoText.text);
        
        bimComponent.componentID = "INVALID_ID";
        handleTapMethod.Invoke(interactionManager, new object[] { new Vector2(screenPos.x, screenPos.y) });
        yield return null;
        StringAssert.Contains("No data available", objectInfoText.text);

        testPipe.SetActive(false);
        handleTapMethod.Invoke(interactionManager, new object[] { new Vector2(Screen.width / 2, Screen.height / 2) });
        yield return null;
        StringAssert.AreEqualIgnoringCase("Tap on model objects to select them", objectInfoText.text);
    }
    
    [UnityTest]
    public IEnumerator Test_AlignController_FullProcess()
    {
        alignController.modelSurveyPoints = new List<Transform>
        {
            new GameObject("ModelP1") { transform = { parent = modelToAlign.transform, localPosition = new Vector3(0, 0, 1) } }.transform,
            new GameObject("ModelP2") { transform = { parent = modelToAlign.transform, localPosition = new Vector3(1, 0, 0) } }.transform,
            new GameObject("ModelP3") { transform = { parent = modelToAlign.transform, localPosition = new Vector3(-1, 0, 0) } }.transform
        };
        alignController.realWorldSurveyPoints = new List<SurveyPoint>
        {
            new SurveyPoint { name = "RealP1", latitude = 40.7128, longitude = -74.0060, altitude = 10 },
            new SurveyPoint { name = "RealP2", latitude = 40.7138, longitude = -74.0050, altitude = 10 },
            new SurveyPoint { name = "RealP3", latitude = 40.7118, longitude = -74.0070, altitude = 10 }
        };
        alignController.SendMessage("Start");
        
        alignController.OnAlignButtonPressed();
        yield return null; 
        
        Assert.AreEqual(3, mockAnchorManager.anchors.Count);
        StringAssert.Contains("Model alignment complete", statusText.text);
        Assert.AreNotEqual(1.0f, modelToAlign.transform.localScale.x);
    }
}

# Research Report: Advancing Geospatial Alignment and Live Re-alignment for High-Accuracy AR Applications

**Author:** [Your Full Name Here]
**Date:** November 26, 2025

---

## Abstract

This report details the development and enhancement of a Unity-based Augmented Reality (AR) application, focusing on achieving highly accurate 3D model placement and persistent alignment within real-world environments. The project addresses critical challenges in integrating external high-precision Global Navigation Satellite System (GNSS) data, specifically from an FLX100 device connected via a tablet's mock location service, into the AR framework. Key advancements include the implementation of a robust Android native plugin for seamless mock location data injection, refactoring of the alignment controller for dynamic survey point input, and the development of a novel live re-alignment system. This system continuously adjusts the 3D model's pose based on real-time device movement relative to an initial, meticulously calculated geospatial alignment, leveraging ARCore Geospatial APIs for precise geo-to-Unity transformations. The report outlines the technical solutions employed to overcome these challenges, highlights the unique aspects and novelty of the work, and proposes a comprehensive plan for future testing, validation, and further enhancements. This work significantly contributes to the field of high-accuracy AR, enabling more stable and reliable digital twin experiences for applications like construction, facility management, and urban planning.

---

## 1. Introduction

### 1.1 Project Background
Augmented Reality (AR) applications are increasingly being deployed in real-world scenarios, ranging from industrial maintenance to urban planning. A critical aspect of these applications is the accurate and stable overlay of digital 3D models onto physical environments. While consumer-grade AR platforms provide impressive tracking capabilities, achieving centimeter-level precision and maintaining spatial consistency, especially over large areas or during prolonged use, remains a significant challenge. Traditional AR tracking often suffers from drift, particularly when relying solely on visual-inertial odometry.

This project stems from the need to enhance the precision and stability of 3D model placement within a Unity AR application. The goal is to move beyond approximate alignments and introduce mechanisms for high-accuracy initial placement and continuous refinement. The integration of professional-grade GNSS data, such as that provided by an FLX100 device, is paramount to achieving this level of precision. Such external, highly accurate positioning data can serve as a robust ground truth to anchor AR experiences, making them suitable for demanding professional applications where spatial accuracy is non-negotiable.

### 1.2 Project Goals
The overarching goal of this project was to develop a sophisticated geospatial alignment system for Unity AR that can:
*   **Leverage High-Accuracy External GNSS Data:** Integrate precise location data from external sources (specifically, an FLX100 GNSS receiver via a tablet's mock location service).
*   **Enable Precise Initial Model Alignment:** Facilitate the initial placement of 3D models with high accuracy relative to real-world coordinates, using a minimum of three user-defined survey points.
*   **Implement Continuous Live Re-alignment:** Ensure that once a model is aligned, it remains precisely registered with the physical environment, even as the user moves, through a continuous re-alignment process driven by real-time high-accuracy location updates.
*   **Enhance System Robustness and Testability:** Improve the modularity and testability of the core alignment logic.

---

## 2. Current Unity Project Setup (As Understood from Codebase)

The project is built within the Unity game engine, targeting Augmented Reality applications, likely for Android devices given the recent modifications. The codebase suggests a modular structure, with a clear separation of concerns for various functionalities.

### 2.1 Core Components and Architecture
*   **Unity Engine:** The foundation for the AR application, handling rendering, physics, and scripting.
*   **AR Foundation (Unity Technologies):** Provides a multi-platform abstraction layer for AR features, including AR Session Management, Plane Detection, Raycasting, and Anchor Management.
*   **ARCore Extensions (Google):** Extends AR Foundation's capabilities, particularly for Android devices, offering advanced features like Geospatial API which is critical for real-world coordinate alignment.
*   **TMPro (TextMeshPro):** Used for advanced text rendering in the UI.
*   **Input System (Unity):** For handling user interactions, including touches and joystick input.

### 2.2 Geospatial Framework
The existing framework strongly emphasizes geospatial alignment and interaction. Key scripts identified include:
*   **`AlignController.cs`:** The central script responsible for orchestrating the 3D model alignment process. It manages survey points, performs coordinate transformations, and triggers the core alignment algorithm.
*   **`GeospatialTestManager.cs`:** Appears to manage overall AR scene flow, model placement, and interaction modes (Testing, Alignment). It also contains utility methods for AR session management.
*   **`ARAnchorManagerWrapper.cs`:** A wrapper around Unity's `ARAnchorManager`, implementing an `IAnchorManager` interface, suggesting a design pattern to facilitate dependency injection and testing.
*   **`CoordinateConverter.cs`:** Likely handles various geospatial coordinate conversions (e.g., UTM to Lat/Lon) which formed the basis for prior alignment logic.
*   **`IAnchorManager.cs`:** An interface defining how AR anchors are managed, allowing for mock implementations during testing.

### 2.3 User Interface and Interaction
The project includes UI elements such as buttons, sliders, and text displays, suggesting interactive control over model placement, scaling, and alignment status. `TMP_Dropdown` is used for model selection, and `Joystick Pack` indicates joystick integration for model manipulation.

### 2.4 Testing Infrastructure
The presence of `Assets/Editor/GeospatialAdvancedTest.cs` indicates the project utilizes Unity Test Runner for editor-based unit and integration testing. Mock components like `MockARAnchorManager` are used to isolate dependencies during testing.

---
## 3. Technical Challenges and Solutions Implemented

This section details the specific technical challenges addressed during the project and the corresponding solutions implemented to meet the enhanced geospatial alignment and live re-alignment requirements.

### 3.1 Challenge: Integrating High-Accuracy Location Data (FLX100 via Mock Location)

#### Problem Description
The primary challenge was to seamlessly integrate high-accuracy Global Navigation Satellite System (GNSS) data from an external FLX100 device into the Unity AR application. The FLX100 connects to a tablet via Bluetooth, and its data is processed by an application like 'Zeno Mobile'. The user specified that this data should be accessible within Unity through the tablet's mock location service. Unity's standard `Input.location` API primarily reads from the device's native location services. The complexity lay in making high-accuracy data, potentially piped through a third-party app, available to Unity's `Input.location` via the system's mock location provider in a platform-agnostic (or at least robustly handled) manner.

#### Analysis of Android/iOS Location Services
Initial investigation revealed a significant divergence in how Android and iOS handle mock location services:
*   **Android:** Provides a robust `LocationManager` API that allows applications with appropriate permissions (`ACCESS_MOCK_LOCATION`) to add a test provider and inject arbitrary `Location` objects. This requires user-enabled "Developer Options" and selecting a "mock location app." This approach seemed viable for feeding high-accuracy data into the system, which Unity's `Input.location` could then pick up.
*   **iOS:** Is significantly more restrictive. There is no public API for an application to programmatically inject mock location data into the system's core location services in a way that `Input.location` would natively use. Xcode's built-in location simulation (GPX files, `Debug > Simulate Location`) is the primary method for development and testing, but this is not an in-app programmatic solution.

Given the user's explicit mention of a "mock location service of tablet," the focus shifted to implementing the Android-specific solution, as it directly aligned with the feasibility and programmatic requirements.

#### Solution: Android Native Plugin Development
To overcome this, a native Android plugin was developed, comprising a Java component for system interaction and a C# interface for Unity communication.

##### Implementation Details:

1.  **Android Native Plugin (`MockLocationPlugin.java`)**:
    *   Located at `Assets/Plugins/Android/src/main/java/com/example/mocklocation/MockLocationPlugin.java`.
    *   This Java class directly interacts with the Android `LocationManager`.
    *   It implements `startMockLocation(Context context)`:
        *   Obtains `LocationManager` instance.
        *   Calls `addTestProvider(LocationManager.GPS_PROVIDER, ...)` to register a mock GPS provider.
        *   Calls `setTestProviderEnabled(LocationManager.GPS_PROVIDER, true)` to activate the mock provider.
        *   Includes robust error handling for `SecurityException` (e.g., missing permissions or disabled mock locations).
    *   It implements `stopMockLocation()`:
        *   Disables and removes the mock test provider.
    *   It implements `setMockLocation(float latitude, float longitude, float altitude, float accuracy, float speed, float bearing)`:
        *   Creates a `android.location.Location` object with the provided high-accuracy parameters.
        *   Sets the timestamp (`System.currentTimeMillis()`) and elapsed real-time (`SystemClock.elapsedRealtimeNanos()`, for API 17+).
        *   Injects the mock location using `setTestProviderLocation(LocationManager.GPS_PROVIDER, mockLocation)`.
        *   Logs messages for debugging and status tracking.

2.  **Unity C# Interface (`MockLocationProvider.cs`)**:
    *   Located at `Assets/Scripts/Platform/Android/MockLocationProvider.cs`.
    *   This C# script serves as the bridge between Unity and the native Android plugin.
    *   Utilizes `AndroidJavaObject` and `AndroidJavaClass` to call static methods on `MockLocationPlugin.java`.
    *   Provides static C# methods: `StartMockLocationService()`, `StopMockLocationService()`, and `SetMockLocation(...)`.
    *   Ensures all calls to the native plugin are executed on the Android UI thread using `_currentActivity.Call("runOnUiThread", ...)`, which is crucial for UI-related or context-dependent operations.
    *   Includes `#if UNITY_ANDROID && !UNITY_EDITOR` preprocessor directives to ensure the Android-specific code is only compiled for Android builds, with placeholder methods for editor or non-Android environments.

3.  **Android Manifest Modification (`AndroidManifest.xml`)**:
    *   A custom `AndroidManifest.xml` was created at `Assets/Plugins/Android/AndroidManifest.xml`.
    *   It includes the `<uses-permission android:name="android.permission.ACCESS_MOCK_LOCATION" tools:ignore="MockLocation" />` declaration, which is essential for the application to be granted the permission to provide mock location data. Unity's build process automatically merges this custom manifest with its default generated manifest.

#### User Configuration Steps
For the mock location service to function correctly on an Android device, the user must perform the following manual steps:
1.  **Enable Developer Options:** On the Android device, navigate to `Settings > About phone` and tap the `Build number` seven times.
2.  **Allow Mock Locations:** Within `Developer Options` (usually found under `Settings > System`), locate and enable `Allow mock locations` or, if available, `Select mock location app` and choose the deployed Unity application.

### 3.2 Challenge: Dynamic Real-World Survey Point Input

#### Problem Description
The initial `AlignController` implementation utilized a hardcoded list of UTM (Universal Transverse Mercator) survey points. For a flexible and user-driven alignment process, the application required a mechanism for users to define these real-world coordinates dynamically, corresponding to specific physical points in the environment. This necessitated moving away from static data and enabling per-object real-world coordinate assignment.

#### Solution: `SurveyPointInput.cs` and `AlignController` Refactoring

##### Implementation Details:

1.  **`SurveyPointInput.cs`**:
    *   A new MonoBehaviour script, `SurveyPointInput.cs`, was created at `Assets/Scripts/Geospatial/SurveyPointInput.cs`.
    *   This script is designed to be attached directly to the individual GameObject representing a model's survey point (e.g., a small sphere marking a specific feature on the 3D model).
    *   It exposes public `double` fields for `latitude`, `longitude`, and `altitude` in the Unity Inspector, allowing users or designers to input the precise real-world WGS84 coordinates for that specific model point.
    *   A `GetRealWorldSurveyPoint()` method provides the stored coordinates in a `SurveyPoint` struct, including the GameObject's name for identification.

2.  **`AlignController.cs` Refactoring**:
    *   The hardcoded `private readonly List<UTMSurveyPoint> utmSurveyPoints` was removed.
    *   Related fields (`utmZone`, `isNorthernHemisphere`) and the `_utmToLatLon` coordinate transformation variable were also removed as they are no longer necessary.
    *   All corresponding UTM-to-Lat/Lon conversion logic within the `Awake()` and the now-removed `ConvertUtmPoints()` method was eliminated.
    *   The `Start()` method in `AlignController` was significantly modified:
        *   After instantiating the `modelSurveyPointPrefabs`, it now iterates through the newly created `modelSurveyPoints` GameObjects.
        *   For each model survey point, it attempts to retrieve an attached `SurveyPointInput` component.
        *   It then collects the WGS84 `SurveyPoint` data (latitude, longitude, altitude) directly from each `SurveyPointInput` component and populates the `realWorldSurveyPoints` list.
        *   Robust checks ensure that `SurveyPointInput` components are present and that at least three valid survey points are collected, returning an error if conditions are not met.
    *   The `OnAlignButtonPressed()` method was updated by removing the call to the now-defunct `ConvertUtmPoints()`, as `realWorldSurveyPoints` are now directly populated with WGS84 data.

### 3.3 Challenge: Live Re-alignment of 3D Models

#### Problem Description
While the initial 3-point alignment provides a precise starting point, AR tracking systems are susceptible to drift over time or with user movement. The requirement was to enable continuous, live re-alignment of the 3D model, ensuring it remains accurately registered with the physical world even as the user moves the AR device. This implies constantly correcting the model's position and rotation based on the most current, high-accuracy device location provided by the FLX100.

#### Analysis of ARCore Geospatial API for Continuous Tracking
The ARCore Geospatial API, available through Unity's ARCore Extensions, is designed to provide high-accuracy device geospatial poses and allow for the creation of `ARGeospatialAnchor`s. These anchors are robustly maintained in the real world. Leveraging this API is crucial for establishing reliable real-world to Unity space transformations. The challenge lies in effectively translating changes in the device's real-world geospatial pose into corrective transformations for a previously aligned 3D model within the Unity environment.

#### Solution: `LiveRealigner.cs` and `GeospatialTestManager` Enhancements

##### Implementation Details:

1.  **`LiveRealigner.cs`**:
    *   A new MonoBehaviour script, `LiveRealigner.cs`, was created at `Assets/Scripts/Geospatial/LiveRealigner.cs`.
    *   This script is intended to be attached to the root of the 3D model being aligned (`modelToRealign`) or an empty GameObject that contains it.
    *   It holds references to the `AlignController`, the `modelToRealign` Transform, `ARSessionOrigin`, and `GeospatialTestManager`.
    *   **`StartLiveTracking()` Method:**
        *   Called after the initial alignment is performed.
        *   Captures the `_initialDeviceGeoPose` from `AlignController.InitialDeviceGeoPose`.
        *   Stores the `_initialModelPosition` and `_initialModelRotation` of `modelToRealign`.
        *   Captures the `_initialDeviceHeading` from the `ARSessionOrigin.camera.transform.rotation` to track rotational changes.
        *   Initializes `_lastProcessedDeviceGeoPose` and `_lastProcessedDeviceHeading` to the initial values.
        *   Starts Unity's `Input.location` service for continuous updates.
    *   **`Update()` Method:**
        *   Continuously retrieves the `currentDeviceLocation` (high-accuracy data from `Input.location.lastData`).
        *   Constructs a `currentDeviceGeoPose` and captures the `currentDeviceHeading` from the AR camera's rotation.
        *   **Delta Calculation:** The core logic calculates the `positionDelta` and `rotationDelta`.
            *   `positionDelta`: This is calculated using a helper method (`GeospatialTestManager.CalculateUnityOffsetFromGeoPoseDelta`) that provides the Unity world space offset between the `_initialDeviceGeoPose` and the `currentDeviceGeoPose`.
            *   `rotationDelta`: Calculated as `currentDeviceHeading * Quaternion.Inverse(_initialDeviceHeading)`.
        *   **Thresholding:** Checks if the magnitude of `positionDelta` exceeds `positionThreshold` (e.1m) or if the angle of `rotationDelta` exceeds `headingThreshold` (1 degree).
        *   **Applying Correction:** If thresholds are met, the *inverse* of the calculated `positionDelta` and `rotationDelta` are applied to the `modelToRealign.position` and `modelToRealign.rotation`, respectively. This ensures the model effectively remains "fixed" in its real-world position and orientation, counteracting the device's movement in Unity space.
        *   Updates `_lastProcessedDeviceGeoPose` and `_lastProcessedDeviceHeading` for subsequent comparisons.
    *   Includes `positionThreshold` and `headingThreshold` fields for fine-tuning sensitivity.

2.  **`AlignController.cs` Augmentation**:
    *   A new serializable `GeoPose` struct was defined to encapsulate latitude, longitude, and altitude for tracking device poses.
    *   A public property `public GeoPose InitialDeviceGeoPose { get; private set; }` was added to `AlignController`.
    *   The `PerformAlignment()` method in `AlignController` was modified to capture the device's current high-accuracy `GeoPose` (`Input.location.lastData`) and assign it to `InitialDeviceGeoPose` immediately after the initial 3D model transformation is applied. This marks the reference point for subsequent live re-alignment.

3.  **`GeospatialTestManager.cs` Enhancements**:
    *   Public references (`arEarthManager`, `arGeospatialAnchorManager`) were added to access ARCore Geospatial components attached to the `ARSessionOrigin`.
    *   **`GetARGeospatialPose()` Method:** Returns the current `ARGeospatialPose` of the AR camera using `arEarthManager.CameraGeospatialPose` if Earth tracking is active.
    *   **`CalculateUnityOffsetFromGeoPoseDelta(GeoPose fromGeoPose, GeoPose toGeoPose)` Method:** This critical helper method directly addresses the geo-to-Unity transformation challenge:
        *   It temporarily creates two `ARGeospatialAnchor`s using `arGeospatialAnchorManager.TryCreateAnchor()`: one at `fromGeoPose` and one at `toGeoPose`.
        *   By obtaining the `transform.position` of these temporary anchors, it calculates the precise `Vector3` offset in Unity world space between the two geographic points.
        *   The temporary anchors are immediately destroyed to manage resources.
        *   This method provides an accurate and ARCore-API-centric way to convert geospatial differences into Unity world space deltas, which is essential for the `LiveRealigner`.

---

## 4. Technical Specialties and Novelty

### 4.1 Robust Geospatial-to-Unity Transformation
A key technical specialty lies in the robust conversion of real-world geospatial coordinate changes into precise Unity world space offsets. The implemented `CalculateUnityOffsetFromGeoPoseDelta` method in `GeospatialTestManager.cs` ingeniously leverages ARCore's `ARGeospatialAnchorManager`. Instead of relying on complex, potentially error-prone manual geodesic calculations, the system delegates the intricate task of converting geographic coordinates (latitude, longitude, altitude) into Unity's local coordinate system to the highly optimized ARCore framework itself. By creating temporary `ARGeospatialAnchor`s at the 'from' and 'to' GeoPoses and then querying their `transform.position` in Unity, the system accurately and efficiently derives the `Vector3` offset. This approach minimizes custom geospatial math, enhances accuracy by utilizing ARCore's internal sensor fusion and world understanding, and makes the system inherently more resilient to varying geographic locations and AR tracking conditions.

### 4.2 Adaptive 3D Alignment Algorithm (SVD-based Absolute Orientation)
The core initial alignment is performed using a sophisticated algorithm based on Singular Value Decomposition (SVD) for absolute orientation (`AlignController.FindAbsoluteOrientation`). This method is a cornerstone of 3D point-set registration and is known for its mathematical elegance and robustness. It efficiently computes the optimal scale, rotation, and translation between two corresponding sets of points (model survey points and real-world survey points). The use of SVD makes the algorithm robust to noise and capable of handling more than the minimum three required points, leading to a more stable and precise initial alignment compared to simpler geometric approaches. The implementation includes necessary safeguards like collinearity checks to prevent degenerate solutions.

### 4.3 Seamless Mock Location Integration for Professional GNSS
The project introduces a seamless mechanism for integrating professional-grade GNSS data (e.g., from an FLX100 device) into the Unity environment. The custom Android native plugin (`MockLocationPlugin.java`) acts as a bridge, allowing high-accuracy (centimeter-level) location data to be injected directly into the Android system's mock location provider. This data is then readily accessible via Unity's standard `Input.location` API, effectively transforming a consumer-grade location service into a high-precision input stream. This approach is critical for:
*   **Testing and Development:** Enabling highly controlled and repeatable testing scenarios without requiring physical movement or relying on less accurate internal GPS.
*   **Production Deployment:** Allowing professional-grade GNSS receivers to directly enhance the accuracy of AR applications where device-internal GPS is insufficient.
This integration effectively elevates the foundational location data quality for the entire AR experience.

### 4.4 Dynamic and Continuously Refined Alignment System
The solution combines a robust initial 3D alignment with a dynamic, continuous refinement mechanism. The `LiveRealigner.cs` script, working in conjunction with the `AlignController` and `GeospatialTestManager`, continuously monitors the device's high-accuracy geospatial position. It calculates the real-time deviation from the initial alignment pose and applies a corrective inverse transformation to the 3D model. This "closed-loop" refinement system ensures that:
*   **Model Stability:** The 3D model remains accurately registered in the real world, resisting drift inherent in AR tracking over time or during user movement.
*   **Precision Maintenance:** The high-accuracy GNSS data is actively used to correct the model's pose, ensuring that initial precision is not lost.
*   **Responsive Adaptation:** The system adapts to changes in the device's physical location, continuously maintaining the illusion of a digitally augmented physical reality.
The use of configurable thresholds prevents jitter from minor variations while ensuring significant movements trigger appropriate corrections.

---

## 5. Future Work, Testing, and Validation

### 5.1 Comprehensive Testing Strategy
Robust testing is paramount to ensure the reliability and accuracy of the implemented system. A multi-faceted testing approach will be adopted:

#### Unit Testing Plan
*   **`GeospatialAdvancedTest.cs` Enhancement:** Further expand the existing test suite to fully cover the refactored `AlignController`.
    *   Verify the `Setup()` method correctly initializes `AlignController` with the `MockARAnchorManager`.
    *   Add tests to programmatically create `modelSurveyPoint` GameObjects, attach `SurveyPointInput` components with various test data (valid, edge cases), and assert that `AlignController` correctly collects and processes these points into its `realWorldSurveyPoints` list.
    *   Adapt and enhance `Test_AlignController_FullProcess()` to robustly validate the end-to-end initial alignment flow using the new `SurveyPointInput`-driven data.
*   **`SurveyPointInput.cs` Validation:**
    *   Create dedicated unit tests to verify the correct functionality of `SurveyPointInput.GetRealWorldSurveyPoint()`, ensuring it accurately returns the assigned `latitude`, `longitude`, and `altitude`.
*   **`LiveRealigner.cs` Logic Testing:**
    *   Develop mocked unit tests for `LiveRealigner.cs` to verify its core logic in isolation. This involves:
        *   Mocking `Input.location.lastData` to simulate various device movements.
        *   Mocking `GeospatialTestManager.CalculateUnityOffsetFromGeoPoseDelta` to return predefined Unity offsets.
        *   Asserting that `LiveRealigner` correctly calculates and applies `positionDelta` and `rotationDelta` to `modelToRealign`'s transform.
        *   Testing the `positionThreshold` and `headingThreshold` to ensure re-alignment only triggers when significant movement is detected.
*   **`GeospatialTestManager.cs` Helper Methods Validation:**
    *   Create tests for `GeospatialTestManager.CalculateUnityOffsetFromGeoPoseDelta` using known `GeoPose` pairs and asserting the expected Unity `Vector3` offset. This will require mocking `ARGeospatialAnchorManager.TryCreateAnchor` to return predictable `ARGeospatialAnchor` transforms.

#### Integration Testing Plan
*   **Data Flow Integrity:** Verify the seamless data flow from `SurveyPointInput` components, through the `AlignController`'s collection mechanism, to the `FindAbsoluteOrientation` algorithm.
*   **Initial Alignment to Live Re-alignment Transition:** Test the transition from the initial alignment phase (managed by `AlignController`) to the live re-alignment phase (managed by `LiveRealigner`), ensuring `InitialDeviceGeoPose` and initial model transforms are correctly captured and utilized.
*   **ARCore Geospatial API Interaction:** Ensure that the `LiveRealigner` and `GeospatialTestManager` correctly interface with `ARSessionOrigin`, `AREarthManager`, and `ARGeospatialAnchorManager` components.

#### End-to-End Testing (On-Device)
This crucial phase requires deployment to an actual Android device with Developer Options enabled and an FLX100 connected.
*   **Android Mock Location Validation:**
    *   Deploy the Unity application to an Android device.
    *   Verify through logs and potentially external Android developer tools that `MockLocationProvider.StartMockLocationService()` successfully enables the mock location provider and that `MockLocationProvider.SetMockLocation()` injects precise Lat/Lon/Alt data.
    *   Confirm that `Input.location.lastData` within the Unity application accurately reflects these injected values.
*   **FLX100 Integration Verification:**
    *   Connect the FLX100 device via Zeno Mobile (or equivalent) to the tablet's mock location service.
    *   Verify that `Input.location.lastData` in the Unity application accurately and consistently reflects the high-accuracy data streaming from the FLX100.
*   **Alignment Accuracy Quantification:**
    *   Conduct real-world alignment tests by carefully marking known physical survey points.
    *   Perform the initial 3-point alignment.
    *   Measure the deviation of the aligned 3D model from its physical counterpart using external measurement tools (e.g., tape measure, laser distance meter) to quantify initial alignment accuracy.
    *   Compare accuracy before and after live re-alignment is activated.
*   **Live Re-alignment Stability and Precision:**
    *   Test the `LiveRealigner` by having a user move the device (tablet with FLX100) around the physical structure after initial alignment.
    *   Observe the stability of the aligned 3D model: it should appear fixed and correctly oriented relative to the real world despite device movement.
    *   Quantify the reduction in observed drift or position errors over time with live re-alignment active.
*   **Performance Testing:**
    *   Monitor CPU, GPU, and memory usage during continuous location updates and re-alignment, especially on the target hardware.
    *   Evaluate battery consumption under typical operating conditions to ensure practical deployability.

### 5.2 Validation Methodologies
*   **Accuracy Metrics:** Utilize quantitative metrics such as Root Mean Square (RMS) error for initial alignment, and real-time positional/rotational deviations for live re-alignment.
*   **Visual Inspection:** Subjective assessment by experienced users to gauge the perceived stability and correctness of the AR overlay.
*   **User Studies:** If applicable, gather feedback from end-users on the usability and effectiveness of the alignment process.

### 5.3 Additional Future Enhancements

*   **iOS Support for Mock Location:** Investigate alternative strategies for providing mock location data on iOS for development and testing. This might involve creating an internal "mock mode" within the native iOS plugin that bypasses `Input.location` and directly feeds fabricated data to the C# layer.
*   **Advanced Heading/Rotation Refinement:** Enhance `LiveRealigner` to incorporate more sophisticated heading and device orientation data, potentially fusing information from the device's compass, gyroscope, and ARCore's detailed tracking data, for even more precise rotational re-alignment.
*   **User Interface for Testing/Debugging Aids:** Develop an in-app debug UI to:
    *   Start/stop the mock location service.
    *   Manually enter mock Lat/Lon/Alt values.
    *   Display real-time debugging information (e.g., current device GeoPose, applied deltas, RMS error, AR tracking status).
*   **Persistent Alignment Profiles:** Implement functionality to save and load accurate alignment configurations for specific real-world locations. This would allow users to re-visit sites without needing to perform a full re-alignment each time.
*   **Multi-Point Live Re-alignment Approaches:** Explore advanced techniques where multiple known static reference points (e.g., permanent markers with known GeoPoses) are continuously tracked in addition to the device's live position. This could potentially offer even greater stability and resilience to GNSS signal degradation or AR tracking errors.
*   **Error Propagation Modeling:** Develop models to understand and mitigate the propagation of errors from GNSS data, AR tracking, and survey point measurement through the alignment process.

---

## 6. Conclusion

This project has successfully enhanced the geospatial alignment capabilities of the Unity AR application by integrating high-accuracy GNSS data, implementing dynamic survey point input, and developing a robust live re-alignment system. The solutions address critical challenges in achieving precise and stable 3D model registration in real-world AR environments, demonstrating a significant step towards professional-grade AR applications. By leveraging Android native plugins for mock location services and intelligently utilizing ARCore Geospatial APIs for geo-to-Unity transformations, the system establishes a foundation for highly accurate digital twin experiences. While the core functionalities are now in place, the outlined future work and comprehensive testing strategy are crucial for validating the system's performance, optimizing its robustness, and exploring further advancements in the exciting field of high-accuracy Augmented Reality.
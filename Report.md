# Project Report: Enhanced Geospatial Alignment and Live Re-alignment in Unity AR

## 1. Introduction & Project Goal

**Goal:** The primary objective of this project was to upgrade the existing geospatial alignment capabilities within a Unity AR application. This upgrade focused on leveraging high-accuracy location data from external sources (specifically, an FLX100 device connected via a tablet's mock location service) to achieve precise initial model alignment and enable continuous, live re-alignment of 3D models within a real-world AR environment. The aim is to ensure 3D models are perfectly aligned with physical structures, even with user movement, by using robust geospatial data processing.

## 2. Technical Challenges and Solutions

### 2.1. Integrating High-Accuracy Location Data

*   **Challenge:** The core requirement was to integrate high-accuracy location data from an FLX100 device, connected via Bluetooth to a tablet running a "Zeno Mobile" app, into the Unity application. The mechanism for Unity to access this data, particularly through a "mock location service," was unclear and platform-dependent.
*   **Solution:** Through investigation, it was determined that the most robust and programmable approach for Android involved utilizing the Android system's mock location provider.
    *   An **Android Native Plugin** (`MockLocationPlugin.java`) was developed. This plugin directly interacts with the Android `LocationManager` to add a test provider and inject synthetic `Location` objects with high precision (latitude, longitude, altitude, accuracy, speed, bearing).
    *   A **Unity C# Interface** (`MockLocationProvider.cs`) was created to allow Unity scripts to easily call the Java plugin's methods, enabling `Input.location.lastData` to receive the high-accuracy mock data.
    *   The **AndroidManifest.xml** was modified to include the `ACCESS_MOCK_LOCATION` permission, a prerequisite for using mock location services on Android.
    *   **User Configuration:** The solution requires the user to enable "Developer Options" on the Android tablet and select the Unity application as the "Mock location app."

### 2.2. Dynamic Real-World Survey Point Input

*   **Challenge:** The original `AlignController` relied on hardcoded UTM survey points for alignment. The new requirement demanded dynamic input of real-world coordinates (latitude, longitude, altitude) for model survey points.
*   **Solution:**
    *   A new Unity script, **`SurveyPointInput.cs`**, was created. This script is designed to be attached to GameObjects representing model survey points, allowing users to input the corresponding real-world WGS84 (Lat/Lon/Alt) coordinates directly via the Inspector.
    *   The **`AlignController.cs`** was refactored:
        *   Removed the hardcoded `utmSurveyPoints` list.
        *   Removed `utmZone`, `isNorthernHemisphere` fields, and all associated UTM-to-Lat/Lon conversion logic (including `_utmToLatLon` and the coordinate system initialization in `Awake()` and `ConvertUtmPoints()`).
        *   The `Start()` method in `AlignController` was updated to automatically discover `SurveyPointInput` components on `modelSurveyPoints` GameObjects and populate its `realWorldSurveyPoints` list directly with the collected WGS84 data.

### 2.3. Live Re-alignment of 3D Models

*   **Challenge:** After an initial alignment, the 3D model needed to continuously re-align itself based on the live, high-accuracy FLX100 data as the user (and thus the AR device) moves within the environment. This required maintaining the model's fixed position in the real world despite the AR camera's changing pose.
*   **Solution:**
    *   A new Unity script, **`LiveRealigner.cs`**, was developed. This script is attached to the model (or a parent of it) and is responsible for continuous pose adjustments.
    *   The **`AlignController.cs`** was augmented to capture and expose the device's `InitialDeviceGeoPose` (latitude, longitude, altitude) at the exact moment of initial alignment.
    *   The **`GeospatialTestManager.cs`** was enhanced with helper methods:
        *   `GetARGeospatialPose()`: Retrieves the current `ARGeospatialPose` of the AR camera from `AREarthManager`.
        *   `CalculateUnityOffsetFromGeoPoseDelta(GeoPose fromGeoPose, GeoPose toGeoPose)`: This crucial method leverages ARCore's `ARGeospatialAnchorManager` to temporarily create anchors at two given `GeoPose`s, allowing for the calculation of their precise `Vector3` offset in Unity world space. This provides a robust geo-to-Unity conversion for calculating movement deltas.
    *   The **`LiveRealigner.cs`** `Update()` method:
        *   Continuously monitors `Input.location.lastData` for the current high-accuracy device GeoPose.
        *   Calculates the `positionDelta` and `rotationDelta` between the `InitialDeviceGeoPose` (from `AlignController`) and the `currentDeviceGeoPose` (from `Input.location`) using the `GeospatialTestManager`'s helper methods and the AR camera's current rotation.
        *   Applies the *inverse* of these deltas to the `modelToRealign`'s `transform.position` and `transform.rotation`. This effectively "locks" the model in its real-world aligned position, counteracting the device's movement in Unity space.
        *   Includes thresholds (`positionThreshold`, `headingThreshold`) to prevent constant, noisy updates, ensuring re-alignment only occurs when significant movement is detected.

## 3. Technical Speciality & Novelty

*   **Robust Geospatial-to-Unity Transformation:** The solution employs a novel approach (within the scope of this project's existing codebase) to derive Unity world space offsets from changes in geographic coordinates. By utilizing ARCore's `ARGeospatialAnchorManager` to establish temporary anchors at specific GeoPoses, the system accurately translates real-world geo-spatial deltas into corresponding Unity `Vector3` offsets. This circumvents complex manual geospatial calculations and leverages the AR framework's inherent understanding of real-world to virtual-world mapping.
*   **Adaptive 3D Alignment Algorithm:** The project continues to utilize a sophisticated SVD-based absolute orientation algorithm (`FindAbsoluteOrientation`) for initial 3D alignment. This algorithm is inherently robust, capable of handling more than three survey points and providing optimal scale, rotation, and translation, which is crucial for high-accuracy requirements.
*   **Seamless Mock Location Integration:** The Android native plugin provides a clean and effective way to integrate external high-accuracy GNSS data (like from an FLX100) into Unity's standard `Input.location` service. This is a common challenge in AR development with professional-grade GNSS receivers and significantly enhances testing and development workflows by allowing precise location simulation.
*   **Dynamic, Live Refinement:** The combination of an initial robust 3-point alignment with continuous, live re-alignment (via `LiveRealigner`) based on single-point, high-accuracy GNSS data offers a dynamic system. This allows for an initial "perfect" placement and subsequent real-time adjustment, correcting for subtle AR tracking drifts or ensuring the model remains visually stable even when the device is actively moving.

## 4. Future Work, Testing, and Validation

### 4.1. Comprehensive Testing and Validation

*   **Unit Tests:**
    *   Expand existing `GeospatialAdvancedTest.cs` to cover `AlignController`'s new dynamic input.
    *   Create dedicated unit tests for `SurveyPointInput.cs` (e.g., verifying `GetRealWorldSurveyPoint()` output).
    *   Create mocked unit tests for `LiveRealigner.cs` to verify delta calculations and thresholding logic, simulating `Input.location.lastData` and `GeospatialTestManager` responses.
    *   Validate the `GeospatialTestManager`'s `CalculateUnityOffsetFromGeoPoseDelta` method with known GeoPose deltas and expected Unity `Vector3` outputs.
*   **Integration Tests:**
    *   Verify the seamless data flow from `SurveyPointInput` components to `AlignController` during the alignment process.
    *   Test the interaction between `AlignController`, `GeospatialTestManager`, and `LiveRealigner` components to ensure a coherent live re-alignment loop.
*   **End-to-End Testing (On-Device):**
    *   **Android Mock Location Validation:** Deploy the Unity application to an Android device.
        *   Verify that `MockLocationProvider.StartMockLocationService()` successfully enables the mock location provider.
        *   Use `MockLocationProvider.SetMockLocation()` to inject precise Lat/Lon/Alt data and confirm that `Input.location.lastData` accurately reflects these injected values within Unity.
    *   **FLX100 Integration:** Connect the FLX100 via Zeno Mobile to the tablet's mock location service.
        *   Verify that `Input.location.lastData` in the Unity app accurately reflects the high-accuracy data from the FLX100.
    *   **Alignment Accuracy:** Perform real-world alignment tests using known survey points. Measure the deviation of the aligned 3D model from its physical counterpart before and after live re-alignment. Quantify the improvement in accuracy.
    *   **Live Re-alignment Stability:** Test the `LiveRealigner` by moving the device (tablet with FLX100) around the physical structure. Observe the stability of the aligned 3D model, ensuring it remains fixed and correctly oriented relative to the real world despite device movement.
    *   **Performance Testing:** Monitor the performance impact (CPU, GPU, battery) of continuous location updates and re-alignment, especially on target hardware.

### 4.2. Additional Future Work

*   **iOS Support:** Investigate non-App Store compliant methods for mock location injection on iOS for development/testing, or provide clear guidance on Xcode simulation.
*   **Heading/Rotation Refinement:** Enhance `LiveRealigner` to incorporate more robust heading and device orientation (e.g., from device compass or ARCore's detailed tracking) into the live re-alignment. Currently, only positional re-alignment is heavily based on GeoPose delta.
*   **User Interface for Mock Location:** Implement a simple in-app UI for starting/stopping the mock location service and manually entering mock coordinates for testing purposes.
*   **Coordinate System Visualization:** Develop in-editor tools or runtime debug visualizations to show the relationship between model points, real-world survey points, device GeoPoses, and their corresponding Unity transformations for easier debugging and understanding of the alignment process.
*   **Persistent Alignment:** Implement functionality to save and load accurate alignments for specific real-world locations, avoiding the need for repeated alignment procedures.
*   **Multi-Point Live Re-alignment:** Explore using multiple live, high-accuracy points (if available from external sensors or other means) for even more robust continuous re-alignment, moving beyond single-point device pose correction.
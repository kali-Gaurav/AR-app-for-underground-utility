### **4. Implementation Details**

This section provides an in-depth technical explanation of the key components and algorithms implemented in our markerless Augmented Reality (AR) application. The focus is on how BIM data is managed, how geospatial alignment is achieved using FLX, and how users interact with the "XR ray vision" feature to visualize concealed infrastructure.

*   **4.1. AR Scene Initialization and Configuration**

    *   **4.1.1. XR Origin and AR Session Configuration**
        The foundation of our AR application is Unity's XR system. An `XR Origin` (specifically, an `AR Session Origin` with a configured `AR Camera`) is the central component for managing the AR camera's pose and transforming real-world tracking data into Unity's coordinate system. The `AR Session` MonoBehaviour controls the lifecycle of the AR experience.
        *   **`ARSession`**: Manages the global AR state (e.g., whether AR is running, paused, or failed).
        *   **`ARSessionOrigin`**: Represents the origin of the AR coordinate system. Its child `Camera` component is the main camera, rendering both the real-world pass-through video and virtual content. The `AR Session Origin` also hosts managers like `ARPlaneManager` (though less critical for our geospatial markerless approach) and `ARAnchorManager`.
        *   **ARCore Extensions for Geospatial**: Integrated by attaching an `ARCoreExtensions` component to a GameObject and enabling `Geospatial Mode` in the Project Settings. This allows the application to request and receive geospatial data (latitude, longitude, altitude, heading) from Google's VPS.

    *   **4.1.2. Camera Setup and Object Interaction (`ObjectInteractionManager.cs`)**
        The `AR Camera` is configured to render both the real-world environment and the overlaid BIM model.
        The `ObjectInteractionManager.cs` script is responsible for handling user input (e.g., touches/taps) on the screen. It performs raycasts from the touch point into the 3D world.
        *   When a user taps on a part of the overlaid BIM model, this script identifies the specific BIM component that was hit.
        *   It then triggers the display of contextual information (e.g., pipe diameter, material, installation date) through the `GeospatialUIManager.cs` and can highlight the selected component.

*   **4.2. BIM Data Management (`BimDataManager.cs`)**

    *   **4.2.1. CSV Data Loading and Parsing**
        The `BimDataManager.cs` script is crucial for handling the structured BIM data. It loads a CSV file containing metadata about the BIM model's components, including their unique IDs, types (e.g., "Water Pipe", "Electrical Conduit"), material properties, and potentially links to their corresponding 3D model elements.
        *   The CSV file acts as a lookup table, associating textual/attribute data with the visual 3D model parts.

    *   **4.2.2. Data Structure and Access**
        Upon loading, the CSV data is parsed into an in-memory data structure (e.g., `Dictionary<string, BimComponentData>`) for efficient access. Each entry might contain:
        *   `componentID`: Unique identifier for a BIM element.
        *   `componentType`: Category (e.g., utility, structural).
        *   `material`: Associated material.
        *   `visibilityLayer`: Which "ray vision" layer it belongs to.
        This structured data allows other scripts (e.g., `ObjectInteractionManager.cs`, `VisibilityController.cs`) to query and manipulate BIM components based on their properties.

*   **4.3. Geospatial Alignment System (`AlignController.cs`, `GeospatialTestManager.cs`)**
    This is the core of our markerless, high-accuracy alignment.

    *   **4.3.1. Survey Point Management (`SurveyPointInput.cs` if applicable)**
        While our current implementation uses pre-loaded survey points from a CSV, a `SurveyPointInput.cs` (if developed) would allow users to define or refine survey points in the field.
        The `AlignController.cs` script utilizes a CSV file containing pairs of coordinates:
        1.  **Real-world (geospatial) coordinates:** Latitude, Longitude, Altitude of physical survey points.
        2.  **BIM model (local) coordinates:** X, Y, Z coordinates of the same points within the BIM model's local coordinate system.

    *   **4.3.2. AR Anchor Management (`ARAnchorManagerWrapper.cs`)**
        The `ARAnchorManagerWrapper.cs` might encapsulate Unity's `ARAnchorManager` and potentially ARCore's `GeospatialAnchorManager`. It's responsible for:
        *   **Creating Geospatial Anchors:** Using the `ARCoreExtensions.GeospatialApi` to place `ARGeospatialAnchors` at specific latitude/longitude/altitude. These anchors are robust and remain fixed in the real world.
        *   **Managing Model Anchors:** Attaching the BIM model to an `ARAnchor` created either directly from a geospatial pose or derived from the FLX alignment calculation. This ensures the model moves and rotates correctly with the AR session's understanding of the real world.

    *   **4.3.3. Coordinate Transformation and Alignment Algorithm (FLX)**
        The `AlignController.cs` implements the FLX (Flexible Local X-form) alignment algorithm. This algorithm performs a 3D absolute orientation (e.g., using a least-squares approach like Horn's method or SVD) to calculate the optimal 7-parameter transformation (3 translation, 3 rotation, 1 uniform scale) that maps the BIM model's local coordinate system onto the real-world coordinate system established by ARCore Geospatial and refined by survey points.
        1.  **Input:** A set of `(BIM_point, RealWorld_point)` correspondences from the survey point CSV.
        2.  **Processing:**
            *   Convert real-world Lat/Lon/Alt to a local East-North-Up (ENU) or similar Cartesian system for calculation.
            *   Calculate the optimal rotation matrix and translation vector that minimizes the error between the transformed BIM points and the real-world points.
        3.  **Output:** A `Matrix4x4` or `Vector3 position, Quaternion rotation` that represents the precise alignment of the BIM model in Unity's world space relative to the `AR Session Origin`.
        *   **Iterative Refinement:** While FLX provides an initial strong alignment, an iterative refinement step (e.g., using an Extended Kalman Filter or visual-inertial odometry feedback) could further reduce errors over time, especially with additional visual cues.

    *   **4.3.4. Handling Geospatial Poses and Offsets**
        The `GeospatialTestManager.cs` (likely a testing or debugging utility) would be used to:
        *   Request and display the current `ARGeospatialPose` (latitude, longitude, altitude, heading, EUN pose) of the device.
        *   Calculate and display the offset between the BIM model's calculated position and the device's current geospatial location, aiding in debugging alignment issues.
        *   Allow manual adjustment of BIM model offsets for fine-tuning during development.

*   **4.4. Model Interaction and Visibility (`BimComponent.cs`, `ModelController.cs`, `GlobalVisibilityManager.cs`, `VisibilityController.cs`)**
    These scripts collectively manage the "XR ray vision" functionality.

    *   **`BimComponent.cs`**: A MonoBehaviour attached to individual BIM game objects (or groups) within the imported model. It stores metadata like `componentType` (e.g., "Water Pipe", "Electrical"), `materialType`, and its associated `visibilityLayer`. This script allows runtime identification of what a given 3D mesh represents.
    *   **`ModelController.cs`**: The main script attached to the root GameObject of the instantiated BIM model. It orchestrates the model's placement, scaling, and overall management. It might subscribe to alignment updates from `AlignController.cs`.
    *   **`GlobalVisibilityManager.cs`**: A singleton or persistent object responsible for managing the global state of the "XR ray vision." It holds settings for which `visibilityLayer`s are currently active, their desired transparency, and the overall "ray vision" effect (e.g., outlining hidden objects, rendering them semi-transparently). It receives commands from the UI (`GeospatialUIManager.cs`).
    *   **`VisibilityController.cs`**: Attached to individual BIM component GameObjects or their parents. It queries the `GlobalVisibilityManager.cs` to determine its own visibility and rendering style. If a component belongs to an active "ray vision" layer, it adjusts its material properties (e.g., shader, color, transparency) to make it appear visible "through" walls or underground. This involves using custom shaders that can render objects through opaque geometry.

*   **4.5. User Interface (`GeospatialUIManager.cs`)**
    The `GeospatialUIManager.cs` manages all Canvas-based UI elements.

    *   **4.5.1. Status Display and Object Information**
        Displays real-time feedback to the user:
        *   ARCore tracking status (e.g., "Tracking, Limited, Not Tracking").
        *   Geospatial API status (e.g., "Available, Enabled, Searching, Success").
        *   GPS accuracy and heading accuracy.
        *   Current BIM model alignment status.
        *   When an object is selected via `ObjectInteractionManager.cs`, it displays relevant information from `BimDataManager.cs` (e.g., "Water Pipe - PVC - 100mm").

    *   **4.5.2. Model Selection and Scaling Controls**
        Provides interactive elements:
        *   **Layer Toggles:** Buttons or dropdowns to activate/deactivate specific `visibilityLayer`s (e.g., "Show Water Pipes", "Hide Electrical").
        *   **Transparency Slider:** Allows users to adjust the overall transparency of the "XR ray vision" effect.
        *   **Recenter Button:** To reset the BIM model's position relative to the user if drift occurs or to re-align.
        *   **Scale Control:** Buttons or a slider to adjust the scale of the BIM model (primarily for initial setup or debugging, not typically for field use after accurate alignment).
        These UI controls send commands to the `GlobalVisibilityManager.cs` and `ModelController.cs` to adjust the BIM model's appearance and behavior.
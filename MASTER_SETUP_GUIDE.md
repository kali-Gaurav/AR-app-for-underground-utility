# Master Setup Guide

This guide provides the definitive setup for the Unity scene hierarchy and project configuration. Following this structure ensures that all project features—including both the CSV-based and the new interactive alignment workflows—will function correctly and without runtime errors.

---

### Part 1: Project Configuration Assets

Before setting up the scene, you must create and configure the necessary data assets.

#### A. The `ProjectSettings` Asset (Required)

This asset stores the default configuration for the application, such as the name of the survey file and the UTM zone.

1.  In the main **Project** window, navigate into the `Assets` folder.
2.  Create a new folder and name it exactly **`Resources`**.
3.  Right-click inside the new `Resources` folder.
4.  From the context menu, go to **Create -> GeospatialTesting -> Project Settings**.
5.  A new asset will be created. **Rename it to `DefaultProjectSettings`**.
6.  You can now select this asset and change its values (like `Utm Zone`) in the Inspector.

#### B. The `StreamingAssets` Files (Optional but Recommended)

For the application to load data at runtime, you need to place files in the `Assets/StreamingAssets` folder.

1.  In the `Assets` folder, create a folder named **`StreamingAssets`** if it doesn't already exist.
2.  Inside `StreamingAssets`, place the following files:
    *   **`survey_points.csv`**: Required for the data-driven (CSV) alignment workflow. Use the format specified in `VALIDATION_GUIDE.md`.
    *   **`settings.json`**: (Optional) You can create this file to override the `DefaultProjectSettings` at runtime. The JSON structure should match the fields in the `ProjectSettings` class.

---

### Part 2: Scene Hierarchy and Components

This section details the GameObjects and components required in your main scene.

#### A. The `_AppManagers` GameObject (Required)

This is a single, empty GameObject that holds all the core logic and manager scripts.

1.  In the **Hierarchy** window, create an empty GameObject and name it **`_AppManagers`**.
2.  Select it, and in the Inspector, use the **"Add Component"** button to add the following **six scripts**:
    *   `SceneContext`
    *   `GeospatialUIManager`
    *   `GeospatialTestManager`
    *   `AlignController`
    *   `InteractiveAlignmentManager`
    *   `LiveRealigner`

#### B. Other Required Scene Objects

Your scene must also contain these standard objects:

*   **AR Foundation / ARCore Objects**: A standard setup including:
    *   `AR Session`
    *   `AR Session Origin` (with an `AR Camera` child)
    *   `AR Anchor Manager`
    *   `AR Earth Manager`
*   **A UI Canvas**: Containing all the `TextMeshPro` text elements and `Button`s required by the UI.
*   **Your 3D Model**: The `BIM_Model_Root` GameObject that you will link in the next step.
*   **EventSystem**: To make UI buttons work.

---

### Part 3: Inspector Connections (Crucial!)

Select your `_AppManagers` GameObject and link the following fields in the Inspector. This is the most common source of runtime errors.

1.  **On the `Geospatial UI Manager` Component:**
    *   `Status Text`: Drag your main `TextMeshPro` UI object for status messages here.
    *   `Object Info Text`: Drag the `TextMeshPro` UI object for displaying info here.
    *   `Realtime Coordinate Text`: Drag the `TextMeshPro` UI object for live GPS display here.

2.  **On the `Align Controller` Component:**
    *   `Model To Align`: **(CRITICAL)** Drag the root GameObject of your 3D model (e.g., `BIM_Model_Root`) onto this slot.

3.  **On the `Live Realigner` Component:**
    *   `Align Controller`: Drag the `_AppManagers` GameObject itself onto this slot.
    *   `Model To Realign`: Drag your `BIM_Model_Root` GameObject here again.
    *   `Xr Origin`: Find your `AR Session Origin` GameObject in the scene and drag it here.

**No other fields on any of the other scripts need to be set in the Inspector.** The system is designed to configure itself at runtime.

# Enhancing Underground Utilities Documentation using Lidar and AR

## Abstract

This report details the development and refinement of an Augmented Reality (AR) application designed to enhance the documentation and visualization of underground and hidden utilities. Addressing the critical challenges in accurately identifying and managing concealed infrastructure, this project leverages pre-existing Building Information Modeling (BIM) and Lidar point cloud data. The application superimposes this digital twin information onto real-world views captured by an AR-enabled device, enabling users to "see through" walls and floors to visualize complex interiors like wiring, pipes, and foundational structures. Key outcomes include improved spatial understanding, enhanced real-time documentation capabilities, and a robust framework for interactive visualization of critical infrastructure.

## 1. Introduction & Background

The accurate documentation and visualization of underground and hidden utilities (e.g., electrical wiring, plumbing, communication lines, sewage systems) present significant challenges across various industries, including construction, urban planning, and infrastructure maintenance. Inaccurate or incomplete documentation can lead to costly delays, accidental damage during excavation, and safety hazards. Traditional methods often rely on outdated blueprints or imprecise ground-penetrating radar, which lack the visual context and spatial accuracy required for efficient operations.

This project aims to address these limitations by developing an innovative AR application that utilizes advanced spatial computing technologies. Our objective is to create a seamless experience where digital representations of hidden infrastructure, derived from BIM and Lidar data, are accurately superimposed onto the user's real-world environment. This real-time visualization capability significantly enhances understanding, improves decision-making, and modernizes utility documentation.

## 2. System Overview & Inputs/Outputs

The AR application functions as a bridge between rich digital models and the physical world, enabling intuitive interaction with concealed infrastructure data.

### 2.1. Inputs

The system ingests and processes several types of data to construct its AR experience:

*   **Pre-existing BIM (Building Information Modeling) Data:** Structured 3D models containing rich semantic information about building components, including pipes, wires, and structural elements. This data is the primary source for visualizing hidden utilities.
*   **Lidar Point Cloud Data:** High-resolution spatial data capturing the precise geometry of physical environments. Lidar data is crucial for accurate mapping, environmental understanding, and potentially for registering BIM models to the real world.
*   **Real-World Camera Feed:** Live video stream from the AR-enabled device's camera, providing the background onto which virtual content is rendered.
*   **GNSS/GPS/RTK Data:** Global Navigation Satellite System (GNSS), Global Positioning System (GPS), and potentially Real-Time Kinematic (RTK) data are used for accurate localization of the device in the physical world, especially in outdoor environments. This ensures virtual models align correctly with their real-world counterparts.
*   **User Input:** Touch gestures (taps, drags, pinches) for interacting with the AR scene, such as selecting models, placing them on detected surfaces, and scaling them.

### 2.2. Outputs

The application delivers several key outputs, transforming how hidden utilities are perceived and managed:

*   **Real-time Augmented Reality Visualization:** Live overlay of 3D virtual models (representing wiring, pipes, and other infrastructure) onto the physical environment, creating the illusion of "seeing through" solid objects.
*   **Accurate Placement and Scaling:** Virtual models are precisely positioned and scaled in the real world, registered correctly to detected surfaces and geospatial coordinates.
*   **Enhanced Spatial Understanding:** Users gain an intuitive understanding of complex, hidden layouts, improving planning, maintenance, and problem diagnosis.
*   **Interactive Exploration:** Users can interact with the visualized data, selecting specific elements, querying information, and manipulating their scale and position.
*   **Improved Documentation:** The AR view serves as a dynamic, real-time documentation tool, offering contextual information directly within the physical environment.

## 3. Key Technologies & Methodologies

The project leverages a suite of modern technologies and methodologies to achieve its objectives:

*   **Augmented Reality (AR) Frameworks:**
    *   **Unity AR Foundation:** Provides a unified interface for developing AR experiences across multiple platforms (Android, iOS), handling fundamental AR capabilities like camera access, device tracking, and plane detection.
    *   **Google ARCore Extensions:** Crucial for enabling advanced AR features, particularly the **Geospatial API**, which allows for accurate, real-world positioning of AR content using device sensors, GPS, and Google's global localization data. This is vital for outdoor utility visualization.
*   **3D Data Integration:**
    *   **Unity's 3D Engine:** Used for importing, rendering, and managing complex 3D models derived from BIM and Lidar data. This includes efficient handling of mesh data, materials, and textures for optimal AR performance.
*   **Geospatial Positioning:**
    *   **GNSS/GPS:** Integrated for initial coarse and fine-grained outdoor positioning.
    *   **RTK (Real-Time Kinematic) Integration (Planned/Explored):** For achieving centimeter-level accuracy in localization, especially when external high-precision GNSS receivers are available.
*   **User Interaction Design:**
    *   **Unity Input System:** Used for handling various user inputs, including touch gestures (taps, drags, pinches) for intuitive manipulation of AR content.
*   **Rendering Techniques:**
    *   **Transparent Shaders/Materials:** Employed to render virtual objects and AR elements (like detected planes) with transparency, allowing the real-world camera feed to remain visible, facilitating the "see-through" effect.

## 4. Project Development & Challenges

The development process involved addressing several technical challenges to refine the application's functionality and improve its architectural integrity.

*   **4.1. Visual Obscuration of Real-World View:**
    *   **Challenge:** Initial implementations resulted in AR visualizations (e.g., detected planes) completely blocking the live camera feed, hindering the "see-through" experience.
    *   **Solution:** The material (`ARPlaneMaterial.mat`) used for rendering detected planes was modified to employ a transparent shader and a `_BaseColor` with a low alpha value. This allowed the virtual planes to be visible for interaction while still permitting the real-world camera feed to show through.

*   **4.2. Code Redundancy and Architectural Complexity:**
    *   **Challenge:** The codebase exhibited two parallel systems for handling AR functionalities (one in `UIManager.cs` + `TapToPlaceARController.cs` and another in `GeospatialTestManager.cs`). This redundancy led to confusion, increased maintenance, and potential for inconsistent behavior.
    *   **Solution:** A major consolidation effort was undertaken. All core AR testing mode logic, including model selection, placement, and scaling, was merged into a single, authoritative script: `GeospatialTestManager.cs`. Redundant scripts (`UIManager.cs`, `TapToPlaceARController.cs`, `AppManager.cs`, `ModeController.cs`, `TestingUIManager.cs`) were subsequently removed.

*   **4.3. Editor Script Conflicts and Dependency Issues:**
    *   **Challenge:** An editor script (`ARGeospatialCreatorOriginEditor.cs`) within the ARCore Extensions package was throwing exceptions related to a missing Cesium dependency, even though Cesium was not required for runtime functionality. This indicated a lingering editor-only dependency.
    *   **Solution:** The unused `geospatialOrigin` GameObject field and its associated conditional logic were removed from `HighAccuracySceneManager.cs`. This prevented the problematic editor script from attempting to inspect a non-existent or conflicting component, resolving the exception without modifying core package files.

*   **4.4. API Deprecation and Code Modernization:**
    *   **Challenge:** The project contained numerous warnings (`CS0618`) due to the use of deprecated Unity and Mapbox SDK API calls (e.g., `Object.FindObjectOfType`, `UnityWebRequest.isNetworkError`).
    *   **Solution:** All identified deprecated API calls were updated to their modern equivalents (e.g., `Object.FindFirstObjectByType`, `UnityWebRequest.Result.ConnectionError`), ensuring future compatibility and adherence to current best practices.

*   **4.5. UI Integration for Enhanced Control:**
    *   **Challenge:** Seamlessly integrating user controls like model selection dropdowns and scaling sliders.
    *   **Solution:** The logic for populating and managing these UI elements was integrated directly into `GeospatialTestManager.cs`. This enables dynamic selection of utility models and real-time adjustment of their scale, with scale preferences saved per model.

## 5. Implementation Details & Outputs

The refined AR application now operates with a consolidated architecture. `GeospatialTestManager.cs` orchestrates the AR experience in "Testing Mode," managing:

*   **Plane Detection:** Utilizes `ARPlaneManager` to accurately detect horizontal and vertical surfaces in the environment.
*   **Model Selection:** Presents users with a dropdown to select different utility models (e.g., "Model Root (Main Building)", "Floor Utilities (Walls & Floor)").
*   **Model Placement:** Enables interactive placement of the selected 3D models onto detected planes via touch input, with an initial auto-placement feature.
*   **Model Scaling:** Provides a slider for real-time scaling of placed models, with individual scale preferences saved using `PlayerPrefs` for each model.
*   **Camera Feed Integration:** Ensures the real-world camera feed is always visible beneath the AR overlays.

The primary output is a compelling AR visualization where BIM and Lidar data (represented by the 3D models) are seamlessly integrated into the user's view, creating an intuitive "X-ray vision" effect for hidden utilities.

## 6. Conclusion & Future Work

This project has successfully developed a robust AR application capable of enhancing underground utilities documentation through real-time visualization of BIM and Lidar data. By addressing core technical challenges, consolidating the codebase, and integrating intuitive user controls, the application provides a strong foundation for future advancements. The initial objectives of ensuring clear camera feed, accurate placement, and interactive model selection have been fully met from a code perspective.

To further elevate this project to an "industry-level" solution and expand its capabilities for research and practical deployment, the following areas for future work are recommended:

*   **Robust Error Handling & User Feedback:** Implement sophisticated user-facing messages and visual cues for AR state changes, tracking issues, and geospatial accuracy.
*   **Advanced Geospatial Data Integration:** Integrate external high-precision GNSS/RTK systems for centimeter-level localization accuracy. Develop a dedicated Coordinate Transformation Manager for seamless conversions between various geospatial reference systems and enable visualization of positional uncertainty.
*   **Scene Persistence:** Implement mechanisms to save and load the state of AR sessions, including the precise placement, orientation, and scale of all placed models and potentially AR anchors across multiple sessions.
*   **Dynamic UI Management:** Develop a more programmatic and less error-prone system for UI element assignment, reducing reliance on manual Editor configuration.
*   **Advanced AR Session Management & Recovery:** Implement robust logic to gracefully handle AR tracking loss, session pauses/resumes, and device-specific AR quirks, providing clear user guidance throughout.
*   **Performance Optimization:** Employ object pooling, mobile-optimized shaders, and efficient draw call management to ensure smooth performance across a range of AR-capable devices.
*   **Enhanced Code Modularity:** Continue refactoring the central `GeospatialTestManager.cs` into smaller, more specialized components (e.g., `ModelPlacementController`, `UISystemManager`, `GameStateManager`) to further improve code clarity and maintainability.
*   **Lidar Data Processing & Visualization:** Investigate real-time processing and efficient rendering techniques for dense Lidar point clouds directly within the AR environment, rather than just using pre-processed models.

## 7. Acknowledgements

This project utilizes the Unity game engine, AR Foundation, Google ARCore Extensions, and the Mapbox SDK for its core functionalities. The architectural improvements and problem-solving methodologies were informed by best practices in software engineering and AR development.
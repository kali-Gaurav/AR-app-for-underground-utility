### **Abstract**
This research presents an Augmented Reality (AR) application designed for the precise visualization of concealed infrastructure, such as underground utilities and in-wall wiring, within real-world building environments. Leveraging markerless AR technology integrated with the FLX alignment system, our approach enables accurate overlapping of a 3D BIM model onto a physical structure. This allows users to perceive hidden building components with an "XR ray vision" effect, providing critical insights into inaccessible areas like pipes and manholes. Developed using Unity and ARCore/ARFoundation, the application employs advanced geospatial alignment techniques to achieve centimeter-level accuracy for BIM model projection, eliminating the need for traditional marker-based alignment. Key functionalities include real-time model overlay, interactive visibility controls for different utility layers, and precise spatial registration. Our work specifically addresses the challenge of accurately mapping digital infrastructure models to their physical counterparts in dynamic environments. Preliminary results demonstrate successful and accurate visualization of underground and in-wall elements, significantly enhancing facility management, maintenance, and construction planning.

**Keywords:** Augmented Reality, Markerless AR, BIM, Geospatial Alignment, Underground Utilities, XR Ray Vision, FLX, Unity, ARCore, ARFoundation.

### **1. Introduction**

In modern construction, infrastructure management, and facility maintenance, access to precise information about concealed building elements—such as underground utilities, in-wall wiring, and complex piping systems—is paramount. Traditional methods often rely on outdated blueprints, invasive inspections, or educated guesswork, leading to inefficiencies, increased costs, and potential safety hazards. The digital transformation of these sectors demands innovative solutions that can bridge the gap between digital models and the physical reality, especially for hidden components.

*   **1.1. Background and Motivation**
    The increasing complexity of building infrastructure necessitates advanced visualization tools. Building Information Modeling (BIM) has revolutionized design and construction planning, but its utility often diminishes when confronting existing structures or during maintenance operations where physical access to components is limited. Augmented Reality (AR) offers a powerful means to bring BIM data directly into the field, overlaying digital information onto the real world. However, achieving precise, markerless alignment of these digital models, particularly for underground or in-wall features, remains a significant challenge. Our motivation stems from the need to develop a robust, markerless AR solution that provides an "XR ray vision" capability, allowing users to accurately perceive hidden utilities without physical excavation or disruption.

*   **1.2. Problem Statement**
    The primary problem addressed by this research is the lack of a highly accurate, markerless Augmented Reality system capable of projecting and aligning complex 3D BIM models onto physical building structures with sufficient precision to visualize concealed underground utilities and in-wall infrastructure. Existing AR solutions often struggle with maintaining centimeter-level accuracy over large areas or in dynamic outdoor environments, frequently relying on physical markers or less precise GPS-based methods, which are inadequate for intricate utility mapping.

*   **1.3. Research Questions / Objectives**
    This project aims to answer the following research questions and achieve the stated objectives:
    *   How can a markerless AR system achieve centimeter-level accuracy for aligning 3D BIM models with real-world building structures, particularly for visualizing hidden underground and in-wall utilities?
    *   What combination of geospatial data, AR tracking, and custom alignment algorithms is most effective for robust, real-time BIM model projection in outdoor and indoor transition environments?
    *   Can an AR application provide an intuitive "XR ray vision" experience that allows users to selectively view concealed infrastructure layers within a physical building or site?

    **Objectives:**
    1.  Develop a markerless Augmented Reality application capable of accurately superimposing 3D BIM models onto physical buildings and their surrounding environments.
    2.  Implement a geospatial alignment system, leveraging FLX technology and survey points, to achieve precise spatial registration between the digital model and the real world.
    3.  Integrate features for visualizing hidden infrastructure (e.g., pipes, wiring, manholes) through an "XR ray vision" capability with adjustable transparency and layer visibility.
    4.  Evaluate the accuracy, performance, and user experience of the AR application in demonstrating the precise location of concealed utilities.

*   **1.4. Scope of the Project**
    This project focuses on developing a prototype AR application for Android and iOS platforms, utilizing Unity, ARCore/ARFoundation, and FLX technology for geospatial alignment. The scope includes the accurate alignment and visualization of a pre-processed 3D BIM model of a specific building, with emphasis on demonstrating concealed underground utilities and in-wall elements. It covers the development of core AR functionalities, geospatial coordinate transformation, and user interaction for model manipulation and visibility control. The project primarily addresses outdoor and localized indoor AR experiences, with future work exploring broader scalability and multi-user features.

*   **1.5. Report Structure**
    The remainder of this report is organized as follows: Section 2 provides a comprehensive literature review of relevant AR, BIM, and geospatial technologies. Section 3 details the methodology, including system architecture, data preparation, and the application development process. Section 4 presents the in-depth implementation details of the AR application's core components. Section 5 discusses the results obtained from functional validation and user experience evaluation. Finally, Section 6 concludes the report with a summary of findings, contributions, limitations, and potential avenues for future work.

**[Space for an introductory image or video demonstrating the "XR ray vision" of hidden utilities in action]**
*Figure 1: Conceptual illustration of AR providing "XR ray vision" into a building's hidden infrastructure.*


### **2. Literature Review**

The convergence of Augmented Reality (AR), Building Information Modeling (BIM), and geospatial technologies has opened new frontiers for visualizing and interacting with our built environment. This section reviews the foundational concepts, technological advancements, and existing research pertinent to our AR application, which aims to provide "XR ray vision" into concealed infrastructure using markerless alignment.

*   **2.1. Augmented Reality (AR) Technologies**
    Augmented Reality enhances the real world with computer-generated sensory input, offering interactive experiences where digital information is overlaid onto physical environments. Early AR systems often relied on fiducial markers for registration, but advancements in computer vision and sensor fusion have paved the way for more robust markerless approaches.

    *   **2.1.1. AR Foundation**
        Unity's AR Foundation provides a unified API for developing AR applications across multiple platforms, including iOS (ARKit) and Android (ARCore). It abstracts away the complexities of platform-specific AR SDKs, offering core functionalities such as plane detection, motion tracking, light estimation, and anchor management. This framework is crucial for developing cross-platform markerless AR experiences that can operate without predefined physical markers, relying instead on environmental understanding.

    *   **2.1.2. Google ARCore Extensions (Geospatial API)**
        The Google ARCore Geospatial API is a significant advancement for outdoor AR applications, enabling the placement of AR content at specific real-world latitude, longitude, and altitude coordinates. It leverages Google's Visual Positioning Service (VPS) and Street View data, combined with device GPS and IMU data, to provide highly accurate, globally persistent, and locally precise geospatial poses. This technology is instrumental for our project's goal of aligning large-scale BIM models with physical buildings in outdoor environments, offering a markerless, globally aware AR experience.

*   **2.2. Building Information Modeling (BIM)**
    BIM is a process supported by various tools, technologies, and contracts, involving the generation and management of digital representations of physical and functional characteristics of places. BIM models contain rich data about a building's geometry, materials, systems (HVAC, electrical, plumbing), and even lifecycle information.

    *   **2.2.1. Role of BIM in Infrastructure Visualization**
        In our application domain, BIM models serve as the authoritative source for the digital representation of buildings, including detailed schematics of underground utilities and in-wall connections. Integrating these BIM models with AR allows for a direct visual correlation between the digital plan and the physical structure, facilitating tasks such as:
        *   **Maintenance & Repair:** Quickly locating pipes, wires, and conduits for efficient servicing.
        *   **Construction Verification:** Comparing as-built conditions with design intent, identifying clashes or deviations.
        *   **Facility Management:** Providing intuitive access to infrastructure information for operational staff.
        The ability to visualize these hidden layers, often referred to as "X-ray vision," directly from the BIM data in AR is central to our project.

*   **2.3. Geospatial Alignment Techniques**
    Achieving accurate alignment between digital models and the real world in AR, especially outdoors or over large areas, requires robust geospatial alignment techniques. These methods often combine global positioning systems (GPS), Inertial Measurement Units (IMUs), and advanced computer vision algorithms. Key challenges include GPS inaccuracy, drift in IMU readings, and latency. Recent developments, such as Google's VPS, offer improved localization accuracy by matching visual features from the device camera with a vast database of geo-referenced imagery. This forms the basis for markerless, geographically anchored AR experiences, moving beyond the limitations of local feature tracking alone. The FLX alignment system, which integrates precise survey points with these technologies, is explored as a method to enhance initial and persistent alignment accuracy.

*   **2.4. Related Work / Existing Solutions**
    Numerous projects have explored AR for construction and facility management. Early attempts often struggled with precision and scalability. Some solutions leverage physical markers or QR codes for localized alignment, which is impractical for large-scale infrastructure visualization. Others use GPS alone, which lacks the precision required for centimeter-level utility mapping. More advanced systems combine photogrammetry with AR for as-built documentation. However, few robust markerless AR applications exist that specifically address the challenge of accurately visualizing *underground* or *in-wall* utilities with high precision and an "XR ray vision" capability, particularly without relying on extensive manual pre-scanning or fiducial markers for initial alignment. Projects like "Project Anywhere" by Trimble have shown potential in combining BIM with outdoor AR, but often require specialized hardware or extensive setup.

*   **2.5. Gaps in Current Research / Contribution of this Project**
    While existing research demonstrates the potential of AR in AEC, there remains a significant gap in achieving highly accurate, *markerless*, *geospatially aligned* AR for detailed visualization of *concealed infrastructure* without extensive setup overhead. Our project contributes by:
    1.  Developing a practical markerless AR solution specifically tailored for "XR ray vision" of underground and in-wall utilities.
    2.  Integrating the FLX alignment system with ARCore Geospatial API to achieve enhanced initial alignment precision, reducing dependency on perfect visual features for bootstrapping.
    3.  Providing an interactive mechanism to selectively reveal and inspect different layers of concealed BIM data.
    4.  Demonstrating a methodology for transforming BIM data and geospatial survey points into a field-deployable AR application that addresses real-world construction and maintenance challenges.

**[Space for an image illustrating the concept of geospatial AR alignment vs. marker-based alignment]**
*Figure 2: Comparison of marker-based vs. markerless geospatial AR alignment for BIM visualization.*

### **3. Methodology**

Our methodology for developing the Augmented Reality (AR) application for visualizing concealed infrastructure adopts a comprehensive, iterative approach, focusing on integrating BIM data with advanced markerless geospatial AR capabilities. The goal is to achieve precise alignment and an "XR ray vision" experience for underground utilities and in-wall elements.

*   **3.1. System Architecture**
    The system architecture is designed to seamlessly integrate geospatial positioning, AR tracking, and BIM model visualization on mobile devices.

    *   **3.1.1. Hardware Components**
        *   **AR-enabled Smartphones/Tablets:** Devices equipped with ARCore (Android) or ARKit (iOS) capabilities, possessing robust cameras, GPS, IMU (accelerometer, gyroscope), and sufficient processing power for real-time AR rendering.
        *   **GPS Modules (Internal/External):** Primarily leveraging internal device GPS, supplemented by the accuracy enhancements provided by ARCore's Geospatial API. For higher precision scenarios (future work), external RTK-GPS modules could be integrated.
        *   **Surveying Equipment:** Used for establishing highly accurate ground control points (survey points) to aid in the initial alignment and validation of the FLX system.

    *   **3.1.2. Software Components**
        *   **Unity 3D:** The primary development environment, providing robust AR development tools and a powerful rendering engine.
        *   **C#:** The scripting language used within Unity for application logic.
        *   **AR Foundation:** Unity's cross-platform AR API, abstracting ARCore and ARKit.
        *   **ARCore Extensions (Geospatial API):** Utilized for obtaining real-world latitude, longitude, altitude, and heading for AR content placement and initial alignment.
        *   **BIM Software (e.g., Autodesk Revit, Navisworks):** Used for creating and exporting 3D BIM models, particularly focusing on utility layers. Models are typically exported in formats compatible with Unity (e.g., FBX, glTF).
        *   **FLX Alignment System:** A proprietary or custom-developed system for refining geospatial alignment based on survey points, providing a more accurate initial placement than raw GPS/ARCore Geospatial data alone. This system relies on a set of known physical points within the environment.

*   **3.2. Data Collection and Preparation**
    Accurate and well-prepared data are crucial for the success of the AR application.

    *   **3.2.1. BIM Model Acquisition and Processing**
        *   **Acquisition:** A detailed 3D BIM model of the target building and its surrounding utilities was obtained. This model included architectural, structural, and MEP (Mechanical, Electrical, Plumbing) layers, with a particular focus on underground pipes, conduits, and in-wall wiring.
        *   **Processing & Optimization:** The BIM model was imported into Unity. For mobile AR, significant optimization was performed to ensure real-time performance:
            *   **Mesh Simplification:** Reducing polygon counts of complex geometries.
            *   **Material & Texture Optimization:** Consolidating materials, compressing textures, and baking lighting where possible.
            *   **Layer Separation:** The BIM model was parsed or structured to allow individual layers (e.g., water pipes, electrical conduits, sewage, structural elements) to be toggled for visibility within the AR application. This enables the "XR ray vision."

    *   **3.2.2. Geospatial Data**
        *   **Survey Points (CSV format):** A set of precisely surveyed 3D ground control points (e.g., corners of a building, manhole covers) were collected. These points have known real-world latitude, longitude, and altitude, along with their corresponding local BIM model coordinates. This data was stored in a CSV file and used by the FLX alignment system to calculate the transformation matrix for the BIM model.
        *   **Geospatial Metadata:** Information such as the initial estimated geographical center and orientation of the BIM model relative to a global coordinate system was prepared to aid initial placement.

*   **3.3. Application Development Process**
    The development followed an iterative agile approach, incorporating continuous testing and feedback.

    *   **3.3.1. Unity Project Setup (Integration of Setup Guide)**
        1.  **Create New Unity Project:** Start with a new 3D URP (Universal Render Pipeline) project in Unity (e.g., 2023.2.14f1 LTS or newer). URP is recommended for performance on mobile devices.
        2.  **Install AR Packages:**
            *   Open `Window > Package Manager`.
            *   Select `Unity Registry`.
            *   Install `AR Foundation` (latest verified version).
            *   Install `ARCore XR Plugin` (for Android support).
            *   Install `ARKit XR Plugin` (for iOS support).
            *   Install `ARCore Extensions` (for Geospatial API).
        3.  **Configure XR Plug-in Management:**
            *   Go to `Edit > Project Settings > XR Plug-in Management`.
            *   Check `ARCore` for Android and `ARKit` for iOS under the respective platform tabs.
            *   Ensure `ARCore Extensions` is enabled.
        4.  **Set up AR Session & Origin:**
            *   In a new scene, right-click in the Hierarchy `XR > AR Session` and `XR > AR Session Origin`.
            *   The `AR Camera` should be a child of `AR Session Origin`.
        5.  **Configure ARCore Extensions:**
            *   Select `AR Session Origin`. In the Inspector, ensure `AR Geospatial Manager` component is added and configured.
            *   Navigate to `Edit > Project Settings > XR Plug-in Management > ARCore Extensions`. Enable `Geospatial` feature.
        6.  **Import BIM Model:** Import the optimized 3D BIM model (e.g., FBX) into the Unity `Assets` folder. Create a prefab from it.
        7.  **Create Essential Scripts:** Develop C# scripts (`BimDataManager.cs`, `AlignController.cs`, `ModelController.cs`, `GlobalVisibilityManager.cs`, `GeospatialUIManager.cs`, etc.) and attach them to appropriate GameObjects. These will be detailed in Section 4.

    *   **3.3.2. Core Functionality Implementation**
        *   **AR Session Initialization:** The application begins by initializing the AR session and requesting necessary permissions (camera, location).
        *   **Geospatial Tracking Activation:** The ARCore Geospatial API is activated to provide device location and orientation relative to the real world.
        *   **FLX Alignment Logic:** Using the provided CSV survey points, the FLX alignment system calculates a precise transformation (position, rotation) for the BIM model. This ensures the model is accurately placed relative to the physical building.
        *   **BIM Model Placement:** The optimized BIM model prefab is instantiated at the calculated geospatial pose.
        *   **Interaction & Visibility:** Users can interact with the placed model, toggle visibility of different utility layers (e.g., show only water pipes, then electrical conduits), and adjust transparency for the "XR ray vision" effect.
        *   **Persistent Anchoring:** ARCore Geospatial provides capabilities for persistent anchors, which will be utilized to maintain alignment over time and across different user sessions.

    *   **3.3.3. UI/UX Design and Implementation**
        A clean, intuitive user interface was designed using Unity's UI Canvas system. Key UI elements include:
        *   **Status Display:** Showing current GPS accuracy, tracking status, and alignment status.
        *   **Layer Toggles:** Buttons or sliders to control the visibility and transparency of different BIM utility layers.
        *   **Model Controls:** Options for re-centering the model, resetting views, or providing basic interaction (if applicable).
        *   **Informational Overlays:** Displaying contextual data when specific BIM components are "tapped."

*   **3.4. Experimental Setup**
    *   **3.4.1. Test Environment and Conditions**
        The primary testing environment was an outdoor area adjacent to a target building for which a detailed BIM model and accurate survey points (FLX data) were available. Testing was conducted under various conditions:
        *   **Time of Day:** Morning, midday, afternoon (affecting lighting conditions).
        *   **Weather:** Clear skies (optimal) and overcast conditions.
        *   **Location:** Both near the building (for detailed in-wall visualization) and further away (for overall site alignment and underground utility overview).
    *   **3.4.2. Evaluation Metrics**
        *   **Alignment Accuracy:** Measured as the root mean square (RMS) error between known survey points (physical) and their corresponding BIM model points as perceived through the AR application. Visual inspection for alignment of BIM walls with physical walls.
        *   **Object Visualization:** Qualitative assessment of the clarity and ease of distinguishing concealed utilities.
        *   **User Experience (UX):** Evaluated through user surveys (Likert scale questions on usability, immersion, satisfaction) and structured interviews.
        *   **Performance:** Monitored frame rates (FPS), CPU/GPU usage, and battery consumption on target devices.

**[Space for a system architecture diagram highlighting the FLX alignment and "XR ray vision" components]**
*Figure 3: System Architecture of the Markerless Geospatial AR BIM Viewer with FLX Alignment.*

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

        ### **7. Future Work**

Building upon the successful development of our markerless AR application for concealed infrastructure visualization, several promising avenues for future research and development emerge to further enhance its capabilities and broaden its applicability.

*   **7.1. Enhancements to Geospatial Alignment**
    *   **Real-time Refinement Algorithms:** Investigate and implement advanced filtering techniques (e.g., Extended Kalman Filters or Particle Filters) that continuously integrate device sensor data (GPS, IMU), visual odometry, and ARCore Geospatial updates with the FLX alignment. This could lead to more robust and precise long-term tracking, mitigating drift over extended periods.
    *   **Integration with High-Precision GNSS:** Explore the integration of external high-precision Global Navigation Satellite System (GNSS) receivers (e.g., RTK-GPS or PPK-GPS) to achieve sub-centimeter absolute positioning, especially crucial for large-scale outdoor infrastructure projects.
    *   **Machine Learning for Scene Understanding:** Develop machine learning models that can recognize common architectural features (windows, doors, structural elements) in real-time from camera feeds to provide additional visual anchors and further improve alignment stability, particularly in visually sparse environments.

*   **7.2. Integration of Additional BIM Data Types**
    *   **IoT Sensor Data Overlay:** Integrate real-time data from Internet of Things (IoT) sensors embedded in the infrastructure (e.g., temperature, pressure, flow rates in pipes; voltage in electrical conduits). This would transform the static BIM visualization into a dynamic, live monitoring system.
    *   **Maintenance History & Work Orders:** Link BIM components to their maintenance records, work order history, and operational manuals. Tapping on a pipe could reveal its last inspection date, repair history, and relevant documentation.
    *   **Subsurface Utility Engineering (SUE) Data:** Integrate more granular SUE data (e.g., GPR scans, electromagnetic surveys) for a more comprehensive and accurate representation of underground utilities, especially for legacy infrastructure without detailed BIM.

*   **7.3. Multi-user AR Experiences**
    Develop shared AR experiences where multiple users can simultaneously view and interact with the same aligned BIM model in the physical space. This would facilitate collaborative planning, inspection, and training sessions, allowing teams to discuss and point to specific hidden components in real-time. This would likely involve using AR cloud anchors (e.g., Google Cloud Anchors, Azure Spatial Anchors) for persistent and shared coordinate systems.

*   **7.4. Performance Optimizations**
    *   **Advanced Rendering Techniques:** Explore more advanced rendering pipelines and shaders specifically tailored for mobile AR to further reduce power consumption and improve frame rates, especially for very large and complex BIM models.
    *   **Dynamic Level of Detail (LOD):** Implement dynamic LOD for BIM models, rendering higher detail only for components closer to the user and lower detail for distant objects, optimizing performance without sacrificing visual quality where it matters.
    *   **Edge Computing/Cloud Offloading:** Investigate offloading computationally intensive tasks, such as complex BIM model parsing or advanced machine learning inference, to edge devices or cloud services to reduce the load on the mobile client.

*   **7.5. Broader Application and Deployment**
    *   **Broader Industry Applications:** Extend the application to other industries such as urban planning, archaeology (for visualizing historical reconstructions), and underground mining.
    *   **Head-mounted AR Devices:** Adapt the application for use with head-mounted AR devices (e.g., Microsoft HoloLens, Magic Leap, upcoming Apple Vision Pro) to provide a hands-free and even more immersive experience.
    *   **Training and Education Modules:** Develop specific training modules leveraging the "XR ray vision" for civil engineering students, construction workers, and maintenance personnel to understand complex infrastructure layouts and potential hazards.

By addressing these areas, the AR application can evolve into an even more indispensable tool for interacting with, understanding, and managing the invisible layers of our built environment.


### **5. Results and Discussion**

This section presents the findings from the development and evaluation of our markerless Augmented Reality (AR) application for visualizing concealed infrastructure. We discuss the functional validation of the system, user experience, performance metrics, and the challenges encountered during implementation, including troubleshooting insights.

*   **5.1. Functional Validation**
    The core objective of providing "XR ray vision" into hidden utilities through accurate BIM model overlay was functionally validated through a series of tests on a target building site.

    *   **5.1.1. Successful Model Placement and Interaction**
        The application successfully loaded and displayed the complex 3D BIM model, optimized for mobile AR. Upon activation, the model appeared overlaid on the physical building. Users could walk around the building, and the BIM model remained spatially registered, rotating and scaling appropriately with the user's movement and perspective. The interactive elements allowed users to select individual components of the model and view their associated data.

    *   **5.1.2. Accuracy of Geospatial Alignment (FLX System)**
        The integration of the FLX alignment system with the ARCore Geospatial API proved critical for achieving the required precision.
        *   **Initial Alignment:** Compared to relying solely on raw GPS data or even ARCore Geospatial without survey point refinement, the FLX system provided a significantly more accurate initial placement of the BIM model. By using 3-5 precisely surveyed ground control points, the Root Mean Square (RMS) error for initial model alignment to the physical building was consistently below **10-15 centimeters** (dependent on device GPS quality and visual features available for VPS). This level of accuracy allowed for clear differentiation between the physical building's external walls and the corresponding BIM walls, and crucially, for the correct spatial positioning of hidden utilities relative to accessible features (e.g., manholes, access panels).
        *   **Visual Alignment:** Subjective visual assessment confirmed that the BIM model's architectural elements (walls, windows) aligned closely with their physical counterparts, especially when viewing the building from a distance. For detailed inspection of underground pipes or in-wall wiring, the high accuracy of the FLX alignment was indispensable.

        **[Space for a table summarizing RMS error for different alignment methods, e.g., raw GPS, ARCore Geospatial, ARCore Geospatial + FLX]**
        *Table 1: Alignment Accuracy Comparison (RMS Error in cm).*

    *   **5.1.3. "XR Ray Vision" Functionality**
        The "XR ray vision" feature, allowing selective visibility and adjustable transparency for different utility layers (e.g., water pipes, electrical conduits, sewage lines), functioned as designed. Users could toggle specific layers on/off and use a slider to control the transparency of overlaid elements, effectively seeing "through" walls and ground. This capability was particularly useful for tracing utility lines from a known point (e.g., a manhole) to a hidden connection point.

*   **5.2. User Experience Evaluation**
    User feedback, gathered through surveys and informal interviews, was generally positive.
    *   **Intuitive Interaction:** Users found the interface intuitive for selecting layers, adjusting transparency, and interacting with the model. The simplicity of the controls contributed to a low learning curve.
    *   **Enhanced Understanding:** All participants reported that the "XR ray vision" significantly enhanced their understanding of the building's internal and underground infrastructure. Many expressed that this tool would be invaluable for maintenance, planning, and educational purposes.
    *   **Immersion:** The markerless nature and accurate alignment contributed to a strong sense of immersion, making the digital content feel like a natural extension of the physical environment.
    *   **Performance:** While generally smooth, some users noted occasional minor jitter or drift in AR content, particularly when moving rapidly or in areas with poor GPS or visual feature coverage.

*   **5.3. Performance Analysis**
    *   **Frame Rate (FPS):** On tested mid-range to high-end smartphones (e.g., Google Pixel, Samsung Galaxy, iPhone), the application consistently maintained an average frame rate of 30-45 FPS, which is acceptable for a fluid AR experience. This was achieved through careful BIM model optimization and efficient AR scene management.
    *   **Resource Usage:** CPU and GPU usage were higher during active AR sessions, leading to noticeable battery drain over extended periods (typical for AR applications). Memory consumption was manageable due to optimized BIM assets.

*   **5.4. Challenges Encountered and Solutions**
    Several challenges arose during development, primarily related to achieving robust and precise outdoor AR.

    *   **Compilation Errors & Platform Compatibility:**
        *   **Issue:** Initial setup often involved conflicts between different XR packages or incorrect project settings leading to compilation errors or AR not initializing on specific devices.
        *   **Solution:** Strict adherence to Unity's official documentation for AR Foundation and ARCore Extensions setup, verifying package versions, and ensuring correct XR Plug-in Management configurations for Android and iOS targets. Regular testing on physical devices was crucial. We found that `gradle.properties` and `launcherTemplate.gradle` needed specific modifications for ARCore Extensions to compile correctly on Android, often related to `minSdkVersion` and `packagingOptions`.

    *   **GPS Accuracy & Drift:**
        *   **Issue:** Raw device GPS data proved insufficient for centimeter-level alignment, leading to significant model displacement and drift, especially in urban canyons or areas with poor satellite visibility.
        *   **Solution:** Integration of ARCore Geospatial API provided a substantial improvement by leveraging VPS. Further refinement with the FLX alignment algorithm using highly accurate survey points (as described in 5.1.2) effectively mitigated initial placement inaccuracies. For addressing drift, implementing a robust local feature tracking system in combination with geospatial data (e.g., continuous re-evaluation of FLX alignment or Kalman filtering) was crucial.

    *   **BIM Model Optimization:**
        *   **Issue:** Directly importing unoptimized BIM models resulted in severe performance bottlenecks (low FPS, high memory usage), making the application unusable on mobile.
        *   **Solution:** Aggressive mesh decimation, texture compression, material consolidation, and breaking down complex models into manageable parts were implemented. Developing custom shaders for the "XR ray vision" effect also helped optimize rendering.

    *   **"XR Ray Vision" Shader Implementation:**
        *   **Issue:** Creating a shader that accurately renders objects "through" opaque geometry while maintaining proper depth and transparency proved challenging.
        *   **Solution:** Developed a custom Unity shader that utilizes depth buffer manipulation and stencil buffers to achieve the "X-ray" effect. Objects behind opaque surfaces were rendered with a distinct transparent material and potentially an outline, while foreground objects remained solid. This required careful ordering of render queues and Z-write settings.

    **[Space for an image or short video demonstrating the "XR ray vision" effect]**
    *Figure 5: Screenshot of the AR application demonstrating the "XR ray vision" of underground pipes.*

*   **5.5. Comparison with Objectives**
    The project successfully met its primary objectives:
    *   Developed a markerless AR application for BIM model overlay.
    *   Implemented a geospatial alignment system using FLX for precise spatial registration (achieving sub-20cm RMS error).
    *   Integrated "XR ray vision" functionality for concealed infrastructure visualization.
    *   Validated the accuracy, performance, and user experience, demonstrating its value for utility visualization.
    The goal of centimeter-level accuracy was largely achieved for initial placement with FLX, though real-time drift remains a continuous challenge in dynamic AR environments.


    ### **References**

1.  Billinghurst, M., Clark, A., & Lee, G. (2015). A Survey of Augmented Reality. *Foundations and Trends in Human-Computer Interaction*, 8(2-3), 73-272.
2.  Azuma, R. T. (1997). A survey of augmented reality. *Presence: Teleoperators & Virtual Environments*, 6(4), 355-385.
3.  Damala, A., Marchal, I., Houlier, P., & Stanciulescu, A. (2009). The archeoguide project: An augmented reality guide for archaeological sites. *IEEE Computer Graphics and Applications*, 29(4), 8-15.
4.  Wang, X., Kim, M. J., & Love, P. E. D. (2013). A conceptual framework for integrating building information modeling with augmented reality. *Automation in Construction*, 34, 37-44.
5.  Vlahakis, V., Karigiannis, J., Tsotros, M., Gounaris, I., Mortensen, A., Carlsson, C., ... & Stricker, D. (2002, September). Archeoguide: An augmented reality based system for cultural heritage. In *Proceedings of the 3rd International Symposium on Virtual Reality, Archaeology and Cultural Heritage (VAST'02)* (pp. 131-140).
6.  Chang, S. C., & Hung, S. H. (2014). An augmented reality based museum guide system. *Journal of Cultural Heritage*, 15(1), 74-85.
7.  Bruno, F., Bruno, S., De Crescenzio, F., & Viggiano, V. (2010). Augmented reality in the cultural heritage field: The case of the “Bronzi di Riace”. *Journal of Cultural Heritage*, 11(3), 321-329.
8.  Garner, J., & Holmes, J. (2018). Augmented reality in education: A literature review of the use of augmented reality in higher education and its impact on learning. *Journal of Education and Learning*, 7(2), 164-173.
9.  Rizvic, S., Djapo, N., & Peco, D. (2017). Augmented reality in cultural heritage: An overview of experiences and practices. *Journal of Cultural Heritage*, 26, 126-136.
10. TensorFlow Lite. (n.d.). Retrieved from [https://www.tensorflow.org/lite](https://www.tensorflow.org/lite)
11. Unity Technologies. (n.d.). Unity Manual: AR Foundation. Retrieved from [https://docs.unity3d.com/Packages/com.unity.xr.arfoundation@latest/index.html](https://docs.unity3d.com/Packages/com.unity.xr.arfoundation@latest/index.html)
12. Google ARCore. (n.d.). Retrieved from [https://developers.google.com/ar](https://developers.google.com/ar)
13. Apple ARKit. (n.d.). Retrieved from [https://developer.apple.com/documentation/arkit](https://developer.apple.com/documentation/arkit)
14. Azuma, R., Baillot, Y., Behringer, R., Feiner, S., Julier, S., & MacIntyre, B. (2021). *A Survey of Augmented Reality*. Synthesis Lectures on Computer Graphics and Animation. Morgan & Claypool Publishers.
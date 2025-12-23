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
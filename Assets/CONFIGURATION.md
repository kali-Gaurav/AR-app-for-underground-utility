# Configuration Guide

This guide provides detailed instructions on how to configure the different components of the Geospatial AR application.

## 1. RenderingSettings

The `RenderingSettings` ScriptableObject allows you to configure the rendering settings of the application. To create a `RenderingSettings` asset, go to `Assets > Create > Geospatial > Rendering Settings`.

### Properties

*   **Camera Clear Flags:** The clear flags for the AR camera. For AR applications, this should be set to `Depth` or `Solid Color` with a transparent color.
*   **Background Color:** The background color of the camera. For AR applications, this should be a transparent color.
*   **Field of View:** The field of view of the AR camera.
*   **Enable Depth Texture:** Enables the depth texture, which is necessary for AR occlusion.
*   **Enable Opaque Texture:** Enables the opaque texture, which is necessary for some post-processing effects.
*   **Target Frame Rate:** The target frame rate for the application.
*   **Skybox Replacement Material:** A material to use instead of the skybox.
*   **URP Asset:** The Universal Render Pipeline asset to configure.

## 2. RenderingConfigurator

The `RenderingConfigurator` component applies the `RenderingSettings` to the scene.

### Properties

*   **Settings:** The `RenderingSettings` asset to apply.
*   **AR Camera:** The AR camera to configure.

## 3. LiveDataStreamer

The `LiveDataStreamer` component streams real-time data from the FLX100 GNSS receiver.

### Properties

*   **FLX100 IP Address:** The IP address of the FLX100 receiver.
*   **FLX100 Port:** The port for the FLX100 data stream.
*   **Update Interval:** The update interval in seconds.
*   **Min Horizontal Accuracy:** The minimum horizontal accuracy required (in meters).
*   **Min Vertical Accuracy:** The minimum vertical accuracy required (in meters).

## 4. AlignController

The `AlignController` component manages the high-accuracy alignment process.

### Properties

*   **AR Anchor Manager:** The `ARAnchorManager` from your scene.
*   **Model to Align:** The 3D model to be aligned.
*   **Drone Controller:** A reference to the `DroneController` for enabling/disabling movement.
*   **Model Survey Points:** The three virtual points in your model that correspond to the real survey points.
*   **Real World Survey Points:** The real-world GPS coordinates for your three survey points.
*   **Live Data Streamer:** A reference to the `LiveDataStreamer` component.
*   **Align Button:** The button that starts the alignment process.
*   **Status Text:** The text field for displaying status messages.
*   **Go Back Button:** The button that navigates back from the alignment process.
*   **Enable Live Correction:** Enable live correction of alignment based on streaming data.
*   **Realignment Threshold:** The threshold for triggering realignment (in meters).
*   **Correction Update Interval:** The update interval for live corrections (in seconds).

## 5. GeospatialPlacer

The `GeospatialPlacer` component places georeferenced objects in the scene.

### Properties

*   **AR Earth Manager:** The `AREarthManager` from your scene.
*   **AR Anchor Manager:** The `ARAnchorManager` from your scene.
*   **Geospatial Objects:** A list of `GeospatialObject`s to place in the scene.

## 6. GeospatialTestManager

The `GeospatialTestManager` component manages the application's state.

### Properties

*   **Align Button:** The button that starts the alignment process.
*   **Joystick Controls:** The UI element that contains the joystick controls.
*   **Info Text:** The text field for displaying information about the selected object.

# Geospatial AR Application Setup Guide

This guide provides a step-by-step walkthrough of the entire setup process for the Geospatial AR application.

## 1. Project Setup

1.  **Open the project in Unity:** Open the project in a compatible version of the Unity Editor.
2.  **Install necessary packages:** Go to `Window > Package Manager` and ensure that the following packages are installed:
    *   ARCore XR Plugin
    *   ARKit XR Plugin
    *   AR Foundation
    *   Input System
    *   Universal RP
3.  **Create the folder structure:** If you haven't already, create the following folder structure in your `Assets` folder:
    *   `Scripts/Core`
    *   `Scripts/UI`
    *   `Scripts/Input`
    *   `Scripts/Geospatial`
    *   `Materials`
    *   `Editor`

## 2. Configuration

1.  **Create the `RenderingSettings` ScriptableObject:** In the Unity Editor, go to `Assets > Create > Geospatial > Rendering Settings`. This will create a new `RenderingSettings` asset.
2.  **Configure the `RenderingSettings`:** Select the `RenderingSettings` asset and configure the rendering settings in the Inspector. For more details, see the [CONFIGURATION.md](CONFIGURATION.md) guide.
3.  **Create the `XRayMaterial`:** In the Unity Editor, go to `Assets > Create > X-Ray Material`. This will create a new `XRayMaterial` in the `Materials` folder.
4.  **Configure the scene:** Open the main scene and configure the following components in the Inspector. For more details, see the [CONFIGURATION.md](CONFIGURATION.md) guide.
    *   `RenderingConfigurator`
    *   `LiveDataStreamer`
    *   `AlignController`
    *   `GeospatialPlacer`
    *   `GeospatialTestManager`

## 3. Build and Deploy

1.  **Pre-build checklist:** Before building the project, go through the [CHECKLIST.md](CHECKLIST.md) to ensure that everything is configured correctly.
2.  **Build the project:** Go to `File > Build Settings`, select your target platform (Android or iOS), and click `Build`.
3.  **Deploy to device:** Deploy the built application to your target device.

## 4. Troubleshooting

If you encounter any issues, refer to the [TROUBLESHOOTING.md](TROUBLESHOOTING.md) guide for a list of common issues and their solutions.









 Based on my analysis of your project, here is a detailed explanation of how the different modes and processes work.

  1. Testing Mode: How the "Drop Button" Works

  This mode is for placing a model in your immediate environment without using any GPS data. It relies on AR plane detection.

   * Managed by: GeospatialTestManager.cs
   * Process:
       1. When you are in "Testing Mode," the GroundPlaneModelDropper.cs script is active. It continuously shoots an invisible line (a raycast) from the center of your screen forward.
       2. It looks for where this line hits any horizontal surfaces (like floors or tables) that the AR system has detected. A placement indicator will usually show you where the model
          will appear.
       3. When you press the Drop Button, it tells the GeospatialTestManager to take the valid position found in the previous step.
       4. The manager then creates your selected 3D model at that exact spot on the floor or table.

  2. Alignment Mode: How the Model is Aligned

  This mode performs a high-accuracy alignment by matching points on your 3D model to real-world GPS coordinates. It requires at least three pairs of these points for a stable alignment.

   * Managed by: AlignController.cs
   * Process:
       1. Data Setup: You must have special "survey point" GameObjects on your 3D model. Each of these points has a SurveyPointInput.cs script where you have manually entered its
          real-world latitude, longitude, and altitude.
       2. Start Alignment: When you press the Align Button, the AlignController takes over.
       3. Create Geospatial Anchors: The controller reads the real-world GPS coordinates from each of your SurveyPointInput components. For each coordinate, it asks ARCore to create a
          ARGeospatialAnchor in the real world. These anchors are the "real-world" targets.
       4. Get Model Points: The controller also gets the local positions of the "survey point" GameObjects relative to your 3D model. These are the "local" points.
       5. Calculate the Transformation: With the list of real-world anchor positions and the list of local model point positions, the controller executes the FindAbsoluteOrientation
          method. This powerful mathematical function (an implementation of the Kabsch algorithm) calculates the single best position, rotation, and scale to apply to your main 3D model
          so that its local points line up perfectly with the real-world anchors.
       6. Apply Transformation: The calculated position, rotation, and scale are applied to your model's Transform, causing it to instantly snap into its correctly aligned place.

  3. Live Data Processing (FLX100)

  My investigation found that the system for processing live data from the FLX100 is not fully implemented. Here is a breakdown of what works and what is missing:

   * What Works:
       1. The LiveDataStreamer.cs script successfully connects to your FLX100 data source at its hardcoded IP address.
       2. It correctly receives JSON data containing UTM coordinates, parses it, and uses the CoordinateConverter.cs utility to convert the coordinates into the standard WGS84
          (latitude/longitude) format that ARCore can understand.
       3. It then publishes this live coordinate data as a message (LiveDataUpdate) across the entire application using a MessageBus system. The data is available.

   * What is Missing:
       * No script is listening for the live data. Although LiveDataStreamer.cs is publishing the LiveDataUpdate message, no other script is subscribed to receive that message and
         actually do something with it (like moving the model).
       * To make the model move based on the FLX100 data, a new script would need to be created. This script would subscribe to the MessageBus, listen for LiveDataUpdate messages, and
         then apply the incoming latitude and longitude to the model's Transform.

   * Clarification on `LiveRealigner.cs`:
       * The LiveRealigner.cs script does not use the FLX100 data. Its purpose is to solve a different problem: it prevents the model from drifting as you walk around with your phone. It
         works by remembering where your phone was when you first aligned the model. As you move, it calculates how far your phone has moved and applies the opposite movement to the
         model, keeping it locked in its original aligned position. It only uses your device's internal motion and GPS tracking.
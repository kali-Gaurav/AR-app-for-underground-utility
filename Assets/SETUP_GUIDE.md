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

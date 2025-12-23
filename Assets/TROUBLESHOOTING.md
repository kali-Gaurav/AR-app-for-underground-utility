# Troubleshooting Guide

This guide provides a list of common issues, their possible causes, and step-by-step solutions.

## 1. Camera feed is not visible

### Possible Causes

*   The camera clear flags are not set correctly.
*   The background color of the camera is not transparent.
*   The URP asset is not configured correctly.
*   The ARCore/ARKit plug-in is not enabled.

### Solutions

1.  **Check the `RenderingSettings`:**
    *   Open your `RenderingSettings` ScriptableObject.
    *   Ensure that `Camera Clear Flags` is set to `Depth` or `Solid Color`.
    *   If `Camera Clear Flags` is set to `Solid Color`, ensure that `Background Color` is set to a transparent color (alpha = 0).
2.  **Check the URP asset:**
    *   Open your URP asset.
    *   Ensure that `Opaque Texture` and `Depth Texture` are enabled.
3.  **Check the XR Plug-in Management:**
    *   Go to `Edit > Project Settings > XR Plug-in Management`.
    *   Ensure that the ARCore plug-in provider is enabled for Android and the ARKit plug-in provider is enabled for iOS.

## 2. Alignment is not accurate

### Possible Causes

*   The survey points are not configured correctly.
*   The GPS signal is weak.
*   The live data from the FLX100 receiver is not accurate.

### Solutions

1.  **Check the survey points:**
    *   Ensure that the `modelSurveyPoints` and `realWorldSurveyPoints` in the `AlignController` are configured correctly.
    *   Ensure that the number of model survey points is equal to the number of real-world survey points.
2.  **Check the GPS signal:**
    *   Ensure that you have a strong GPS signal.
    *   Test the application in an open area with a clear view of the sky.
3.  **Check the live data:**
    *   Check the accuracy of the live data from the FLX100 receiver.
    *   Ensure that the `minHorizontalAccuracy` and `minVerticalAccuracy` in the `LiveDataStreamer` are set to appropriate values.

## 3. Application crashes on startup

### Possible Causes

*   The application does not have the necessary permissions.
*   A required package is not installed.

### Solutions

1.  **Check the permissions:**
    *   **Android:** Ensure that your `AndroidManifest.xml` file includes the necessary permissions for the camera (`android.permission.CAMERA`) and location (`android.permission.ACCESS_FINE_LOCATION`).
    *   **iOS:** Ensure that your `Info.plist` file includes the necessary descriptions for the camera (`NSCameraUsageDescription`) and location (`NSLocationWhenInUseUsageDescription`).
2.  **Check the packages:**
    *   Go to `Window > Package Manager` and ensure that all the necessary packages are installed.

## 4. Underground utilities are not visible

### Possible Causes

*   The `XRayMaterial` is not assigned to the underground utilities.
*   The `XRay.shader` has errors.

### Solutions

1.  **Assign the `XRayMaterial`:**
    *   Select your underground utility objects and ensure that the `XRayMaterial` is assigned to their `Renderer` component.
2.  **Check the `XRay.shader`:**
    *   Open the `XRay.shader` file and check for any errors.
    *   Ensure that the shader is compiled correctly.

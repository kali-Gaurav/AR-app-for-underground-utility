# Pre-Build Checklist

This checklist provides a list of things you should verify before building the project.

## 1. Build Settings

- [ ] **Platform:** The correct platform (Android or iOS) is selected in `File > Build Settings`.
- [ ] **Scenes:** All the necessary scenes are included in the build.
- [ ] **Player Settings:** The player settings in `Edit > Project Settings > Player` are correct (package name, version, signing credentials, etc.).

## 2. XR Plug-in Management

- [ ] **ARCore/ARKit:** The ARCore plug-in provider is enabled for Android and the ARKit plug-in provider is enabled for iOS in `Edit > Project Settings > XR Plug-in Management`.
- [ ] **AR Required/Optional:** The "AR Required" or "AR Optional" setting is correctly configured for your application.

## 3. Rendering Settings

- [ ] **`RenderingSettings` Asset:** The `RenderingSettings` ScriptableObject is correctly configured.
- [ ] **URP Asset:** The Universal Render Pipeline asset is correctly configured for the target platform.

## 4. Permissions

- [ ] **Android:** The `AndroidManifest.xml` file includes the necessary permissions for the camera (`android.permission.CAMERA`) and location (`android.permission.ACCESS_FINE_LOCATION`).
- [ ] **iOS:** The `Info.plist` file includes the necessary descriptions for the camera (`NSCameraUsageDescription`) and location (`NSLocationWhenInUseUsageDescription`).

## 5. Dependencies

- [ ] **Packages:** All the necessary packages (e.g., ARCore XR Plugin, ARKit XR Plugin, AR Foundation, Input System) are installed and up-to-date in the Package Manager.

## 6. Scene Configuration

- [ ] **`RenderingConfigurator`:** The `RenderingConfigurator` component has the correct `RenderingSettings` asset assigned.
- [ ] **`LiveDataStreamer`:** The `LiveDataStreamer` component is configured with the correct IP address and port for the FLX100 receiver.
- [ ] **`AlignController`:** The `AlignController` component is configured with the correct survey points.
- [ ] **`GeospatialPlacer`:** The `GeospatialPlacer` component is configured with the correct geospatial objects.
- [ ] **`GeospatialTestManager`:** The `GeospatialTestManager` component is configured with the correct UI elements.
- [ ] **Underground Utilities:** The `XRayMaterial` is assigned to the underground utility objects.

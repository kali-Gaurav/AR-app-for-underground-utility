# Unity Implementation Guide

This document provides a step-by-step guide on how to set up the Unity scene, connect scripts to GameObjects, and configure the project to use all the implemented features.

## Section 1: Scene and Manager Setup

1.  **Create a Main Scene**: Start with a new scene.
2.  **AR Session Objects**: Add the standard AR and Geospatial objects to your scene.
    *   Go to `GameObject > XR > AR Session`.
    *   Go to `GameObject > XR > AR Session Origin`. Make sure it has an `AR Raycast Manager`, `AR Plane Manager`, and `AR Anchor Manager`.
    *   On the `AR Session Origin` GameObject, add the `AREarthManager` component.
    *   Add the `AR Core Extensions` component to the `AR Session Origin` GameObject.
3.  **Create an `AppManager` GameObject**:
    *   Create an empty GameObject and name it `AppManager`.
    *   Attach the following scripts to the `AppManager` GameObject:
        *   `GeospatialTestManager.cs`
        *   `BimDataManager.cs`
        *   `FLX100Manager.cs`
        *   `AlignmentManager.cs`
        *   `LogManager.cs`
        *   `PermissionsManager.cs`
        *   `GestureManager.cs` (and a `PlayerInput` component, see Section 2).

## Section 2: Input System for Gesture Control

1.  **Install Input System**: If not already installed, go to `Window > Package Manager`, select `Unity Registry`, find `Input System`, and install it.
2.  **Create Input Actions Asset**:
    *   In your `Project` window, right-click and go to `Create > Input Actions`. Name it `TouchControls`.
    *   Double-click the asset to open the editor.
    *   Create a new `Action Map` called `Touch`.
    *   Add the following `Actions`:
        *   **`Touch0Contact`**: Action Type: `Value`, Control Type: `Button`. Add a binding path: `Touchscreen > Primary Touch > Press`.
        *   **`Touch1Contact`**: Action Type: `Value`, Control Type: `Button`. Add a binding path: `Touchscreen > Touch 1 > Press`.
        *   **`Touch0Position`**: Action Type: `Value`, Control Type: `Vector2`. Add a binding path: `Touchscreen > Primary Touch > Position`.
        *   **`Touch1Position`**: Action Type: `Value`, Control Type: `Vector2`. Add a binding path: `Touchscreen > Touch 1 > Position`.
    *   Click `Save Asset`.
3.  **Configure `PlayerInput`**:
    *   On your `AppManager` GameObject, add the `PlayerInput` component.
    *   Set the `Actions` field to your newly created `TouchControls` asset.

## Section 3: UI Canvas and Elements Setup

1.  **Create a Canvas**:
    *   Go to `GameObject > UI > Canvas`. Name it `MainCanvas`. Ensure it has a `Graphic Raycaster`.
2.  **Create an Event System**:
    *   Go to `GameObject > UI > Event System`.

3.  **Setup UI Panels and Scripts**:
    *   **Settings UI**:
        *   Create a panel: `GameObject > UI > Panel`. Name it `SettingsPanel`.
        *   Add a `Dropdown - TextMeshPro` to it.
        *   Attach `SettingsUI.cs` to the `SettingsPanel`.
        *   Drag the `Dropdown` to the `dataSourceDropdown` field in the `SettingsUI` component.
        *   In the `Dropdown` options, add "Mock" and "Live".
    *   **Logging UI**:
        *   Create a panel: `GameObject > UI > Panel`. Name it `LogPanel`.
        *   Add a `Scroll View - TextMeshPro` to it. This will create a hierarchy with a `Text (TMP)` object inside.
        *   Add a `Dropdown - TextMeshPro` (for filtering) and a `Button - TextMeshPro` (for export).
        *   Attach `LogUI.cs` to the `LogPanel`.
        *   Drag the `Text (TMP)` object to the `logText` field.
        *   Drag the `Scroll View` to the `scrollRect` field.
        *   Drag the `Dropdown` to the `logTypeDropdown` field. Add options: "All", "Info", "Warning", "Error".
    *   **Connection Status UI**:
        *   Create a `Text - TextMeshPro` object on the canvas. Name it `ConnectionStatusText`.
        *   Attach `ConnectionStatusUI.cs` to it.
        *   Drag the `ConnectionStatusText` object itself to its own `statusText` field.
    *   **Confirmation Dialog**:
        *   Create a `Panel`. Name it `ConfirmationDialogPanel`. Disable it.
        *   Add a `Text - TextMeshPro` for the message and two `Button - TextMeshPro` (Confirm, Cancel).
        *   Attach `ConfirmationDialog.cs` to the `ConfirmationDialogPanel`.
        *   Link the UI elements to the corresponding fields in the script.
        *   Drag this panel into your Project window to create a prefab, then delete it from the scene (it will be instantiated if needed, or you can leave it disabled).
    *   **BIM Info UI**:
        *   Create a `Panel`. Name it `BimInfoPanel`. Add a `Button` to it to act as a close button.
        *   Add several `Text - TextMeshPro` objects for each piece of BIM data (ComponentName, Category, etc.).
        *   Attach `BimInfoUI.cs` to the `BimInfoPanel`. Link all the text fields and the panel itself.
        *   The close button's `OnClick()` event should be set to call the `BimInfoUI.HideInfo()` method.
        *   Disable the panel.

## Section 4: Managers Configuration

*   Go to your `AppManager` GameObject.
*   **`GeospatialTestManager` Component**:
    *   Drag the `AR Raycast Manager`, `AR Plane Manager`, `AR Anchor Manager`, and `AREarthManager` from your `AR Session Origin` to the corresponding fields.
    *   Drag all the UI `Buttons`, `Dropdowns`, and `Sliders` from your canvas to the respective fields.
    *   Drag the `ConfirmationDialogPanel` to the `confirmationDialog` field.
*   **`BimDataManager` Component**:
    *   Create the `AppSettings` asset: Right-click in the Project window, `Create > BTP > App Settings`. Name it `DefaultAppSettings`.
    *   Select `DefaultAppSettings` and choose your desired `DataSourceMode` (Mock for testing, Live for FLX100).
    *   On the `BimDataManager` component, drag the `DefaultAppSettings` asset to the `appSettings` field.
*   **`GestureManager` Component**:
    *   Find the `modelToAlign` object (this will be instantiated by `GeospatialTestManager`). You will need to assign this at runtime or have a reference to it. A good approach is to have `GeospatialTestManager` set this field on `GestureManager` when a model is selected.

## Section 5: Model and Data Setup

1.  **Model Prefabs**:
    *   For each of your 3D models, create a prefab.
    *   Within each prefab, identify or create the GameObjects that represent your survey points.
    *   On each of these survey point GameObjects, add the `SurveyPointSelector.cs` script.
    *   In the `pointName` field of `SurveyPointSelector`, enter the **exact name** of that point as it appears in your `combined_bim_schedule.csv` file (e.g., "Point1").
2.  **`GeospatialTestManager` Model List**:
    *   In the `GeospatialTestManager` component on `AppManager`, expand the `Available Models` list.
    *   Set the size to the number of models you have.
    *   For each element, provide a `modelName` and drag the corresponding model prefab to the `modelPrefab` field.
3.  **CSV Data**:
    *   Ensure your `combined_bim_schedule.csv` file is located in the `Assets/StreamingAssets` folder.

This guide covers the essential steps to get the project running. You will need to arrange the UI elements on the canvas to your liking.

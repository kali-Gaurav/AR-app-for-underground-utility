# Interactive Georeferencing Guide

This guide explains how to use the new interactive, in-app georeferencing feature to align your model with the real world.

---

### Overview

This workflow allows you to align your model by selecting points on the 3D model directly within the app and then capturing their corresponding real-world GPS coordinates. This is an alternative to the CSV-based workflow.

The process has two main phases:
1.  **Model Point Selection**: You will select at least 3 known points on your 3D model.
2.  **Real-World Capture**: You will walk to the physical locations of those points and capture a GPS coordinate for each one.

The system will then automatically calculate the correct position, rotation, and scale for your model.

---

### How to Use

#### Prerequisites

-   A new UI button should be created and linked to call the **`InteractiveAlignmentManager.BeginModelPointSelection()`** method. This will start the process. Let's call this the **"Start Interactive Align"** button.
-   The existing "Capture" button should be linked to call the **`InteractiveAlignmentManager.OnCaptureButtonPressed()`** method.
-   A "Finish Model Selection" button should be linked to **`InteractiveAlignmentManager.FinishModelPointSelection()`**.
-   A new `TextMeshPro` UI element should be added to the scene and assigned to the **`Realtime Coordinate Text`** field in the `GeospatialUIManager` component.
-   **All compilation errors and obsolescence warnings in `InteractiveAlignmentManager.cs` have been addressed.**

#### Step-by-Step Workflow

1.  **Start the Process**: Press the **"Start Interactive Align"** button.
    *   The UI will update with the instruction: *"Tap on a survey point in the model to select it."*

2.  **Select Model Points**:
    *   Physically walk around your 3D model in the AR view.
    *   Tap directly on the first known survey point on the model. A message will appear: *"Selected '[YourPointName]'. Press 'Capture' to add it to the set."*
    *   Press the **"Capture"** button. A confirmation will appear: *"Added '[YourPointName]' to alignment set."*
    *   Repeat this process for at least **three** survey points.

3.  **Finish Model Selection**:
    *   Once you have captured at least three model points, press the **"Finish Model Selection"** button.
    *   The UI will now guide you to the next phase. The instruction will be: *"Walk to the real-world location of '[YourFirstPointName]' and press 'Capture'."*
    *   The real-time coordinate display will now show your device's live GPS location.

4.  **Capture Real-World Coordinates**:
    *   Go to the exact physical location that corresponds to the first model point you selected.
    *   Press the **"Capture"** button. A confirmation will appear: *"Captured real-world point 1 of X."*
    *   The UI will automatically update with instructions for the next point (e.g., *"Walk to the real-world location of '[YourSecondPointName]' and press 'Capture'."*).
    *   Repeat this for all the points you selected.

5.  **Alignment Complete**:
    *   After you capture the final real-world coordinate, the system will automatically perform the alignment.
    *   The UI will display: *"Interactive alignment complete!"*
    *   Your model will now be correctly positioned, rotated, and scaled in the real world.

#### Resetting the Process

At any point, you can add a "Reset" button linked to **`InteractiveAlignmentManager.Reset()`** to cancel the current interactive alignment and start over.
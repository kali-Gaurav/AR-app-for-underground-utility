# System Functionality Report

This document outlines the core functionality of the augmented reality alignment system, detailing the user workflow between "Testing Mode" and "Alignment Mode".

## 1. Testing Mode: Model Placement

The initial state of the application is **Testing Mode**. This mode is designed for placing the digital 3D model in the real world before proceeding to the high-accuracy alignment.

### Ground Plane Detection
- The system continuously scans the user's environment to detect horizontal surfaces (ground planes).
- A visual indicator is displayed on the detected planes, showing the user where the model can be placed.

### Model Selection and Placement
1.  **Select a Model:** The user selects a 3D model from a dropdown menu.
2.  **Place the Model:** The user can then tap on a detected ground plane to place the selected model at that location.
3.  **Reset Placement:** If the user is unsatisfied with the model's placement, they can press the **Reset** button while a model is selected. This will remove the placed model, allowing the user to place it again.

### Manual Adjustments: Scaling
- After placing a model, the user can manually adjust its scale using a slider.
- The slider allows the user to scale the model from its original size up to 10 times larger.
- This manual scale is preserved until the user enters Alignment Mode. After the automatic alignment is complete, the model's scale will be determined by the alignment calculation. If the user returns to Testing Mode, the previously set manual scale is restored.

## 2. Alignment Mode: High-Accuracy Alignment

Once the model is placed, the user can proceed to **Alignment Mode** for precise positioning and orientation.

### Entering Alignment Mode
- The **Align** button becomes active after a model has been placed in the world.
- Pressing the **Align** button switches the application to **Alignment Mode**.

### FLX100 Integration and Alignment Process
- Upon entering Alignment Mode, the system initiates a connection with the **FLX100 Total Station**.
- **Live Data Acquisition:** The system is designed to receive live survey point data (real-world coordinates) from the FLX100.
    - _Note: Currently, the system loads survey data from a local CSV file for testing purposes. The integration point for live FLX100 data is marked in the code._
- **Alignment Calculation:** The system uses the live data from the FLX100 and the corresponding points on the 3D model to calculate the precise scale, rotation, and translation required to align the model with the real world.
- **Model Alignment:** The 3D model is automatically transformed to match the calculated alignment, ensuring it is perfectly positioned and oriented at the real-world site.

### Button Functionality in Alignment Mode

-   **Back Button:** Pressing the **Back** button will cancel the alignment process and return the application to **Testing Mode**. This allows the user to re-place the model or select a different one.
-   **Reset Button:** Pressing the **Reset** button while in Alignment Mode will discard the current alignment calculation and restart the process. This is useful if the initial alignment is not satisfactory and a recalibration is needed.

## 3. Advanced Reset Functionality

The **Reset** button has dual functionality depending on the context:

-   **In Testing Mode (with a model selected):** Resets the placed model, allowing the user to place it again.
-   **In Testing Mode (with "None" selected in the dropdown):** Triggers a full recalibration of the alignment system by re-initiating the alignment process, as if the Reset button was pressed in Alignment Mode. This provides a convenient way to restart the entire calibration process without placing a model first.
-   **In Alignment Mode:** Restarts the alignment calculation.

## 4. User Guidance and Status Updates

Throughout the entire process, the system provides clear on-screen instructions and status updates to the user. This includes:
-   Guidance on finding and placing the model.
-   Status of the Earth tracking and anchor placement.
-   Real-time feedback on the alignment process, including RMS error.
-   Success and error messages to keep the user informed.

This comprehensive feedback system ensures that the user is always aware of the system's state and what actions are required next.

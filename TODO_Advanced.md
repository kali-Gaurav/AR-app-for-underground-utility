# Advanced Prototype - Areas for Improvement

This document outlines a list of potential improvements and missing features required to elevate the current project to an advanced, production-ready prototype for high-accuracy model alignment.

## FLX100 & Data Integration
- [x]  **Live FLX100 Connection:** Implement the actual hardware connection to the FLX100. This is the highest priority and in-volves choosing a communication protocol (e.g., Bluetooth, Serial, Wi-Fi) and writing the connection logic.
- [x]  **Real-time Data Streaming:** Develop a robust, non-blocking data streamer to handle live data packets from the FLX100.
- [x]  **Data Parsing & Validation:** Implement a specific parser for the FLX100's output format, including checksums or other forms of data validation to ensure integrity.
- [x]  **Connection Status UI:** Add clear UI elements (icons, text) to display the FLX100 connection status (e.g., Connected, Disconnected, Connecting, Error).
- [x]  **Automatic Reconnection:** Implement logic to automatically attempt to reconnect to the device if the connection is lost during operation.
- [x]  **Formalize Mock Data Mode:** Improve the current CSV reader into a formal "Mock Data" mode that can be easily toggled on/off for testing without the physical device.

## Alignment & Calibration Algorithm
- [x]  **Advanced Solver:** Consider replacing the current SVD solver with a non-linear solver (like Levenberg-Marquardt) for potentially higher accuracy, especially when using more than the minimum number of survey points.
- [x]  **Weighted Points:** Allow users to assign a "weight" or "confidence" to each survey point, giving more importance to trusted points during the alignment calculation.
- [x]  **Outlier Detection (RANSAC):** Implement a RANSAC (Random Sample Consensus) algorithm to automatically detect and discard outlier/erroneous survey points.
- [x]  **Visual Point Error Feedback:** After alignment, visually indicate the error for each point (e.g., by coloring anchor markers from green to red based on deviation).
- [x]  **Save/Load Alignment Profiles:** Allow users to save a successful alignment (the final transformation matrix) to a file and load it in a future session to avoid recalibration.
- [x]  **Incremental Alignment:** Enable users to add more survey points to an *existing* alignment to refine it, rather than forcing a full reset.

## UI/UX (User Interface & Experience)
- [x]  **Interactive Point Selection:** Allow users to tap directly on the model's survey point locations in the 3D view to select them for alignment, which is more intuitive than relying on name matching.
- [x]  **Dedicated Settings Screen:** Move configuration options (UTM zone, FLX100 connection parameters, quality settings) from the Inspector to a dedicated in-app "Settings" screen.
- [x]  **Advanced Logging UI:** Improve the on-screen log with features like filtering (Errors, Warnings, Info), timestamps, and an "Export Log" button.
- [x]  **Augmented Reality Instructions:** Use 3D arrows, animated guides, or highlighted areas in the AR view to guide the user, instead of relying only on 2D text.
- [x]  **Intuitive Gesture Controls:** Augment or replace the joystick with intuitive mobile gestures for manipulating the model (e.g., pinch-to-scale, two-finger-rotate, drag-to-move).
- [x]  **Confirmation Dialogs:** Add "Are you sure?" confirmation dialogs for critical actions like "Reset Alignment" or "Exit to Main Menu" to prevent accidental data loss.

## Error Handling & Robustness
- [x]  **Specific Error States:** Expand the generic `GameState.Error` into more descriptive states (e.g., `TrackingLost`, `ConnectionFailed`, `AlignmentFailed_NotEnoughPoints`, `AlignmentFailed_CollinearPoints`) to provide more precise user feedback.
- [x]  **Permissions Handling:** Implement a robust workflow for requesting Camera and Location permissions, and gracefully guiding the user to the device settings if they are denied.
- [x]  **Graceful Degradation:** Define application behavior for when key features fail. For example, if Geospatial tracking is not available, the app should fall back to a simpler ground-plane-only placement mode.

## Performance & Optimization
- [x]  **Asset Optimization:** Thoroughly audit and optimize all 3D models for mobile performance (e.g., polygon count, material batching, texture compression).
- [x]  **Shader Optimization:** Ensure all shaders are mobile-friendly and performant. Avoid complex, multi-pass shaders where possible.
- [x]  **Memory Profiling:** Profile the application to identify and fix potential memory leaks, especially around the creation and destruction of anchors and other `GameObject`s in a loop.

## Code Architecture & Best Practices
- [x]  **Dependency Injection:** Refactor the code to use Dependency Injection (DI) instead of service locators like `FindFirstObjectByType`. This would decouple classes like `GeospatialTestManager` and `AlignController`, making them easier to test and maintain.
- [x]  **Unit & Integration Testing:** Develop a suite of tests that can verify the logic of alignment calculations, data parsing, and state transitions without needing to run the full AR application on a device.
- [x]  **Configuration Files:** Move settings currently in public Inspector fields (like file names, error thresholds, iteration counts) into a more manageable external configuration file (e.g., a JSON or ScriptableObject).
- [x]  **Asynchronous Operations:** Ensure all potentially long-running operations (file I/O, network requests, complex calculations) are run asynchronously to prevent freezing the UI.
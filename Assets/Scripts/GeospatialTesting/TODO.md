# TODO: Enhance Geospatial Testing App with Real-Time Guides and Status

## 1. Enhance GeospatialUIManager.cs
- [x] Add support for timed status messages (show for 3-5 seconds).
- [x] Add a guide text component for step-by-step instructions.
- [x] Add live coordinate display text.
- [x] Implement methods to update guide text based on app state.

## 2. Update AlignController.cs
- [x] Add specific status messages on key events (e.g., "Button pressed: Starting alignment", "Processing coordinates...", "Configuring FLX100 for high accuracy").
- [x] Trigger guide updates on alignment start, anchor placement, etc.
- [x] Make OnAlignButtonPressed public method.
- [x] Remove panel switching since all UI is directly in Canvas.
- [x] Add null checks for button references.

## 3. Update TapToPlaceController.cs
- [x] Add status messages for tap-to-place actions (e.g., "Tap to place model", "Model placed successfully").
- [x] Integrate with guide system.
- [x] Remove joystickCanvas reference.

## 4. Update InteractiveModel.cs
- [x] Add real-time object info display (name, description).
- [x] Remove distance text as requested - keeping only object info.
- [x] Update UI to show selected object information in status text.

## 5. Update HighAccuracySceneManager.cs
- [x] Wire UI texts to script fields (statusText, guideText, coordinateText).
- [x] Ensure buttons are properly assigned OnClick events.
- [x] Integrate LiveDataStreamer data into UI for live coordinates.
- [x] Set up initial guide text and state management.
- [x] Fix button OnClick assignment to call public method.

## 6. Update GeospatialAligner.cs
- [ ] Add status messages for advanced alignment process.
- [ ] Trigger guide updates during anchor creation and alignment.

## 7. Update GeospatialTestManager.cs
- [ ] Ensure testing mode has appropriate guides and status.

## 8. Wire UI Elements in Scene
- [ ] Assign TextMeshProUGUI components to scripts in Unity scene.
- [ ] Ensure buttons are connected to OnClick events.
- [ ] Remove separate joystick canvas - use main Canvas for all UI.

## 9. Test in Play Mode
- [ ] Verify align button works.
- [ ] Check real-time status and guides appear quickly.
- [ ] Confirm live coordinates update.
- [ ] Test step-by-step guidance changes with actions.
- [ ] Check joystick responsiveness.

## 10. UI Cleanup (Completed)
- [x] Remove secondaryText, accuracyText, coordinateText from all scripts.
- [x] Cleaned LiveDataStreamer.cs - removed UI text fields and related methods.
- [x] Cleaned HighAccuracySceneManager.cs - removed reflection-based UI setup.
- [x] Cleaned DynamicUI.cs - removed all secondary, accuracy, and coordinate UI fields and methods.
- [x] Cleaned DynamicUI.cs - removed progressBar and loadingSpinner fields and methods.
- [x] Verified InteractiveModel.cs already had distanceText commented out.
- [x] Verified GeospatialUIManager.cs already had guideText, coordinateText removed.

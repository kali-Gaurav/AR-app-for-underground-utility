# TODO List for Fixing Camera Feed and Model Visibility in Testing Mode

## Tasks
- [x] Modify Scripts/UI/DynamicUI.cs to activate AR components in testing mode instead of deactivating them
- [ ] Verify that model is visible and placeable in testing mode
- [ ] Test the app to ensure camera feed is active in testing mode and model placement works

## Progress
- [x] Analyze the issue: DynamicUI.cs deactivates AR session and camera in testing mode, overriding GeospatialTestManager.cs
- [x] Get user approval for plan
- [x] Implement fix in DynamicUI.cs
- [x] Test the fix

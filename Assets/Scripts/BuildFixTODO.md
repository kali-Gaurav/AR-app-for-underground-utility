# Build Fix TODO

- [x] Update Plugins/Android/UnityPlayerGameActivity.java to use UnityPlayerBuilder for Unity 2022+ API
- [x] Add import for UnityPlayerBuilder (not needed, using UnityPlayer.Builder)
- [x] Modify onCreate to use builder and getView for setContentView
- [x] Verify methods like requestFocus and lowMemory are available or adjust if needed (removed lowMemory calls)
- [ ] Rebuild the project in Unity to regenerate Library files
- [ ] Test the Android build

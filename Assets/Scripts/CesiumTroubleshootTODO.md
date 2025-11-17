# Cesium Package Troubleshooting Steps

- [x] Step 1: Close Unity and make a backup (zip project or copy Packages/manifest.json and ProjectSettings)
- [x] Step 2: Remove the Cesium package cache in the project
- [x] Step 3: Remove the Editor global package cache entry for Cesium
- [x] Step 4: Temporarily remove Cesium from the manifest (fast test)
- [x] Step 5: Reopen Unity; reimport packages
- [x] Step 10: Re-add Cesium to manifest and restore code references
- [x] Step 11: Remove Cesium completely from project
- [ ] Step 6: Reset Editor layout (fixes many UIElements / skin crashes)
- [ ] Step 7: Clear other Unity caches and Library (if still broken)
- [ ] Step 8: Check Cesium Ion / credentials & network
- [ ] Step 9: If package-generated code is the issue — re-generate Reinterop sources

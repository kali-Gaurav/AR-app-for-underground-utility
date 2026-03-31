# Field Validation Checklist — Sphere-based Alignment

Purpose: short checklist for on-site validation when using Blender-imported spheres as survey markers and FLX100 for live GNSS.

Equipment
- RTK GNSS (FLX100) with RTK corrections available
- Android device supporting ARCore Geospatial API
- Tripod / stable mount for GNSS receiver
- Optional secondary GNSS or total station for independent verification

Pre-flight (in Editor)
- [ ] Import model; verify `BIM_Model_Root` pivot and scale (meters).
- [ ] Ensure spheres placed at corners are children of `BIM_Model_Root`.
- [ ] Attach `SurveyPointMarker` to each sphere and set `pointName` exactly to CSV/device names.
- [ ] Assign `BIM_Model_Root` to `AlignmentManager.modelToAlign` and `AlignController.modelToAlign`.
- [ ] Place `survey_points.csv` in `Assets/StreamingAssets` (if using CSV) and verify header `name,easting,northing,altitude`.

On-device checklist (field)
1. Start app and wait for ARCore Geospatial to initialize.
   - Confirm `AREarthManager` reports `Tracking`.
2. Ensure FLX100 is connected and receiving corrections.
   - `FLX100Manager.IsConnected` true and `Status` reports `RTK Fixed`.
   - If device reports HAcc/VAcc, ensure values are within tolerance (recommended HAcc <= 0.5 m).
3. For each corner sphere:
   - Place FLX100 over physical corner point.
   - In-app, select or press the `Capture` button for the corresponding `pointName`.
   - Confirm capture result shows `RTK Fixed` and reports HAcc/VAcc.
   - If a point fails (not RTK or HAcc too large), retry or capture additional points.
4. After capturing ≥ 3 non-collinear points, press `Align`.
   - Check the console/in-app logs for matched pairs and LocalPos values.
   - Observe `RANSAC` inlier count and RMS error.
5. Evaluate RMS error:
   - Accept if RMS <= `ransacDistanceThreshold` (default 0.5 m) or your project tolerance.
   - If RMS high, capture more points or re-capture unreliable ones.
6. Once satisfied, press `Drop` to lock the model transform.
7. (Optional) Start continuous correction and monitor model drift over time.

Validation (post-alignment)
- [ ] Visually inspect alignment against known features.
- [ ] If available, verify several model points with independent survey equipment.
- [ ] Save an alignment profile (`AlignmentManager.SaveProfile`) for future reuse.

Troubleshooting quick fixes
- If `LocalPos` of matched spheres is (0,0,0) — sphere not child of `BIM_Model_Root` or names mismatch.
- If anchors are unstable — wait for AREarthManager accurate tracking before placing anchors.
- Large systematic offset — check `utmZone`, altitude reference (geoid vs ellipsoid), and model import scale.

Notes
- Prefer ellipsoidal heights (GNSS) or implement geoid correction for orthometric heights when sub-meter accuracy is required.
- Increase `ransacIterations` if dataset noisy or many outliers. Default set to 500 for robustness.


# Unity Hierarchy & Setup Guide — Sphere-based Alignment

Purpose: ensure your Blender-imported spheres (model corners) are used reliably as named survey markers for FLX100 capture and RANSAC+SVD alignment.

**Scene structure (recommended)**
- SceneRoot (optional)
  - GeospatialManagers
    - AR Session (component)
    - AR Session Origin / XROrigin (component)
      - AR Camera
    - AREarthManager (ARCore Extensions)
    - ARAnchorManager + ARAnchorManagerWrapper (same GameObject)
    - GeospatialTestManager (optional)
    - AlignController (assign in Inspector)
    - AlignmentManager (assign in Inspector)
    - FLX100Manager (assign `DeviceSettings`)
- BIM_Model_Root (assign to `AlignmentManager.modelToAlign` and `AlignController.modelToAlign`)
  - Model geometry (meshes)
  - SurveyPoints (parent for spheres)
    - SurveyPoint01 (sphere) — attach `SurveyPointMarker` and set `pointName`
    - SurveyPoint02 (sphere)
    - SurveyPoint03 (sphere)

Rules for imported spheres
- Each sphere must be a child (descendant) of `BIM_Model_Root`.
- GameObject name must exactly match the survey point name in your CSV or FLX100 output (case-sensitive).
- Local positions must be in metres relative to `BIM_Model_Root` origin.
- Local scale must be (1,1,1); `SurveyPointMarker` will auto-reset and warn if not.

Component assignments & inspector
- `AlignmentManager.modelToAlign` -> assign `BIM_Model_Root`.
- `AlignController.modelToAlign` -> assign same `BIM_Model_Root`.
- `FLX100Manager.settings` -> assign `DeviceSettings` with correct IP/port.
- Attach `SurveyPointMarker` to each sphere and set `pointName`.
- Use `SurveyPointMarkerEditor` (Inspector) buttons: `Validate Parenting`, `Show Local Position`, `Capture Point (FLX100)`.

Survey data formats
- CSV (StreamAssets): `name,easting,northing,altitude[,hAcc,vAcc]` (first line header).
- Live FLX100 JSON must include: `easting`, `northing`, `elevation` (altitude), `status` (expect `RTK Fixed`) and, if available, HAcc/VAcc.
- Configure `utmZone` and `surveyAltitudeReference` in your configuration service before running.

Recommended default parameters
- `ransacIterations`: 500
- `ransacDistanceThreshold`: 0.5 m (tune down to 0.1–0.3 m for high-accuracy)
- GNSS acceptance: `status == "RTK Fixed"` and `horizontalAccuracy <= 0.5 m` (tighten if available)
- Minimum points: 3 non-collinear (4–8 recommended)

Operator workflow (quick)
1. Start app; confirm `AREarthManager` shows Tracking and `FLX100Manager.IsConnected`.
2. At each physical corner, place FLX100; in app capture the point for the sphere name (or use CSV preloaded data).
3. After capturing ≥3 points, press Align — app runs RANSAC+SVD and applies transform to `BIM_Model_Root`.
4. Check RMS and inlier count. If acceptable, press `Drop` to lock transform.
5. Optionally start continuous GNSS correction if configured.

Troubleshooting
- LocalPos shows (0,0,0): sphere is not a child of `BIM_Model_Root` or model origin mismatch.
- Large errors: wrong `utmZone`, altitude-reference mismatch (geoid vs ellipsoid), model import scale incorrect, or misnamed survey points.
- Anchor instability: wait for anchor tracking state and accept only anchors with low HAcc.

Quick checklist
- [ ] All spheres are children of `BIM_Model_Root`.
- [ ] Each sphere has `SurveyPointMarker` with correct `pointName`.
- [ ] `AlignmentManager.modelToAlign` assigned to `BIM_Model_Root`.
- [ ] `FLX100Manager.settings` configured and device reachable.
- [ ] `Assets/StreamingAssets/survey_points.csv` present (if using CSV).

If you want, I can add an Editor wizard to auto-assign `pointName` values from your CSV and validate presence of all spheres.

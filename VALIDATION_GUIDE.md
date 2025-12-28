# Geospatial Alignment Validation Guide

This guide will help you ensure your Unity scene and survey data are correctly configured for the automatic georeferencing workflow. If the alignment is not working as expected, please verify your setup against every step in this checklist.

---

### 1. Unity Scene Hierarchy

The correct scene hierarchy is critical for the alignment process. The `AlignController` applies the calculated transformation to the `modelToAlign` GameObject. This means your entire BIM model must be a child of this object.

**Correct Setup:**

```
- SceneContext            // The DI system
- AR Session Origin
  - AR Camera
- AR Session
- GeospatialManagers      // Parent for your manager scripts
  - GeospatialTestManager
  - AlignController       // -> Has 'modelToAlign' field
  - LiveRealigner
- BIM_Model_Root          // -> This is your 'modelToAlign'
  - BIM_Model_Geometry    // All your model's visuals
  - SurveyPoints          // Parent for survey point locators
    - SurveyPoint01       // Empty GameObject with correct transform
    - SurveyPoint02
    - SurveyPoint03
    - ...
```

**Checklist:**

- [ ] There is a single root GameObject for your entire BIM model.
- [ ] This root GameObject is assigned to the **`Model To Align`** field in the `AlignController` component in the Inspector.
- [ ] Inside your model hierarchy, you have empty GameObjects that represent your survey points (e.g., `SurveyPoint01`, `SurveyPoint02`).
- [ ] The names of these survey point GameObjects **exactly match** the names in your survey data CSV file.
- [ ] The `Transform` of these survey point GameObjects represents their position **relative to the `BIM_Model_Root`'s origin (0,0,0)**. This is very important.

---

### 2. Survey Data CSV File

The system expects a CSV file with a specific format. By default, it looks for a file named `survey_points.csv` in the `Assets/StreamingAssets` folder.

**File Format:**

The CSV file must have a header row and then the data, with columns in the following order: `name,easting,northing,altitude`.

**Example `survey_points.csv`:**

```csv
name,easting,northing,altitude
SurveyPoint01,589417.817,5813735.213,100.0
SurveyPoint02,589425.432,5813742.871,100.5
SurveyPoint03,589419.987,5813748.111,100.2
```

**Checklist:**

- [ ] The survey data file is a `.csv` file.
- [ ] The file is located in the `Assets/StreamingAssets` directory.
- [ ] The file name matches the `surveyDataFileName` setting in your configuration.
- [ ] The first line of the file is the header: `name,easting,northing,altitude`.
- [ ] The data columns are in the correct order.
- [ ] The `name` column values exactly match the names of the survey point GameObjects in your Unity model.
- [ ] The coordinate values are in the **UTM (Universal Transverse Mercator)** projection.

---

### 3. Configuration Service (`ProjectSettings.cs`)

The system needs to know which UTM zone your coordinates are in to correctly convert them to Latitude and Longitude. This is configured in `ProjectSettings.cs`.

**Checklist:**

- [ ] Open `Assets/Scripts/Configuration/ProjectSettings.cs`.
- [ ] Find the `utmZone` property.
- [ ] **Ensure the value of `utmZone` is correct for the real-world location of your project.** You can find the UTM zone for any location online. An incorrect UTM zone is a very common reason for alignment failure.

---

### 4. How to Use the New Logs

After making these changes, run the application and press the "Align" button. The new, detailed logs will appear in the Unity Console or the in-app log viewer.

**What to look for:**

1.  **"--- Survey Point Validation ---"**:
    *   Check if the number of loaded UTM points is correct.
    *   Verify that the Easting, Northing, and Altitude values match your CSV file.

2.  **"Matched X survey points in the model:"**:
    *   Confirm that the number of matched points is what you expect (at least 3 are required).
    *   Look at the `LocalPos` values. These are the positions of the survey points *within your model*. Do they look correct? If they are all `(0, 0, 0)`, there is a problem with your model hierarchy or the survey point GameObjects.

3.  **"--- SVD Alignment Calculation ---"**:
    *   This is the most critical log section. It shows the pairs of points being used for alignment.
    *   **Model (Local: ...)**: This is the local position within your BIM model.
    *   **World (World: ...)**: This is the real-world position of the AR Anchor created from your CSV data.
    *   Do these pairs match up correctly?

4.  **"SVD Calculated -> Scale / Rotation / Translation"**:
    *   **Scale**: Should be a positive number, close to 1.0 if your model is already at the correct scale.
    *   **Rotation / Translation**: These are the calculated values to align the model.

By carefully reviewing this log output against your known data and scene setup, you should be able to quickly identify where the process is failing.

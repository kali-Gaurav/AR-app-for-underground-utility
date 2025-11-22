# Recalibration of Alignment Method in AlignController.cs

## Tasks

1. Survey Points Quality Improvement
   - Add validation for survey points distribution and spacing.
   - Add user warnings for poor survey point configurations.

2. Enhanced Coordinate Conversion & Handling
   - Verify and improve altitude handling in UTM to lat/lon conversion.
   - Add support for optional manual offset corrections.

3. Error Estimation
   - Calculate RMS or similar error metrics between aligned model points and anchors.
   - Display error metrics in UI status messages.

4. Improved Alignment Algorithm Options
   - Implement iterative refinement method (e.g., ICP) as an option.
   - Allow toggle between basic alignment and refined alignment.

5. User Control Features
   - Add UI controls for manual adjustment of model position and rotation.
   - Add a button to trigger recalibration with updated points.

6. Robust Anchor Placement and Management
   - Improve anchor cleanup to avoid stale anchors.
   - Ensure consistent anchor placement during recalibration.

7. UI and Feedback Improvements
   - Enhance status messages for detailed recalibration feedback.
   - Add warnings and success messages for user clarity.

## Follow-up

- Test recalibration end-to-end in AR environment.
- Iterate based on user feedback and test results.

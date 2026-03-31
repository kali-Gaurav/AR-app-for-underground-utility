# Comprehensive Testing & Validation Guide
**Project:** BTPFinal XR Geospatial System  
**Version:** 1.0  
**Date:** December 30, 2025

---

## Table of Contents
1. [System Architecture Overview](#system-architecture-overview)
2. [Pre-Launch Checklist](#pre-launch-checklist)
3. [Unit Testing Guide](#unit-testing-guide)
4. [Integration Testing Guide](#integration-testing-guide)
5. [Validation Procedures](#validation-procedures)
6. [Troubleshooting Guide](#troubleshooting-guide)
7. [Performance Benchmarks](#performance-benchmarks)

---

## System Architecture Overview

### Core Components
```
┌─────────────────────────────────────────────────┐
│         Application Entry Point                  │
│  (SceneContext - Dependency Injection Setup)    │
└──────────────────┬──────────────────────────────┘
                   │
        ┌──────────┴──────────┬──────────────┐
        ▼                     ▼              ▼
┌──────────────┐  ┌──────────────┐  ┌─────────────┐
│ GNSS System  │  │ Alignment    │  │ UI Manager  │
│              │  │              │  │             │
│ FLX100       │  │ RANSAC       │  │ Status      │
│ MockGNSS     │  │ Calibration  │  │ Coordinates │
└──────────────┘  └──────────────┘  └─────────────┘
        │                │                │
        └────────────┬───┴────────────────┘
                     ▼
         ┌──────────────────────┐
         │ Model Placement &    │
         │ Transformation       │
         └──────────────────────┘
```

### Data Flow
```
GNSS Device/Mock → FLX100Manager → AlignmentManager
                                         ↓
                                   Capture Points
                                         ↓
                                   RANSAC Analysis
                                         ↓
                                   Transform Matrix
                                         ↓
                                   Update Model Position
                                         ↓
                                   UI Status Update
```

---

## Pre-Launch Checklist

### Scene Setup Verification
- [ ] **Scene Root**: Scene has a single SceneContext GameObject (marked as DontDestroyOnLoad)
- [ ] **AR Foundation**: ARSession, ARCameraManager present
- [ ] **Geospatial**: AREarthManager configured for your region
- [ ] **GNSS**: Either real FLX100 device OR MockGNSSManager in scene
- [ ] **UI Canvas**: Main canvas with GeospatialUIManager and UI components
- [ ] **Models**: At least one model prefab assigned in GeospatialTestManager

### Inspector Assignments
```
SceneContext
├─ (auto-finds and wires all services)

GeospatialTestManager
├─ AR Raycast Manager: ✓
├─ AR Plane Manager: ✓
├─ AR Local Anchor Manager: ✓
├─ AR Earth Manager: ✓
├─ AR Geospatial Anchor Manager: ✓
├─ Ground Plane Model Dropper: ✓
├─ Align Button: ✓
├─ Back Button: ✓
├─ Reset Button: ✓
├─ Drop Button: ✓
├─ Model Selection Dropdown: ✓
├─ Info Text: ✓
├─ Joystick Controls: ✓
├─ Scale Slider: ✓
├─ Confirmation Dialog: ✓
├─ Align Controller: ✓
└─ Available Models: [list of model configs]

AlignmentManager
├─ Survey Config: ✓
├─ Model To Align: ✓
├─ RANSAC Iterations: 500 (recommended)
└─ RANSAC Distance Threshold: 0.5 (meters)

FLX100Manager (or MockFLX100Device)
└─ Device Settings: IP, Port configured
```

### Configuration Files
- [ ] **ProjectSettings.asset** exists at Assets/Resources/
- [ ] **settings.json** present in StreamingAssets/ (or will use defaults)
- [ ] **SurveyPoints.csv** present in Assets/Resources/

### Console Check
On scene load, you should see:
```
ServiceLocator: Registered service of type ConfigurationService
Registered MockGNSSManager as IGNSSManager.
Registered MockFLX100Device as IFLX100Device.
Registered GeospatialTestManager as IGeospatialManager.
Configuration loaded from ...
GeospatialTestManager: All dependencies resolved successfully
```

**If you see errors** → See [Troubleshooting Guide](#troubleshooting-guide)

---

## Unit Testing Guide

### Test 1: Dependency Injection System
**Objective**: Verify all services are registered and resolvable

**Steps**:
1. Open scene in Unity Editor
2. Look at Console output
3. Check that all services show "Registered"

**Expected Results**:
```
✓ ServiceLocator registers ConfigurationService
✓ SceneContext finds and registers GNSS Manager (Mock or Real)
✓ SceneContext finds and registers FLX100Device
✓ SceneContext finds and registers AlignController
✓ SceneContext finds and registers GeospatialTestManager
```

**Failure Handling**:
- Missing component → Check hierarchy and inspector assignments
- Service not registered → Check SceneContext.cs OnGnssReceived method

---

### Test 2: Configuration Loading
**Objective**: Verify ProjectSettings load correctly with fallbacks

**Steps**:
1. Start application with settings.json in StreamingAssets
2. Observe Console for configuration source
3. Verify settings values:
   ```csharp
   var config = ServiceLocator.Resolve<IConfigurationService>();
   Debug.Log($"GNSS H-Acc Threshold: {config.Settings.gnssHorizontalAccuracyThreshold}");
   Debug.Log($"GNSS V-Acc Threshold: {config.Settings.gnssVerticalAccuracyThreshold}");
   ```

**Expected Results**:
```
Configuration loaded from StreamingAssets/settings.json
GNSS H-Acc Threshold: 0.5
GNSS V-Acc Threshold: 1.0
```

**Failure Handling**:
- File not found → Falls back to default settings (OK)
- Parse error → Check JSON format, uses defaults (OK)

---

### Test 3: GNSS Data Reception
**Objective**: Verify GNSS/Mock data is received and parsed

**Steps**:
1. With MockFLX100Device active, check Console:
   ```csharp
   FLX100Manager.Instance.TryGetLastValidFix(out var fix);
   Debug.Log($"Last Fix: E={fix.Easting}, N={fix.Northing}, Status={fix.Status}");
   ```
2. Or with real device, connect to FLX100 hardware
3. Wait for RTK Fixed status

**Expected Results**:
```
Last Fix: E=123456.789, N=234567.890, Status=RTK Fixed
HorizontalAccuracy: 0.05m, VerticalAccuracy: 0.10m
```

**Test Data Capture**:
- Test with MockFLX100Device: Use predefined test coordinates
- Test with real device: Ensure RTK fixed solution achieved

---

### Test 4: Point Capture & Validation
**Objective**: Verify alignment point capture with validation

**Steps**:
1. Open GnssStatusPanel (or use AlignmentManager directly)
2. Capture at least 3 points:
   ```csharp
   string result = AlignmentManager.Instance.CapturePoint("Point1");
   Debug.Log(result); // Should show "Captured Point 'Point1' (1 total)"
   ```
3. Verify each point is accepted

**Expected Results**:
```
✓ Point 1 captured successfully
✓ Point 2 captured successfully
✓ Point 3 captured successfully
✓ All points added to _capturedRealPoints list
```

**Validation Checks**:
- Horizontal accuracy below threshold → Accept
- Vertical accuracy below threshold → Accept
- Status not "RTK Fixed" → Reject with message
- Point name doesn't exist in survey → Reject
- Duplicate point capture → Overwrite with warning

---

### Test 5: RANSAC Alignment
**Objective**: Verify alignment transformation calculation

**Steps**:
1. Capture 3+ points (see Test 4)
2. Call PerformAlignment:
   ```csharp
   AlignmentManager.Instance.PerformAlignment();
   ```
3. Observe model transformation

**Expected Results**:
```
[RANSAC] Best fit found with N/N inliers.
[AlignmentManager] Model aligned with N/N inliers!
[AlignmentManager] Model aligned with 3/3 inliers!
```

**Validation**:
- Model position changed → ✓
- Model rotation changed → ✓
- AlignmentState set to Aligned → ✓
- No errors in console → ✓

**Edge Cases**:
- Test with collinear points (should fail gracefully)
- Test with 4+ points (should use RANSAC filtering)
- Test with points far apart (should work, check rotation accuracy)

---

### Test 6: UI Status Updates
**Objective**: Verify UI responds to state changes

**Steps**:
1. Perform alignment workflow
2. Observe StatusText updates
3. Check message display:
   ```
   Ready to place model...
   → Model is selected...
   → Alignment Mode active...
   → Model aligned with X/Y inliers!
   ```

**Expected Results**:
- All status messages appear correctly
- Colors change based on status type (Info=white, Success=green, Error=red)
- Temporary messages auto-clear after 3 seconds
- Real-time coordinates display during capture

---

## Integration Testing Guide

### Integration Test 1: End-to-End Alignment Workflow
**Objective**: Complete workflow from model selection to alignment

**Duration**: ~5 minutes

**Steps**:
1. Start scene
2. Select a model from dropdown
3. Place model on detected plane (tap screen)
4. Enter alignment mode
5. Switch to GNSS capture panel
6. Capture Point1 location
7. Capture Point2 location
8. Capture Point3 location
9. Press "Perform Alignment" button
10. Verify model alignment

**Expected Outputs**:
```
Console:
✓ Model placed on plane
✓ Point1 captured (1 total)
✓ Point2 captured (2 total)
✓ Point3 captured (3 total)
✓ Alignment successful with X/X inliers

Screen:
✓ Model visible and positioned
✓ Status shows alignment status
✓ Coordinates displayed in real-time
```

**Success Criteria**:
- All points captured without errors
- RANSAC finds valid transformation
- Model appears in correct real-world position
- No console errors or warnings

---

### Integration Test 2: Configuration & Data Integration
**Objective**: Verify settings flow through system correctly

**Steps**:
1. Edit ProjectSettings asset with custom thresholds:
   ```
   GNSS Horizontal Accuracy Threshold: 0.3 (stricter)
   GNSS Vertical Accuracy Threshold: 0.5 (stricter)
   ```
2. Reload scene
3. Verify thresholds are applied to point capture
4. Try to capture with data beyond thresholds
5. Verify rejection message appears

**Expected Results**:
```
Capture attempt with H-Acc=0.6m:
→ "Horizontal accuracy too large: 0.60m (threshold 0.30m)"

Capture attempt with H-Acc=0.2m:
→ "Captured Point 'Point1' (1 total)"
```

---

### Integration Test 3: Error Recovery
**Objective**: Verify system handles errors gracefully

**Test Scenarios**:

**Scenario A: Missing AlignmentManager**
- Remove AlignmentManager from scene
- Try to capture point
- Expected: Error message, no crash

**Scenario B: Missing Configuration**
- Remove settings.json from StreamingAssets
- Start scene
- Expected: Uses default settings, logs warning

**Scenario C: Invalid GNSS Data**
- With MockFLX100Device, inject invalid coordinates (NaN, Infinity)
- Try to capture
- Expected: Data rejected, message shown

**Scenario D: Network Disconnection**
- With real FLX100 device, disconnect network
- Observe status updates
- Expected: FLX100Manager shows disconnected, can't capture

---

## Validation Procedures

### Accuracy Validation
**Objective**: Verify alignment accuracy in real-world conditions

**Equipment**:
- Reference survey points with known coordinates
- Real FLX100 device with RTK correction
- Measuring tape or laser rangefinder

**Procedure**:
1. Place 3-5 physical reference points
2. Measure actual distances between points
3. Record actual UTM coordinates
4. Input survey point configuration with reference coordinates
5. Capture actual GNSS positions
6. Perform alignment
7. Measure model placement accuracy

**Acceptance Criteria**:
- RMS error < 0.5m for well-conditioned points
- No systematic bias in one direction
- Error scales with GNSS accuracy (better GNSS → better alignment)

**Data to Record**:
```
Point  | Actual E/N        | Captured E/N      | Error
-------|-------------------|-------------------|----------
Pt1    | 123456/234567     | 123456.1/234567.2 | 0.22m
Pt2    | 123500/234600     | 123499.9/234600.3 | 0.32m
Pt3    | 123400/234500     | 123400.2/234500.1 | 0.22m
-------|-------------------|-------------------|----------
RMS Error: 0.26m ✓ PASS
```

---

### Load Testing
**Objective**: Verify system stability under sustained operation

**Duration**: 30 minutes minimum

**Procedure**:
1. Start scene
2. Repeatedly:
   - Perform model selection/placement
   - Capture test points
   - Perform alignment
   - Reset and repeat
3. Monitor:
   - Memory usage (should not exceed 200MB delta)
   - Frame rate (should stay above 30fps)
   - No memory leaks
   - No console errors accumulating

**Success Criteria**:
- No memory growth over time
- No frame rate degradation
- No service registration failures
- All operations complete in consistent time

---

### Multi-User Validation
**Objective**: Verify system works with different users/devices

**Procedure**:
1. Have 5+ testers run same alignment workflow
2. Each tester records:
   - Number of retries needed
   - Time to successful alignment
   - Any errors encountered
   - User experience rating (1-5)

**Expected Results**:
```
Tester | Retries | Time | Errors | Rating
-------|---------|------|--------|--------
User1  |    0    | 3m   |  None  |   5
User2  |    1    | 4m   | RTK Timeout |  4
User3  |    0    | 3m   |  None  |   5
-------|---------|------|--------|--------
Average Success Rate: 80%+
Average Time: 3-4 minutes
```

---

## Troubleshooting Guide

### Issue: "AlignmentManager instance not found"
**Symptoms**: 
- GnssStatusPanel can't capture points
- Console error: "AlignmentManager instance not found"

**Root Causes**:
1. AlignmentManager not in scene
2. AlignmentManager disabled
3. Scene loaded wrong

**Solutions**:
```
1. Check Hierarchy:
   - Ensure AlignmentManager GameObject exists
   - Verify it's not marked as Inactive
   
2. Check Inspector:
   - Assign SurveyPointConfig
   - Assign Model To Align
   - Verify RANSAC parameters set
   
3. Re-add Manager:
   - Delete AlignmentManager from scene
   - Create new GameObject with AlignmentManager script
   - Re-assign all references
   - Test again
```

---

### Issue: "GNSS Status not RTK Fixed"
**Symptoms**:
- Points rejected: "GNSS status not RTK Fixed"
- Can't capture alignment points
- FLX100 shows "Disconnected"

**Root Causes**:
1. Real FLX100 not connected
2. Network connection issue
3. MockFLX100Device not returning RTK Fixed status

**Solutions**:

**For Real Device**:
```
1. Verify Hardware:
   - FLX100 powered on
   - Network connection active
   - IP Address correct in DeviceSettings
   
2. Check Network:
   - Ping FLX100 device: ping <IP>
   - Check firewall allows port 8080
   - Verify same network subnet
   
3. Test Connection:
   var manager = FLX100Manager.Instance;
   bool connected = manager.IsConnected;
   Debug.Log($"Connected: {connected}");
```

**For Mock Device**:
```
1. Verify MockFLX100Device in scene
2. Check if providing RTK Fixed status:
   - Edit MockFLX100Device script
   - Ensure status = "RTK Fixed"
   - Verify data parsing works
```

---

### Issue: "Horizontal accuracy too large"
**Symptoms**:
- Points rejected with accuracy warning
- GNSS data received but accuracy poor

**Root Causes**:
1. Poor satellite geometry
2. Multipath interference
3. Threshold set too strict

**Solutions**:
```
1. Improve GNSS Conditions:
   - Move to open sky area
   - Away from tall buildings
   - Avoid tunnels/overpasses
   
2. Wait for Better Fix:
   - RTK convergence takes 30-120 seconds
   - Wait for horizontal accuracy < 0.5m
   
3. Adjust Thresholds (if needed):
   - Edit ProjectSettings asset
   - Increase gnssHorizontalAccuracyThreshold
   - Setting: 0.5m (default) → 1.0m (relaxed)
   - Note: May affect alignment accuracy
```

---

### Issue: "Alignment failed: RANSAC could not find valid transformation"
**Symptoms**:
- 3+ points captured but alignment fails
- Console: "RANSAC could not find valid transformation"
- Model doesn't move

**Root Causes**:
1. Points are collinear (on a line)
2. RANSAC distance threshold too strict
3. Digital survey points don't match real points

**Solutions**:
```
1. Check Point Geometry:
   Debug.Log("Points:");
   for (int i = 0; i < points.Count; i++)
       Debug.Log($"Pt{i}: {points[i]}");
   // Should not be on same line!
   
2. Relax RANSAC Threshold:
   - Current: 0.5m
   - Try: 1.0m (more permissive)
   - Check AlignmentManager in Inspector
   
3. Verify Point Matching:
   - Check survey points in SurveyPointConfig
   - Ensure digital points match real layout
   - Names must match exactly
```

---

### Issue: "ConfigurationService failed to initialize"
**Symptoms**:
- Config not loading
- Using default settings instead of custom

**Solutions**:
```
1. Create settings.json:
   {
     "surveyDataFileName": "SurveyPoints.csv",
     "utmZone": 32,
     "gnssHorizontalAccuracyThreshold": 0.5,
     "gnssVerticalAccuracyThreshold": 1.0
   }
   
2. Place in:
   Assets/StreamingAssets/settings.json
   
3. Reload scene
   
4. Check Console:
   "Configuration loaded from ..."
```

---

### Issue: Low Frame Rate During Alignment
**Symptoms**:
- Frame rate drops to < 30fps
- UI lags during RANSAC calculation
- Stuttering motion

**Solutions**:
```
1. Check RANSAC Iterations:
   - Reduce from 500 to 250
   - Trade accuracy for speed
   
2. Run Alignment Async:
   - Move RANSAC to coroutine
   - Show progress bar while computing
   
3. Profile Performance:
   - Window > Analysis > Profiler
   - Check which script takes time
   - Optimize bottlenecks
```

---

## Performance Benchmarks

### Expected Performance Metrics

| Operation | Time | Memory |
|-----------|------|--------|
| SceneContext Init | 50-100ms | ~5MB |
| Configuration Load | 10-50ms | ~2MB |
| Single Point Capture | < 10ms | negligible |
| RANSAC (500 iterations) | 200-400ms | ~10MB |
| Model Placement | < 50ms | < 1MB |
| UI Status Update | < 5ms | negligible |

### Memory Usage Baseline
```
Application Start: ~100MB
After First Alignment: ~120MB
Sustained (no leaks): ~120MB (±5MB)
After 30-min session: ~130MB max
```

### GNSS Update Frequency
- Poll Rate: 1 second
- Update Rate: Variable (based on device)
- UI Update Rate: Real-time (capped at 60fps)

### Alignment Accuracy Targets
```
Well-Conditioned Points:
- 3-4 points: ±0.3m
- 5+ points: ±0.2m (RANSAC filtering)

Poor Conditions:
- Limited satellites: ±0.5-1.0m
- Multipath area: ±0.5-1.0m
```

---

## Sign-Off Checklist

- [ ] All unit tests passed
- [ ] All integration tests passed
- [ ] Accuracy validation complete
- [ ] Load testing passed (30+ min)
- [ ] No memory leaks detected
- [ ] Frame rate maintained > 30fps
- [ ] Error recovery verified
- [ ] Multi-user testing done
- [ ] Documentation complete
- [ ] Ready for deployment

---

**Document Version**: 1.0  
**Last Updated**: December 30, 2025  
**Status**: ✅ READY FOR TESTING

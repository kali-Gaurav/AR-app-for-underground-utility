using System.Collections.Generic;
using GeospatialTesting.Core;
using Google.XR.ARCoreExtensions;
using UnityEngine;
using GeospatialTesting.Core.DI;
using UnityEngine.XR.ARSubsystems;
using System.Linq;

namespace GeospatialTesting.Managers
{
    /// <summary>
    /// Manages the interactive, in-app georeferencing workflow.
    /// </summary>
    public class InteractiveAlignmentManager : MonoBehaviour
    {
        public AlignmentState CurrentState { get; private set; } = AlignmentState.Idle;

        private List<Transform> _modelPoints = new List<Transform>();
        private List<GeoPose> _realWorldPoints = new List<GeoPose>();

        private Transform _selectedModelPoint; // The currently highlighted model point
        private AlignController _alignController;
        private AREarthManager _earthManager;
        private GeospatialUIManager _uiManager;

        private void Start()
        {
            _alignController = FindFirstObjectByType<AlignController>();
            _earthManager = FindFirstObjectByType<AREarthManager>();
            _uiManager = ServiceLocator.Resolve<GeospatialUIManager>();

            if (_alignController == null || _earthManager == null || _uiManager == null)
            {
                Debug.LogError("InteractiveAlignmentManager: A critical dependency could not be resolved. Disabling component.");
                enabled = false;
            }
        }

        private void Update()
        {
            // Safety check - disable if critical components are null
            if (_alignController == null || _earthManager == null || _uiManager == null)
            {
                return;
            }
            
            // Handle model point selection when in the correct state
            if (CurrentState == AlignmentState.SelectingModelPoints)
            {
                HandleModelSelection();
            }

            // Update real-time coordinate display when waiting for capture
            if (CurrentState == AlignmentState.AwaitingRealWorldCapture)
            {
                if (_earthManager.EarthTrackingState == TrackingState.Tracking) // Use ARCore's tracking state
                {
                    var geospatialPose = _earthManager.CameraGeospatialPose;
                    if (_uiManager != null)
                    {
                        _uiManager.UpdateRealtimeCoordinates(geospatialPose.Latitude, geospatialPose.Longitude, geospatialPose.Altitude);
                        _uiManager.UpdateRealtimeAccuracy(geospatialPose.HorizontalAccuracy, geospatialPose.VerticalAccuracy);
                    }
                }
                else if (Input.location.status == LocationServiceStatus.Running) // Fallback to raw GNSS if Earth tracking is not active
                {
                    var loc = Input.location.lastData;
                    if (_uiManager != null)
                    {
                        _uiManager.UpdateRealtimeCoordinates(loc.latitude, loc.longitude, loc.altitude);
                        // Input.location.lastData does not provide accuracy, use placeholder or don't update
                        _uiManager.UpdateRealtimeAccuracy(-1.0, -1.0); // -1.0 to indicate unknown accuracy
                    }
                }
                else
                {
                    // Clear UI if no tracking/location is available
                    if (_uiManager != null)
                    {
                        _uiManager.UpdateRealtimeCoordinates(0, 0, 0);
                        _uiManager.UpdateRealtimeAccuracy(0, 0);
                    }
                }
            }
            else
            {
                // Clear UI if not in awaiting capture state
                if (_uiManager != null)
                {
                    _uiManager.UpdateRealtimeCoordinates(0, 0, 0);
                    _uiManager.UpdateRealtimeAccuracy(0, 0);
                }
            }
        }

        /// <summary>
        /// Handles the logic for the main "Capture" button, which has different
        /// functions depending on the current alignment state.
        /// </summary>
        public void OnCaptureButtonPressed()
        {
            switch (CurrentState)
            {
                case AlignmentState.SelectingModelPoints:
                    CaptureSelectedModelPoint();
                    break;
                case AlignmentState.AwaitingRealWorldCapture:
                    CaptureRealWorldPoint();
                    break;
            }
        }

        /// <summary>
        /// Called by a UI button to begin the interactive alignment process.
        /// </summary>
        public void BeginModelPointSelection()
        {
            if (CurrentState != AlignmentState.Idle) return;

            Reset();
            CurrentState = AlignmentState.SelectingModelPoints;
            _uiManager.UpdateStatus("Tap on a survey point in the model to select it.", StatusType.Info);
        }

        /// <summary>
        /// Called by a UI button to confirm that all model points have been selected.
        /// </summary>
        public void FinishModelPointSelection()
        {
            if (CurrentState != AlignmentState.SelectingModelPoints || _modelPoints.Count < 3)
            {
                _uiManager.ShowQuickStatus("You must select at least 3 model points to proceed.", StatusType.Warning);
                return;
            }

            CurrentState = AlignmentState.AwaitingRealWorldCapture;
            UpdateRealWorldCaptureInstructions();
        }

        private void CaptureSelectedModelPoint()
        {
            if (_selectedModelPoint == null)
            {
                _uiManager.ShowQuickStatus("No model point selected. Tap on a point.", StatusType.Warning);
                return;
            }

            if (_modelPoints.Contains(_selectedModelPoint))
            {
                _uiManager.ShowQuickStatus($"'{_selectedModelPoint.name}' has already been added.", StatusType.Warning);
                return;
            }

            _modelPoints.Add(_selectedModelPoint);
            _uiManager.ShowQuickStatus($"Added '{_selectedModelPoint.name}' to alignment set ({_modelPoints.Count} total).", StatusType.Success);
            _selectedModelPoint = null; // Deselect after adding
        }

        private void CaptureRealWorldPoint()
        {
            if (_earthManager.EarthTrackingState != TrackingState.Tracking)
            {
                _uiManager.ShowQuickStatus("Cannot capture point: ARCore Earth Tracking is not active.", StatusType.Error);
                return;
            }
            
            var pose = _earthManager.CameraGeospatialPose;
            _realWorldPoints.Add(new GeoPose { latitude = pose.Latitude, longitude = pose.Longitude, altitude = pose.Altitude });
            _uiManager.ShowQuickStatus($"Captured real-world point {_realWorldPoints.Count} of {_modelPoints.Count}.", StatusType.Success);

            // If we have captured all the required points, perform alignment
            if (_realWorldPoints.Count == _modelPoints.Count)
            {
                PerformAlignment();
            }
            else
            {
                // Otherwise, update instructions for the next point
                UpdateRealWorldCaptureInstructions();
            }
        }

        private void PerformAlignment()
        {
            if (_modelPoints.Count != _realWorldPoints.Count)
            {
                Debug.LogError("Mismatch between model point and real-world point counts!");
                CurrentState = AlignmentState.Idle;
                _uiManager.UpdateStatus("Alignment failed: Point count mismatch.", StatusType.Error);
                return;
            }

            CurrentState = AlignmentState.CalculatingAlignment;
            _uiManager.UpdateStatus("Calculating alignment...", StatusType.Processing);

            var modelPositions = _modelPoints.Select(p => p).ToList(); // Pass Transforms directly
            
            // Call the new method in AlignController
            _alignController.PerformAlignmentWithProvidedPoints(modelPositions, _realWorldPoints);

            CurrentState = AlignmentState.AlignmentComplete;
            _uiManager.UpdateStatus("Interactive alignment complete!", StatusType.Success);
            Reset(); // Reset for the next alignment
        }

        /// <summary>
        /// Uses raycasting to select a model point.
        /// </summary>
        private void HandleModelSelection()
        {
            if (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began)
            {
                Ray ray = Camera.main.ScreenPointToRay(Input.GetTouch(0).position);
                if (Physics.Raycast(ray, out RaycastHit hit))
                {
                    // Check if the hit object is part of the model we want to align
                    if (hit.transform.IsChildOf(_alignController.modelToAlign))
                    {
                        _selectedModelPoint = hit.transform;
                        // Provide feedback to the user
                        _uiManager.UpdateStatus($"Selected '{_selectedModelPoint.name}'. Press 'Capture' to add it to the set.", StatusType.Info);
                    }
                }
            }
        }

        private void UpdateRealWorldCaptureInstructions()
        {
            int nextPointIndex = _realWorldPoints.Count;
            if (nextPointIndex < _modelPoints.Count)
            {
                string nextPointName = _modelPoints[nextPointIndex].name;
                _uiManager.UpdateStatus($"Walk to the real-world location of '{nextPointName}' and press 'Capture'.", StatusType.Info);
            }
        }

        public void Reset()
        {
            CurrentState = AlignmentState.Idle;
            _modelPoints.Clear();
            _realWorldPoints.Clear();
            _selectedModelPoint = null;
            _uiManager.UpdateStatus("Interactive alignment reset.", StatusType.Info);
        }
    }
}

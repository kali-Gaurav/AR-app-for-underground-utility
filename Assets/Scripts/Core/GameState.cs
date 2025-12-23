using System;
using UnityEngine;

namespace GeospatialTesting
{
    /// <summary>
    /// Event for game state changes.
    /// </summary>
    public class GameStateChanged
    {
        public GameState NewState { get; }

        public GameStateChanged(GameState newState)
        {
            NewState = newState;
        }
    }

    public enum GameState
    {
        Idle,
        Testing, // User is placing models on planes, selecting models
        Alignment, // User is in alignment UI, can refine or drop
        ProcessingAlignment, // Alignment calculations are running
        Error,
        TrackingLost,
        ConnectionFailed,
        AlignmentFailed_NotEnoughPoints,
        AlignmentFailed_CollinearPoints
    }

    [Serializable]
    public class ModelConfiguration
    {
        public string modelName;
        public GameObject modelPrefab;
        [HideInInspector] // This should not be set manually in the editor
        public GameObject instantiatedObject;
    }
}
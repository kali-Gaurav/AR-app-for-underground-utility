namespace GeospatialTesting.Core
{
    /// <summary>
    /// Defines the states for the interactive alignment workflow.
    /// </summary>
    public enum AlignmentState
    {
        Idle,
        SelectingModelPoints,
        AwaitingRealWorldCapture,
        CalculatingAlignment,
        AlignmentComplete
    }
}

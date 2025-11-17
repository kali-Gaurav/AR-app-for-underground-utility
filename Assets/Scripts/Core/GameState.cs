namespace GeospatialTesting
{
    public enum GameState
    {
        Testing,
        Alignment
    }

    public class GameStateChanged
    {
        public GameState NewState { get; }

        public GameStateChanged(GameState newState)
        {
            NewState = newState;
        }
    }
}

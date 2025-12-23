using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace GeospatialTesting
{
    public class GameStateChangedEventArgs
    {
        public GameState NewState { get; private set; }

        public GameStateChangedEventArgs(GameState newState)
        {
            NewState = newState;
        }
    }
}

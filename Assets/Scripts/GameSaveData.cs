using System;
using System.Collections.Generic;

// [Serializable] is required for JSON serialization
[Serializable]
public class GameSaveData 
{
    // Game State
    public int CurrentClueIndex;
    public string TeamName;
    // Store StartTime as a string so JSON serialization/deserialization remains simple
    // and matches how GameManager writes/reads the value (using ToString / TryParse).
    public string StartTime;
    
    // Checkpoint Data
    public List<int> SelectedIndices;
    
    // Model Activation State (optional but recommended for robustness)
    // You can determine the active models based on CurrentClueIndex, 
    // but saving explicit activation state can be a good safeguard.
    // public List<bool> ModelActivationStates; 
}
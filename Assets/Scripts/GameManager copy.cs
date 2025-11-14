using UnityEngine;
using UnityEngine.UIElements;
using System.Collections.Generic;
using System;
using System.Collections;
using System.IO; // Required for file operations

public class GameManager0 : MonoBehaviour
{
    [Header("UI")]
    public UIDocument mainMenuUI;
    public UIDocument gameUI;
    public UIDocument gameOverUI;

    [Header("Vuforia Targets")]
    public List<GameObject> clueTargets; // assign Image Target GameObjects (Trackers) in Inspector
    public List<string> clueTexts;       // Hints corresponding to the trackers

    private int currentClueIndex = 0;
    private string teamName = "";
    private DateTime startTime;
    private bool isGameActive = false;
    private bool clueJustFound = false;
    private Label clueLabel;
    
    // Maintain selected indices privately after load/start
    private List<int> selectedIndices = new List<int>(); 

    void Start()
    {
        Application.targetFrameRate = 30;
        QualitySettings.vSyncCount = 0;
        
        // --- NEW: Check for saved game state ---
        if (LoadGameFromFile())
        {
            // If file loads successfully, resume the game
            ResumeGame();
        }
        else
        {
            // Otherwise, start fresh
            ShowMainMenu();
        }
    }

    void ShowMainMenu()
    {
        mainMenuUI.rootVisualElement.style.display = DisplayStyle.Flex;
        gameUI.rootVisualElement.style.display = DisplayStyle.None;
        gameOverUI.rootVisualElement.style.display = DisplayStyle.None;

        var startBtn = mainMenuUI.rootVisualElement.Q<Button>("startButton");
        startBtn.clicked -= OnStartClicked;
        startBtn.clicked += OnStartClicked;
    }

    void OnStartClicked()
    {
        var teamField = mainMenuUI.rootVisualElement.Q<TextField>("teamNameField");
        teamName = teamField != null ? teamField.value : "Unknown Team";

        if (string.IsNullOrEmpty(teamName)) teamName = "Unknown Team";
        StartCoroutine(SafeStartGame());
    }

    IEnumerator SafeStartGame()
    {
        Debug.Log($"🚀 Starting Game for Team: {teamName}");
        
        // Switch UI
        mainMenuUI.rootVisualElement.style.display = DisplayStyle.None;
        gameUI.rootVisualElement.style.display = DisplayStyle.Flex;
        gameOverUI.rootVisualElement.style.display = DisplayStyle.None;

        clueLabel = gameUI.rootVisualElement.Q<Label>("clueText");
        if (clueLabel == null)
        {
            Debug.LogError("❌ Missing Label named 'clueText' in Game UI UXML!");
            yield break;
        }

        // --- Initial Tracker/Model Setup ---
        
        // Ensure ALL Image Target Trackers are active, but their 3D MODEL children are hidden
        foreach (var tracker in clueTargets)
        {
            tracker.SetActive(true); // Tracker MUST be active to be found
            if (tracker.transform.childCount > 0)
            {
                tracker.transform.GetChild(0).gameObject.SetActive(false);
            }
        }
        
        // Randomize 3 clues
        selectedIndices.Clear();
        while (selectedIndices.Count < 3 && selectedIndices.Count < clueTargets.Count)
        {
            int idx = UnityEngine.Random.Range(0, clueTargets.Count);
            if (!selectedIndices.Contains(idx)) selectedIndices.Add(idx);
        }
        
        if (selectedIndices.Count == 0)
        {
            Debug.LogError("❌ Cannot start game: No clue targets were assigned or selected. Check 'clueTargets' in the Inspector.");
            ShowMainMenu(); 
            yield break;
        }
        Debug.Log($"🎯 Selected Clue Indices: {string.Join(", ", selectedIndices)}");
        
        // --- Set up listeners ONCE for ALL selected trackers ---
        SetupTrackerListeners(selectedIndices);
        
        // --- Initialize Game State and Save to File ---
        
        startTime = DateTime.Now;
        currentClueIndex = 0;
        isGameActive = false;
        clueJustFound = false;

        // Save initial state to file (now redundant PlayerPrefs calls are gone)
        SaveGameToFile(); 
        
        // Show countdown directly on clueText
        yield return StartCoroutine(CountdownRoutine());

        // After countdown, start the game by showing the first hint
        isGameActive = true;
        ShowCurrentHint();
    }
    
    // --- NEW: Function to handle game resume ---
    private void ResumeGame()
    {
        // Switch UI and get label reference
        mainMenuUI.rootVisualElement.style.display = DisplayStyle.None;
        gameUI.rootVisualElement.style.display = DisplayStyle.Flex;
        gameOverUI.rootVisualElement.style.display = DisplayStyle.None;
        clueLabel = gameUI.rootVisualElement.Q<Label>("clueText");
        
        // Re-initialize environment based on loaded data
        SetupTrackerListeners(selectedIndices); // Re-arm listeners

        // Activate previously found models and setup environment
        for (int i = 0; i < selectedIndices.Count; i++)
        {
            int targetIndex = selectedIndices[i];
            var tracker = clueTargets[targetIndex];
            tracker.SetActive(true); // Tracker always active

            // If this checkpoint was already cleared, activate its 3D model child
            if (i < currentClueIndex)
            {
                if (tracker.transform.childCount > 0)
                    tracker.transform.GetChild(0).gameObject.SetActive(true);
            }
            else
            {
                // Otherwise, ensure it remains hidden
                if (tracker.transform.childCount > 0)
                    tracker.transform.GetChild(0).gameObject.SetActive(false);
            }
        }
        
        // Resume Game Flow
        isGameActive = true;
        clueJustFound = false;
        ShowCurrentHint(); // Display the hint for the current checkpoint
    }
    
    // --- Helper to setup listeners (used by Start and Resume) ---
    private void SetupTrackerListeners(List<int> indices)
    {
         for (int i = 0; i < indices.Count; i++)
        {
            int targetIndex = indices[i];
            var tracker = clueTargets[targetIndex];
            var handler = tracker.GetComponentInChildren<DefaultObserverEventHandler>();
            
            if (handler != null)
            {
                handler.OnTargetFound.RemoveAllListeners(); 
                handler.OnTargetFound.AddListener(() => OnClueFound(targetIndex));
            }
        }
    }


    IEnumerator CountdownRoutine()
    {
        string[] countdowns = { "3", "2", "1", "Go!" };
        foreach (string text in countdowns)
        {
            clueLabel.text = text;
            yield return new WaitForSeconds(1f);
        }
    }

    void ShowCurrentHint()
    {
        if (currentClueIndex < selectedIndices.Count)
        {
            int masterClueIndex = selectedIndices[currentClueIndex];
            
            if (masterClueIndex >= 0 && masterClueIndex < clueTexts.Count)
            {
                clueLabel.text = $"Clue {currentClueIndex + 1}: {clueTexts[masterClueIndex]}";
                Debug.Log($"Hint Displayed: Clue {currentClueIndex + 1}");
            }
        }
    }


    void OnClueFound(int clueIndex)
    {
        // clueIndex here is the index in the MASTER clueTargets list
        if (!isGameActive || clueJustFound) return;
        
        // Need to check if this is the target we expect for the current stage
        if (currentClueIndex < selectedIndices.Count)
        {
            int expected = selectedIndices[currentClueIndex];
            if (clueIndex != expected)
            {
                Debug.Log($"Found Target Index {clueIndex}, but expected Checkpoint {currentClueIndex + 1} (Target Index {expected}).");
                return; // Found a target for a different stage, ignore it
            }
        }

        // It is the correct target!
        clueJustFound = true;
        StartCoroutine(HandleClueProgress(clueIndex));
    }

    IEnumerator HandleClueProgress(int clueIndex)
    {
        // Give a short grace period
        yield return new WaitForSeconds(0.5f);
        
        // 1. Activate the 3D MODEL child associated with the found tracker
        var foundTracker = clueTargets[clueIndex];
        if (foundTracker.transform.childCount > 0)
        {
            foundTracker.transform.GetChild(0).gameObject.SetActive(true);
        }

        // 2. Advance to the next game state
        currentClueIndex++;
        
        // --- NEW: SAVE TO FILE AT CHECKPOINT ---
        SaveGameToFile();
        
        // 3. Provide visual feedback and pause
        clueLabel.text = $"✅ CHECKPOINT {currentClueIndex} CLEARED! Next Hint Loading..."; // Using new index for the next hint number
        Debug.Log($"Checkpoint {currentClueIndex} cleared (Target Index {clueIndex}). PROGRESS SAVED.");
        
        yield return new WaitForSeconds(2.0f); // Give time for the user to see the activated model
        
        clueJustFound = false; // Allow tracking again

        if (currentClueIndex >= selectedIndices.Count)
        {
            EndGame();
        }
        else
        {
            ShowCurrentHint();
        }
    }

    void EndGame()
    {
        isGameActive = false;
        DateTime endTime = DateTime.Now;
        TimeSpan totalTime = endTime - startTime;

        // Delete the save file on game completion
        DeleteGameSaveFile(); 
        
        Debug.Log($"🏁 Game Over | Team: {teamName} | Time: {totalTime.TotalSeconds:F1}s");

        gameUI.rootVisualElement.style.display = DisplayStyle.None;
        gameOverUI.rootVisualElement.style.display = DisplayStyle.Flex;

        var resultText = gameOverUI.rootVisualElement.Q<Label>("resultText");
        resultText.text = $"Team: {teamName}\nTotal Time: {Mathf.RoundToInt((float)totalTime.TotalSeconds)}s";

        var restartBtn = gameOverUI.rootVisualElement.Q<Button>("restartButton");
        restartBtn.clicked -= OnRestartClicked;
        restartBtn.clicked += OnRestartClicked;
    }

    void OnRestartClicked()
    {
        // Delete all data and start fresh
        DeleteGameSaveFile();
        PlayerPrefs.DeleteAll();
        ShowMainMenu();
    }
    
    // --- FILE I/O IMPLEMENTATION ---

    private string GetSaveFilePath()
    {
        return Path.Combine(Application.persistentDataPath, "gamedata.json");
    }
    private void SaveGameToFile()
{
    var savePath = GetSaveFilePath();
    
    // Create the data object from the current game state
    GameSaveData data = new GameSaveData
    {
        CurrentClueIndex = currentClueIndex,
        TeamName = teamName,
        StartTime = startTime.ToString(), 
        SelectedIndices = selectedIndices
    };

    // 1. Serialize the object to a JSON string
    string json = JsonUtility.ToJson(data);

    try
    {
        // 2. Write the JSON string to the file
        File.WriteAllText(savePath, json);
        Debug.Log($"💾 Game state saved to: {savePath}");
    }
    catch (Exception e)
    {
        Debug.LogError($"❌ Failed to save game data: {e.Message}");
    }
}
private bool LoadGameFromFile()
{
    var savePath = GetSaveFilePath();

    if (!File.Exists(savePath))
    {
        return false;
    }

    try
    {
        string json = File.ReadAllText(savePath);
        GameSaveData data = JsonUtility.FromJson<GameSaveData>(json);

        // Apply the loaded data to the GameManager state
        currentClueIndex = data.CurrentClueIndex;
        teamName = data.TeamName;
        
        // 🔥 FIX: Safely parse the string back into a DateTime object 🔥
        if (DateTime.TryParse(data.StartTime, out DateTime loadedStartTime))
        {
            startTime = loadedStartTime;
        }
        else
        {
            // Fallback if parsing fails (shouldn't happen if SaveGameToFile is correct)
            startTime = DateTime.Now; 
        }
        // 🔥 END FIX 🔥
        
        selectedIndices = data.SelectedIndices;
        

        Debug.Log($"✅ Game state loaded successfully. Resuming at Checkpoint {currentClueIndex + 1}");
        return true;
    }
    catch (Exception e)
    {
        Debug.LogError($"❌ Failed to load game data: {e.Message}. Starting fresh.");
        // If load fails, delete the corrupted file
        DeleteGameSaveFile(); 
        return false;
    }
}
    private void DeleteGameSaveFile()
    {
        var savePath = GetSaveFilePath();
        if (File.Exists(savePath))
        {
            File.Delete(savePath);
            Debug.Log("🗑️ Game save file deleted.");
        }
    }
    
    // --- LIFECYCLE HOOKS (SAVES) ---

    void OnApplicationPause(bool pauseStatus)
    {
        // When the app goes to the background (paused)
        if (pauseStatus && isGameActive) 
        {
            Debug.Log("💾 Application Paused. Saving state to file.");
            SaveGameToFile();
        }
    }

    void OnApplicationQuit()
    {
        // When the app is closed gracefully
        if (isGameActive)
        {
            Debug.Log("💾 Application Quitting. Saving state to file.");
            SaveGameToFile();
        }
    }
}
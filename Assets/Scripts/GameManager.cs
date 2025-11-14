using UnityEngine;
using UnityEngine.UIElements;
using System.Collections.Generic;
using System;
using System.Collections;
using System.IO;

public class GameManager : MonoBehaviour
{
    [Header("UI")]
    public UIDocument mainMenuUI;
    public UIDocument gameUI;
    public UIDocument gameOverUI;

    [Header("Vuforia Targets")]
    public List<GameObject> clueTargets; // Assign Image Target GameObjects in Inspector
    public List<string> clueTexts;       // Hints corresponding to the trackers
    public int totalCluesToUse = 3; // Number of clues to use in a game session
    private int currentClueIndex = 0;
    private string teamName = "";
    private DateTime startTime;
    private bool isGameActive = false;
    private bool clueJustFound = false;
    private Label clueLabel;
    
    private List<int> selectedIndices = new List<int>(); 

    void Start()
    {
        Application.targetFrameRate = 30;
        QualitySettings.vSyncCount = 0;
        
        if (LoadGameFromFile())
        {
            ResumeGame();
        }
        else
        {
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
        
        mainMenuUI.rootVisualElement.style.display = DisplayStyle.None;
        gameUI.rootVisualElement.style.display = DisplayStyle.Flex;
        gameOverUI.rootVisualElement.style.display = DisplayStyle.None;

        clueLabel = gameUI.rootVisualElement.Q<Label>("clueText");
        if (clueLabel == null)
        {
            Debug.LogError("❌ Missing Label named 'clueText' in Game UI UXML!");
            yield break;
        }

        foreach (var tracker in clueTargets)
        {
            tracker.SetActive(true); 
            if (tracker.transform.childCount > 0)
            {
                tracker.transform.GetChild(0).gameObject.SetActive(false);
            }
        }
        
        selectedIndices.Clear();
        // Use the configurable totalCluesToUse instead of a hardcoded 3
        while (selectedIndices.Count < totalCluesToUse && selectedIndices.Count < clueTargets.Count)
        {
            int idx = UnityEngine.Random.Range(0, clueTargets.Count);
            if (!selectedIndices.Contains(idx)) selectedIndices.Add(idx);
        }
        
        if (selectedIndices.Count == 0)
        {
            Debug.LogError("❌ Cannot start game: No clue targets were assigned or selected.");
            ShowMainMenu(); 
            yield break;
        }
        Debug.Log($"🎯 Selected Clue Indices: {string.Join(", ", selectedIndices)}");
        
        SetupTrackerListeners(selectedIndices);
        
        startTime = DateTime.Now;
        currentClueIndex = 0;
        isGameActive = false;
        clueJustFound = false;

        SaveGameToFile(); 
        
        yield return StartCoroutine(CountdownRoutine());

        isGameActive = true;
        ShowCurrentHint();
    }
    
    private void ResumeGame()
    {
        mainMenuUI.rootVisualElement.style.display = DisplayStyle.None;
        gameUI.rootVisualElement.style.display = DisplayStyle.Flex;
        gameOverUI.rootVisualElement.style.display = DisplayStyle.None;
        clueLabel = gameUI.rootVisualElement.Q<Label>("clueText");
        
        SetupTrackerListeners(selectedIndices);

        for (int i = 0; i < selectedIndices.Count; i++)
        {
            int targetIndex = selectedIndices[i];
            var tracker = clueTargets[targetIndex];
            tracker.SetActive(true);

            if (i < currentClueIndex)
            {
                if (tracker.transform.childCount > 0)
                    tracker.transform.GetChild(0).gameObject.SetActive(true);
            }
            else
            {
                if (tracker.transform.childCount > 0)
                    tracker.transform.GetChild(0).gameObject.SetActive(false);
            }
        }
        
        isGameActive = true;
        clueJustFound = false;
        ShowCurrentHint();
    }
    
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
                clueLabel.text = $"{clueTexts[masterClueIndex]}";
                Debug.Log($"Hint Displayed: Clue {currentClueIndex + 1}");
            }
        }
    }

    void OnClueFound(int clueIndex)
    {
        if (!isGameActive || clueJustFound) return;
        
        if (currentClueIndex < selectedIndices.Count)
        {
            int expected = selectedIndices[currentClueIndex];
            if (clueIndex != expected)
            {
                Debug.Log($"Found Target Index {clueIndex}, but expected Checkpoint {currentClueIndex + 1} (Target Index {expected}).");
                return;
            }
        }

        clueJustFound = true;
        StartCoroutine(HandleClueProgress(clueIndex));
    }
// In GameManager.cs, replace your existing HandleClueProgress method with this one:

IEnumerator HandleClueProgress(int clueIndex)
{
    yield return new WaitForSeconds(0.5f);
    
    var foundTracker = clueTargets[clueIndex];
    GameObject modelObject = null;
    if (foundTracker.transform.childCount > 0)
    {
        modelObject = foundTracker.transform.GetChild(0).gameObject;
        modelObject.SetActive(true);
    }

    // --- START: DYNAMIC CLUE LOGIC ---
    // This is the missing part that tells the 3D model what clue to show.
    if (modelObject != null)
    {
        var clueObjectComponent = modelObject.GetComponent<ClueObject>();
        if (clueObjectComponent != null)
        {
            // Check if there is a NEXT clue in our randomized list
            if (currentClueIndex + 1 < selectedIndices.Count)
            {
                // If so, get the index and text for the NEXT clue
                int nextMasterIndex = selectedIndices[currentClueIndex + 1];
                string nextClueText = clueTexts[nextMasterIndex];
                
                // Tell the current 3D model to display the NEXT clue's text
                clueObjectComponent.DisplayClue(nextClueText);
            }
            else
            {
                // This is the LAST clue, so display a completion message on the model
                clueObjectComponent.DisplayClue("Final clue found! The end is near!");
            }
        }
        else
        {
            Debug.LogError($"ERROR: The 3D model on '{foundTracker.name}' is missing the 'ClueObject.cs' script!");
        }
    }
    // --- END: DYNAMIC CLUE LOGIC ---

    currentClueIndex++;
    SaveGameToFile();
    
    // This updates the main UI label to show progress
    clueLabel.text = $"✅ CHECKPOINT {currentClueIndex} CLEARED!";
    Debug.Log($"Checkpoint {currentClueIndex} cleared. PROGRESS SAVED.");
    
    // Wait a moment so the player can read the "Cleared" message
    yield return new WaitForSeconds(3.0f); 
    
    clueJustFound = false;

    // Check if the game is over
    if (currentClueIndex >= selectedIndices.Count)
    {
        EndGame();
    }
    else
    {
        // If not over, update the UI with the hint for the new current checkpoint
        ShowCurrentHint();
    }
}
    void EndGame()
    {
        isGameActive = false;
        DateTime endTime = DateTime.Now;
        TimeSpan totalTime = endTime - startTime;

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
        DeleteGameSaveFile();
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
        
        GameSaveData data = new GameSaveData
        {
            CurrentClueIndex = currentClueIndex,
            TeamName = teamName,
            StartTime = startTime.ToString(), 
            SelectedIndices = selectedIndices
        };

        string json = JsonUtility.ToJson(data);

        try
        {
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
        if (!File.Exists(savePath)) return false;

        try
        {
            string json = File.ReadAllText(savePath);
            GameSaveData data = JsonUtility.FromJson<GameSaveData>(json);

            currentClueIndex = data.CurrentClueIndex;
            teamName = data.TeamName;
            
            if (DateTime.TryParse(data.StartTime, out DateTime loadedStartTime))
            {
                startTime = loadedStartTime;
            }
            else
            {
                startTime = DateTime.Now; 
            }
            
            selectedIndices = data.SelectedIndices;
            
            Debug.Log($"✅ Game state loaded successfully. Resuming at Checkpoint {currentClueIndex + 1}");
            return true;
        }
        catch (Exception e)
        {
            Debug.LogError($"❌ Failed to load game data: {e.Message}. Starting fresh.");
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
    
    void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus && isGameActive) 
        {
            SaveGameToFile();
        }
    }

    void OnApplicationQuit()
    {
        if (isGameActive)
        {
            SaveGameToFile();
        }
    }
}
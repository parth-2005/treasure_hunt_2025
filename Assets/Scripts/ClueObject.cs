using UnityEngine;
using TMPro; // Make sure you have TextMeshPro imported

public class ClueObject : MonoBehaviour
{
    // Drag the child TextMeshPro object here in the Unity Inspector
    public TextMeshPro clueDisplay;

    void Awake()
    {
        // Ensure the text is hidden when the game starts
        if (clueDisplay != null)
        {
            clueDisplay.gameObject.SetActive(false);
        }
    }

    // The GameManager will call this function to show a clue
    public void DisplayClue(string textToShow)
    {
        if (clueDisplay != null)
        {
            clueDisplay.text = textToShow;
            clueDisplay.gameObject.SetActive(true); // Show the text
        }
    }
}
using UnityEngine;

// Data model for branching dialogue.
// DialogueNode holds the NPC text and an array of player choices.
// Each choice points to the next node by index (-1 closes the dialogue).
[System.Serializable]
public class DialogueChoice
{
    public string text;
    public int nextNodeIndex; // -1 to end the conversation
}

[System.Serializable]
public class DialogueNode
{
    [TextArea(2, 5)]
    public string text;
    public bool isSecret;
    public DialogueChoice[] choices;
}

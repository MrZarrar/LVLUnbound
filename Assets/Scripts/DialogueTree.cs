using UnityEngine;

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

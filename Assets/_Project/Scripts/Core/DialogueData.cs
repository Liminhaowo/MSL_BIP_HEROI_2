using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "BipRPG/Dialogue", fileName = "Dialogue")]
public class DialogueData : ScriptableObject
{
    public string speakerName;
    [TextArea(2, 5)] public List<string> lines = new List<string>();
    public bool unlocksLightPulse;
}

using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Game/TurnConfig")]
public class TurnConfig : ScriptableObject
{
    public TurnType turnType;
    public List<TurnStep> steps = new();
}

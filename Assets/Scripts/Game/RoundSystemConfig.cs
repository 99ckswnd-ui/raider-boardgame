using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Game/RoundSystemConfig")]
public class RoundSystemConfig : ScriptableObject
{
    [Tooltip("16446")]
    public List<TurnConfig> turnsInOrder = new(4);
}

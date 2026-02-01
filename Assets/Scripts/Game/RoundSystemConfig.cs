using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Game/RoundSystemConfig")]
public class RoundSystemConfig : ScriptableObject
{
    [Tooltip("1 라운드는 4개의 턴으로 고정: 턴시작/다이스/배틀/턴종료")]
    public List<TurnConfig> turnsInOrder = new(4);
}

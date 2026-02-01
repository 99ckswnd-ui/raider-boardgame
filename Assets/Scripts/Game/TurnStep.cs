using System;
using UnityEngine;

[Serializable]
public class TurnStep
{
    public StepId stepId;

    [Tooltip("디버그/표시용 (비워도 됨)")]
    public string label;
}

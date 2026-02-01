using UnityEngine;

[CreateAssetMenu(menuName = "Game/GameConfig")]
public class GameConfig : ScriptableObject
{
    [Header("Progress")]
    public int maxRounds = 30;
    public int heroesCount = 3;

    [Header("Dice")]
    public int dicePerHero = 3;   // 영웅 1명당 주사위 개수

    [Header("Boards")]
    public Vector2Int heroBoardSize = new Vector2Int(4, 5);
    public Vector2Int bossBoardSize = new Vector2Int(4, 5);
    public Vector2Int bossFootprintSize = new Vector2Int(2, 2);

    [Header("Win Conditions")]
    public bool winBySurviveMaxRounds = true;
    public bool winByKillBoss = true;

    [Header("Lose Conditions")]
    public bool loseByCoreDestroyed = true;
    public bool loseByAllHeroesExhausted = true;

    [Header("UI/Counter Caps")]
    public int manaMax = 99;
}

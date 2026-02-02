using UnityEngine;

public class BattleContext
{
  
    public int Round; 
    public int TurnIndexInRound; 

    public int SharedResource;
    public int RerollResourceLeft;

 
    public int HeroesCount; 
    public int DicePerHero; 


    public Vector2Int HeroBoardSize;       
    public Vector2Int[] HeroPositions;     
    public int[] MoveRangePerHero;         


    public string RevealedEnemyAction; 
    public bool ExtraMoveChosen;       

    public int[,] RevealedHeroDice;

    public int[,] SelectedDiceIndicesPerHero;


    public int[,] SelectedDiceValuesPerHero;


    public int[] HeroDefense;           
    public int[] HeroBuffTurnsLeft;     
    public int[] HeroDebuffTurnsLeft;   


    public void InitFromConfig(GameConfig config)
    {
        HeroesCount = config != null ? config.heroesCount : 3;
        DicePerHero = config != null ? config.dicePerHero : 3;

        HeroBoardSize = config != null ? config.heroBoardSize : new Vector2Int(4, 5);

  
        HeroPositions = new Vector2Int[HeroesCount];
        MoveRangePerHero = new int[HeroesCount];

        HeroDefense = new int[HeroesCount];
        HeroBuffTurnsLeft = new int[HeroesCount];
        HeroDebuffTurnsLeft = new int[HeroesCount];

        for (int h = 0; h < HeroesCount; h++)
        {
            HeroDefense[h] = 0;
            HeroBuffTurnsLeft[h] = 0;
            HeroDebuffTurnsLeft[h] = 0;
        }



        for (int h = 0; h < HeroesCount; h++)
        {
            HeroPositions[h] = new Vector2Int(h, 0);
            MoveRangePerHero[h] = 1; 
        }

  
        RevealedHeroDice = new int[HeroesCount, DicePerHero];
        SelectedDiceIndicesPerHero = new int[HeroesCount, 2];
        SelectedDiceValuesPerHero = new int[HeroesCount, 2];

        ResetDiceTurnState();
    }


    public void ResetDiceTurnState()
    {
        RevealedEnemyAction = string.Empty;
        ExtraMoveChosen = false;


        if (RevealedHeroDice != null)
        {
            for (int h = 0; h < HeroesCount; h++)
            {
                for (int d = 0; d < DicePerHero; d++)
                {
                    RevealedHeroDice[h, d] = 0;
                }
            }
        }


        if (SelectedDiceIndicesPerHero != null)
        {
            for (int h = 0; h < HeroesCount; h++)
            {
                SelectedDiceIndicesPerHero[h, 0] = -1;
                SelectedDiceIndicesPerHero[h, 1] = -1;

                SelectedDiceValuesPerHero[h, 0] = 0;
                SelectedDiceValuesPerHero[h, 1] = 0;
            }
        }
    }


    public string GetRevealedDiceDebugString()
    {
        if (RevealedHeroDice == null) return "(no dice)";

        string s = "";
        for (int h = 0; h < HeroesCount; h++)
        {
            if (h > 0) s += " / ";
            s += $"Hero{h}(";
            for (int d = 0; d < DicePerHero; d++)
            {
                if (d > 0) s += ",";
                s += RevealedHeroDice[h, d];
            }
            s += ")";
        }
        return s;
    }

    public string GetSelectedDiceDebugString()
    {
        if (SelectedDiceIndicesPerHero == null) return "(no selection)";

        string s = "";
        for (int h = 0; h < HeroesCount; h++)
        {
            if (h > 0) s += " / ";

            int i0 = SelectedDiceIndicesPerHero[h, 0];
            int i1 = SelectedDiceIndicesPerHero[h, 1];
            int v0 = SelectedDiceValuesPerHero[h, 0];
            int v1 = SelectedDiceValuesPerHero[h, 1];

            s += $"Hero{h}: idx({i0},{i1}) val({v0},{v1})";
        }
        return s;
    }

    public string GetHeroPositionsDebugString()
    {
        if (HeroPositions == null) return "(no heroes)";
        string s = "";
        for (int h = 0; h < HeroesCount; h++)
        {
            if (h > 0) s += " / ";
            s += $"Hero{h}@{HeroPositions[h]}";
        }
        return s;
    }

}

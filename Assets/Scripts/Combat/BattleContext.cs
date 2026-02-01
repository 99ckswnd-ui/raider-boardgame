using UnityEngine;

public class BattleContext
{
    // ─────────────────────────
    // 진행 상태
    // ─────────────────────────
    public int Round;            // 1..maxRounds
    public int TurnIndexInRound; // 1..4 (턴시작/다이스/배틀/턴종료)

    // ─────────────────────────
    // 공용 자원(임시/확장 가능)
    // ─────────────────────────
    public int SharedResource;
    public int RerollResourceLeft;

    // ─────────────────────────
    // 설정값 (전투 시작 시 GameConfig에서 세팅)
    // ─────────────────────────
    public int HeroesCount; // = gameConfig.heroesCount (현재 3)
    public int DicePerHero; // = gameConfig.dicePerHero (현재 3)

    // ─────────────────────────
    // 보드/이동 (이동은 주사위와 무관한 독립 시스템)
    // ─────────────────────────
    public Vector2Int HeroBoardSize;       // = gameConfig.heroBoardSize
    public Vector2Int[] HeroPositions;     // [heroIndex] => 좌표
    public int[] MoveRangePerHero;         // [heroIndex] => 이동거리(기본 1, 효과로 변경 가능)

    // ─────────────────────────
    // 다이스(턴) 상태
    // ─────────────────────────
    public string RevealedEnemyAction; // 적 행동 공개(임시 텍스트)
    public bool ExtraMoveChosen;       // 추가 이동 여부(이동을 1회 더 반복)

    // 영웅별 주사위 결과: [heroIndex, dieIndex] => 1..6
    public int[,] RevealedHeroDice;

    // 영웅별 선택 주사위 2개: [heroIndex, 0 or 1] => dieIndex(0..DicePerHero-1)
    public int[,] SelectedDiceIndicesPerHero;

    // (편의) 선택된 주사위 값 2개: [heroIndex, 0 or 1] => 1..6
    public int[,] SelectedDiceValuesPerHero;

    // ─────────────────────────
    // 턴종료(턴) 임시 상태(카운트다운 검증용)
    // ─────────────────────────
    public int[] HeroDefense;           // 영웅별 방어력(턴종료에 감소/제거 테스트용)
    public int[] HeroBuffTurnsLeft;     // 영웅별 버프 남은 턴(임시)
    public int[] HeroDebuffTurnsLeft;   // 영웅별 디버프 남은 턴(임시)


    // ─────────────────────────
    // 초기화
    // ─────────────────────────
    public void InitFromConfig(GameConfig config)
    {
        HeroesCount = config != null ? config.heroesCount : 3;
        DicePerHero = config != null ? config.dicePerHero : 3;

        HeroBoardSize = config != null ? config.heroBoardSize : new Vector2Int(4, 5);

        // 보드/이동
        HeroPositions = new Vector2Int[HeroesCount];
        MoveRangePerHero = new int[HeroesCount];

        HeroDefense = new int[HeroesCount];
        HeroBuffTurnsLeft = new int[HeroesCount];
        HeroDebuffTurnsLeft = new int[HeroesCount];

        // 임시 초기값(원하면 0으로 둬도 됨)
        for (int h = 0; h < HeroesCount; h++)
        {
            HeroDefense[h] = 0;
            HeroBuffTurnsLeft[h] = 0;
            HeroDebuffTurnsLeft[h] = 0;
        }


        // 임시 시작 위치(겹치지 않게 배치)
        // 예: (0,0), (1,0), (2,0) …
        for (int h = 0; h < HeroesCount; h++)
        {
            HeroPositions[h] = new Vector2Int(h, 0);
            MoveRangePerHero[h] = 1; // 기본 이동 1칸
        }

        // 다이스(턴)
        RevealedHeroDice = new int[HeroesCount, DicePerHero];
        SelectedDiceIndicesPerHero = new int[HeroesCount, 2];
        SelectedDiceValuesPerHero = new int[HeroesCount, 2];

        ResetDiceTurnState();
    }

    // 다이스(턴) 시작 시 호출 권장
    public void ResetDiceTurnState()
    {
        RevealedEnemyAction = string.Empty;
        ExtraMoveChosen = false;

        // 주사위 결과 초기화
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

        // 선택 초기화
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

    // ─────────────────────────
    // 디버그 유틸
    // ─────────────────────────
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

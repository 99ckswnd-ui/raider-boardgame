using System.Collections;
using UnityEngine;

public class StepExecutor
{
    public struct DiceRef
    {
        public int heroIndex;
        public int dieIndex;

        public DiceRef(int heroIndex, int dieIndex)
        {
            this.heroIndex = heroIndex;
            this.dieIndex = dieIndex;
        }
    }


    public event System.Action OnEnemyTurnStartEffects;
    public event System.Action OnAllyTurnStartEffects;


    public event System.Action OnDiceTurnEnemyActionRevealed;

    public event System.Action OnDiceTurnExtraMoveChoiceRequested; 
    public event System.Action OnDiceTurnExtraMoveChoiceResolved;  

    public event System.Action OnDiceTurnSlotsRevealed;
    public event System.Action OnDiceTurnSlotChosen;


    public event System.Action OnDiceTurnDiceChoiceRequested; 
    public event System.Action OnDiceTurnDiceChoiceResolved;  


    public event System.Action<int> OnDiceTurnRerollResourceChanged;
    public event System.Action OnDiceTurnRerollPerformed;


    public System.Func<BattleContext, int, int, MoveDir> DecideMoveDirection;

    public event System.Action OnAllyTurnEndEffects;
    public event System.Action OnEnemyTurnEndEffects;


    private bool? _pendingExtraMoveChoice;

    public void SetExtraMoveChoice(bool choice)
    {
        _pendingExtraMoveChoice = choice;
    }


    private int[,] _pendingSelectedDiceIndices; 
    private bool[] _heroSelectionSubmitted;     

    private bool _rerollRequested;
    private DiceRef[] _rerollTargets;

    private bool _confirmRequested;


    public void SubmitDiceSelection(int heroIndex, int dieIdx0, int dieIdx1)
    {
        if (_heroSelectionSubmitted == null || _pendingSelectedDiceIndices == null)
            return; 

        if (heroIndex < 0 || heroIndex >= _heroSelectionSubmitted.Length)
            return;

        if (dieIdx0 == dieIdx1)
            return;


        if (dieIdx0 < 0 || dieIdx0 >= 3) return;
        if (dieIdx1 < 0 || dieIdx1 >= 3) return;

        _pendingSelectedDiceIndices[heroIndex, 0] = dieIdx0;
        _pendingSelectedDiceIndices[heroIndex, 1] = dieIdx1;
        _heroSelectionSubmitted[heroIndex] = true;
    }


    public void RequestRerollHighlightedDice(DiceRef[] targets)
    {
        _rerollTargets = targets;
        _rerollRequested = true;
    }


    public void RequestConfirmDiceSelection()
    {
        _confirmRequested = true;
    }

    public IEnumerator ExecuteStep(BattleContext ctx, StepId stepId)
    {
        switch (stepId)
        {

            case StepId.IncreaseSharedResource:
                ctx.SharedResource += 2; 
                ctx.RerollResourceLeft = 1; 
                Debug.Log($"11 -> SharedResource={ctx.SharedResource}, RerollLeft={ctx.RerollResourceLeft}");
                yield break;

            case StepId.EnemyTurnStartEffects:
                Debug.Log(" 136");
                OnEnemyTurnStartEffects?.Invoke();
                yield break;

            case StepId.AllyTurnStartEffects:
                Debug.Log("   136   ");
                OnAllyTurnStartEffects?.Invoke();
                yield break;


            case StepId.RevealEnemyAction:
                yield return RevealEnemyAction(ctx);
                yield break;

            case StepId.ChooseExtraMove:
                yield return ChooseExtraMove(ctx);
                yield break;

            case StepId.RollDiceRevealSlots:
                yield return RollDiceAndRevealSlots(ctx);
                yield break;

            case StepId.RerollAndChoose:
                yield return ChooseDicePerHero(ctx);
                yield break;


            case StepId.ExecuteMovement:
                yield return ExecuteMovement(ctx);
                yield break;

            default:
                Debug.LogWarning($"[StepExecutor] StepId: {stepId}");
                yield break;


            case StepId.AllyTurnEndEffects:
                yield return AllyTurnEndEffects(ctx);
                yield break;

            case StepId.EnemyTurnEndEffects:
                yield return EnemyTurnEndEffects(ctx);
                yield break;

            case StepId.TickAndCleanupStatuses:
                yield return TickAndCleanupStatuses(ctx);
                yield break;
        }
    }

    private IEnumerator RevealEnemyAction(BattleContext ctx)
    {
        ctx.ResetDiceTurnState();

        string[] actions =
        {
            "236623"
        };

        ctx.RevealedEnemyAction = actions[Random.Range(0, actions.Length)];

        Debug.Log($"    375 -> {ctx.RevealedEnemyAction}");
        OnDiceTurnEnemyActionRevealed?.Invoke();
        yield break;
    }

    private IEnumerator ChooseExtraMove(BattleContext ctx)
    {
        _pendingExtraMoveChoice = null;

        Debug.Log("   137 -> YES/NO");
        OnDiceTurnExtraMoveChoiceRequested?.Invoke();

        while (_pendingExtraMoveChoice == null)
            yield return null;

        ctx.ExtraMoveChosen = _pendingExtraMoveChoice.Value;

        Debug.Log($"  16  -> {(ctx.ExtraMoveChosen ? "y" : "n")}");
        OnDiceTurnExtraMoveChoiceResolved?.Invoke();

        yield break;
    }

    private IEnumerator RollDiceAndRevealSlots(BattleContext ctx)
    {
        for (int h = 0; h < ctx.HeroesCount; h++)
        {
            for (int d = 0; d < ctx.DicePerHero; d++)
            {
                ctx.RevealedHeroDice[h, d] = Random.Range(1, 7);
            }
        }

        Debug.Log("   663");
        OnDiceTurnSlotsRevealed?.Invoke();
        yield break;
    }


    private IEnumerator ChooseDicePerHero(BattleContext ctx)
    {
        _rerollRequested = false;
        _rerollTargets = null;
        _confirmRequested = false;


        OnDiceTurnRerollResourceChanged?.Invoke(ctx.RerollResourceLeft);


        if (ctx == null || ctx.RevealedHeroDice == null ||
            ctx.SelectedDiceIndicesPerHero == null || ctx.SelectedDiceValuesPerHero == null)
        {
            Debug.LogWarning("    BattleContext .");
            yield break;
        }

        int heroes = ctx.HeroesCount;


        _pendingSelectedDiceIndices = new int[heroes, 2];
        _heroSelectionSubmitted = new bool[heroes];

        for (int h = 0; h < heroes; h++)
        {
            _pendingSelectedDiceIndices[h, 0] = -1;
            _pendingSelectedDiceIndices[h, 1] = -1;
            _heroSelectionSubmitted[h] = false;
        }

        Debug.Log("        (UI) ->, Confirm");
        OnDiceTurnDiceChoiceRequested?.Invoke();

        while (true)
        {
            if (_rerollRequested)
            {
                _rerollRequested = false;

                if (ctx.RerollResourceLeft > 0 && _rerollTargets != null && _rerollTargets.Length > 0)
                {
                    for (int i = 0; i < _rerollTargets.Length; i++)
                    {
                        int h = _rerollTargets[i].heroIndex;
                        int d = _rerollTargets[i].dieIndex;

                        if (h < 0 || h >= ctx.HeroesCount) continue;
                        if (d < 0 || d >= ctx.DicePerHero) continue;

                        ctx.RevealedHeroDice[h, d] = Random.Range(1, 7);
                    }

                    ctx.RerollResourceLeft = 0;
                    OnDiceTurnRerollResourceChanged?.Invoke(ctx.RerollResourceLeft);

                    OnDiceTurnRerollPerformed?.Invoke();
                    OnDiceTurnSlotsRevealed?.Invoke(); 
                }

                _rerollTargets = null;
            }


            if (_confirmRequested)
            {
                bool allDone = true;
                for (int h = 0; h < heroes; h++)
                {
                    if (!_heroSelectionSubmitted[h])
                    {
                        allDone = false;
                        break;
                    }
                }

                if (allDone) break;

                yield return null;
                continue;
            }

            yield return null;
        }


        for (int h = 0; h < heroes; h++)
        {
            int i0 = _pendingSelectedDiceIndices[h, 0];
            int i1 = _pendingSelectedDiceIndices[h, 1];

            if (i0 < 0 || i0 >= ctx.DicePerHero || i1 < 0 || i1 >= ctx.DicePerHero || i0 == i1)
            {
                Debug.LogWarning($"         Hero{h} . idx({i0},{i1}) -> (0,1)");
                i0 = 0;
                i1 = 1;
            }

            ctx.SelectedDiceIndicesPerHero[h, 0] = i0;
            ctx.SelectedDiceIndicesPerHero[h, 1] = i1;

            int v0 = ctx.RevealedHeroDice[h, i0];
            int v1 = ctx.RevealedHeroDice[h, i1];

            ctx.SelectedDiceValuesPerHero[h, 0] = v0;
            ctx.SelectedDiceValuesPerHero[h, 1] = v1;
        }

        Debug.Log("        14");
        OnDiceTurnDiceChoiceResolved?.Invoke();
        OnDiceTurnSlotChosen?.Invoke();
        yield break;
    }


    private IEnumerator ExecuteMovement(BattleContext ctx)
    {
        int moveRepeats = ctx.ExtraMoveChosen ? 2 : 1;

        Debug.Log($"         {moveRepeats}{(ctx.ExtraMoveChosen ? "ON" : "OFF")})");

        for (int rep = 0; rep < moveRepeats; rep++)
        {
            Debug.Log($"         {rep + 1}/{moveRepeats}");

            for (int h = 0; h < ctx.HeroesCount; h++)
            {
                int range = 1;
                if (ctx.MoveRangePerHero != null && h < ctx.MoveRangePerHero.Length)
                    range = Mathf.Max(1, ctx.MoveRangePerHero[h]);

                MoveDir dir = DecideMoveDirection != null
                    ? DecideMoveDirection(ctx, h, rep)
                    : GetForcedRandomDir();

                Vector2Int before = ctx.HeroPositions[h];

                bool movedAtLeastOnce = false;
                for (int step = 0; step < range; step++)
                {
                    bool ok = MovementSystem.TryMoveHero(ctx, h, dir);
                    if (!ok) break;
                    movedAtLeastOnce = true;
                }

                Vector2Int after = ctx.HeroPositions[h];

                if (movedAtLeastOnce)
                    Debug.Log($"          - Hero{h} : {before} -> {after} (dir={dir}, range={range})");
                else
                    Debug.Log($"          - Hero{h} : {before} (dir={dir}, range={range})");
            }
        }

        yield break;
    }

    private MoveDir GetForcedRandomDir()
    {
        MoveDir[] dirs = { MoveDir.Up, MoveDir.Down, MoveDir.Left, MoveDir.Right };
        return dirs[Random.Range(0, dirs.Length)];
    }

    private IEnumerator AllyTurnEndEffects(BattleContext ctx)
    {
        Debug.Log("        1");
        OnAllyTurnEndEffects?.Invoke();
        yield break;
    }

    private IEnumerator EnemyTurnEndEffects(BattleContext ctx)
    {
        Debug.Log("   2     ");
        OnEnemyTurnEndEffects?.Invoke();
        yield break;
    }

    private IEnumerator TickAndCleanupStatuses(BattleContext ctx)
    {
        if (ctx.HeroDefense == null || ctx.HeroBuffTurnsLeft == null || ctx.HeroDebuffTurnsLeft == null)
        {
            Debug.LogWarning("      3  . BattleContext.InitFromConfig.");
            yield break;
        }

        for (int h = 0; h < ctx.HeroesCount; h++)
        {
            int defBefore = ctx.HeroDefense[h];
            int buffBefore = ctx.HeroBuffTurnsLeft[h];
            int debuffBefore = ctx.HeroDebuffTurnsLeft[h];

            if (ctx.HeroDefense[h] > 0)
                ctx.HeroDefense[h] = Mathf.Max(0, ctx.HeroDefense[h] - 1);

            if (ctx.HeroBuffTurnsLeft[h] > 0)
                ctx.HeroBuffTurnsLeft[h]--;

            if (ctx.HeroDebuffTurnsLeft[h] > 0)
                ctx.HeroDebuffTurnsLeft[h]--;

            Debug.Log($"         Hero{h} : " +
                      $"DEF {defBefore}->{ctx.HeroDefense[h]}, " +
                      $"BUFF {buffBefore}->{ctx.HeroBuffTurnsLeft[h]}, " +
                      $"DEBUFF {debuffBefore}->{ctx.HeroDebuffTurnsLeft[h]}");
        }

        yield break;
    }
}

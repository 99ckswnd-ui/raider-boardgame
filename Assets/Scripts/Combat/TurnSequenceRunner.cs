using System.Collections;
using UnityEngine;

public class TurnSequenceRunner : MonoBehaviour
{
    [Header("Configs")]
    public GameConfig gameConfig;
    public RoundSystemConfig roundSystem;

    [Header("UI")]
    public ExtraMoveChoiceUI extraMoveChoiceUI;
    public DiceSelectionUI diceSelectionUI;

    [Header("Test / Debug")]
    public int maxRoundsForTest = 1;

    [Header("Delay")]
    public float stepDelay = 0.4f;

    private int round;

    private BattleContext ctx;
    private StepExecutor executor;

    private void Start()
    {
        if (roundSystem == null || roundSystem.turnsInOrder == null || roundSystem.turnsInOrder.Count == 0)
        {
            Debug.LogError("RoundSystemConfig roundSystem turnsInOrder.");
            return;
        }

 
        if (roundSystem.turnsInOrder.Count != 4)
        {
            Debug.LogWarning($"turnsInOrder {roundSystem.turnsInOrder.Count}");

        }


        ctx = new BattleContext();
        ctx.InitFromConfig(gameConfig);

        executor = new StepExecutor();


        if (diceSelectionUI != null)
        {
            diceSelectionUI.Bind(executor);

            executor.OnDiceTurnRerollResourceChanged += diceSelectionUI.SetRerollResource;


            executor.OnDiceTurnDiceChoiceRequested += diceSelectionUI.Show;
            executor.OnDiceTurnDiceChoiceResolved += diceSelectionUI.Hide;

            executor.OnDiceTurnSlotsRevealed += () =>
            {
                for (int h = 0; h < ctx.HeroesCount; h++)
                {
                    int v0 = ctx.RevealedHeroDice[h, 0];
                    int v1 = ctx.RevealedHeroDice[h, 1];
                    int v2 = ctx.RevealedHeroDice[h, 2];
                    diceSelectionUI.SetDiceValues(h, v0, v1, v2);
                }

                diceSelectionUI.SetRerollResource(ctx.RerollResourceLeft);
            };
        }
        else
        {
            Debug.LogWarning("[TurnSequenceRunner] diceSelectionUI.");
        }


        if (extraMoveChoiceUI != null)
        {
            extraMoveChoiceUI.Bind(executor);

            executor.OnDiceTurnExtraMoveChoiceRequested += extraMoveChoiceUI.Show;

            executor.OnDiceTurnExtraMoveChoiceResolved += extraMoveChoiceUI.Hide;
        }
        else
        {
            Debug.LogWarning("[TurnSequenceRunner] extraMoveChoiceUI");
        }


        executor.OnEnemyTurnStartEffects += () =>
            Debug.Log("251");

        executor.OnAllyTurnStartEffects += () =>
            Debug.Log("125");

        StartCoroutine(RunBattle());
    }


    private IEnumerator RunBattle()
    {
        Debug.Log("111");

        int maxRounds = gameConfig != null ? gameConfig.maxRounds : maxRoundsForTest;

        for (round = 1; round <= maxRounds; round++)
        {
            ctx.Round = round;
            Debug.Log($"[Round {round}] 111");

            for (int i = 0; i < roundSystem.turnsInOrder.Count; i++)
            {
                var turnConfig = roundSystem.turnsInOrder[i];
                int turnIndexInRound = i + 1;

                yield return RunTurn(turnConfig, turnIndexInRound);
                yield return Wait();
            }

            Debug.Log($"[Round {round}] 333");
        }

        Debug.Log("333");
    }

    private IEnumerator RunTurn(TurnConfig turnConfig, int turnIndexInRound)
    {
        ctx.TurnIndexInRound = turnIndexInRound;

        string turnName = GetTurnName(turnConfig.turnType);

        Debug.Log($"    [{turnName}] 1 (Round {ctx.Round} - {turnIndexInRound}/4)");
        yield return Wait();

        foreach (var step in turnConfig.steps)
        {
            string label = !string.IsNullOrWhiteSpace(step.label)
                ? step.label
                : step.stepId.ToString();

            Debug.Log($"      - {label}");
            yield return Wait();

            yield return executor.ExecuteStep(ctx, step.stepId);

            yield return Wait();
        }

        Debug.Log($"    [{turnName}] 3");
        yield return Wait();
    }

    private string GetTurnName(TurnType type)
    {
        return type switch
        {
            TurnType.TurnStart => "1",
            TurnType.Dice => "2",
            TurnType.Battle => "3",
            TurnType.TurnEnd => "4",
            _ => type.ToString()
        };
    }

    private IEnumerator Wait()
    {
        if (stepDelay <= 0f)
            yield break;

        yield return new WaitForSeconds(stepDelay);
    }
}

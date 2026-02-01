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
            Debug.LogError("RoundSystemConfig가 비어있습니다. roundSystem을 연결하고 turnsInOrder(4턴)를 설정하세요.");
            return;
        }

        // (권장) 라운드가 4턴 고정이므로, 혹시 누락됐을 때 경고
        if (roundSystem.turnsInOrder.Count != 4)
        {
            Debug.LogWarning($"turnsInOrder가 4개가 아닙니다. 현재: {roundSystem.turnsInOrder.Count}개 (턴시작/다이스/배틀/턴종료 순서 확인)");
        }

        //  BattleContext는 InitFromConfig로 통일 (NullReference 방지의 핵심)
        ctx = new BattleContext();
        ctx.InitFromConfig(gameConfig);

        executor = new StepExecutor();

        //  DiceSelection UI 연결
        if (diceSelectionUI != null)
        {
            diceSelectionUI.Bind(executor);
            // 리롤 자원(1회) UI 갱신 연결
            executor.OnDiceTurnRerollResourceChanged += diceSelectionUI.SetRerollResource;


            // 주사위 선택 단계 진입/종료 시 UI 표시/숨김
            executor.OnDiceTurnDiceChoiceRequested += diceSelectionUI.Show;
            executor.OnDiceTurnDiceChoiceResolved += diceSelectionUI.Hide;

            // 주사위 굴림 결과가 공개되면 UI에 값 반영
            executor.OnDiceTurnSlotsRevealed += () =>
            {
                for (int h = 0; h < ctx.HeroesCount; h++)
                {
                    int v0 = ctx.RevealedHeroDice[h, 0];
                    int v1 = ctx.RevealedHeroDice[h, 1];
                    int v2 = ctx.RevealedHeroDice[h, 2];
                    diceSelectionUI.SetDiceValues(h, v0, v1, v2);
                }

                // 리롤 자원 표시도 동기화(초기/리롤 후 공통)
                diceSelectionUI.SetRerollResource(ctx.RerollResourceLeft);
            };
        }
        else
        {
            Debug.LogWarning("[TurnSequenceRunner] diceSelectionUI가 연결되지 않았습니다.");
        }


        //  ExtraMoveChoice UI 연결
        if (extraMoveChoiceUI != null)
        {
            extraMoveChoiceUI.Bind(executor);

            // StepExecutor가 선택 요청하면 UI 표시
            executor.OnDiceTurnExtraMoveChoiceRequested += extraMoveChoiceUI.Show;

            // 선택 끝나면 UI 숨김
            executor.OnDiceTurnExtraMoveChoiceResolved += extraMoveChoiceUI.Hide;
        }
        else
        {
            Debug.LogWarning("[TurnSequenceRunner] extraMoveChoiceUI가 연결되지 않았습니다.");
        }


        // 턴시작(턴) 훅 더미 연결
        executor.OnEnemyTurnStartEffects += () =>
            Debug.Log("          -> (더미) 적 턴시작 효과들 실행됨");

        executor.OnAllyTurnStartEffects += () =>
            Debug.Log("          -> (더미) 아군 턴시작 효과들 실행됨");

        StartCoroutine(RunBattle());
    }


    private IEnumerator RunBattle()
    {
        Debug.Log("=== 전투 시작 ===");

        int maxRounds = gameConfig != null ? gameConfig.maxRounds : maxRoundsForTest;

        for (round = 1; round <= maxRounds; round++)
        {
            ctx.Round = round;
            Debug.Log($"[Round {round}] 시작");

            // 1 라운드 = 4개의 턴(엑셀 용어 그대로)
            for (int i = 0; i < roundSystem.turnsInOrder.Count; i++)
            {
                var turnConfig = roundSystem.turnsInOrder[i];
                int turnIndexInRound = i + 1;

                yield return RunTurn(turnConfig, turnIndexInRound);
                yield return Wait();
            }

            Debug.Log($"[Round {round}] 종료");
        }

        Debug.Log("=== 전투 종료 ===");
    }

    private IEnumerator RunTurn(TurnConfig turnConfig, int turnIndexInRound)
    {
        ctx.TurnIndexInRound = turnIndexInRound;

        string turnName = GetTurnName(turnConfig.turnType);

        Debug.Log($"    [{turnName}] 시작 (Round {ctx.Round} - {turnIndexInRound}/4)");
        yield return Wait();

        foreach (var step in turnConfig.steps)
        {
            string label = !string.IsNullOrWhiteSpace(step.label)
                ? step.label
                : step.stepId.ToString();

            Debug.Log($"      - {label}");
            yield return Wait();

            // 실제 처리
            yield return executor.ExecuteStep(ctx, step.stepId);

            yield return Wait();
        }

        Debug.Log($"    [{turnName}] 종료");
        yield return Wait();
    }

    private string GetTurnName(TurnType type)
    {
        return type switch
        {
            TurnType.TurnStart => "턴시작(턴)",
            TurnType.Dice => "다이스(턴)",
            TurnType.Battle => "배틀(턴)",
            TurnType.TurnEnd => "턴종료(턴)",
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

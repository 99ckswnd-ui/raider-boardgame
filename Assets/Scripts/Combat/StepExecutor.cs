using System.Collections;
using UnityEngine;

public class StepExecutor
{
    //  UI가 리롤 대상 전달할 때 쓰는 참조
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

    // (훗날 유물/특성/퍽/카드 시스템 연결)
    public event System.Action OnEnemyTurnStartEffects;
    public event System.Action OnAllyTurnStartEffects;

    // 다이스(턴)
    public event System.Action OnDiceTurnEnemyActionRevealed;

    // ChooseExtraMove: UI 입력 대기
    public event System.Action OnDiceTurnExtraMoveChoiceRequested; // UI: 패널 표시
    public event System.Action OnDiceTurnExtraMoveChoiceResolved;  // UI: 패널 숨김

    public event System.Action OnDiceTurnSlotsRevealed;
    public event System.Action OnDiceTurnSlotChosen;

    // 주사위 선택 UI 표시/숨김
    public event System.Action OnDiceTurnDiceChoiceRequested; // UI: 주사위 선택 패널 표시
    public event System.Action OnDiceTurnDiceChoiceResolved;  // UI: 주사위 선택 패널 숨김

    // 리롤 UI 갱신/리롤 발생 알림 (유지)
    public event System.Action<int> OnDiceTurnRerollResourceChanged;
    public event System.Action OnDiceTurnRerollPerformed;

    // 이동 방향 결정 훅(나중에 UI 연결)
    public System.Func<BattleContext, int, int, MoveDir> DecideMoveDirection;

    public event System.Action OnAllyTurnEndEffects;
    public event System.Action OnEnemyTurnEndEffects;

    // 추가 이동 선택 대기
    private bool? _pendingExtraMoveChoice;

    public void SetExtraMoveChoice(bool choice)
    {
        _pendingExtraMoveChoice = choice;
    }

    // ─────────────────────────
    // (유지) 영웅별 2개 확정 제출 상태
    // ─────────────────────────
    private int[,] _pendingSelectedDiceIndices; // [heroIndex, 0..1]
    private bool[] _heroSelectionSubmitted;     // [heroIndex]

    // 리롤/확정 요청 플래그(리롤은 1회지만, "요청"은 여러 번 들어올 수 있으니 처리 후 무시)
    private bool _rerollRequested;
    private DiceRef[] _rerollTargets;

    private bool _confirmRequested;

    // UI가 영웅별로 선택(2개)을 "확정 시점에" 제출할 때 호출
    public void SubmitDiceSelection(int heroIndex, int dieIdx0, int dieIdx1)
    {
        if (_heroSelectionSubmitted == null || _pendingSelectedDiceIndices == null)
            return; // 아직 선택 단계가 시작되지 않음

        if (heroIndex < 0 || heroIndex >= _heroSelectionSubmitted.Length)
            return;

        if (dieIdx0 == dieIdx1)
            return;

        // 현재 DicePerHero=3 전제
        if (dieIdx0 < 0 || dieIdx0 >= 3) return;
        if (dieIdx1 < 0 || dieIdx1 >= 3) return;

        _pendingSelectedDiceIndices[heroIndex, 0] = dieIdx0;
        _pendingSelectedDiceIndices[heroIndex, 1] = dieIdx1;
        _heroSelectionSubmitted[heroIndex] = true;
    }

    //  UI가 "하이라이트된 주사위 목록"을 넘겨서 리롤 요청
    // - 리롤 자원이 0이면 Step 내부에서 자동으로 무시됨
    public void RequestRerollHighlightedDice(DiceRef[] targets)
    {
        _rerollTargets = targets;
        _rerollRequested = true;
    }

    //  UI Confirm 버튼에서 호출 (SubmitDiceSelection 3명분 호출 후 이걸 호출)
    public void RequestConfirmDiceSelection()
    {
        _confirmRequested = true;
    }

    public IEnumerator ExecuteStep(BattleContext ctx, StepId stepId)
    {
        switch (stepId)
        {
            // ─────────────────────────
            // 턴시작(턴)
            // ─────────────────────────
            case StepId.IncreaseSharedResource:
                ctx.SharedResource += 2; // 마나 최소구현
                ctx.RerollResourceLeft = 1; // 리롤 자원 1회 유지
                Debug.Log($"        (처리) 공용 자원 상승 -> SharedResource={ctx.SharedResource}, RerollLeft={ctx.RerollResourceLeft}");
                yield break;

            case StepId.EnemyTurnStartEffects:
                Debug.Log("        (처리) 적 턴 시작 효과 발동 (훅)");
                OnEnemyTurnStartEffects?.Invoke();
                yield break;

            case StepId.AllyTurnStartEffects:
                Debug.Log("        (처리) 아군 턴 시작 효과 발동 (훅)");
                OnAllyTurnStartEffects?.Invoke();
                yield break;

            // ─────────────────────────
            // 다이스(턴)
            // ─────────────────────────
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

            // ─────────────────────────
            // 배틀(턴) - 이동 실행
            // ─────────────────────────
            case StepId.ExecuteMovement:
                yield return ExecuteMovement(ctx);
                yield break;

            default:
                Debug.LogWarning($"[StepExecutor] 미구현 StepId: {stepId}");
                yield break;

            // ─────────────────────────
            // 턴종료(턴)
            // ─────────────────────────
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
            "공격: 전방 2칸 타격",
            "광역: 전체 약화 1",
            "이동: 좌측으로 1칸 이동 후 공격",
            "방어: 다음 피해 -1",
        };

        ctx.RevealedEnemyAction = actions[Random.Range(0, actions.Length)];

        Debug.Log($"        (처리) 적 행동 공개 -> {ctx.RevealedEnemyAction}");
        OnDiceTurnEnemyActionRevealed?.Invoke();
        yield break;
    }

    private IEnumerator ChooseExtraMove(BattleContext ctx)
    {
        _pendingExtraMoveChoice = null;

        Debug.Log("        (처리) 추가 이동 여부 선택 대기 -> YES/NO 입력 필요");
        OnDiceTurnExtraMoveChoiceRequested?.Invoke();

        while (_pendingExtraMoveChoice == null)
            yield return null;

        ctx.ExtraMoveChosen = _pendingExtraMoveChoice.Value;

        Debug.Log($"        (처리) 추가 이동 여부 선택 완료 -> {(ctx.ExtraMoveChosen ? "예" : "아니오")}");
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

        Debug.Log("        (처리) 주사위 굴림 → 영웅별 공개");
        OnDiceTurnSlotsRevealed?.Invoke();
        yield break;
    }

    // 선택은 Confirm 전까지 자유롭게(무제한). 리롤은 자원 1회.
    // UI는 이 Step 동안:
    // - 드래그&드롭/슬롯배치/하이라이트 토글을 마음대로 수행
    // - 리롤 버튼 누르면 RequestRerollHighlightedDice(targets) 호출
    // - Confirm 버튼 누르면 SubmitDiceSelection(0/1/2...) + RequestConfirmDiceSelection() 호출
    private IEnumerator ChooseDicePerHero(BattleContext ctx)
    {
        _rerollRequested = false;
        _rerollTargets = null;
        _confirmRequested = false;

        // 자원 표시 초기 반영
        OnDiceTurnRerollResourceChanged?.Invoke(ctx.RerollResourceLeft);

        // 안전장치
        if (ctx == null || ctx.RevealedHeroDice == null ||
            ctx.SelectedDiceIndicesPerHero == null || ctx.SelectedDiceValuesPerHero == null)
        {
            Debug.LogWarning("        (처리) 주사위 선택에 필요한 BattleContext 배열이 준비되지 않았습니다.");
            yield break;
        }

        int heroes = ctx.HeroesCount;

        // 제출 상태 초기화 (확정 시점에만 채워질 것)
        _pendingSelectedDiceIndices = new int[heroes, 2];
        _heroSelectionSubmitted = new bool[heroes];

        for (int h = 0; h < heroes; h++)
        {
            _pendingSelectedDiceIndices[h, 0] = -1;
            _pendingSelectedDiceIndices[h, 1] = -1;
            _heroSelectionSubmitted[h] = false;
        }

        Debug.Log("        (처리) 주사위 선택 단계 진입(UI) -> 선택은 자유, 리롤 1회, Confirm 시 확정");
        OnDiceTurnDiceChoiceRequested?.Invoke();

        // Confirm 될 때까지 계속 대기하면서 리롤 요청도 처리
        while (true)
        {
            // 1) 리롤 요청 처리(자원 1회)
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
                    OnDiceTurnSlotsRevealed?.Invoke(); // UI가 ctx에서 다시 읽어 갱신
                }

                _rerollTargets = null;
            }

            // 2) Confirm 요청이면, 제출 완료 여부 확인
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

                // 아직 3명 제출이 다 안 들어왔으면 계속 기다림
                yield return null;
                continue;
            }

            yield return null;
        }

        // 제출 결과를 BattleContext에 반영
        for (int h = 0; h < heroes; h++)
        {
            int i0 = _pendingSelectedDiceIndices[h, 0];
            int i1 = _pendingSelectedDiceIndices[h, 1];

            if (i0 < 0 || i0 >= ctx.DicePerHero || i1 < 0 || i1 >= ctx.DicePerHero || i0 == i1)
            {
                Debug.LogWarning($"        (처리) Hero{h} 주사위 확정이 유효하지 않습니다. idx({i0},{i1}) -> 강제(0,1)");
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

        Debug.Log("        (처리) 주사위 확정 완료(UI)");
        OnDiceTurnDiceChoiceResolved?.Invoke();
        OnDiceTurnSlotChosen?.Invoke();
        yield break;
    }

    // ============================
    // 배틀(턴) - 이동 실행 (강제 이동)
    // ============================

    private IEnumerator ExecuteMovement(BattleContext ctx)
    {
        int moveRepeats = ctx.ExtraMoveChosen ? 2 : 1;

        Debug.Log($"        (처리) 이동 실행 시작 -> 총 이동시도 {moveRepeats}회 (추가이동={(ctx.ExtraMoveChosen ? "ON" : "OFF")})");

        for (int rep = 0; rep < moveRepeats; rep++)
        {
            Debug.Log($"        (처리) 이동 반복 {rep + 1}/{moveRepeats}");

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
                    Debug.Log($"          - Hero{h} 이동 성공: {before} -> {after} (dir={dir}, range={range})");
                else
                    Debug.Log($"          - Hero{h} 이동 실패: {before} (dir={dir}, range={range})");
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
        Debug.Log("        (처리) 아군 턴 종료 효과 발동 (훅)");
        OnAllyTurnEndEffects?.Invoke();
        yield break;
    }

    private IEnumerator EnemyTurnEndEffects(BattleContext ctx)
    {
        Debug.Log("        (처리) 적 턴 종료 효과 발동 (훅)");
        OnEnemyTurnEndEffects?.Invoke();
        yield break;
    }

    private IEnumerator TickAndCleanupStatuses(BattleContext ctx)
    {
        if (ctx.HeroDefense == null || ctx.HeroBuffTurnsLeft == null || ctx.HeroDebuffTurnsLeft == null)
        {
            Debug.LogWarning("        (처리) 상태 배열이 초기화되지 않았습니다. BattleContext.InitFromConfig를 확인하세요.");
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

            Debug.Log($"        (처리) Hero{h} 상태 카운트다운: " +
                      $"DEF {defBefore}->{ctx.HeroDefense[h]}, " +
                      $"BUFF {buffBefore}->{ctx.HeroBuffTurnsLeft[h]}, " +
                      $"DEBUFF {debuffBefore}->{ctx.HeroDebuffTurnsLeft[h]}");
        }

        yield break;
    }
}

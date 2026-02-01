public enum StepId
{
    // 턴시작(턴)
    IncreaseSharedResource,
    EnemyTurnStartEffects,
    AllyTurnStartEffects,

    // 다이스(턴)
    RevealEnemyAction,
    ChooseExtraMove,
    RollDiceRevealSlots,
    RerollAndChoose,

    // 배틀(턴)
    ExecuteMovement,
    EnemyBattleStartEffects,
    AllyBattleStartEffects,
    AllyQuickEffects,
    EnemyUseRevealedAction,
    AllyResolveSelectedDiceActions,

    // 턴종료(턴)
    AllyTurnEndEffects,
    EnemyTurnEndEffects,
    TickAndCleanupStatuses

}
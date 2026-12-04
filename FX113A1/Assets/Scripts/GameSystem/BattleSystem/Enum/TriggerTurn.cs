namespace GameSystem.BattleSystem.Enum
{
    public enum TriggerTurn
    {
        // 序列化编号固定；新增成员使用新编号，不修改或复用已有编号。
        Nothing = 0,
        // 战斗开始
        EnterBattle = 1,
        BeforeBattle = 2,
        StartBattle = 3,

        // 战斗回合循环
        BeforeTurn = 4,
        StartTurn = 5,
        BeforePlayerTurn = 6,
        StartPlayerTurn = 7,
        DuringPlayerTurn = 8,
        EndPlayerTurn = 9,
        AfterPlayerTurn = 10,
        BeforeEnemyTurn = 11,
        StartEnemyTurn = 12,
        DuringEnemyTurn = 13,
        EndEnemyTurn = 14,
        AfterEnemyTurn = 15,
        EndTurn = 16,
        AfterTurn = 17,

        // 战斗结束
        EndBattle = 18,
        AfterBattle = 19,
        ExistBattle = 20,
    }
}

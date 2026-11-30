using GameSystem.BattleSystem.Enum;

namespace GameSystem.GameSystem.BattleSystem.Turn
{
    public class TurnContext
    {
        public int CurrentTurnNumber { get; set; }
        public TriggerTurn TriggerTurn { get; set; }
    }
}
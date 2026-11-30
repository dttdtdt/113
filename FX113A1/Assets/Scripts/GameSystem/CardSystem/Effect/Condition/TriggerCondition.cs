using System;
using GameSystem.BattleSystem.Enum;
using UnityEngine;

namespace GameSystem.CardSystem.Effect.Condition
{
    [Serializable]
    public class TriggerCondition
    {
        [SerializeField] private int durationTurns = -1; // -1 表示永久，消耗时序尚未实现。
        [SerializeField,Min(0)] private int intervalTurns = 0; // 触发间隔，0 表示每次触发，消耗时序尚未实现。
        [SerializeField] private TriggerTurn triggerTurn = TriggerTurn.Nothing;
        [SerializeField] private bool snapshotDurationTurns = false;
        [SerializeField] private bool snapshotIntervalTurns = false;

        public TriggerCondition(int durationTurns, int intervalTurns, TriggerTurn triggerTurn,
            bool snapshotDurationTurns = false, bool snapshotIntervalTurns = false)
        {
            this.durationTurns = durationTurns;
            this.intervalTurns = intervalTurns;
            this.triggerTurn = triggerTurn;
            this.snapshotDurationTurns = snapshotDurationTurns;
            this.snapshotIntervalTurns = snapshotIntervalTurns;
        }

        public TriggerCondition() { }

        public int DurationTurns => durationTurns;
        public int IntervalTurns => intervalTurns;
        public TriggerTurn TriggerTurn => triggerTurn;
        public bool SnapshotDurationTurns => snapshotDurationTurns;
        public bool SnapshotIntervalTurns => snapshotIntervalTurns;
    }
}

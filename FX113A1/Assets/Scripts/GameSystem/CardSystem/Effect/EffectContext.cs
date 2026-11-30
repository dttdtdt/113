using System.Collections.Generic;
using GameSystem.BattleSystem.Enum;
using JetBrains.Annotations;
using GameSystem.CardSystem.Effect.Utils;
using GameSystem.GameSystem.BattleSystem.Turn;

namespace GameSystem.CardSystem.Effect
{
    public class EffectContext
    {
        [CanBeNull] public object Caster { get; set; }
        [CanBeNull] public List<object> Target { get; set; } = new();


        // 本次执行的数值快照；null 表示未提供，0 仍是有效值。
        public float? Amount { get; set; }

        public TriggerTurn? Trigger { get; set; }

        // 触发注册使用；null 表示未提供，-1 表示永久。
        public int? DurationTurns { get; set; }

        // null 表示未提供，0 表示每个匹配事件都触发。
        public int? IntervalTurns { get; set; }

        // 注册扳机时使用；直接传计算器引用，由配置决定快照或实时绑定。
        [CanBeNull] public TurnContext TurnContext { get; set; }
        public (EffectAttributeData durationTurns, EffectAttributeData intervalTurns,
            EffectAttributeData instantEffectAmount)? TriggerData { get; set; }
    }
}

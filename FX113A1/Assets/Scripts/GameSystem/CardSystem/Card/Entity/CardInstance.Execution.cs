using System.Collections.Generic;
using GameSystem.CardSystem.Effect;
using GameSystem.CardSystem.Effect.impact;
using GameSystem.CardSystem.Effect.Trigger.Manager;
using GameSystem.GameSystem.BattleSystem.Turn;

namespace GameSystem.CardSystem.Card.Entity
{
    public partial class CardInstance
    {
        // 仅执行卡牌效果；费用支付、使用条件与牌堆流转由出牌流程处理。
        // 返回 false 时停止后续效果，已经执行的效果不自动回滚。
        public bool UseCard(object caster, IEnumerable<object> targets, TurnContext turnContext = null)
        {
            var effects = new List<IEffect>(Effects);
            var registeredTargets = targets == null ? null : new List<object>(targets);
            var turnSnapshot = CopyTurnContext(turnContext);
            TriggerManager manager = null;

            // 先检查本卡片的数值绑定和注册条件，避免可预见的部分执行。
            foreach (var effect in effects)
            {
                switch (effect)
                {
                    case InstantEffect instant:
                        if (!TryGetInstantData(instant, out _)) return false;
                        break;
                    case TriggeredEffect triggered:
                        if (turnSnapshot == null || triggered.TriggerCondition == null || triggered.Effect == null)
                            return false;
                        if (!TryGetTriggerData(triggered, out var data)
                            || data.intervalTurns == null || data.instantEffectAmount == null
                            || (triggered.TriggerCondition.DurationTurns != -1 && data.durationTurns == null))
                            return false;
                        if (manager == null && !TriggerManager.TryGetInstance(out manager)) return false;
                        break;
                    default:
                        return false;
                }
            }

            foreach (var effect in effects)
            {
                // 卡牌执行期间若切关，不把旧卡牌剩余的扳机注册到新管理器。
                if (manager != null && (!TriggerManager.TryGetInstance(out var currentManager)
                    || !ReferenceEquals(manager, currentManager))) return false;

                var context = new EffectContext
                {
                    Caster = caster,
                    Target = registeredTargets == null ? null : new List<object>(registeredTargets),
                    TurnContext = CopyTurnContext(turnSnapshot),
                    Trigger = turnSnapshot?.TriggerTurn,
                };

                switch (effect)
                {
                    case InstantEffect instant:
                        context.Amount = GetInstantAmount(instant);
                        break;
                    case TriggeredEffect triggered:
                        context.TriggerData = GetTriggerData(triggered);
                        context.Amount = GetTriggeredAmount(triggered);
                        context.Trigger = triggered.TriggerCondition.TriggerTurn;
                        context.DurationTurns = GetDurationTurns(triggered);
                        context.IntervalTurns = GetIntervalTurns(triggered);
                        break;
                }

                if (!effect.Execute(context)) return false;
            }

            return true;
        }

        private static TurnContext CopyTurnContext(TurnContext context)
            => context == null ? null : new TurnContext
            {
                CurrentTurnNumber = context.CurrentTurnNumber,
                TriggerTurn = context.TriggerTurn,
            };
    }
}

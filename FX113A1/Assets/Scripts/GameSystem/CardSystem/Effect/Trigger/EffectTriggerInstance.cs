 using System;
using System.Collections.Generic;
using GameSystem.CardSystem.Effect.Condition;
using GameSystem.CardSystem.Effect.EffectTemplate;
using GameSystem.CardSystem.Effect.Attributes;
using GameSystem.BattleSystem.Turn;

namespace GameSystem.CardSystem.Effect.Trigger
{
    public class EffectTriggerInstance
    {
        public TurnContext TurnContextSnapshot { get;}
        public TriggerCondition TriggerCondition { get; }
        public InstantEffect InstantEffect { get; }
        public EffectAttributeData DurationTurnsData { get; }
        public EffectAttributeData IntervalTurnsData { get; }
        public EffectAttributeData InstantEffectData { get; }
        public EffectContext Context { get; }

        // 永久持续时间不创建计算器；有限时间与间隔在使用时取整。
        public int DurationTurns => DurationTurnsData == null
            ? -1 : ToNonNegativeInt(DurationTurnsData.CurrentValue);

        public int IntervalTurns => ToNonNegativeInt(IntervalTurnsData.CurrentValue);

        public bool ExpiredCheck(TurnContext currentTurnContext)
        {
            if (currentTurnContext == null) throw new ArgumentNullException(nameof(currentTurnContext));
            var currentTurnNumber = currentTurnContext.CurrentTurnNumber;
            return currentTurnNumber - TurnContextSnapshot.CurrentTurnNumber >= DurationTurns && DurationTurns != -1;
        }

        private bool IntervalCheck(TurnContext currentTurnContext)
        {
            if (currentTurnContext == null) throw new ArgumentNullException(nameof(currentTurnContext));
            var currentTurnNumber = currentTurnContext.CurrentTurnNumber;
            return IntervalTurns == 0 || (currentTurnNumber - TurnContextSnapshot.CurrentTurnNumber) % IntervalTurns == 0;
        }

        public void TriggerInvoke(TurnContext currentTurnContext)
        {
            if (!IntervalCheck(currentTurnContext)) return;

            Context.TurnContext = new TurnContext
            {
                CurrentTurnNumber = currentTurnContext.CurrentTurnNumber,
                TriggerTurn = currentTurnContext.TriggerTurn,
            };
            Context.Amount = InstantEffectData.CurrentValue;
            Context.DurationTurns = DurationTurns;
            Context.IntervalTurns = IntervalTurns;
            InstantEffect.Execute(Context);
        }
        public EffectTriggerInstance(TurnContext turnContext, TriggeredEffect triggeredEffect,
            (EffectAttributeData durationTurns, EffectAttributeData intervalTurns,
                EffectAttributeData instantEffectAmount) data, EffectContext context)
        {
            if (turnContext == null) throw new ArgumentNullException(nameof(turnContext));
            if (triggeredEffect == null) throw new ArgumentNullException(nameof(triggeredEffect));
            TriggerCondition = triggeredEffect.TriggerCondition
                ?? throw new ArgumentException("The trigger condition is not configured.", nameof(triggeredEffect));
            InstantEffect = triggeredEffect.Effect
                ?? throw new ArgumentException("The instant effect is not configured.", nameof(triggeredEffect));
            if (context == null) throw new ArgumentNullException(nameof(context));

            TurnContextSnapshot = new TurnContext
            {
                CurrentTurnNumber = turnContext.CurrentTurnNumber,
                TriggerTurn = TriggerCondition.TriggerTurn
            };
            DurationTurnsData = TriggerCondition.DurationTurns == -1 ? null : BindData(
                data.durationTurns ?? throw new ArgumentException("Duration data is required for a finite trigger.", nameof(data)),
                TriggerCondition.SnapshotDurationTurns);
            IntervalTurnsData = BindData(
                data.intervalTurns ?? throw new ArgumentException("Interval data is required.", nameof(data)),
                TriggerCondition.SnapshotIntervalTurns);
            InstantEffectData = BindData(
                data.instantEffectAmount ?? throw new ArgumentException("Instant effect data is required.", nameof(data)),
                triggeredEffect.SnapshotAmount);

            // 每次注册持有自己的上下文与目标列表，施法者及目标对象仍保留原引用。
            Context = new EffectContext
            {
                Caster = context.Caster,
                Targets = context.Targets == null ? null : new List<object>(context.Targets),
                Trigger = TriggerCondition.TriggerTurn,
                Amount = context.Amount,
                DurationTurns = context.DurationTurns,
                IntervalTurns = context.IntervalTurns,
            };
        }

        private static EffectAttributeData BindData(EffectAttributeData data, bool isSnapshot)
            => isSnapshot ? data.Snapshot() : data;

        private static int ToNonNegativeInt(float value)
            => Math.Max(0, (int)Math.Round(value, MidpointRounding.AwayFromZero));
    }
}

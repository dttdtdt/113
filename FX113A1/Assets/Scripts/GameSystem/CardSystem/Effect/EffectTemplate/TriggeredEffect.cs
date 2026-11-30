using System;
using GameSystem.CardSystem.Effect.Condition;
using GameSystem.CardSystem.Effect.Trigger;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace GameSystem.CardSystem.Effect.EffectTemplate
{
    /// <summary>
    /// 扳机效果携带：在满足条件时触发的效果
    /// 把触发条件和效果组合在一起，执行效果时把效果注册到触发管理器中
    /// </summary>
    [Serializable]
    [MovedFrom("GameSystem.CardSystem.Effect.impact")]
    public class TriggeredEffect : IEffect
    {
        [SerializeField] private TriggerCondition triggerCondition;
        [SerializeReference] private InstantEffect effect;
        [SerializeField] private bool snapshotAmount = false;

        public TriggeredEffect(TriggerCondition triggerCondition, InstantEffect effect, bool snapshotAmount = false)
        {
            this.triggerCondition = triggerCondition;
            this.effect = effect;
            this.snapshotAmount = snapshotAmount;
        }

        public TriggerCondition TriggerCondition => triggerCondition;

        public InstantEffect Effect => effect;

        public bool SnapshotAmount => snapshotAmount;

        public bool Execute(EffectContext context)
        {
            if (context == null || context.TurnContext == null || !context.TriggerData.HasValue
                || triggerCondition == null || effect == null) return false;

            var data = context.TriggerData.Value;
            if (data.intervalTurns == null || data.instantEffectAmount == null
                || (triggerCondition.DurationTurns != -1 && data.durationTurns == null)) return false;
            if (!TriggerManager.TryGetInstance(out var manager)) return false;

            var instance = new EffectTriggerInstance(context.TurnContext, this, data, context);
            return manager.Subscribe(instance);
        }
    }
}

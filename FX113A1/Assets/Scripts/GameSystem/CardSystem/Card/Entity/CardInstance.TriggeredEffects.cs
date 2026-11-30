using System;
using System.Collections.Generic;
using GameSystem.CardSystem.Effect.EffectTemplate;
using GameSystem.CardSystem.Effect.Attributes;

namespace GameSystem.CardSystem.Card.Entity
{
    public partial class CardInstance
    {
        private readonly Dictionary<TriggeredEffect, (
            EffectAttributeData durationTurns,
            EffectAttributeData intervalTurns,
            EffectAttributeData instantEffectAmount)> _triggeredEffectData
            = new(new ReferenceComparer<TriggeredEffect>());

        public bool TryGetTriggerData(TriggeredEffect effect, out (
            EffectAttributeData durationTurns,
            EffectAttributeData intervalTurns,
            EffectAttributeData instantEffectAmount) data)
        {
            data = default;
            return effect != null && _triggeredEffectData.TryGetValue(effect, out data);
        }

        // 永久持续时间对应的 durationTurns 为 null；未配置的条件或内部效果也不创建计算器。
        public (EffectAttributeData durationTurns, EffectAttributeData intervalTurns,
            EffectAttributeData instantEffectAmount) GetTriggerData(TriggeredEffect effect)
        {
            if (effect == null) throw new ArgumentNullException(nameof(effect));
            if (TryGetTriggerData(effect, out var data)) return data;
            throw new KeyNotFoundException("The triggered effect is not registered on this card.");
        }

        public int GetDurationTurns(TriggeredEffect effect)
        {
            var data = GetTriggerData(effect);
            var condition = effect.TriggerCondition
                ?? throw new InvalidOperationException("The trigger condition is not configured.");
            return condition.DurationTurns == -1 ? -1 : ToNonNegativeInt(data.durationTurns.CurrentValue);
        }

        public int GetIntervalTurns(TriggeredEffect effect)
        {
            var interval = GetTriggerData(effect).intervalTurns
                ?? throw new InvalidOperationException("The trigger condition is not configured.");
            return ToNonNegativeInt(interval.CurrentValue);
        }

        public float GetTriggeredAmount(TriggeredEffect effect)
        {
            var amount = GetTriggerData(effect).instantEffectAmount
                ?? throw new InvalidOperationException("The triggered instant effect is not configured.");
            return amount.CurrentValue;
        }

        public int GetTriggeredIntAmount(TriggeredEffect effect) => ToNonNegativeInt(GetTriggeredAmount(effect));

        private void RegisterTriggeredEffect(TriggeredEffect effect)
        {
            if (_triggeredEffectData.ContainsKey(effect)) return;
            var condition = effect.TriggerCondition;
            _triggeredEffectData.Add(effect, (
                condition == null || condition.DurationTurns == -1
                    ? null : CreateAttribute(condition.DurationTurns),
                condition == null ? null : CreateAttribute(condition.IntervalTurns),
                effect.Effect == null
                    ? null : CreateAttribute(effect.Effect.BaseAmount)));
        }
    }
}

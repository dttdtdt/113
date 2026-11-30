using System;
using System.Collections.Generic;
using GameSystem.CardSystem.Effect.EffectTemplate;
using GameSystem.CardSystem.Effect.Attributes;

namespace GameSystem.CardSystem.Card.Entity
{
    public partial class CardInstance
    {
        private readonly Dictionary<InstantEffect, EffectAttributeData> _instantEffectData
            = new(new ReferenceComparer<InstantEffect>());

        public bool TryGetInstantData(InstantEffect effect, out EffectAttributeData data)
        {
            data = null;
            return effect != null && _instantEffectData.TryGetValue(effect, out data);
        }

        public EffectAttributeData GetInstantData(InstantEffect effect)
        {
            if (effect == null) throw new ArgumentNullException(nameof(effect));
            if (TryGetInstantData(effect, out var data)) return data;
            throw new KeyNotFoundException("The instant effect is not registered on this card.");
        }

        public float GetInstantAmount(InstantEffect effect) => GetInstantData(effect).CurrentValue;

        public int GetInstantIntAmount(InstantEffect effect) => ToNonNegativeInt(GetInstantAmount(effect));

        public void AddEffectBonus(InstantEffect effect, float value) => GetInstantData(effect).AddBonus(value);

        public void MultiplyEffectBonus(InstantEffect effect, float value) => GetInstantData(effect).MultiplyBonus(value);

        public void SetEffectBase(InstantEffect effect, float value) => GetInstantData(effect).BaseValue = value;

        public void ResetEffect(InstantEffect effect) => GetInstantData(effect).Reset();

        private void RegisterInstantEffect(InstantEffect effect)
        {
            if (!_instantEffectData.ContainsKey(effect))
                _instantEffectData.Add(effect, CreateAttribute(effect.BaseAmount));
        }
    }
}

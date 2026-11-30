using System;
using GameSystem.CardSystem.Effect.EffectTemplate.InstantEffects.Enum;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace GameSystem.CardSystem.Effect.EffectTemplate.InstantEffects
{
    [Serializable]
    [MovedFrom("GameSystem.CardSystem.Effect.EffectTemplate.CardEffects")]
    public class DamageEffect : InstantEffect
    {
        public override CardEffect EffectKind => CardEffect.Damage;

        public override float BaseAmount => value;
        
        [SerializeField] private float value;

        public DamageEffect()
        {
        }

        public DamageEffect(float value)
        {
            this.value = value;
        }

        public float Value => value;

        public override bool Execute(EffectContext context)
        {
            throw new System.NotImplementedException();
        }
    }
}

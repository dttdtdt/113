using System;
using GameSystem.CardSystem.Effect.EffectTemplate.CardEffects.Enum;
using UnityEngine;

namespace GameSystem.CardSystem.Effect.impact.CardEffects
{
    [Serializable]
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

using System;
using GameSystem.CardSystem.Effect.EffectTemplate.InstantEffects.Enum;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace GameSystem.CardSystem.Effect.EffectTemplate.InstantEffects
{
    [Serializable]
    [MovedFrom("GameSystem.CardSystem.Effect.EffectTemplate.CardEffects")]
    public class ApplyBuffEffect : InstantEffect
    {
        public override CardEffect EffectKind => CardEffect.ApplyBuff;

        public override float BaseAmount => stacks;

        [SerializeField] private BuffSo buffSo;
        [SerializeField] private float stacks;

        public ApplyBuffEffect()
        {
        }

        public ApplyBuffEffect(BuffSo buffSo, float stacks)
        {
            this.buffSo = buffSo;
            this.stacks = stacks;
        }

        public BuffSo BuffSo => buffSo;

        public float Stacks => stacks;

        public override bool Execute(EffectContext context)
        {
            throw new System.NotImplementedException();
        }
    }
}

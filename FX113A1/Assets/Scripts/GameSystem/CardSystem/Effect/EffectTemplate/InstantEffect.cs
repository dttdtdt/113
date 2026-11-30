using System;
using GameSystem.CardSystem.Effect.EffectTemplate.InstantEffects.Enum;

namespace GameSystem.CardSystem.Effect.EffectTemplate
{
    /// <summary>
    /// 即时生效的效果
    /// </summary>
    [Serializable]
    public abstract class InstantEffect : IEffect
    { 
        public abstract CardEffect EffectKind { get; }

        public abstract float BaseAmount { get; }

        public abstract bool Execute(EffectContext context);
    }
}

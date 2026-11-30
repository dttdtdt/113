using System;
using GameSystem.CardSystem.Effect.EffectTemplate.CardEffects.Enum;

namespace GameSystem.CardSystem.Effect.impact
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

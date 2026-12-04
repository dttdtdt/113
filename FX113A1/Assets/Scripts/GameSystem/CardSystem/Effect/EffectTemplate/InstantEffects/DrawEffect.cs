using System;
using GameSystem.CardSystem.Deck.Enum;
using GameSystem.CardSystem.Effect.EffectTemplate.InstantEffects.Enum;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace GameSystem.CardSystem.Effect.EffectTemplate.InstantEffects
{
    [Serializable]
    [MovedFrom("GameSystem.CardSystem.Effect.EffectTemplate.CardEffects")]
    public class DrawEffect : InstantEffect
    {
        public override CardEffect EffectKind => CardEffect.DrawCard;

        public override float BaseAmount => drawCount;

        [SerializeField] private DeckType drawDeckType = DeckType.DrawDeck;
        [SerializeField] private int drawCount;
        [SerializeField] private DeckType targetDeckType = DeckType.HandDeck;

        public DrawEffect()
        {
        }

        public DrawEffect(DeckType drawDeckType, int drawCount, DeckType targetDeckType)
        {
            this.drawDeckType = drawDeckType;
            this.drawCount = drawCount;
            this.targetDeckType = targetDeckType;
        }

        public DeckType DrawDeckType => drawDeckType;

        public int DrawCount => drawCount;

        public DeckType TargetDeckType => targetDeckType;

        public override bool Execute(EffectContext context)
        {
            throw new System.NotImplementedException();
        }
    }
}

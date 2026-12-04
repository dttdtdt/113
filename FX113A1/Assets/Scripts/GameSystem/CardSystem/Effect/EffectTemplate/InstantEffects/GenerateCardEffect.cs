using System;
using GameSystem.CardSystem.Card.So;
using GameSystem.CardSystem.Deck.Enum;
using GameSystem.CardSystem.Effect.EffectTemplate.InstantEffects.Enum;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace GameSystem.CardSystem.Effect.EffectTemplate.InstantEffects
{
    [Serializable]
    [MovedFrom("GameSystem.CardSystem.Effect.EffectTemplate.CardEffects")]
    public class GenerateCardEffect : InstantEffect
    {
        public override CardEffect EffectKind => CardEffect.GenerateCard;

        public override float BaseAmount => generateCount;

        [SerializeField] private CardSo cardSo;
        [SerializeField] private int generateCount;
        [SerializeField] private DeckType targetDeckType = DeckType.HandDeck;

        public GenerateCardEffect()
        {
        }

        public GenerateCardEffect(CardSo cardSo, int generateCount, DeckType targetDeckType)
        {
            this.cardSo = cardSo;
            this.generateCount = generateCount;
            this.targetDeckType = targetDeckType;
        }

        public CardSo CardSo => cardSo;

        public int GenerateCount => generateCount;

        public DeckType TargetDeckType => targetDeckType;

        public override bool Execute(EffectContext context)
        {
            throw new System.NotImplementedException();
        }
    }
}

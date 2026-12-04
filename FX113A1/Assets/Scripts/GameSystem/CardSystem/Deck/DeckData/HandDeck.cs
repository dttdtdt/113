using System;
using GameSystem.CardSystem.Card.Entity;
using GameSystem.CardSystem.Deck.Enum;
using UnityEngine;

namespace GameSystem.CardSystem.Deck.DeckData
{
    public class HandDeck : Deck
    {
        public override DeckType DeckType => DeckType.HandDeck;
    }
}

using System;
using System.Collections.Generic;
using GameSystem.CardSystem.Card.Entity;
using GameSystem.CardSystem.Deck.Enum;

namespace GameSystem.CardSystem.Deck.DeckData
{
    [Serializable]
    public class DiscardDeck : Deck
    {
        public override DeckType DeckType => DeckType.DiscardDeck;
    }
}

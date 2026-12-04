using System;
using GameSystem.CardSystem.Deck.Enum;

namespace GameSystem.CardSystem.Deck.DeckData
{
    [Serializable]
    public class ReserveDeck : Deck
    {
        public override DeckType DeckType => DeckType.ReserveDeck;
    }
}

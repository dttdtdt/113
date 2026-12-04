using System;
using GameSystem.CardSystem.Deck.Enum;

namespace GameSystem.CardSystem.Deck.DeckData
{
    [Serializable]
    public class DrawDeck : Deck
    {
        public override DeckType DeckType => DeckType.DrawDeck;
    }
}

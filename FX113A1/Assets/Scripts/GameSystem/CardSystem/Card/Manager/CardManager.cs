using System;
using GameSystem.CardSystem.Card.So;
using GameSystem.CardSystem.Card.Entity;

namespace GameSystem.CardSystem.Card.Manager
{
    public static class CardManager
    {
        public static CardInstance CreateCard(CardSo cardso)
        {
            CardInstance card = new CardInstance(cardso);
            return card;
        }
    }
}

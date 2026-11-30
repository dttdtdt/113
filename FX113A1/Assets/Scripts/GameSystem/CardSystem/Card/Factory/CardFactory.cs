using GameSystem.CardSystem.Card.So;
using GameSystem.CardSystem.Card.Entity;

namespace GameSystem.CardSystem.Card.Factory
{
    public static class CardFactory
    {
        public static CardInstance CreateCard(CardSo definition) => new(definition);
    }
}

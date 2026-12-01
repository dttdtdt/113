using System.Collections.Generic;
using System.Linq;
using System;
using GameSystem.CardSystem.Card.So;

namespace GameSystem.CardSystem.Card.Entity
{
    public class CardCatalog
    {
        private readonly Dictionary<string, CardSo> _cardCatalog = new(StringComparer.Ordinal);

        public CardCatalog(CardCatalogSo cardCatalogSo)
        {
            if (cardCatalogSo == null) throw new ArgumentNullException(nameof(cardCatalogSo));

            var cards = cardCatalogSo.Cards;
            for (var index = 0; index < cards.Count; index++)
            {
                var cardSo = cards[index];
                if (cardSo == null)
                    throw new ArgumentException($"Catalog '{cardCatalogSo.name}' contains a null card at index {index}.", nameof(cardCatalogSo));

                var id = cardSo.CardId;
                if (string.IsNullOrWhiteSpace(id) || !string.Equals(id, id.Trim(), StringComparison.Ordinal))
                    throw new ArgumentException($"Card '{cardSo.name}' has an empty CardId or surrounding whitespace.", nameof(cardCatalogSo));
                if (_cardCatalog.TryGetValue(id, out var existing))
                    throw new ArgumentException($"Duplicate CardId '{id}': '{existing.name}' and '{cardSo.name}'.", nameof(cardCatalogSo));

                _cardCatalog.Add(id, cardSo);
            }
        }

        public CardSo GetCardSo(string cardId)
        {
            if (string.IsNullOrWhiteSpace(cardId)) throw new ArgumentException("CardId must not be empty.", nameof(cardId));
            if (TryGetCardSo(cardId, out var cardSo))
            {
                return cardSo;
            }
            else
            {
                throw new KeyNotFoundException($"Card with ID '{cardId}' not found in the catalog.");
            }
        }

        public bool TryGetCardSo(string cardId, out CardSo cardSo)
        {
            cardSo = null;
            return !string.IsNullOrWhiteSpace(cardId) && _cardCatalog.TryGetValue(cardId, out cardSo);
        }

        public IReadOnlyList<CardSo> GetAllCards()
        {
            return _cardCatalog.Values.ToList().AsReadOnly();
        }
    }
}

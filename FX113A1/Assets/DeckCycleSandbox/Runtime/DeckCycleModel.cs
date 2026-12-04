using System;
using System.Collections.Generic;
using GameSystem.CardSystem.Card.Entity;
using GameSystem.CardSystem.Card.Factory;
using GameSystem.CardSystem.Card.So;
using GameSystem.CardSystem.Deck;
using GameSystem.CardSystem.Deck.Entity;
using GameSystem.CardSystem.Deck.Enum;
using CardDeck = GameSystem.CardSystem.Deck.DeckData.Deck;

namespace DeckCycleSandbox
{
    // UI/test adapter. All card mutations use production public APIs.
    public sealed class DeckCycleModel
    {
        public static readonly DeckType[] Piles = { DeckType.DrawDeck, DeckType.HandDeck, DeckType.DiscardDeck, DeckType.ReserveDeck };
        private readonly Dictionary<CardInstance, int> _ids = new();
        public LevelDeckInstance Level { get; private set; }
        public DeckCycleModel() { Reset(); }
        public void Reset() { Level = new LevelDeckInstance(Array.Empty<CardInstance>()); _ids.Clear(); }
        public CardDeck Pile(DeckType type) => Level.GetDeckData(type);
        public int Id(CardInstance card) => _ids.TryGetValue(card, out int id) ? id : 0;

        public int Generate(CardSo template, DeckType target, InsertMethod method, int index, int count)
        {
            if (template == null) throw new ArgumentNullException(nameof(template));
            if (count < 1 || count > 1000) throw new ArgumentOutOfRangeException(nameof(count), "Count must be 1..1000.");
            int completed = 0;
            for (int i = 0; i < count; i++)
            {
                var card = CardFactory.CreateCard(template);
                if (!Level.TryInsertExtraCard(card, new DeckTransferContext {
                    ToDeckType = target, InsertMethod = method, ToIndex = index
                })) break;
                _ids.Add(card, _ids.Count + 1);
                completed++;
            }
            Validate();
            return completed;
        }

        public bool Transfer(DeckType from, DeckType to, DrawMethod draw, InsertMethod insert,
            int fromIndex, int toIndex, CardInstance selected)
        {
            bool result = Level.TryTransferCard(new DeckTransferContext {
                FromDeckType = from, ToDeckType = to, DrawMethod = draw, InsertMethod = insert,
                FromIndex = fromIndex, ToIndex = toIndex, SelectedCard = selected
            });
            Validate();
            return result;
        }

        public void Shuffle(DeckType pile)
        {
            if (!Level.TryShuffleDeck(pile)) throw new ArgumentException("Unknown pile.");
            Validate();
        }

        public void Validate()
        {
            var seen = new HashSet<CardInstance>();
            foreach (var type in Piles)
                foreach (var card in Pile(type).GetAllCards())
                    if (card == null || !seen.Add(card)) throw new InvalidOperationException("Null or duplicate pile member.");
            var all = Level.GetAllCards();
            if (all.Count != seen.Count || all.Count != Level.ExtraCards.Count)
                throw new InvalidOperationException("Level membership and piles disagree.");
            foreach (var card in all) if (!seen.Contains(card)) throw new InvalidOperationException("Card missing from piles.");
        }
    }
}

using System;
using System.Collections.Generic;
using GameSystem.CardSystem.Card.Entity;
using GameSystem.CardSystem.Card.So;
using GameSystem.CardSystem.Card.Factory;
using GameSystem.CardSystem.Deck;
using GameSystem.CardSystem.Deck.Entity;
using GameSystem.CardSystem.Deck.Enum;

namespace DeckCycleSandbox
{
    public static class DeckCycleChecks
    {
        public static string Run(CardSo template)
        {
            int checks = 0;
            void Check(bool value, string label) { checks++; if (!value) throw new Exception(label); }
            foreach (DrawMethod draw in Enum.GetValues(typeof(DrawMethod)))
            foreach (InsertMethod insert in Enum.GetValues(typeof(InsertMethod)))
            {
                var model = new DeckCycleModel();
                Check(model.Generate(template, DeckType.DrawDeck, InsertMethod.Top, 0, 3) == 3, "Seed source");
                Check(model.Generate(template, DeckType.HandDeck, InsertMethod.Top, 0, 2) == 2, "Seed target");
                var source = new List<CardInstance>(model.Pile(DeckType.DrawDeck).GetAllCards());
                var target = new List<CardInstance>(model.Pile(DeckType.HandDeck).GetAllCards());
                Check(model.Transfer(DeckType.DrawDeck, DeckType.HandDeck, draw, insert, 1, 1, source[1]), "20 combinations");
                CardInstance moved = null;
                foreach (var card in source) if (!model.Pile(DeckType.DrawDeck).ContainsCard(card)) { Check(moved == null, "Only one removed"); moved = card; }
                Check(moved != null && model.Pile(DeckType.HandDeck).ContainsCard(moved), "Identity conserved");
                if (draw != DrawMethod.Random) Check(ReferenceEquals(moved, source[draw == DrawMethod.Top ? 2 : draw == DrawMethod.Bottom ? 0 : 1]), "Source selection");
                source.Remove(moved);
                for (int i = 0; i < source.Count; i++) Check(ReferenceEquals(source[i], model.Pile(DeckType.DrawDeck).GetAllCards()[i]), "Source order");
                var actual = model.Pile(DeckType.HandDeck).GetAllCards();
                int position = -1;
                for (int i = 0; i < actual.Count; i++) if (ReferenceEquals(actual[i], moved)) position = i;
                Check(position >= 0, "Destination membership");
                if (insert != InsertMethod.Random) Check(position == (insert == InsertMethod.Top ? 2 : insert == InsertMethod.Bottom ? 0 : 1), "Destination index");
                target.Insert(position, moved);
                for (int i = 0; i < target.Count; i++) Check(ReferenceEquals(target[i], actual[i]), "Destination order");
                model.Validate();
            }
            foreach (var type in DeckCycleModel.Piles)
            foreach (InsertMethod insert in Enum.GetValues(typeof(InsertMethod)))
            {
                var model = new DeckCycleModel();
                Check(model.Generate(template, type, insert, 0, 5) == 5, "Generate all pile/method combinations");
                var originals = new List<CardInstance>(model.Pile(type).GetAllCards());
                model.Shuffle(type);
                Check(model.Pile(type).GetCardsCount() == 5, "Shuffle count");
                foreach (var card in originals) Check(model.Pile(type).ContainsCard(card), "Shuffle identity");
                Check(model.Generate(template, type, InsertMethod.Index, -1, 1) == 0, "Invalid generation index");
                Check(!model.Transfer(type, type, DrawMethod.Top, InsertMethod.Top, 0, 0, null), "Same pile rejected");
                var other = type == DeckType.HandDeck ? DeckType.DrawDeck : DeckType.HandDeck;
                Check(!model.Transfer(type, other, DrawMethod.Index, InsertMethod.Top, 99, 0, null), "Source index rejected");
                Check(!model.Transfer(type, other, DrawMethod.Top, InsertMethod.Index, 0, 99, null), "Target index rejected");
                Check(!model.Transfer(type, other, DrawMethod.SpecifiedCard, InsertMethod.Top, 0, 0, null), "No selected card rejected");
                Check(model.Level.GetAllCards().Count == 5, "Rejected operations conserve count");
                model.Reset(); model.Shuffle(type);
                Check(!model.Transfer(type, other, DrawMethod.Top, InsertMethod.Top, 0, 0, null), "Empty source");
                Check(model.Level.GetAllCards().Count == 0, "Reset");
            }
            foreach (var from in DeckCycleModel.Piles)
            foreach (var to in DeckCycleModel.Piles)
            {
                if (from == to) continue;
                var model = new DeckCycleModel();
                model.Generate(template, from, InsertMethod.Top, 0, 1);
                var card = model.Pile(from).GetAllCards()[0];
                Check(model.Transfer(from, to, DrawMethod.SpecifiedCard, InsertMethod.Top, 0, 0, card), "All directed pile pairs");
                Check(model.Pile(from).IsEmpty() && model.Pile(to).ContainsCard(card), "Pair identity");
            }
            var baseCard = CardFactory.CreateCard(template);
            var level = new LevelDeckInstance(new[] { baseCard });
            var add = new DeckTransferContext {
                FromDeckType = (DeckType)999, DrawMethod = (DrawMethod)999, FromIndex = -99,
                ToDeckType = DeckType.HandDeck, InsertMethod = InsertMethod.Top, ToIndex = -99
            };
            var extra = CardFactory.CreateCard(template);
            Check(!level.TryInsertExtraCard(null, add), "Null new card");
            Check(!level.TryInsertExtraCard(extra, null), "Null insertion context");
            Check(!level.TryInsertExtraCard(baseCard, add), "Cannot re-register base card");
            Check(level.TryInsertExtraCard(extra, add), "Insertion ignores unused source/index fields");
            Check(level.ExtraCards.Count == 1 && level.GetAllCards().Count == 2, "Extra membership registered");
            Check(level.GetDeckData(DeckType.HandDeck).ContainsCard(extra), "Extra enters target");
            Check(!level.TryInsertExtraCard(extra, add), "Cannot re-register extra card");
            Check(level.TryInsertExtraCard(CardFactory.CreateCard(template), add), "Different instance of same template allowed");
            var orphan = CardFactory.CreateCard(template);
            level.GetDeckData(DeckType.DrawDeck).InsertCardToIndex(orphan, 0);
            Check(!level.TryInsertExtraCard(orphan, add), "Reject card already in a pile through direct low-level API");
            foreach (var invalid in new[] {
                new DeckTransferContext { ToDeckType = (DeckType)999 },
                new DeckTransferContext { ToDeckType = DeckType.HandDeck, InsertMethod = (InsertMethod)999 },
                new DeckTransferContext { ToDeckType = DeckType.HandDeck, InsertMethod = InsertMethod.Index, ToIndex = -1 },
                new DeckTransferContext { ToDeckType = DeckType.HandDeck, InsertMethod = InsertMethod.Index, ToIndex = 999 }
            })
            {
                Check(!level.TryInsertExtraCard(CardFactory.CreateCard(template), invalid), "Invalid insertion rejected");
                Check(level.ExtraCards.Count == 2 && level.GetAllCards().Count == 3, "No registration on refusal");
            }
            Check(!level.TryShuffleDeck((DeckType)999), "Invalid shuffle target rejected");
            return $"PASS: {checks} assertions; 20 transfer combinations, 16 generation combinations, 12 pile pairs, public insertion/shuffle API, unused source fields, duplicate guards, membership and reset.";
        }
    }
}

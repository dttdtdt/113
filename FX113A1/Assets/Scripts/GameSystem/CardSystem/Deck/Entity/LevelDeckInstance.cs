using System.Collections.Generic;
using GameSystem.CardSystem.Card.Entity;
using System;
using GameSystem.CardSystem.Deck.DeckData;
using GameSystem.CardSystem.Deck.Enum;

namespace GameSystem.CardSystem.Deck.Entity
{
    public class LevelDeckInstance
    {
        private readonly Dictionary<DeckType, DeckData.Deck> _deckInstances = new();
        private readonly Random _random = new();

        private readonly List<CardInstance> _baseCards;
        private readonly List<CardInstance> _extraCards = new();
        private bool _initialShuffleDone;

        public IReadOnlyList<CardInstance> BaseCards => _baseCards.AsReadOnly();
        public IReadOnlyList<CardInstance> ExtraCards => _extraCards.AsReadOnly();

        public LevelDeckInstance(IEnumerable<CardInstance> runCards)
        {
            if (runCards == null) throw new ArgumentNullException(nameof(runCards));
            _baseCards = new List<CardInstance>(runCards);

            DeckData.Deck handDeck = new HandDeck();
            DeckData.Deck discardDeck = new DiscardDeck();
            DeckData.Deck drawDeck = new DrawDeck();
            DeckData.Deck reserveDeck = new ReserveDeck();

            _deckInstances[handDeck.DeckType] = handDeck;
            _deckInstances[discardDeck.DeckType] = discardDeck;
            _deckInstances[drawDeck.DeckType] = drawDeck;
            _deckInstances[reserveDeck.DeckType] = reserveDeck;

            // 复制成员关系、复用实例；入关事件之前只装牌，不提前洗牌。
            // Deck 的插入检查会拒绝空卡牌和重复实例。
            foreach (var card in _baseCards)
                drawDeck.InsertCardToIndex(card, drawDeck.GetCardsCount());
        }

        // 按需合并为只读快照，后续生成新牌不会改变已经返回的列表。
        public IReadOnlyList<CardInstance> GetAllCards()
        {
            var cards = new List<CardInstance>(_baseCards);
            cards.AddRange(_extraCards);
            return cards.AsReadOnly();
        }

        // 入关事件结算完成后，由首次玩家回合开始的流程调用。
        public void ShuffleForFirstPlayerTurn()
        {
            if (_initialShuffleDone) return;
            if (!TryShuffleDeck(DeckType.DrawDeck))
                throw new InvalidOperationException("抽牌堆尚未创建。");
            _initialShuffleDone = true;
        }

        public bool TryShuffleDeck(DeckType deckType)
        {
            var deck = GetDeckData(deckType);
            if (deck == null) return false;
            deck.Shuffle(_random);
            return true;
        }

        // 关联每个牌堆的操作方法
        public DeckData.Deck GetDeckData(DeckType deckType)
        {
            if (_deckInstances.TryGetValue(deckType, out var deck))
            {
                return deck;
            }
            return null;
        }

        public IReadOnlyList<CardInstance> GetDisplayDeck(DeckType deckType)
        {
            var deck = GetDeckData(deckType);
            return deck?.GetDisplayCards() ?? new List<CardInstance>();
        }

        // 新牌没有来源，仅使用 Context 的 ToDeckType、InsertMethod、ToIndex。
        public bool TryInsertExtraCard(CardInstance card, DeckTransferContext context)
        {
            if (card == null || context == null) return false;
            if (_baseCards.Exists(existing => ReferenceEquals(existing, card))
                || _extraCards.Exists(existing => ReferenceEquals(existing, card))) return false;
            foreach (var existingDeck in _deckInstances.Values)
                if (existingDeck.ContainsCard(card)) return false;

            var target = GetDeckData(context.ToDeckType);
            if (target == null || !TryResolveInsert(target, context, out int index)) return false;
            if (!target.CanInsertCard(card, index)) return false;

            target.InsertCardToIndex(card, index);
            _extraCards.Add(card);
            return true;
        }

        public bool TryTransferCard(DeckTransferContext context)
        {
            if (context == null) return false;
            var fromDeck = GetDeckData(context.FromDeckType);
            var toDeck = GetDeckData(context.ToDeckType);
            if (fromDeck == null || toDeck == null || ReferenceEquals(fromDeck, toDeck)) return false;

            if (!TryResolveDraw(fromDeck, context, out int fromIndex, out var card)) return false;
            if (!TryResolveInsert(toDeck, context, out int toIndex)) return false;
            if (!toDeck.CanInsertCard(card, toIndex)) return false;
            if (!fromDeck.DrawCardFromIndex(fromIndex, out var removedCard)) return false;

            try
            {
                toDeck.InsertCardToIndex(removedCard, toIndex);
            }
            catch
            {
                // 非预期插入异常时恢复来源位置，再交由调用方处理异常。
                fromDeck.InsertCardToIndex(removedCard, fromIndex);
                throw;
            }
            return true;
        }

        // 只选择、不移出；随机结果只解析一次，后续检查和执行复用它。
        private bool TryResolveDraw(DeckData.Deck deck, DeckTransferContext context,
            out int index, out CardInstance card)
        {
            card = null;
            index = -1;
            int count = deck.GetCardsCount();
            if (count == 0) return false;

            index = context.DrawMethod switch
            {
                DrawMethod.Top => count - 1,
                DrawMethod.Bottom => 0,
                DrawMethod.Random => _random.Next(count),
                DrawMethod.Index => context.FromIndex,
                DrawMethod.SpecifiedCard => deck.IndexOfCard(context.SelectedCard),
                _ => -1,
            };

            if (index < 0 || index >= count) return false;
            card = deck.GetAllCards()[index];
            return true;
        }

        // 只解析插入位置，不改变目标牌堆。
        private bool TryResolveInsert(DeckData.Deck deck, DeckTransferContext context, out int index)
        {
            int count = deck.GetCardsCount();
            index = context.InsertMethod switch
            {
                InsertMethod.Top => count,
                InsertMethod.Bottom => 0,
                InsertMethod.Random => _random.Next(count + 1),
                InsertMethod.Index => context.ToIndex,
                _ => -1,
            };
            return index >= 0 && index <= count;
        }
    }
}

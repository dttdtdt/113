using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using GameSystem.CardSystem.Card.Entity;
using GameSystem.CardSystem.Deck.Enum;

namespace GameSystem.CardSystem.Deck.DeckData
{
    public abstract class Deck
    {
        public abstract DeckType DeckType { get; }
        
        // 列表存储，便于在运行时进行增删改查。
        // 按牌堆看，0号位为最下方的卡牌，末尾为最上方的卡牌。
        private readonly List<CardInstance> _cardsList = new();

        // 只读视图保持实际列表顺序，并随列表变化更新，不是快照。
        public IReadOnlyList<CardInstance> GetAllCards() => _cardsList.AsReadOnly();

        public virtual IReadOnlyList<CardInstance> GetDisplayCards() => _cardsList.AsReadOnly();

        public int GetCardsCount() => _cardsList.Count;

        // 按实例引用判断，同一模板创建的不同卡牌可以同时存在。
        public bool ContainsCard(CardInstance card) => IndexOfCard(card) >= 0;

        internal int IndexOfCard(CardInstance card)
        {
            if (card == null) return -1;
            for (int index = 0; index < _cardsList.Count; index++)
                if (ReferenceEquals(_cardsList[index], card)) return index;
            return -1;
        }

        public virtual void InsertCardToIndex([NotNull] CardInstance card, int index)
        {
            if (card == null) throw new ArgumentNullException(nameof(card));
            if (index < 0 || index > _cardsList.Count)
                throw new ArgumentOutOfRangeException(nameof(index), "Index is out of range.");
            if (ContainsCard(card))
                throw new ArgumentException("The card instance already exists in this deck.", nameof(card));
            if (!CanInsertCard(card, index))
                throw new InvalidOperationException("The deck cannot accept this card at the specified index.");

            // 所有插入方式共用此入口，子类可在这里扩展接收规则。
            _cardsList.Insert(index, card);
        }

        // 基类没有容量上限；子类在此补充自己的容量或接收规则。
        // 此方法仅检查条件，不得修改牌堆内容。
        public virtual bool CanInsertCard(CardInstance card, int index)
            => card != null && index >= 0 && index <= _cardsList.Count && !ContainsCard(card);

        public virtual bool DrawCardFromIndex(int index, out CardInstance card)
        {
            card = null;
            if (index < 0 || index >= _cardsList.Count) return false;
            card = _cardsList[index];
            _cardsList.RemoveAt(index);
            return true;
        }

        public bool IsEmpty() => _cardsList.Count == 0;

        // 改变实际内部顺序；洗牌时机由关卡流程决定。
        internal void Shuffle(Random random)
        {
            if (random == null) throw new ArgumentNullException(nameof(random));
            for (int index = _cardsList.Count - 1; index > 0; index--)
            {
                int other = random.Next(index + 1);
                (_cardsList[index], _cardsList[other]) = (_cardsList[other], _cardsList[index]);
            }
        }
    }
}

using System;
using System.Collections.Generic;
using GameSystem.CardSystem.Card.Entity;

namespace GameSystem.CardSystem.Deck.DeckData
{
    [Serializable]
    public class DiscardPile : Deck
    {
        // 原型预留的分区，尚未接入流转规则。
        [NonSerialized] private List<CardInstance> locked = new();
        [NonSerialized] private List<CardInstance> recycled = new();
    }
}

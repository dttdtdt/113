using System.Collections.Generic;
using GameSystem.CardSystem.Card.Entity;

namespace GameSystem.RunSystem.Data
{
    public class RunGameData
    {
        private readonly List<CardInstance> _runCards = new();
        public IReadOnlyList<CardInstance> RunCards => _runCards.AsReadOnly();
        
        public void AddRunCard(CardInstance cardInstance)
        {
            if (cardInstance == null) return;
            if (_runCards.Exists(card => ReferenceEquals(card, cardInstance))) return;
            _runCards.Add(cardInstance);
        }

        public void RemoveRunCard(CardInstance cardInstance)
        {
            if (cardInstance == null) return;
            _runCards.Remove(cardInstance);
        }
        
        public void Clear()
        
        {
            _runCards.Clear();
        }
    }
}

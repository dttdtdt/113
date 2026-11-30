using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using GameSystem.CardSystem.Card.So;
using GameSystem.CardSystem.Effect.EffectTemplate;
using GameSystem.CardSystem.Effect.Attributes;

namespace GameSystem.CardSystem.Card.Entity
{
    public partial class CardInstance
    {
        private int _dataChangeDepth;
        private bool _hasPendingChange;

        public event Action DataChanged;

        public CardInstance(CardSo cardDefinition)
        {
            CardDefinition = cardDefinition ?? throw new ArgumentNullException(nameof(cardDefinition));
            CostData = CreateAttribute(cardDefinition.Cost);
            foreach (var effect in Effects)
            {
                switch (effect)
                {
                    case InstantEffect instant:
                        RegisterInstantEffect(instant);
                        break;
                    case TriggeredEffect triggered:
                        RegisterTriggeredEffect(triggered);
                        break;
                }
            }
        }

        public void ResetAllAttributes()
        {
            ApplyDataChange(() =>
            {
                CostData.Reset();
                foreach (var data in _instantEffectData.Values) data.Reset();
                foreach (var data in _triggeredEffectData.Values)
                {
                    data.durationTurns?.Reset();
                    data.intervalTurns?.Reset();
                    data.instantEffectAmount?.Reset();
                }
            });
        }

        private EffectAttributeData CreateAttribute(float baseValue)
        {
            var data = new EffectAttributeData(baseValue);
            data.Changed += NotifyDataChanged;
            return data;
        }

        private void NotifyDataChanged()
        {
            if (_dataChangeDepth > 0) _hasPendingChange = true;
            else DataChanged?.Invoke();
        }

        // 多个计算器同时更新时，在最终状态完成后统一通知 UI。
        private void ApplyDataChange(Action update)
        {
            _dataChangeDepth++;
            try { update(); }
            finally
            {
                _dataChangeDepth--;
                if (_dataChangeDepth == 0 && _hasPendingChange)
                {
                    _hasPendingChange = false;
                    DataChanged?.Invoke();
                }
            }
        }

        private static int ToNonNegativeInt(float value)
            => Math.Max(0, (int)Math.Round(value, MidpointRounding.AwayFromZero));

        private sealed class ReferenceComparer<T> : IEqualityComparer<T> where T : class
        {
            public bool Equals(T x, T y) => ReferenceEquals(x, y);
            public int GetHashCode(T value) => RuntimeHelpers.GetHashCode(value);
        }
    }
}

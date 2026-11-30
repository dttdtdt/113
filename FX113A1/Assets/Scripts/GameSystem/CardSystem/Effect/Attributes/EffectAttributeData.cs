using System;

namespace GameSystem.CardSystem.Effect.Attributes
{
    public class EffectAttributeData
    {
        private float _baseValue;
        private float _additiveBonus;
        private float _multiplier = 1f;

        public event Action Changed;

        public float BaseValue
        {
            get => _baseValue;
            set
            {
                if (_baseValue.Equals(value)) return;
                _baseValue = value;
                Changed?.Invoke();
            }
        }

        public EffectAttributeData(float value)
        {
            _baseValue = value;
        }

        public void AddBonus(float value)
        {
            if (value == 0f) return;
            _additiveBonus += value;
            Changed?.Invoke();
        }

        public void MultiplyBonus(float value)
        {
            if (value == 1f) return;
            _multiplier *= value;
            Changed?.Invoke();
        }

        public void Reset()
        {
            if (_additiveBonus == 0f && _multiplier == 1f) return;
            _additiveBonus = 0.0f;
            _multiplier = 1.0f;
            Changed?.Invoke();
        }

        public float CurrentValue => (BaseValue + _additiveBonus) * _multiplier;
        
        public EffectAttributeData Snapshot()
        {
            var snapshot = new EffectAttributeData(CurrentValue);
            return snapshot;
        }
    }
}

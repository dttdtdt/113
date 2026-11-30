using System;

namespace GameSystem.CardSystem.Effect.Utils
{
    public class EffectAttributeData
    {
        private float baseValue;

        public event Action Changed;

        public float BaseValue
        {
            get => baseValue;
            set
            {
                if (baseValue.Equals(value)) return;
                baseValue = value;
                Changed?.Invoke();
            }
        }
        private float AMall;
        private float MDall;

        public EffectAttributeData(float value)
        {
            baseValue = value;
            AMall = 0.0f;
            MDall = 1.0f;
        }

        public void AddBonus(float value)
        {
            if (value == 0f) return;
            AMall += value;
            Changed?.Invoke();
        }

        public void MultiplyBonus(float value)
        {
            if (value == 1f) return;
            MDall *= value;
            Changed?.Invoke();
        }

        public void Reset()
        {
            if (AMall == 0f && MDall == 1f) return;
            AMall = 0.0f;
            MDall = 1.0f;
            Changed?.Invoke();
        }

        public float CurrentValue => (BaseValue + AMall) * MDall;
        
        public EffectAttributeData Snapshot()
        {
            var snapshot = new EffectAttributeData(CurrentValue);
            return snapshot;
        }
    }
}

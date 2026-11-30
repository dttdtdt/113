using GameSystem.CardSystem.Effect.Attributes;

namespace GameSystem.CardSystem.Card.Entity
{
    public partial class CardInstance
    {
        private EffectAttributeData CostData { get; }

        public int Cost => ToNonNegativeInt(CostData.CurrentValue);

        // 保留直接设置费用的语义：更新实例基础值并清除现有修正。
        public void SetCost(int value)
        {
            ApplyDataChange(() =>
            {
                CostData.BaseValue = value;
                CostData.Reset();
            });
        }

        public void ModifyCost(int delta) => CostData.AddBonus(delta);

        public void MultiplyCost(float multiplier) => CostData.MultiplyBonus(multiplier);

        public void ResetCost() => CostData.Reset();
    }
}

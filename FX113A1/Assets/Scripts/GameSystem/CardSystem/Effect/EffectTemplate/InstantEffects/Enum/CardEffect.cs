namespace GameSystem.CardSystem.Effect.EffectTemplate.InstantEffects.Enum
{
    public enum CardEffect
    {
        // 序列化编号固定；新增成员使用新编号，不修改或复用已有编号。
        DrawCard = 0,
        GenerateCard = 1,
        RestoreCost = 2,
        Damage = 3,
        Defense = 4,
        RestoreHp = 5,
        ApplyBuff = 6,
    }
}

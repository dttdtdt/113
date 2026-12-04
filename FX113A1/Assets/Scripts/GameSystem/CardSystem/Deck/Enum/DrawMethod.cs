namespace GameSystem.CardSystem.Deck.Enum
{
    public enum DrawMethod
    {
        // 序列化编号固定；新增成员使用新编号，不修改或复用已有编号。
        Top = 0,
        Bottom = 1,
        Random = 2,
        Index = 3,
        SpecifiedCard = 4,
    }
}

namespace GameSystem.CardSystem.Deck.Enum
{
    public enum DeckType
    {
        // 序列化编号固定；新增成员使用新编号，不修改或复用已有编号。
        Deck = 0,
        HandDeck = 1,
        DiscardDeck = 2,
        DrawDeck = 3,
        ReserveDeck = 4,
    }
}

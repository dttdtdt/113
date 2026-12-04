using GameSystem.CardSystem.Card.Entity;
using GameSystem.CardSystem.Deck.Enum;
using JetBrains.Annotations;

namespace GameSystem.CardSystem.Deck
{
    // 单次、单张牌的取放请求；不保存牌堆实例或执行操作。
    // 新牌入堆只使用目标相关字段；跨堆转移同时使用来源与目标字段。
    public sealed class DeckTransferContext
    {
        public DeckType FromDeckType { get; set; }
        public DeckType ToDeckType { get; set; }
        public DrawMethod DrawMethod { get; set; } = DrawMethod.Top;
        public InsertMethod InsertMethod { get; set; } = InsertMethod.Top;

        // 仅 DrawMethod.SpecifiedCard 使用，必须是来源牌堆中的实例。
        public CardInstance SelectedCard { get; set; }
        // 索引从牌底开始；只在对应方法为 Index 时使用。
        public int FromIndex { get; set; }
        public int ToIndex { get; set; }
    }
}

using GameSystem.CardSystem.Card.Entity;
using GameSystem.CardSystem.Card.So;
using System.Collections.Generic;
using System;
using UnityEngine;

namespace GameSystem.CardSystem.Card.Service
{
    public sealed class CardService
    {
        private static CardService _instance;
        private readonly CardCatalog _catalog;

        public static CardService Instance => _instance
            ?? throw new InvalidOperationException("CardService 尚未初始化，请先调用 Initialize。");

        private CardService(CardCatalogSo cardCatalogSo)
        {
            _catalog = new CardCatalog(cardCatalogSo);
        }

        // 由游戏启动入口初始化，关卡切换时无需重建模板库。
        public static void Initialize(CardCatalogSo cardCatalogSo)
        {
            // 先完成配置校验，失败时不替换当前有效实例。
            _instance = new CardService(cardCatalogSo);
        }

        public static void Clear()
        {
            _instance = null;
        }

        // 关闭 Domain Reload 时，进入 Play Mode 仍清除上一次运行的静态引用。
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            Clear();
        }

        public CardSo GetCardSo(string cardId) => _catalog.GetCardSo(cardId);

        public bool TryGetCardSo(string cardId, out CardSo cardSo)
        {
            return _catalog.TryGetCardSo(cardId, out cardSo);
        }

        public IReadOnlyList<CardSo> GetAllCards() => _catalog.GetAllCards();
    }
}

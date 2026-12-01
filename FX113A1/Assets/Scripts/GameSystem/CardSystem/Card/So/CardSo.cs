using System.Collections.Generic;
using System;
using GameSystem.CardSystem.Card.Enum;
using GameSystem.CardSystem.Effect.EffectTemplate;
using UnityEngine;

namespace GameSystem.CardSystem.Card.So
{
    [CreateAssetMenu(fileName = "Card", menuName = "GameSystem/Card")]
    public class CardSo : ScriptableObject
    {
        [SerializeField, Tooltip("固定的卡牌模板 ID，例如 1001_1。手动配置、区分大小写，不随名称或路径变化。")]
        private string cardId = string.Empty;
        [SerializeField] private string cardName;
        [SerializeField] private Texture2D cardImage;
        [SerializeField] private CardType cardType;
        [SerializeField] private CardOccupation occupation;
        [SerializeField] private Rarity cardRarity;
        [SerializeField] private int cost;
        // Unity 使用条目列表保存效果配置，运行时再转换为查询字典。
        [SerializeReference] private List<IEffect> effects = new();
        [SerializeField] private List<string> description = new();
        [SerializeField] private bool temp;

        // 模板标识；同一模板创建的所有卡牌实例共享此 ID。
        public string CardId => cardId;

        public string CardName => cardName;

        public Texture2D CardImage => cardImage;

        public CardType CardType => cardType;

        public CardOccupation Occupation => occupation;

        public Rarity CardRarity => cardRarity;

        public int Cost => cost;

        // 运行时只读配置结构；数值修改交由 CardInstance 的计算器处理。
        public IReadOnlyList<IEffect> Effects => effects?.AsReadOnly()
            ?? (IReadOnlyList<IEffect>)Array.Empty<IEffect>();

        public IReadOnlyList<string> Description => description?.AsReadOnly()
            ?? (IReadOnlyList<string>)Array.Empty<string>();

        public bool Temp => temp;
    }
}

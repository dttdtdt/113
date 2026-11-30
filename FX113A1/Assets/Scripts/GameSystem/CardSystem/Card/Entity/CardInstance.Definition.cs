using System.Collections.Generic;
using GameSystem.CardSystem.Card.Enum;
using GameSystem.CardSystem.Card.So;
using GameSystem.CardSystem.Effect.EffectTemplate;
using UnityEngine;

namespace GameSystem.CardSystem.Card.Entity
{
    public partial class CardInstance
    {
        private CardSo CardDefinition { get; }

        // 配置展示信息直接转发，不在每张运行时卡牌中重复存储。
        public string CardName => CardDefinition.CardName;
        public Texture2D CardImage => CardDefinition.CardImage;
        public CardType CardType => CardDefinition.CardType;
        public CardOccupation Occupation => CardDefinition.Occupation;
        public Rarity CardRarity => CardDefinition.CardRarity;
        public bool Temp => CardDefinition.Temp;

        public IReadOnlyList<string> Description => CardDefinition.Description;

        // 返回效果配置供定位与展示；当前数值通过对应的运行时读取方法获取。
        public IReadOnlyList<IEffect> Effects => CardDefinition.Effects;
    }
}

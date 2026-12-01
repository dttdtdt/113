using System.Collections.Generic;
using UnityEngine;

namespace GameSystem.CardSystem.Card.So
{
    [CreateAssetMenu(fileName = "CardCatalog", menuName = "GameSystem/CardCatalog")]
    public class CardCatalogSo:ScriptableObject
    {
        [SerializeField] private List<CardSo> cards = new();

        public IReadOnlyList<CardSo> Cards => cards?.AsReadOnly()
            ?? (IReadOnlyList<CardSo>)System.Array.Empty<CardSo>();
    }
}

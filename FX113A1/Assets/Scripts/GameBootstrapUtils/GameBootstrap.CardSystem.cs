using GameSystem.CardSystem.Card.So;
using GameSystem.CardSystem.Card.Service;
using UnityEngine;

namespace GameBootstrapUtils
{
    public partial class GameBootstrap
    {
        [SerializeField] private CardCatalogSo cardCatalog;
        private void InitializeCardService()
        {
            CardService.Initialize(cardCatalog);
        }
    }
}

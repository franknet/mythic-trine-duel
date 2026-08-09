using System;
using System.Collections.Generic;
using MythicTrineDuel.Data;
using UnityEngine;

namespace MythicTrineDuel.Managers
{
    public enum PurchaseResult
    {
        Success,
        AlreadyOwned,
        NotEnoughCoins,
        NotForSale
    }

    /// <summary>
    /// Loja de compra direta (GDD §8): só cartas Normal e Rara, sem aleatoriedade.
    /// Cartas não adquiridas continuam listadas como silhueta — é o incentivo de coleção.
    /// </summary>
    public class ShopManager : MonoBehaviour
    {
        public static ShopManager Instance { get; private set; }

        public event Action<CardData> OnCardPurchased;

        private GameConfig _config;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            _config = GameConfig.Instance;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Catálogo completo da loja, incluindo as ainda bloqueadas (mostradas em silhueta).</summary>
        public List<CardData> GetCatalog()
        {
            var database = _config != null ? _config.cardDatabase : null;
            return database != null ? database.GetShopCards() : new List<CardData>();
        }

        public int GetPrice(CardData card) => _config != null ? _config.GetPrice(card) : 0;

        public bool IsOwned(CardData card)
        {
            var player = PlayerDataManager.Instance;
            return card != null && player != null && player.Data.OwnsCard(card.cardId);
        }

        public bool CanAfford(CardData card)
        {
            var player = PlayerDataManager.Instance;
            return card != null && player != null && player.Data.coins >= GetPrice(card);
        }

        public PurchaseResult PurchaseCard(CardData card)
        {
            if (card == null) return PurchaseResult.NotForSale;

            // Épicas e Únicas só caem no Arcade — a loja nunca as vende (GDD §8).
            if (card.rarity != Rarity.Normal && card.rarity != Rarity.Rare) return PurchaseResult.NotForSale;

            var player = PlayerDataManager.Instance;
            if (player == null) return PurchaseResult.NotForSale;
            if (player.Data.OwnsCard(card.cardId)) return PurchaseResult.AlreadyOwned;

            int price = GetPrice(card);
            if (!player.TrySpendCoins(price)) return PurchaseResult.NotEnoughCoins;

            player.AddCardToCollection(card);
            OnCardPurchased?.Invoke(card);
            return PurchaseResult.Success;
        }
    }
}

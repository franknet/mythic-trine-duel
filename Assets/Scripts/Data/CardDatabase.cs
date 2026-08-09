using System.Collections.Generic;
using UnityEngine;

namespace MythicTrineDuel.Data
{
    /// <summary>Catálogo de todas as cartas do jogo, com busca por id em O(1).</summary>
    [CreateAssetMenu(fileName = "CardDatabase", menuName = "MythicTrineDuel/Card Database")]
    public class CardDatabase : ScriptableObject
    {
        [SerializeField] private List<CardData> cards = new List<CardData>();

        private Dictionary<string, CardData> _byId;

        public IReadOnlyList<CardData> AllCards => cards;

        private void OnEnable() => _byId = null;

        private Dictionary<string, CardData> Index
        {
            get
            {
                if (_byId == null)
                {
                    _byId = new Dictionary<string, CardData>(cards.Count);
                    for (int i = 0; i < cards.Count; i++)
                    {
                        var card = cards[i];
                        if (card != null && !string.IsNullOrEmpty(card.cardId))
                            _byId[card.cardId] = card;
                    }
                }
                return _byId;
            }
        }

        public CardData GetById(string cardId)
        {
            if (string.IsNullOrEmpty(cardId)) return null;
            return Index.TryGetValue(cardId, out var card) ? card : null;
        }

        public List<CardData> Resolve(IEnumerable<string> cardIds)
        {
            var result = new List<CardData>();
            if (cardIds == null) return result;

            foreach (string id in cardIds)
            {
                var card = GetById(id);
                if (card != null) result.Add(card);
            }
            return result;
        }

        public List<CardData> GetByRarity(Rarity rarity)
        {
            var result = new List<CardData>();
            for (int i = 0; i < cards.Count; i++)
            {
                if (cards[i] != null && cards[i].rarity == rarity) result.Add(cards[i]);
            }
            return result;
        }

        /// <summary>Cartas vendidas na Shop — apenas Normal e Raro, conforme GDD §8.</summary>
        public List<CardData> GetShopCards()
        {
            var result = new List<CardData>();
            for (int i = 0; i < cards.Count; i++)
            {
                var card = cards[i];
                if (card == null) continue;
                if (card.rarity == Rarity.Normal || card.rarity == Rarity.Rare) result.Add(card);
            }
            result.Sort((a, b) =>
            {
                int byRarity = a.rarity.CompareTo(b.rarity);
                if (byRarity != 0) return byRarity;
                int byMythology = a.mythology.CompareTo(b.mythology);
                return byMythology != 0 ? byMythology : string.CompareOrdinal(a.cardId, b.cardId);
            });
            return result;
        }

#if UNITY_EDITOR
        public void EditorSetCards(List<CardData> newCards)
        {
            cards = newCards;
            _byId = null;
        }
#endif
    }
}

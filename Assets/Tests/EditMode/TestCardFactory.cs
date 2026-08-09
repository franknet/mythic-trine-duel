using System.Collections.Generic;
using MythicTrineDuel.Data;
using UnityEngine;

namespace MythicTrineDuel.Tests
{
    /// <summary>
    /// Cria CardData sintéticos em memória. Os testes não dependem dos assets gerados —
    /// assim continuam válidos mesmo se o balanceamento das cartas reais mudar.
    /// </summary>
    public static class TestCardFactory
    {
        private static readonly List<CardData> Created = new List<CardData>();

        public static CardData Make(string id, int north, int east, int south, int west,
            Rarity rarity = Rarity.Normal, Mythology mythology = Mythology.Greek)
        {
            var card = ScriptableObject.CreateInstance<CardData>();
            card.cardId = id;
            card.cardName = id;
            card.north = north;
            card.east = east;
            card.south = south;
            card.west = west;
            card.rarity = rarity;
            card.mythology = mythology;

            Created.Add(card);
            return card;
        }

        /// <summary>Carta uniforme — útil quando o valor exato não importa para o teste.</summary>
        public static CardData Uniform(string id, int value, Rarity rarity = Rarity.Normal)
        {
            return Make(id, value, value, value, value, rarity);
        }

        public static List<CardData> MakeDeck(string prefix, int value)
        {
            var deck = new List<CardData>();
            for (int i = 0; i < DeckSlot.DeckSize; i++)
            {
                deck.Add(Uniform($"{prefix}_{i}", value));
            }
            return deck;
        }

        /// <summary>Deck com um valor uniforme por carta, na ordem em que serão jogadas.</summary>
        public static List<CardData> MakeDeck(string prefix, params int[] values)
        {
            var deck = new List<CardData>();
            for (int i = 0; i < values.Length; i++)
            {
                deck.Add(Uniform($"{prefix}_{i}", values[i]));
            }
            return deck;
        }

        /// <summary>Destrói os ScriptableObjects criados — evita vazar objetos entre fixtures.</summary>
        public static void Cleanup()
        {
            for (int i = 0; i < Created.Count; i++)
            {
                if (Created[i] != null) Object.DestroyImmediate(Created[i]);
            }
            Created.Clear();
        }
    }
}

using System.Collections.Generic;
using MythicTrineDuel.Data;
using NUnit.Framework;
using UnityEngine;

namespace MythicTrineDuel.Tests
{
    /// <summary>Deck inicial do GDD §4: 5 Normais entre mitologias, com piso mínimo de força.</summary>
    public class StarterDeckBuilderTests
    {
        private CardDatabase _database;

        [SetUp]
        public void SetUp()
        {
            _database = ScriptableObject.CreateInstance<CardDatabase>();

            var cards = new List<CardData>();
            // Três mitologias, força crescente, mais algumas Raras que não devem entrar.
            for (int i = 0; i < 4; i++)
            {
                cards.Add(TestCardFactory.Make($"greek_{i}", 3 + i, 3 + i, 3 + i, 3 + i,
                    Rarity.Normal, Mythology.Greek));
                cards.Add(TestCardFactory.Make($"norse_{i}", 4 + i, 4 + i, 4 + i, 4 + i,
                    Rarity.Normal, Mythology.Norse));
                cards.Add(TestCardFactory.Make($"egypt_{i}", 2 + i, 2 + i, 2 + i, 2 + i,
                    Rarity.Normal, Mythology.Egyptian));
            }
            cards.Add(TestCardFactory.Make("greek_rara", 9, 9, 9, 9, Rarity.Rare, Mythology.Greek));

            _database.EditorSetCards(cards);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_database);
            TestCardFactory.Cleanup();
        }

        [Test]
        public void GeraExatamenteCincoCartas()
        {
            var deck = StarterDeckBuilder.Build(_database, 0, new System.Random(1));
            Assert.AreEqual(DeckSlot.DeckSize, deck.Count);
        }

        [Test]
        public void NaoRepeteCartas()
        {
            var deck = StarterDeckBuilder.Build(_database, 0, new System.Random(3));
            var unique = new HashSet<string>();

            foreach (var card in deck) Assert.IsTrue(unique.Add(card.cardId), $"Carta repetida: {card.cardId}");
        }

        [Test]
        public void UsaApenasCartasNormais()
        {
            var deck = StarterDeckBuilder.Build(_database, 0, new System.Random(5));
            foreach (var card in deck) Assert.AreEqual(Rarity.Normal, card.rarity);
        }

        [Test]
        public void CobreMultiplasMitologias()
        {
            // O deck inicial é a vitrine do jogo: mostra que existem várias mitologias.
            var deck = StarterDeckBuilder.Build(_database, 0, new System.Random(7));
            var mythologies = new HashSet<Mythology>();
            foreach (var card in deck) mythologies.Add(card.mythology);

            Assert.GreaterOrEqual(mythologies.Count, 3);
        }

        [Test]
        public void RespeitaOPisoDeForcaQuandoOPoolPermite()
        {
            const int minPower = 80;
            var deck = StarterDeckBuilder.Build(_database, minPower, new System.Random(11));

            Assert.GreaterOrEqual(StarterDeckBuilder.TotalPower(deck), minPower);
        }

        [Test]
        public void PisoInalcancavel_NaoTravaEAindaDevolveUmDeck()
        {
            var deck = StarterDeckBuilder.Build(_database, 10000, new System.Random(13));
            Assert.AreEqual(DeckSlot.DeckSize, deck.Count);
        }

        [Test]
        public void BaseDeDadosNula_RetornaDeckVazio()
        {
            Assert.AreEqual(0, StarterDeckBuilder.Build(null, 0).Count);
        }
    }
}

using System.Collections.Generic;
using MythicTrineDuel.Data;
using NUnit.Framework;

namespace MythicTrineDuel.Tests
{
    /// <summary>Regras de deck do GDD §4: 5 cartas, sem repetição, e todas na coleção do jogador.</summary>
    public class DeckValidatorTests
    {
        private PlayerData _player;

        [SetUp]
        public void SetUp()
        {
            _player = new PlayerData();
            _player.ownedCardIds.AddRange(new[] { "a", "b", "c", "d", "e", "f" });
        }

        [Test]
        public void DeckCompletoESemRepeticao_EhValido()
        {
            var validation = DeckValidator.Validate(new List<string> { "a", "b", "c", "d", "e" }, _player);
            Assert.IsTrue(validation.IsValid);
        }

        [Test]
        public void DeckComMenosDeCincoCartas_EhInvalido()
        {
            var validation = DeckValidator.Validate(new List<string> { "a", "b", "c" }, _player);

            Assert.IsFalse(validation.IsValid);
            Assert.AreEqual("deck.error.size", validation.ErrorKey);
        }

        [Test]
        public void DeckComMaisDeCincoCartas_EhInvalido()
        {
            var validation = DeckValidator.Validate(new List<string> { "a", "b", "c", "d", "e", "f" }, _player);

            Assert.IsFalse(validation.IsValid);
            Assert.AreEqual("deck.error.size", validation.ErrorKey);
        }

        [Test]
        public void DeckComCartaRepetida_EhInvalido()
        {
            var validation = DeckValidator.Validate(new List<string> { "a", "a", "c", "d", "e" }, _player);

            Assert.IsFalse(validation.IsValid);
            Assert.AreEqual("deck.error.duplicate", validation.ErrorKey);
        }

        [Test]
        public void DeckComCartaNaoPossuida_EhInvalido()
        {
            var validation = DeckValidator.Validate(new List<string> { "a", "b", "c", "d", "z" }, _player);

            Assert.IsFalse(validation.IsValid);
            Assert.AreEqual("deck.error.notowned", validation.ErrorKey);
        }

        [Test]
        public void DeckNulo_EhInvalido()
        {
            Assert.IsFalse(DeckValidator.Validate(null, _player).IsValid);
        }

        [Test]
        public void SemJogador_IgnoraAVerificacaoDePosse()
        {
            // Decks de oponente não passam pela coleção do jogador.
            var validation = DeckValidator.Validate(new List<string> { "x", "y", "z", "w", "v" }, null);
            Assert.IsTrue(validation.IsValid);
        }

        [Test]
        public void DeckAtivo_RespeitaIndiceForaDoIntervalo()
        {
            _player.savedDecks.Add(new DeckSlot("Deck 1", new[] { "a", "b", "c", "d", "e" }));
            _player.activeDeckIndex = 7;

            Assert.IsNotNull(_player.GetActiveDeck());
            Assert.AreEqual("Deck 1", _player.GetActiveDeck().deckName);
        }
    }
}

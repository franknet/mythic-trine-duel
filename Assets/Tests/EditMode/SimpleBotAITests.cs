using System.Collections.Generic;
using MythicTrineDuel.AI;
using MythicTrineDuel.Core;
using MythicTrineDuel.Data;
using NUnit.Framework;

namespace MythicTrineDuel.Tests
{
    /// <summary>Bot do MVP: escolhe a jogada que captura mais cartas no turno (TDD §4.4).</summary>
    public class SimpleBotAITests
    {
        private BoardState _board;
        private SimpleBotAI _bot;

        [SetUp]
        public void SetUp()
        {
            _board = new BoardState();
            // Seed fixa: o desempate é aleatório, e os testes precisam ser reproduzíveis.
            _bot = new SimpleBotAI(0, new System.Random(1));
        }

        [TearDown]
        public void TearDown() => TestCardFactory.Cleanup();

        [Test]
        public void EscolheAJogadaQueCapturaMais()
        {
            // Cartas fracas do jogador nos dois cantos de cima: apenas a casa entre elas (0,1)
            // captura duas de uma vez. Qualquer outra casa vazia captura no máximo uma.
            _board.Place(0, 0, TestCardFactory.Uniform("fraca_a", 2), Owner.Player);
            _board.Place(0, 2, TestCardFactory.Uniform("fraca_b", 2), Owner.Player);

            var hand = new List<CardData> { TestCardFactory.Uniform("forte", 9) };
            var move = _bot.ChooseMove(_board, hand, Owner.Opponent);

            Assert.IsTrue(move.IsValid);
            Assert.AreEqual(0, move.Row);
            Assert.AreEqual(1, move.Col);
        }

        [Test]
        public void EscolheACartaCertaDaMao()
        {
            // Só a carta forte captura o alvo; o bot deve preferi-la à fraca.
            _board.Place(1, 1, TestCardFactory.Uniform("alvo", 6), Owner.Player);

            var hand = new List<CardData>
            {
                TestCardFactory.Uniform("fraca", 3),
                TestCardFactory.Uniform("forte", 9)
            };

            var move = _bot.ChooseMove(_board, hand, Owner.Opponent);

            Assert.IsTrue(move.IsValid);
            Assert.AreEqual(1, move.HandIndex, "O bot deveria ter escolhido a carta forte.");
        }

        [Test]
        public void TabuleiroVazio_AindaEscolheUmaJogadaValida()
        {
            var hand = new List<CardData> { TestCardFactory.Uniform("qualquer", 5) };
            var move = _bot.ChooseMove(_board, hand, Owner.Opponent);

            Assert.IsTrue(move.IsValid);
            Assert.IsTrue(_board.IsEmpty(move.Row, move.Col));
        }

        [Test]
        public void NuncaEscolheCasaOcupada()
        {
            for (int r = 0; r < BoardState.Size; r++)
            {
                for (int c = 0; c < BoardState.Size; c++)
                {
                    if (r == 2 && c == 2) continue;
                    _board.Place(r, c, TestCardFactory.Uniform($"c_{r}{c}", 5), Owner.Player);
                }
            }

            var hand = new List<CardData> { TestCardFactory.Uniform("ultima", 1) };
            var move = _bot.ChooseMove(_board, hand, Owner.Opponent);

            Assert.IsTrue(move.IsValid);
            Assert.AreEqual(2, move.Row);
            Assert.AreEqual(2, move.Col);
        }

        [Test]
        public void MaoVazia_NaoRetornaJogada()
        {
            var move = _bot.ChooseMove(_board, new List<CardData>(), Owner.Opponent);
            Assert.IsFalse(move.IsValid);
        }

        [Test]
        public void TabuleiroCheio_NaoRetornaJogada()
        {
            for (int r = 0; r < BoardState.Size; r++)
            {
                for (int c = 0; c < BoardState.Size; c++)
                {
                    _board.Place(r, c, TestCardFactory.Uniform($"c_{r}{c}", 5), Owner.Player);
                }
            }

            var hand = new List<CardData> { TestCardFactory.Uniform("sobrando", 9) };
            var move = _bot.ChooseMove(_board, hand, Owner.Opponent);

            Assert.IsFalse(move.IsValid);
        }

        [Test]
        public void DificuldadesMaisAltas_ContinuamPriorizandoCapturas()
        {
            _board.Place(0, 0, TestCardFactory.Uniform("fraca_a", 2), Owner.Player);
            _board.Place(0, 2, TestCardFactory.Uniform("fraca_b", 2), Owner.Player);

            var hand = new List<CardData> { TestCardFactory.Uniform("forte", 9) };

            for (int difficulty = 0; difficulty <= 2; difficulty++)
            {
                var bot = new SimpleBotAI(difficulty, new System.Random(7));
                var move = bot.ChooseMove(_board, hand, Owner.Opponent);

                Assert.AreEqual(0, move.Row, $"Dificuldade {difficulty} abriu mão da captura dupla.");
                Assert.AreEqual(1, move.Col, $"Dificuldade {difficulty} abriu mão da captura dupla.");
            }
        }
    }
}

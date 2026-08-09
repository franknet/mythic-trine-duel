using System.Collections.Generic;
using MythicTrineDuel.Core;
using MythicTrineDuel.Data;
using NUnit.Framework;

namespace MythicTrineDuel.Tests
{
    /// <summary>
    /// Fluxo de um duelo: alternância de turnos, jogadas ilegais, fim de partida e contagem
    /// final — incluindo a carta que sobra na mão de quem joga em segundo.
    /// </summary>
    public class DuelEngineTests
    {
        private DuelEngine _engine;

        [SetUp]
        public void SetUp() => _engine = new DuelEngine();

        [TearDown]
        public void TearDown() => TestCardFactory.Cleanup();

        private void StartDuel(int playerValue = 5, int opponentValue = 5, Owner first = Owner.Player)
        {
            _engine.Start(
                TestCardFactory.MakeDeck("p", playerValue),
                TestCardFactory.MakeDeck("o", opponentValue),
                first);
        }

        [Test]
        public void Start_ComecaEmAndamentoComAsDuasMaosCheias()
        {
            StartDuel();

            Assert.AreEqual(DuelPhase.InProgress, _engine.Phase);
            Assert.AreEqual(DeckSlot.DeckSize, _engine.PlayerHand.Count);
            Assert.AreEqual(DeckSlot.DeckSize, _engine.OpponentHand.Count);
            Assert.AreEqual(Owner.Player, _engine.CurrentTurn);
        }

        [Test]
        public void Start_SorteioDeIniciativa_EhDeterministicoComSeed()
        {
            var engineA = new DuelEngine();
            var engineB = new DuelEngine();

            engineA.Start(TestCardFactory.MakeDeck("a", 5), TestCardFactory.MakeDeck("b", 5),
                Owner.None, new System.Random(42));
            engineB.Start(TestCardFactory.MakeDeck("c", 5), TestCardFactory.MakeDeck("d", 5),
                Owner.None, new System.Random(42));

            Assert.AreEqual(engineA.FirstPlayer, engineB.FirstPlayer);
        }

        [Test]
        public void Turnos_AlternamAposCadaJogada()
        {
            StartDuel();

            Assert.IsTrue(_engine.TryPlaceCard(Owner.Player, 0, 0, 0));
            Assert.AreEqual(Owner.Opponent, _engine.CurrentTurn);

            Assert.IsTrue(_engine.TryPlaceCard(Owner.Opponent, 0, 0, 1));
            Assert.AreEqual(Owner.Player, _engine.CurrentTurn);
        }

        [Test]
        public void Jogada_ForaDoTurno_EhRecusada()
        {
            StartDuel();

            Assert.IsFalse(_engine.TryPlaceCard(Owner.Opponent, 0, 0, 0));
            Assert.AreEqual(DeckSlot.DeckSize, _engine.OpponentHand.Count);
        }

        [Test]
        public void Jogada_EmCasaOcupada_EhRecusada()
        {
            StartDuel();
            _engine.TryPlaceCard(Owner.Player, 0, 1, 1);

            Assert.IsFalse(_engine.TryPlaceCard(Owner.Opponent, 0, 1, 1));
        }

        [Test]
        public void Jogada_ComIndiceDeMaoInvalido_EhRecusada()
        {
            StartDuel();

            Assert.IsFalse(_engine.TryPlaceCard(Owner.Player, 99, 0, 0));
            Assert.IsFalse(_engine.TryPlaceCard(Owner.Player, -1, 0, 0));
        }

        [Test]
        public void Jogada_ForaDoTabuleiro_EhRecusada()
        {
            StartDuel();

            Assert.IsFalse(_engine.TryPlaceCard(Owner.Player, 0, 3, 0));
            Assert.IsFalse(_engine.TryPlaceCard(Owner.Player, 0, 0, -1));
        }

        [Test]
        public void FimDeJogo_TabuleiroCheio_EncerraODuelo()
        {
            StartDuel();
            PlayUntilBoardFull();

            Assert.AreEqual(DuelPhase.Finished, _engine.Phase);
            Assert.IsNotNull(_engine.Result);
            Assert.IsTrue(_engine.Board.IsFull());
        }

        [Test]
        public void Placar_ContaACartaQueSobraNaMao()
        {
            // Quem joga primeiro esvazia a mão (5 cartas); quem joga em segundo termina
            // com 1 carta, que conta como controlada. O total é sempre 10.
            StartDuel(first: Owner.Player);
            PlayUntilBoardFull();

            var result = _engine.Result;
            Assert.AreEqual(0, _engine.PlayerHand.Count);
            Assert.AreEqual(1, _engine.OpponentHand.Count);
            Assert.AreEqual(10, result.playerScore + result.opponentScore);
        }

        [Test]
        public void Vitoria_QuemControlaMaisCartasVence()
        {
            // Cartas do jogador muito mais fortes: ele deveria capturar quase tudo.
            _engine.Start(TestCardFactory.MakeDeck("forte", 9), TestCardFactory.MakeDeck("fraco", 1), Owner.Player);
            PlayUntilBoardFull();

            Assert.IsTrue(_engine.Result.playerWon);
            Assert.Greater(_engine.Result.playerScore, _engine.Result.opponentScore);
        }

        [Test]
        public void Empate_EhSinalizadoNoResultado()
        {
            // Decks montados para que nenhuma captura seja possível: como PlayUntilBoardFull
            // preenche as casas em ordem, cada carta jogada é estritamente mais fraca que as
            // vizinhas já em jogo — nunca captura e nunca empata valor (o que dispararia Same).
            // Sem capturas, o placar fecha em 5 × 5: 5 cartas do jogador no tabuleiro contra
            // 4 do oponente mais a que sobrou na mão dele.
            _engine.Start(
                TestCardFactory.MakeDeck("p", 9, 7, 5, 3, 1),
                TestCardFactory.MakeDeck("o", 8, 6, 4, 2, 1),
                Owner.Player);
            PlayUntilBoardFull();

            Assert.AreEqual(5, _engine.Result.playerScore);
            Assert.AreEqual(5, _engine.Result.opponentScore);
            Assert.IsTrue(_engine.Result.isDraw);
            Assert.IsFalse(_engine.Result.playerWon);
        }

        [Test]
        public void MaiorCombo_RegistraApenasJogadasDoJogador()
        {
            StartDuel(playerValue: 9, opponentValue: 1);
            PlayUntilBoardFull();

            Assert.GreaterOrEqual(_engine.Result.maxComboSize, 1);
            Assert.GreaterOrEqual(_engine.Result.cardsWon, _engine.Result.maxComboSize);
        }

        [Test]
        public void Desistir_EncerraComoDerrota()
        {
            StartDuel();
            _engine.Surrender();

            Assert.AreEqual(DuelPhase.Finished, _engine.Phase);
            Assert.IsFalse(_engine.Result.playerWon);
            Assert.IsFalse(_engine.Result.isDraw);
        }

        [Test]
        public void Desistir_MarcaOResultadoComoAbandono()
        {
            StartDuel();
            _engine.TryPlaceCard(Owner.Player, 0, 1, 1);
            _engine.TryPlaceCard(Owner.Opponent, 0, 0, 0);

            _engine.Surrender();

            Assert.IsTrue(_engine.Result.wasSurrender,
                "Sem esta marca, o abandono paga recompensa de derrota.");
        }

        [Test]
        public void DerrotaJogada_NaoEhMarcadaComoAbandono()
        {
            _engine.Start(TestCardFactory.MakeDeck("fraco", 1), TestCardFactory.MakeDeck("forte", 9), Owner.Player);
            PlayUntilBoardFull();

            Assert.IsFalse(_engine.Result.wasSurrender);
        }

        [Test]
        public void Desistir_AposOFim_NaoFazNada()
        {
            StartDuel();
            PlayUntilBoardFull();
            var original = _engine.Result;

            _engine.Surrender();

            Assert.AreSame(original, _engine.Result);
        }

        [Test]
        public void Eventos_SaoDisparadosNaOrdemCerta()
        {
            var placements = new List<PlacementEvent>();
            DuelResult ended = null;

            _engine.OnCardPlaced += placements.Add;
            _engine.OnDuelEnded += r => ended = r;

            StartDuel();
            PlayUntilBoardFull();

            Assert.AreEqual(BoardState.CellCount, placements.Count);
            Assert.IsNotNull(ended);
        }

        /// <summary>Preenche o tabuleiro alternando os turnos, sempre na primeira casa livre.</summary>
        private void PlayUntilBoardFull()
        {
            int guard = 0;
            while (_engine.Phase == DuelPhase.InProgress && guard++ < 20)
            {
                var current = _engine.CurrentTurn;
                bool played = false;

                for (int r = 0; r < BoardState.Size && !played; r++)
                {
                    for (int c = 0; c < BoardState.Size && !played; c++)
                    {
                        if (_engine.Board.IsEmpty(r, c))
                            played = _engine.TryPlaceCard(current, 0, r, c);
                    }
                }

                if (!played) break;
            }
        }
    }
}

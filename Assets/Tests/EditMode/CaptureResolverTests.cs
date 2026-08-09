using MythicTrineDuel.Core;
using MythicTrineDuel.Data;
using NUnit.Framework;

namespace MythicTrineDuel.Tests
{
    /// <summary>
    /// Testes das regras de captura (GDD §3). É o núcleo do jogo: um erro aqui contamina
    /// balanceamento, IA e recompensas, então cada regra é coberta isoladamente.
    /// </summary>
    public class CaptureResolverTests
    {
        private BoardState _board;

        [SetUp]
        public void SetUp() => _board = new BoardState();

        [TearDown]
        public void TearDown() => TestCardFactory.Cleanup();

        // ------------------------------------------------------------------ Regra Básica

        [Test]
        public void RegraBasica_ValorMaior_CapturaVizinho()
        {
            // Oponente no centro com Oeste 4; jogador entra à esquerda com Leste 7.
            _board.Place(1, 1, TestCardFactory.Make("alvo", 5, 5, 5, 4), Owner.Opponent);
            _board.Place(1, 0, TestCardFactory.Make("ataque", 1, 7, 1, 1), Owner.Player);

            var result = CaptureResolver.Resolve(_board, 1, 0);

            Assert.AreEqual(1, result.ComboSize);
            Assert.AreEqual(Owner.Player, _board.Get(1, 1).Owner);
        }

        [Test]
        public void RegraBasica_ValorMenor_NaoCaptura()
        {
            _board.Place(1, 1, TestCardFactory.Make("alvo", 5, 5, 5, 8), Owner.Opponent);
            _board.Place(1, 0, TestCardFactory.Make("ataque", 1, 3, 1, 1), Owner.Player);

            var result = CaptureResolver.Resolve(_board, 1, 0);

            Assert.AreEqual(0, result.ComboSize);
            Assert.AreEqual(Owner.Opponent, _board.Get(1, 1).Owner);
        }

        [Test]
        public void RegraBasica_ValoresIguais_NaoCapturaSozinho()
        {
            // Empate de valores só captura via Regra Same, que exige 2+ lados.
            _board.Place(1, 1, TestCardFactory.Make("alvo", 5, 5, 5, 6), Owner.Opponent);
            _board.Place(1, 0, TestCardFactory.Make("ataque", 1, 6, 1, 1), Owner.Player);

            var result = CaptureResolver.Resolve(_board, 1, 0);

            Assert.AreEqual(0, result.ComboSize);
            Assert.AreEqual(Owner.Opponent, _board.Get(1, 1).Owner);
        }

        [Test]
        public void RegraBasica_NaoCapturaCartaPropria()
        {
            _board.Place(1, 1, TestCardFactory.Uniform("aliada", 1), Owner.Player);
            _board.Place(1, 0, TestCardFactory.Make("ataque", 1, 9, 1, 1), Owner.Player);

            var result = CaptureResolver.Resolve(_board, 1, 0);

            Assert.AreEqual(0, result.ComboSize);
        }

        [Test]
        public void RegraBasica_FuncionaNasQuatroDirecoes()
        {
            // Carta forte no centro cercada por quatro cartas fracas do oponente.
            _board.Place(0, 1, TestCardFactory.Uniform("norte", 2), Owner.Opponent);
            _board.Place(2, 1, TestCardFactory.Uniform("sul", 2), Owner.Opponent);
            _board.Place(1, 2, TestCardFactory.Uniform("leste", 2), Owner.Opponent);
            _board.Place(1, 0, TestCardFactory.Uniform("oeste", 2), Owner.Opponent);
            _board.Place(1, 1, TestCardFactory.Uniform("centro", 9), Owner.Player);

            var result = CaptureResolver.Resolve(_board, 1, 1);

            Assert.AreEqual(4, result.ComboSize);
            Assert.AreEqual(4, _board.CountOwned(Owner.Player) - 1);
        }

        // ------------------------------------------------------------------ Regra Same

        [Test]
        public void RegraSame_DoisLadosIguais_CapturaAmbos()
        {
            // Centro do jogador: Norte 5 casa com Sul 5 de cima, Oeste 4 casa com Leste 4 da esquerda.
            _board.Place(0, 1, TestCardFactory.Make("cima", 1, 1, 5, 1), Owner.Opponent);
            _board.Place(1, 0, TestCardFactory.Make("esquerda", 1, 4, 1, 1), Owner.Opponent);
            _board.Place(1, 1, TestCardFactory.Make("centro", 5, 1, 1, 4), Owner.Player);

            var result = CaptureResolver.Resolve(_board, 1, 1);

            Assert.IsTrue(result.TriggeredSame, "A Regra Same deveria ter disparado.");
            Assert.AreEqual(2, result.ComboSize);
            Assert.AreEqual(Owner.Player, _board.Get(0, 1).Owner);
            Assert.AreEqual(Owner.Player, _board.Get(1, 0).Owner);
        }

        [Test]
        public void RegraSame_UmLadoIgualApenas_NaoDispara()
        {
            _board.Place(0, 1, TestCardFactory.Make("cima", 1, 1, 5, 1), Owner.Opponent);
            _board.Place(1, 1, TestCardFactory.Make("centro", 5, 1, 1, 1), Owner.Player);

            var result = CaptureResolver.Resolve(_board, 1, 1);

            Assert.IsFalse(result.TriggeredSame);
            Assert.AreEqual(0, result.ComboSize);
        }

        [Test]
        public void RegraSame_CartaPropriaContaParaOMinimo_MasNaoVira()
        {
            // Um lado casa com carta própria e outro com carta inimiga: atinge os 2 lados
            // exigidos, mas só a carta do oponente é capturada.
            _board.Place(0, 1, TestCardFactory.Make("aliada", 1, 1, 5, 1), Owner.Player);
            _board.Place(1, 0, TestCardFactory.Make("inimiga", 1, 4, 1, 1), Owner.Opponent);
            _board.Place(1, 1, TestCardFactory.Make("centro", 5, 1, 1, 4), Owner.Player);

            var result = CaptureResolver.Resolve(_board, 1, 1);

            Assert.IsTrue(result.TriggeredSame);
            Assert.AreEqual(1, result.ComboSize);
            Assert.AreEqual(Owner.Player, _board.Get(1, 0).Owner);
        }

        [Test]
        public void RegraSame_TresLadosIguais_CapturaOsTres()
        {
            _board.Place(0, 1, TestCardFactory.Make("cima", 1, 1, 6, 1), Owner.Opponent);
            _board.Place(1, 0, TestCardFactory.Make("esquerda", 1, 6, 1, 1), Owner.Opponent);
            _board.Place(1, 2, TestCardFactory.Make("direita", 1, 1, 1, 6), Owner.Opponent);
            _board.Place(1, 1, TestCardFactory.Make("centro", 6, 6, 1, 6), Owner.Player);

            var result = CaptureResolver.Resolve(_board, 1, 1);

            Assert.IsTrue(result.TriggeredSame);
            Assert.AreEqual(3, result.ComboSize);
        }

        // ------------------------------------------------------------------ Combo em cadeia

        [Test]
        public void Combo_CartaViradaPeloSame_EncadeiaRegraBasica()
        {
            // Same vira duas cartas; uma delas é forte o bastante para capturar uma terceira.
            // É exatamente o cenário da lição 3 do tutorial.
            _board.Place(0, 0, TestCardFactory.Make("canto", 1, 2, 1, 1), Owner.Opponent);
            _board.Place(0, 1, TestCardFactory.Make("cima", 1, 1, 5, 8), Owner.Opponent);
            _board.Place(1, 0, TestCardFactory.Make("esquerda", 1, 4, 1, 1), Owner.Opponent);
            _board.Place(1, 1, TestCardFactory.Make("centro", 5, 1, 1, 4), Owner.Player);

            var result = CaptureResolver.Resolve(_board, 1, 1);

            Assert.IsTrue(result.TriggeredSame);
            Assert.AreEqual(3, result.ComboSize, "A carta virada pelo Same deveria encadear e virar a terceira.");
            Assert.AreEqual(Owner.Player, _board.Get(0, 0).Owner);
        }

        [Test]
        public void Combo_CapturaSimplesNaoEncadeia()
        {
            // A carta capturada pela Regra Básica é forte, mas capturas básicas não iniciam cadeia.
            _board.Place(0, 0, TestCardFactory.Uniform("vitima", 1), Owner.Opponent);
            _board.Place(0, 1, TestCardFactory.Make("meio", 1, 1, 1, 2), Owner.Opponent);
            _board.Place(0, 2, TestCardFactory.Make("ataque", 1, 1, 1, 9), Owner.Player);

            var result = CaptureResolver.Resolve(_board, 0, 2);

            Assert.AreEqual(1, result.ComboSize);
            Assert.AreEqual(Owner.Opponent, _board.Get(0, 0).Owner, "A cadeia não deveria ter continuado.");
        }

        // ------------------------------------------------------------------ simulação

        [Test]
        public void Simulacao_NaoAlteraOTabuleiroReal()
        {
            _board.Place(1, 1, TestCardFactory.Uniform("alvo", 2), Owner.Opponent);
            var attacker = TestCardFactory.Uniform("ataque", 9);

            int captures = CaptureResolver.SimulateCaptureCount(_board, 1, 0, attacker, Owner.Player);

            Assert.AreEqual(1, captures);
            Assert.AreEqual(Owner.Opponent, _board.Get(1, 1).Owner, "A simulação alterou o tabuleiro real.");
            Assert.IsTrue(_board.IsEmpty(1, 0));
        }

        [Test]
        public void Simulacao_CasaOcupada_RetornaInvalido()
        {
            _board.Place(1, 1, TestCardFactory.Uniform("ocupada", 5), Owner.Player);

            int captures = CaptureResolver.SimulateCaptureCount(
                _board, 1, 1, TestCardFactory.Uniform("nova", 9), Owner.Player);

            Assert.AreEqual(-1, captures);
        }
    }
}

using System.Collections;
using System.Collections.Generic;
using MythicTrineDuel.Core;
using MythicTrineDuel.Data;
using MythicTrineDuel.Managers;
using MythicTrineDuel.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MythicTrineDuel.Tests
{
    /// <summary>
    /// Testes do fluxo real de um duelo na cena. Existem porque três bugs de jogo chegaram ao
    /// aparelho passando por todos os testes EditMode: quem começa é sorteado, e quando o
    /// oponente ganhava a iniciativa ninguém chamava o bot — o duelo travava antes da primeira
    /// jogada, tanto no duelo livre quanto na revanche.
    /// </summary>
    public class DuelFlowTests
    {
        private const int MaxCoinFlipAttempts = 60;
        private const float BotMoveTimeout = 6f;

        private DuelScreen _screen;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            // Os managers já vêm do bootstrap automático; carregar a cena Boot aqui só criaria
            // corrida com a navegação dela.
            GameBootstrap.EnsureBootstrapped();
            yield return null;

            DuelSetupHolder.Set(BuildTrainingSetup());
            SceneManager.LoadScene(SceneNames.Duel);
            yield return null;

            _screen = Object.FindFirstObjectByType<DuelScreen>();
            Assert.IsNotNull(_screen, "A cena Duel deveria ter um DuelScreen.");
        }

        [TearDown]
        public void TearDown() => DuelSetupHolder.Clear();

        private static List<string> ActiveDeckIds()
        {
            var ids = PlayerDataManager.Instance.GetActiveDeckIds();
            Assert.IsNotNull(ids, "O jogador deveria ter deck ativo para duelar.");
            return ids;
        }

        private static DuelSetup BuildTrainingSetup()
        {
            var playerIds = ActiveDeckIds();
            return new DuelSetup
            {
                mode = DuelMode.Training,
                playerCardIds = playerIds,
                opponentCardIds = SparringDeckBuilder.Build(GameConfig.Instance.cardDatabase, playerIds),
                botDifficulty = 0
            };
        }

        private static DuelSetup BuildArcadeSetup()
        {
            var stage = GameConfig.Instance.stageDatabase.GetFirstStage();
            Assert.IsNotNull(stage, "Deveria existir ao menos um estágio de Arcade.");

            return new DuelSetup
            {
                mode = DuelMode.Arcade,
                playerCardIds = ActiveDeckIds(),
                opponentCardIds = new List<string>(stage.opponentDeckCardIds),
                stageData = stage,
                botDifficulty = stage.botDifficulty
            };
        }

        /// <summary>Reinicia o duelo até o oponente ganhar a iniciativa — o caso que travava.</summary>
        private bool ForceOpponentToStart()
        {
            for (int attempt = 0; attempt < MaxCoinFlipAttempts; attempt++)
            {
                if (_screen.Engine.FirstPlayer == Owner.Opponent) return true;
                _screen.StartDuel(_screen.Setup);
            }
            return _screen.Engine.FirstPlayer == Owner.Opponent;
        }

        private IEnumerator WaitForPlayerTurn()
        {
            float remaining = BotMoveTimeout;
            while (remaining > 0f && _screen.Engine.CurrentTurn != Owner.Player)
            {
                remaining -= Time.deltaTime;
                yield return null;
            }
        }

        // ------------------------------------------------------------------ início do duelo

        [UnityTest]
        public IEnumerator DueloLivre_JogadorConsegueJogar()
        {
            yield return WaitForPlayerTurn();

            Assert.AreEqual(DuelPhase.InProgress, _screen.Engine.Phase);
            Assert.IsTrue(_screen.Engine.CanPlay(Owner.Player),
                "O jogador deveria conseguir escolher uma carta ao entrar no duelo livre.");
        }

        [UnityTest]
        public IEnumerator QuandoOOponenteComeca_OBotJogaSozinho()
        {
            Assert.IsTrue(ForceOpponentToStart(), "Não consegui sortear a iniciativa do oponente.");
            Assert.AreEqual(Owner.Opponent, _screen.Engine.CurrentTurn);

            yield return WaitForPlayerTurn();

            Assert.AreEqual(Owner.Player, _screen.Engine.CurrentTurn,
                "O bot não jogou o primeiro turno — o duelo travou e o jogador não pode tocar em nada.");
            Assert.AreEqual(DeckSlot.DeckSize - 1, _screen.Engine.OpponentHand.Count,
                "O oponente deveria ter jogado exatamente uma carta.");
        }

        // ------------------------------------------------------------------ revanche

        [UnityTest]
        public IEnumerator Revanche_DeixaODueloJogavelDeNovo()
        {
            _screen.Engine.Surrender();
            yield return null;

            _screen.Rematch();
            yield return WaitForPlayerTurn();

            Assert.AreEqual(DuelPhase.InProgress, _screen.Engine.Phase);
            Assert.AreEqual(DeckSlot.DeckSize, _screen.Engine.PlayerHand.Count, "A mão deveria ter voltado ao início.");
            Assert.IsTrue(_screen.Engine.CanPlay(Owner.Player),
                "Depois da revanche o jogador deveria conseguir escolher uma carta.");
        }

        [UnityTest]
        public IEnumerator Revanche_ComOOponenteComecando_TambemDestrava()
        {
            _screen.Engine.Surrender();
            yield return null;

            _screen.Rematch();
            Assert.IsTrue(ForceOpponentToStart(), "Não consegui sortear a iniciativa do oponente.");

            yield return WaitForPlayerTurn();

            Assert.AreEqual(Owner.Player, _screen.Engine.CurrentTurn,
                "A revanche travou quando o oponente ganhou a iniciativa.");
        }

        // ------------------------------------------------------------------ desistência

        /// <summary>
        /// No Arcade a recompensa é creditada de verdade — é onde o abandono precisa não pagar
        /// nada. Em Treinamento nada é creditado de qualquer forma, então o teste seria vazio.
        /// </summary>
        [UnityTest]
        public IEnumerator DesistirNoArcade_NaoCreditaXpNemMoedas()
        {
            _screen.StartDuel(BuildArcadeSetup());
            yield return null;

            var player = PlayerDataManager.Instance;
            int xpAntes = player.Data.totalXP;
            int moedasAntes = player.Data.coins;

            _screen.Engine.Surrender();

            // Folga para a animação do painel de resultado terminar — é lá que o crédito aconteceria.
            yield return new WaitForSeconds(2f);

            Assert.AreEqual(xpAntes, player.Data.totalXP, "Desistir creditou XP.");
            Assert.AreEqual(moedasAntes, player.Data.coins, "Desistir creditou moedas.");
        }

        // ------------------------------------------------------------------ tela pós-duelo

        /// <summary>
        /// A seção de drop só aparece quando houve rolagem de chefe. É o que a lição 6 do
        /// tutorial usa para demonstrar a recompensa de semi-deus e de deus.
        /// </summary>
        [UnityTest]
        public IEnumerator TelaPosDuelo_MostraODropQuandoHouveRolagem()
        {
            var panel = _screen.ResultPanel;
            var dropSection = panel.transform.Find("Panel/DropSection");
            Assert.IsNotNull(dropSection, "O painel de resultado deveria ter a seção de drop.");

            var epica = GameConfig.Instance.cardDatabase.GetByRarity(Rarity.Epic)[0];

            panel.Show(new DuelOutcome
            {
                result = new DuelResult { playerWon = true, playerScore = 7, opponentScore = 3 },
                rewardsGranted = false,
                stage = new StageClearOutcome { rolledForDrop = true, droppedCard = epica }
            });
            yield return null;

            Assert.IsTrue(dropSection.gameObject.activeSelf, "A seção de drop deveria estar visível.");

            var dropCard = dropSection.GetComponentInChildren<CardView>(true);
            Assert.AreEqual(epica, dropCard.Card, "A carta conquistada deveria ser a do drop.");
        }

        [UnityTest]
        public IEnumerator TelaPosDuelo_EscondeODropEmDueloComum()
        {
            var panel = _screen.ResultPanel;
            var dropSection = panel.transform.Find("Panel/DropSection");

            panel.Show(new DuelOutcome
            {
                result = new DuelResult { playerWon = true, playerScore = 6, opponentScore = 4 },
                rewardsGranted = false,
                stage = null
            });
            yield return null;

            Assert.IsFalse(dropSection.gameObject.activeSelf,
                "Duelo sem chefe não pode mostrar seção de drop.");
        }

        [UnityTest]
        public IEnumerator DesistirNoArcade_NaoDesbloqueiaEstagio()
        {
            var setup = BuildArcadeSetup();
            _screen.StartDuel(setup);
            yield return null;

            var player = PlayerDataManager.Instance;
            bool jaVencido = player.Data.IsStageCleared(setup.stageData.stageId);

            _screen.Engine.Surrender();
            yield return new WaitForSeconds(2f);

            Assert.AreEqual(jaVencido, player.Data.IsStageCleared(setup.stageData.stageId),
                "Desistir não pode marcar o estágio como vencido.");
        }
    }
}

using System.Collections;
using System.Collections.Generic;
using MythicTrineDuel.Core;
using MythicTrineDuel.Data;
using MythicTrineDuel.Managers;
using MythicTrineDuel.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace MythicTrineDuel.Tests
{
    /// <summary>
    /// O botão de desistir pelo caminho real do jogador: o toque na tela. Os testes de duelo
    /// chamam <c>Engine.Surrender()</c> direto, o que pula justamente a parte que pode quebrar —
    /// se o botão está acessível ao toque e se o clique chega ao DuelScreen.
    /// </summary>
    public class SurrenderButtonTests
    {
        private DuelScreen _screen;
        private Button _surrender;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            GameBootstrap.EnsureBootstrapped();
            yield return null;

            var playerIds = PlayerDataManager.Instance.GetActiveDeckIds();
            DuelSetupHolder.Set(new DuelSetup
            {
                mode = DuelMode.Training,
                playerCardIds = playerIds,
                opponentCardIds = SparringDeckBuilder.Build(GameConfig.Instance.cardDatabase, playerIds),
                botDifficulty = 0
            });

            SceneManager.LoadScene(SceneNames.Duel);
            yield return null;

            _screen = Object.FindFirstObjectByType<DuelScreen>();
            _surrender = FindSurrenderButton();
            Assert.IsNotNull(_surrender, "A cena Duel deveria ter o botão de desistir.");
        }

        [TearDown]
        public void TearDown() => DuelSetupHolder.Clear();

        private static Button FindSurrenderButton()
        {
            foreach (var button in Object.FindObjectsByType<Button>(FindObjectsSortMode.None))
            {
                if (button.name == "SurrenderButton") return button;
            }
            return null;
        }

        private static Vector2 ScreenCenterOf(RectTransform rect)
        {
            // Canvas em Screen Space Overlay: o ponto de mundo já está em coordenadas de tela.
            return RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
        }

        [UnityTest]
        public IEnumerator BotaoEstaHabilitadoEVisivel()
        {
            Assert.IsTrue(_surrender.gameObject.activeInHierarchy, "O botão deveria estar ativo.");
            Assert.IsTrue(_surrender.interactable, "O botão deveria estar interativo.");
            Assert.IsTrue(_surrender.targetGraphic.raycastTarget,
                "O gráfico do botão precisa receber raycast, senão o toque nunca chega nele.");
            yield break;
        }

        /// <summary>
        /// Um botão pode estar habilitado e ainda assim inalcançável, se outro elemento estiver
        /// por cima. Este teste dispara um raycast de UI no centro do botão e confere quem recebe.
        /// </summary>
        [UnityTest]
        public IEnumerator NadaEstaCobrindoOBotao()
        {
            var rect = (RectTransform)_surrender.transform;
            var pointer = new PointerEventData(EventSystem.current) { position = ScreenCenterOf(rect) };

            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, hits);

            Assert.Greater(hits.Count, 0, "Nenhum elemento de UI recebeu o toque na posição do botão.");

            var topo = hits[0].gameObject;
            bool doBotao = topo == _surrender.gameObject || topo.transform.IsChildOf(_surrender.transform);

            Assert.IsTrue(doBotao,
                $"O toque no botão de desistir está sendo capturado por '{topo.name}' " +
                $"(pai: '{topo.transform.parent?.name}').");
            yield break;
        }

        [UnityTest]
        public IEnumerator Clicar_EncerraODueloEAbreOResultado()
        {
            Assert.AreEqual(DuelPhase.InProgress, _screen.Engine.Phase);

            _surrender.onClick.Invoke();
            yield return null;

            Assert.AreEqual(DuelPhase.Finished, _screen.Engine.Phase,
                "Clicar em desistir deveria encerrar o duelo.");
            Assert.IsTrue(_screen.Engine.Result.wasSurrender);

            var painel = _screen.ResultPanel.GetComponent<CanvasGroup>();
            Assert.IsTrue(painel.blocksRaycasts, "A tela pós-duelo deveria ter aberto.");
        }

        /// <summary>
        /// O tutorial também sai da tela de Treinamento e também mostra o botão. Ali não há
        /// duelo a abandonar — mas o botão precisa fazer alguma coisa, e nunca deixar a lição
        /// num estado do qual o jogador não consegue sair.
        /// </summary>
        [UnityTest]
        public IEnumerator NoTutorial_OBotaoNaoTravaALicao()
        {
            DuelSetupHolder.Set(new DuelSetup { mode = DuelMode.Tutorial });
            SceneManager.LoadScene(SceneNames.Duel);
            yield return null;
            yield return null;

            var screen = Object.FindFirstObjectByType<DuelScreen>();
            var button = FindSurrenderButton();
            Assert.IsTrue(screen.ExternallyDriven, "A cena deveria estar em modo tutorial.");

            string cenaAntes = SceneManager.GetActiveScene().name;
            button.onClick.Invoke();
            yield return null;

            // Ou o botão tira o jogador do tutorial, ou não faz nada. O que não pode é encerrar
            // o duelo da lição: isso trava o tabuleiro sem abrir a tela de resultado.
            bool saiuDoTutorial = SceneManager.GetActiveScene().name != cenaAntes;
            if (saiuDoTutorial) yield break;

            Assert.AreNotEqual(DuelPhase.Finished, screen.Engine.Phase,
                "O botão encerrou o duelo do tutorial: o tabuleiro trava e nenhuma tela abre.");
        }

        /// <summary>Desistir durante a animação de uma jogada não pode ser engolido.</summary>
        [UnityTest]
        public IEnumerator Clicar_FuncionaMesmoLogoAposUmaJogada()
        {
            while (_screen.Engine.CurrentTurn != Owner.Player) yield return null;

            _screen.Engine.TryPlaceCard(Owner.Player, 0, 1, 1);
            _surrender.onClick.Invoke();

            // Tempo de sobra para a fila de animação terminar e a tela de resultado abrir.
            yield return new WaitForSeconds(2.5f);

            Assert.AreEqual(DuelPhase.Finished, _screen.Engine.Phase);
            var painel = _screen.ResultPanel.GetComponent<CanvasGroup>();
            Assert.IsTrue(painel.blocksRaycasts,
                "Desistir logo após uma jogada deveria abrir a tela pós-duelo mesmo assim.");
        }
    }
}

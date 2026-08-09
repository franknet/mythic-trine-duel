using System.Collections;
using MythicTrineDuel.Managers;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MythicTrineDuel.Tests
{
    /// <summary>
    /// Testes de fluxo de cena. Existem porque um bug real passou por todos os testes EditMode:
    /// o bootstrap criado automaticamente vencia a disputa do singleton contra o da cena Boot,
    /// e o jogo travava na tela de carregamento. Nada disso aparece sem entrar em play mode.
    /// </summary>
    public class SceneFlowTests
    {
        private const int MaxFramesToLeaveBoot = 240; // ~4s a 60fps, folga suficiente no CI

        [UnityTest]
        public IEnumerator BootNaoTravaNaTelaDeCarregamento()
        {
            SceneManager.LoadScene(SceneNames.Boot);
            yield return null;

            Assert.AreEqual(SceneNames.Boot, SceneManager.GetActiveScene().name,
                "A cena Boot deveria ter carregado.");

            for (int frame = 0; frame < MaxFramesToLeaveBoot; frame++)
            {
                if (SceneManager.GetActiveScene().name != SceneNames.Boot) yield break;
                yield return null;
            }

            Assert.Fail($"O jogo continuou na cena Boot após {MaxFramesToLeaveBoot} frames. " +
                        "Provavelmente ninguém navegou para a primeira tela.");
        }

        [UnityTest]
        public IEnumerator BootstrapCriaOsManagersPersistentes()
        {
            SceneManager.LoadScene(SceneNames.Boot);
            yield return null;

            Assert.IsNotNull(PlayerDataManager.Instance, "PlayerDataManager não foi criado.");
            Assert.IsNotNull(ShopManager.Instance, "ShopManager não foi criado.");
            Assert.IsNotNull(ArcadeProgressManager.Instance, "ArcadeProgressManager não foi criado.");
            Assert.IsNotNull(PlayerDataManager.Instance.Data, "O save não foi carregado.");
        }

        [UnityTest]
        public IEnumerator ManagersSobrevivemATrocaDeCena()
        {
            SceneManager.LoadScene(SceneNames.Boot);
            yield return null;

            var player = PlayerDataManager.Instance;
            Assert.IsNotNull(player);

            SceneManager.LoadScene(SceneNames.MainMenu);
            yield return null;

            Assert.AreSame(player, PlayerDataManager.Instance,
                "O PlayerDataManager deveria ser o mesmo após trocar de cena.");
        }

        /// <summary>Todo jogador novo precisa nascer com um deck jogável (GDD §4).</summary>
        [UnityTest]
        public IEnumerator JogadorTemDeckAtivoJogavel()
        {
            SceneManager.LoadScene(SceneNames.Boot);
            yield return null;

            var deck = PlayerDataManager.Instance.GetActiveDeckCards();

            Assert.IsNotNull(deck, "O jogador deveria começar com um deck ativo completo.");
            Assert.AreEqual(Data.DeckSlot.DeckSize, deck.Count);
        }
    }
}

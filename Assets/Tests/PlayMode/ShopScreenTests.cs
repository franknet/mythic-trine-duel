using System.Collections;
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
    /// Comportamento da loja na cena: as cartas mostram arte e atributos mesmo sem terem sido
    /// adquiridas (apenas mais escuras), e tocar numa carta abre a visualização em tela cheia.
    /// </summary>
    public class ShopScreenTests
    {
        private CardDetailPanel _detail;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            GameBootstrap.EnsureBootstrapped();
            yield return null;

            SceneManager.LoadScene(SceneNames.Shop);
            yield return null;
            yield return null; // Start() monta o catálogo

            _detail = Object.FindFirstObjectByType<CardDetailPanel>(FindObjectsInactive.Include);
            Assert.IsNotNull(_detail, "A cena Loja deveria ter um CardDetailPanel.");
        }

        private static ShopCardEntry FindEntry(bool owned)
        {
            var entries = Object.FindObjectsByType<ShopCardEntry>(FindObjectsSortMode.None);
            var shop = ShopManager.Instance;

            foreach (var entry in entries)
            {
                if (entry.Card != null && shop.IsOwned(entry.Card) == owned) return entry;
            }
            return null;
        }

        [UnityTest]
        public IEnumerator CatalogoMostraCartasNormaisERaras()
        {
            var entries = Object.FindObjectsByType<ShopCardEntry>(FindObjectsSortMode.None);

            Assert.Greater(entries.Length, 0, "A loja deveria listar cartas.");
            foreach (var entry in entries)
            {
                Assert.IsNotNull(entry.Card);
                Assert.IsTrue(entry.Card.rarity == Rarity.Normal || entry.Card.rarity == Rarity.Rare,
                    $"{entry.Card.cardId} não deveria estar à venda (GDD §8).");
            }
            yield break;
        }

        /// <summary>
        /// O ponto da mudança: a carta não adquirida continua legível. Antes o nome virava
        /// "???" e os quatro valores viravam "?".
        /// </summary>
        [UnityTest]
        public IEnumerator CartaNaoAdquirida_MostraNomeEAtributos()
        {
            var entry = FindEntry(owned: false);
            Assert.IsNotNull(entry, "Precisa haver ao menos uma carta ainda não adquirida.");

            var view = entry.GetComponentInChildren<CardView>(true);
            var nameLabel = view.transform.Find("Name").GetComponent<TMPro.TMP_Text>();
            var northLabel = view.transform.Find("North/Value").GetComponent<TMPro.TMP_Text>();

            Assert.AreEqual(entry.Card.cardName, nameLabel.text, "O nome deveria estar visível.");
            Assert.AreEqual(CardData.FormatSideValue(entry.Card.north), northLabel.text,
                "O valor Norte deveria estar visível.");
            yield break;
        }

        [UnityTest]
        public IEnumerator TocarNaCarta_AbreATelaCheia()
        {
            var entry = FindEntry(owned: false) ?? FindEntry(owned: true);
            Assert.IsNotNull(entry);

            var view = entry.GetComponentInChildren<CardView>(true);
            var canvasGroup = _detail.GetComponent<CanvasGroup>();

            Assert.IsFalse(canvasGroup.blocksRaycasts, "O painel deveria começar fechado.");

            view.OnClicked?.Invoke(view);
            yield return null;

            Assert.IsTrue(canvasGroup.blocksRaycasts, "Tocar na carta deveria abrir a tela cheia.");

            var big = _detail.GetComponentInChildren<CardView>(true);
            Assert.AreEqual(entry.Card, big.Card, "A tela cheia deveria mostrar a carta tocada.");
        }

        [UnityTest]
        public IEnumerator FecharATelaCheia_VoltaParaOCatalogo()
        {
            var entry = FindEntry(owned: false) ?? FindEntry(owned: true);
            var view = entry.GetComponentInChildren<CardView>(true);
            var canvasGroup = _detail.GetComponent<CanvasGroup>();

            view.OnClicked?.Invoke(view);
            yield return null;
            Assert.IsTrue(canvasGroup.blocksRaycasts);

            _detail.Hide();
            yield return null;

            Assert.IsFalse(canvasGroup.blocksRaycasts, "Fechar deveria liberar o toque no catálogo.");
            Assert.AreEqual(0f, canvasGroup.alpha, 0.01f);
        }
    }
}

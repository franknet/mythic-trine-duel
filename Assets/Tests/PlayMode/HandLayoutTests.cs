using System.Collections;
using MythicTrineDuel.Core;
using MythicTrineDuel.Data;
using MythicTrineDuel.Managers;
using MythicTrineDuel.UI;
using MythicTrineDuel.Utils;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace MythicTrineDuel.Tests
{
    /// <summary>
    /// A mão precisa caber inteira na tela em qualquer aparelho. Com o CanvasScaler em
    /// match 0.5, a largura útil do canvas encolhe conforme a tela fica mais alta — 1080
    /// unidades na referência 16:9, ~966 num 20:9, ~943 num 21:9 — enquanto as 5 cartas
    /// somam 1040. Os testes estreitam a fileira de propósito para simular esses aparelhos.
    /// </summary>
    public class HandLayoutTests
    {
        /// <summary>Largura útil aproximada de um aparelho 21:9, o caso mais apertado.</summary>
        private const float NarrowWidth = 919f;

        private DuelScreen _screen;
        private RectTransform _playerHand;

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
            yield return null; // deixa o layout assentar

            _screen = Object.FindFirstObjectByType<DuelScreen>();
            _playerHand = GameObject.Find("PlayerHand").GetComponent<RectTransform>();
            Assert.IsNotNull(_playerHand, "A cena Duel deveria ter a fileira PlayerHand.");
        }

        [TearDown]
        public void TearDown() => DuelSetupHolder.Clear();

        /// <summary>Fixa a largura da fileira para simular um aparelho estreito.</summary>
        private static IEnumerator ForceWidth(RectTransform row, float width)
        {
            row.anchorMin = new Vector2(0.5f, row.anchorMin.y);
            row.anchorMax = new Vector2(0.5f, row.anchorMax.y);
            row.sizeDelta = new Vector2(width, row.sizeDelta.y);

            LayoutRebuilder.ForceRebuildLayoutImmediate(row);
            row.GetComponent<CardRowFitter>().Refit();
            yield return null;
        }

        /// <summary>Largura ocupada pelas cartas, já com a escala da fileira aplicada.</summary>
        private static float OccupiedWidth(RectTransform row)
        {
            float min = float.MaxValue;
            float max = float.MinValue;
            var corners = new Vector3[4];

            for (int i = 0; i < row.childCount; i++)
            {
                var child = (RectTransform)row.GetChild(i);
                child.GetWorldCorners(corners);
                min = Mathf.Min(min, corners[0].x);
                max = Mathf.Max(max, corners[2].x);
            }

            return row.childCount == 0 ? 0f : max - min;
        }

        private static float RowWidth(RectTransform row)
        {
            var corners = new Vector3[4];
            row.GetWorldCorners(corners);
            return corners[2].x - corners[0].x;
        }

        [UnityTest]
        public IEnumerator MaoTemCincoCartas()
        {
            Assert.AreEqual(DeckSlot.DeckSize, _playerHand.childCount,
                "A mão deveria começar com 5 cartas.");
            yield break;
        }

        /// <summary>
        /// O bug relatado: numa tela estreita a fileira transbordava e a carta da ponta
        /// ficava cortada. Sem o fitter, as 5 cartas ocupam 1040 contra 919 disponíveis.
        /// </summary>
        [UnityTest]
        public IEnumerator EmTelaEstreita_TodasAsCartasCabemNaFileira()
        {
            yield return ForceWidth(_playerHand, NarrowWidth);

            float ocupado = OccupiedWidth(_playerHand);
            float disponivel = RowWidth(_playerHand);

            Assert.LessOrEqual(ocupado, disponivel + 0.5f,
                $"A mão ocupa {ocupado:F0} unidades numa fileira de {disponivel:F0} — " +
                "as cartas das pontas ficam fora da tela.");
        }

        [UnityTest]
        public IEnumerator EmTelaEstreita_NenhumaCartaUltrapassaAsBordas()
        {
            yield return ForceWidth(_playerHand, NarrowWidth);

            var rowCorners = new Vector3[4];
            _playerHand.GetWorldCorners(rowCorners);
            float esquerda = rowCorners[0].x;
            float direita = rowCorners[2].x;

            var corners = new Vector3[4];
            for (int i = 0; i < _playerHand.childCount; i++)
            {
                var card = (RectTransform)_playerHand.GetChild(i);
                card.GetWorldCorners(corners);

                Assert.GreaterOrEqual(corners[0].x, esquerda - 0.5f,
                    $"A carta {i} passa da borda esquerda.");
                Assert.LessOrEqual(corners[2].x, direita + 0.5f,
                    $"A carta {i} (última: {i == _playerHand.childCount - 1}) passa da borda direita.");
            }
        }

        /// <summary>Numa tela larga a mão não deve crescer além do tamanho de projeto.</summary>
        [UnityTest]
        public IEnumerator EmTelaLarga_AsCartasNaoEsticam()
        {
            yield return ForceWidth(_playerHand, 2000f);

            Assert.LessOrEqual(_playerHand.localScale.x, 1.001f,
                "A fileira não deveria crescer além da escala 1.");
        }

        /// <summary>A mão do oponente e a fileira do deck usam o mesmo fitter.</summary>
        [UnityTest]
        public IEnumerator MaoDoOponente_TambemCabeEmTelaEstreita()
        {
            var opponentHand = GameObject.Find("OpponentHand").GetComponent<RectTransform>();
            yield return ForceWidth(opponentHand, NarrowWidth);

            Assert.LessOrEqual(OccupiedWidth(opponentHand), RowWidth(opponentHand) + 0.5f,
                "A mão do oponente transbordou.");
        }
    }
}

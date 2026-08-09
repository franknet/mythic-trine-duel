using System.Collections;
using MythicTrineDuel.Managers;
using MythicTrineDuel.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MythicTrineDuel.Tests
{
    /// <summary>
    /// Os dois gestos da tela de Deck: toque curto monta o deck, toque longo abre a carta em
    /// tela cheia. O ponto delicado é não disparar os dois no mesmo gesto.
    /// </summary>
    public class DeckScreenTests
    {
        /// <summary>Folga sobre o limiar de 0,45s do CardView.</summary>
        private const float LongPressHold = 0.7f;

        private CardDetailPanel _detail;
        private CanvasGroup _detailGroup;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            GameBootstrap.EnsureBootstrapped();
            yield return null;

            SceneManager.LoadScene(SceneNames.Deck);
            yield return null;
            yield return null; // Start() monta coleção e deck

            _detail = Object.FindFirstObjectByType<CardDetailPanel>(FindObjectsInactive.Include);
            Assert.IsNotNull(_detail, "A cena Deck deveria ter um CardDetailPanel.");
            _detailGroup = _detail.GetComponent<CanvasGroup>();
        }

        /// <summary>Uma carta da coleção (a lista com scroll), não a fileira do deck.</summary>
        private static CardView FindCollectionCard()
        {
            var container = GameObject.Find("Collection");
            Assert.IsNotNull(container, "A cena deveria ter a lista Collection.");

            var card = container.GetComponentInChildren<CardView>(true);
            Assert.IsNotNull(card, "O jogador deveria ter ao menos uma carta na coleção.");
            return card;
        }

        private static CardView FindCollectionCard(Data.CardData wanted)
        {
            foreach (var view in GameObject.Find("Collection").GetComponentsInChildren<CardView>(true))
            {
                if (view.Card == wanted) return view;
            }

            Assert.Fail($"A carta {wanted.cardId} deveria estar na coleção.");
            return null;
        }

        private static int DeckCount() =>
            GameObject.Find("DeckRow").GetComponentsInChildren<CardView>(true).Length;

        /// <summary>
        /// O deck inicial já vem com as 5 cartas, e um deck cheio recusa novas adições. Sem
        /// abrir espaço antes, qualquer teste de "adicionar" passaria sem provar nada.
        /// </summary>
        private static Data.CardData MakeRoomInDeck()
        {
            var deckCard = GameObject.Find("DeckRow").GetComponentInChildren<CardView>(true);
            Assert.IsNotNull(deckCard, "O deck deveria começar montado.");

            var removed = deckCard.Card;
            ShortTap(deckCard);
            return removed;
        }

        private static PointerEventData NewPointer() =>
            new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };

        /// <summary>Reproduz um toque longo: pressiona, segura, solta e clica.</summary>
        private IEnumerator LongPress(CardView card)
        {
            var pointer = NewPointer();
            card.OnPointerDown(pointer);
            yield return new WaitForSecondsRealtime(LongPressHold);
            card.OnPointerUp(pointer);
            card.OnPointerClick(pointer);
        }

        private static void ShortTap(CardView card)
        {
            var pointer = NewPointer();
            card.OnPointerDown(pointer);
            card.OnPointerUp(pointer);
            card.OnPointerClick(pointer);
        }

        [UnityTest]
        public IEnumerator ToqueLongo_AbreACartaEmTelaCheia()
        {
            var card = FindCollectionCard();
            var cardData = card.Card;

            Assert.IsFalse(_detailGroup.blocksRaycasts, "O painel deveria começar fechado.");

            yield return LongPress(card);

            Assert.IsTrue(_detailGroup.blocksRaycasts, "Segurar a carta deveria abrir a tela cheia.");

            var big = _detail.GetComponentInChildren<CardView>(true);
            Assert.AreEqual(cardData, big.Card, "A tela cheia deveria mostrar a carta segurada.");
        }

        /// <summary>
        /// A armadilha do gesto: sem engolir o clique que vem depois do toque longo, segurar
        /// uma carta abriria o detalhe e ainda a adicionaria ao deck.
        /// </summary>
        [UnityTest]
        public IEnumerator ToqueLongo_NaoAdicionaACartaAoDeck()
        {
            // Espaço aberto de propósito: com o deck cheio a adição seria recusada de qualquer
            // jeito e o teste passaria mesmo sem o clique ser engolido.
            var livre = MakeRoomInDeck();
            yield return null;

            int antes = DeckCount();
            yield return LongPress(FindCollectionCard(livre));

            Assert.AreEqual(antes, DeckCount(), "O toque longo não pode mexer no deck.");
            Assert.IsTrue(_detailGroup.blocksRaycasts, "O toque longo deveria ter aberto a tela cheia.");
        }

        [UnityTest]
        public IEnumerator ToqueCurto_RemoveEDevolveACartaAoDeck()
        {
            int original = DeckCount();
            Assert.Greater(original, 0, "O deck deveria começar montado.");

            var removida = MakeRoomInDeck();
            yield return null;
            Assert.AreEqual(original - 1, DeckCount(), "Toque curto no deck deveria remover a carta.");

            ShortTap(FindCollectionCard(removida));
            yield return null;

            Assert.AreEqual(original, DeckCount(), "Toque curto na coleção deveria devolver a carta.");
            Assert.IsFalse(_detailGroup.blocksRaycasts, "O toque curto não pode abrir a tela cheia.");
        }

        [UnityTest]
        public IEnumerator RolarALista_NaoViraToqueLongo()
        {
            var card = FindCollectionCard();
            var pointer = NewPointer();

            card.OnPointerDown(pointer);

            // O ScrollRect assume o arrasto: o EventSystem marca o mesmo evento como "dragging".
            pointer.dragging = true;
            yield return new WaitForSecondsRealtime(LongPressHold);

            card.OnPointerUp(pointer);

            Assert.IsFalse(_detailGroup.blocksRaycasts,
                "Rolar a lista segurando o dedo não pode abrir a tela cheia.");
        }
    }
}

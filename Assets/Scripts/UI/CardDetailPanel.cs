using System.Collections;
using MythicTrineDuel.Data;
using MythicTrineDuel.Localization;
using MythicTrineDuel.Utils;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MythicTrineDuel.UI
{
    /// <summary>
    /// Visualização de uma carta em tela cheia. Nas grades da loja e da coleção a carta é
    /// pequena demais para ler os quatro valores com calma — aqui ela aparece grande.
    ///
    /// A linha de situação é opcional e vem pronta de quem chama: posse e preço são assunto
    /// da Loja, não desta view.
    /// </summary>
    public class CardDetailPanel : MonoBehaviour
    {
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private CardView cardView;
        [SerializeField] private TMP_Text nameLabel;
        [SerializeField] private TMP_Text subtitleLabel;
        [SerializeField] private TMP_Text statusLabel;
        [SerializeField] private Button closeButton;
        [SerializeField] private Button backdropButton;

        private void Awake()
        {
            if (closeButton != null) closeButton.onClick.AddListener(Hide);
            // Tocar fora da carta também fecha — é o gesto que a maioria tenta primeiro.
            if (backdropButton != null) backdropButton.onClick.AddListener(Hide);

            Hide();
        }

        /// <summary>Abre sem linha de situação — usado na coleção, onde tudo já é do jogador.</summary>
        public void Show(CardData card) => Show(card, null, default);

        public void Show(CardData card, string status, Color statusColor)
        {
            if (card == null) return;

            gameObject.SetActive(true);

            if (cardView != null)
            {
                cardView.Bind(card);
                // Em tela cheia a carta aparece sempre no tom normal: quem está aqui já
                // escolheu olhar esta carta, escurecer só atrapalharia a leitura.
                cardView.SetDimmed(false);
                cardView.OnClicked = null;
            }

            if (nameLabel != null) nameLabel.text = card.cardName;
            if (subtitleLabel != null)
                subtitleLabel.text = $"{Loc.Mythology(card.mythology)} · {Loc.Rarity(card.rarity)}";

            if (statusLabel != null)
            {
                bool hasStatus = !string.IsNullOrEmpty(status);
                statusLabel.gameObject.SetActive(hasStatus);

                if (hasStatus)
                {
                    statusLabel.text = status;
                    statusLabel.color = statusColor;
                }
            }

            if (canvasGroup != null)
            {
                canvasGroup.blocksRaycasts = true;
                canvasGroup.interactable = true;

                StopAllCoroutines();
                StartCoroutine(AnimateIn());
            }
        }

        private IEnumerator AnimateIn()
        {
            if (cardView != null) StartCoroutine(UIAnim.Pop(cardView.transform, 0.22f, 1.06f));
            yield return UIAnim.FadeCanvas(canvasGroup, 0f, 1f, 0.15f);
        }

        public void Hide()
        {
            StopAllCoroutines();

            if (canvasGroup == null)
            {
                gameObject.SetActive(false);
                return;
            }

            canvasGroup.alpha = 0f;
            canvasGroup.blocksRaycasts = false;
            canvasGroup.interactable = false;
        }

#if UNITY_EDITOR
        public void EditorWire(CanvasGroup group, CardView card, TMP_Text name, TMP_Text subtitle,
            TMP_Text status, Button close, Button backdrop)
        {
            canvasGroup = group;
            cardView = card;
            nameLabel = name;
            subtitleLabel = subtitle;
            statusLabel = status;
            closeButton = close;
            backdropButton = backdrop;
        }
#endif
    }
}

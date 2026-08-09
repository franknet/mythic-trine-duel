using MythicTrineDuel.Data;
using MythicTrineDuel.Localization;
using MythicTrineDuel.Managers;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MythicTrineDuel.UI
{
    /// <summary>Item da loja: carta (ou silhueta) + preço + botão de compra.</summary>
    public class ShopCardEntry : MonoBehaviour
    {
        [SerializeField] private CardView cardView;
        [SerializeField] private TMP_Text priceLabel;
        [SerializeField] private Button buyButton;
        [SerializeField] private TMP_Text buyLabel;

        private CardData _card;
        private System.Action<CardData> _onBuy;
        private System.Action<CardData> _onPreview;

        public CardData Card => _card;

        private void Awake()
        {
            if (buyButton != null) buyButton.onClick.AddListener(() => _onBuy?.Invoke(_card));
        }

        public void Bind(CardData card, System.Action<CardData> onBuy, System.Action<CardData> onPreview)
        {
            _card = card;
            _onBuy = onBuy;
            _onPreview = onPreview;

            // Tocar na carta abre a visualização em tela cheia; o botão de compra fica à parte.
            if (cardView != null) cardView.OnClicked = _ => _onPreview?.Invoke(_card);

            Refresh();
        }

        public void Refresh()
        {
            if (_card == null) return;

            var shop = ShopManager.Instance;
            bool owned = shop != null && shop.IsOwned(_card);

            // Arte e atributos ficam sempre visíveis; a carta não adquirida apenas aparece
            // mais escura, para o jogador poder avaliar o que vale a pena comprar.
            if (cardView != null)
            {
                cardView.Bind(_card);
                cardView.SetDimmed(!owned);
            }

            int price = shop != null ? shop.GetPrice(_card) : 0;
            if (priceLabel != null) priceLabel.text = owned ? "—" : price.ToString();

            if (buyLabel != null) buyLabel.text = Loc.T(owned ? "shop.owned" : "shop.buy");

            if (buyButton != null)
            {
                var colors = buyButton.colors;
                colors.disabledColor = owned ? CardVisualPalette.Positive : CardVisualPalette.PanelLight;
                buyButton.colors = colors;
            }

            RefreshAffordability();
        }

        /// <summary>
        /// Reavalia só o que muda quando o saldo do jogador muda. Uma compra afeta o preço
        /// relativo de todas as cartas, mas redesenhar o catálogo inteiro por causa disso
        /// suja o canvas sem necessidade.
        /// </summary>
        public void RefreshAffordability()
        {
            if (buyButton == null || _card == null) return;

            var shop = ShopManager.Instance;
            buyButton.interactable = shop != null && !shop.IsOwned(_card) && shop.CanAfford(_card);
        }

#if UNITY_EDITOR
        public void EditorWire(CardView view, TMP_Text price, Button buy, TMP_Text buyText)
        {
            cardView = view;
            priceLabel = price;
            buyButton = buy;
            buyLabel = buyText;
        }
#endif
    }
}

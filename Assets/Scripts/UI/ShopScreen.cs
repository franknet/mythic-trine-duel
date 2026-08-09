using System.Collections.Generic;
using MythicTrineDuel.Data;
using MythicTrineDuel.Localization;
using MythicTrineDuel.Managers;
using MythicTrineDuel.Utils;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MythicTrineDuel.UI
{
    /// <summary>Loja de compra direta. Lista Normais e Raras; Épicas e Únicas nunca aparecem aqui.</summary>
    public class ShopScreen : MonoBehaviour
    {
        [SerializeField] private RectTransform catalogContainer;
        [SerializeField] private ShopCardEntry entryPrefab;
        [SerializeField] private TMP_Text messageLabel;
        [SerializeField] private Button backButton;
        [SerializeField] private CardDetailPanel detailPanel;

        private readonly List<ShopCardEntry> _entries = new List<ShopCardEntry>();

        private void Awake()
        {
            if (backButton != null) backButton.onClick.AddListener(SceneRouter.GoMainMenu);
        }

        private void Start()
        {
            BuildCatalog();
            messageLabel.SetLocalized("shop.hint", CardVisualPalette.TextMuted);
        }

        private void BuildCatalog()
        {
            var shop = ShopManager.Instance;
            if (shop == null || catalogContainer == null || entryPrefab == null) return;

            ViewList.Rebuild(_entries, entryPrefab, catalogContainer, shop.GetCatalog(),
                (entry, card) => entry.Bind(card, OnBuyClicked, OnCardPreviewRequested));
        }

        private void OnCardPreviewRequested(CardData card)
        {
            var shop = ShopManager.Instance;
            if (detailPanel == null || card == null || shop == null) return;

            if (shop.IsOwned(card))
            {
                detailPanel.Show(card, Loc.T("shop.owned"), CardVisualPalette.Positive);
                return;
            }

            detailPanel.Show(card, $"{Loc.T("shop.notowned")} · {shop.GetPrice(card)}",
                CardVisualPalette.Accent);
        }

        private void OnBuyClicked(CardData card)
        {
            var shop = ShopManager.Instance;
            if (shop == null || card == null) return;

            var result = shop.PurchaseCard(card);
            switch (result)
            {
                case PurchaseResult.Success:
                    messageLabel.SetMessage(Loc.T("shop.purchased", card.cardName), CardVisualPalette.Positive);
                    break;
                case PurchaseResult.NotEnoughCoins:
                    messageLabel.SetLocalized("shop.nocoins", CardVisualPalette.Danger);
                    break;
                default:
                    return;
            }

            // A carta comprada muda de silhueta para revelada; nas outras só o saldo mudou,
            // então basta reavaliar se ainda dá para comprar — sem redesenhar o catálogo inteiro.
            for (int i = 0; i < _entries.Count; i++)
            {
                if (_entries[i].Card == card) _entries[i].Refresh();
                else _entries[i].RefreshAffordability();
            }
        }

#if UNITY_EDITOR
        public void EditorWire(RectTransform container, ShopCardEntry prefab, TMP_Text message,
            Button back, CardDetailPanel detail)
        {
            catalogContainer = container;
            entryPrefab = prefab;
            messageLabel = message;
            backButton = back;
            detailPanel = detail;
        }
#endif
    }
}

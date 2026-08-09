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
    /// <summary>
    /// Montagem de deck (GDD §4): 3 slots salvos, 5 cartas cada, sem repetição.
    /// A edição acontece num rascunho local; nada é gravado até tocar em "Salvar deck".
    /// </summary>
    public class DeckScreen : MonoBehaviour
    {
        [SerializeField] private RectTransform collectionContainer;
        [SerializeField] private RectTransform deckContainer;
        [SerializeField] private CardView cardViewPrefab;

        [Header("Slots")]
        [SerializeField] private Button[] slotButtons = new Button[PlayerData.MaxDeckSlots];
        [SerializeField] private TMP_Text[] slotLabels = new TMP_Text[PlayerData.MaxDeckSlots];

        [Header("Ações")]
        [SerializeField] private Button saveButton;
        [SerializeField] private Button setActiveButton;
        [SerializeField] private Button backButton;
        [SerializeField] private TMP_Text countLabel;
        [SerializeField] private TMP_Text messageLabel;
        [SerializeField] private TMP_Text activeDeckLabel;
        [SerializeField] private CardDetailPanel detailPanel;

        private readonly List<string> _draft = new List<string>();
        private readonly List<CardView> _collectionViews = new List<CardView>();
        private readonly List<CardView> _deckViews = new List<CardView>();

        private int _currentSlot;

        private void Awake()
        {
            if (backButton != null) backButton.onClick.AddListener(SceneRouter.GoMainMenu);
            if (saveButton != null) saveButton.onClick.AddListener(OnSaveClicked);
            if (setActiveButton != null) setActiveButton.onClick.AddListener(OnSetActiveClicked);

            for (int i = 0; i < slotButtons.Length; i++)
            {
                int index = i;
                if (slotButtons[i] != null) slotButtons[i].onClick.AddListener(() => SelectSlot(index));
            }
        }

        private void Start()
        {
            var player = PlayerDataManager.Instance;
            SelectSlot(player != null ? player.Data.activeDeckIndex : 0);
            BuildCollection();
        }

        private void SelectSlot(int slotIndex)
        {
            _currentSlot = Mathf.Clamp(slotIndex, 0, PlayerData.MaxDeckSlots - 1);

            var player = PlayerDataManager.Instance;
            _draft.Clear();

            if (player != null && _currentSlot < player.Data.savedDecks.Count)
                _draft.AddRange(player.Data.savedDecks[_currentSlot].cardIds);

            RefreshSlotLabels();
            RefreshDeck();
            messageLabel.SetLocalized("deck.hint", CardVisualPalette.TextMuted);
        }

        private void RefreshSlotLabels()
        {
            var player = PlayerDataManager.Instance;

            for (int i = 0; i < slotLabels.Length; i++)
            {
                if (slotLabels[i] == null) continue;

                string name = Loc.T("deck.slot", i + 1);
                if (player != null && i < player.Data.savedDecks.Count &&
                    !string.IsNullOrEmpty(player.Data.savedDecks[i].deckName))
                {
                    name = player.Data.savedDecks[i].deckName;
                }

                slotLabels[i].text = name;
                slotLabels[i].color = i == _currentSlot
                    ? CardVisualPalette.Accent
                    : CardVisualPalette.TextMuted;
            }

            if (activeDeckLabel != null && player != null)
                activeDeckLabel.text = $"{Loc.T("deck.active")}: {Loc.T("deck.slot", player.Data.activeDeckIndex + 1)}";
        }

        // ------------------------------------------------------------------ listas

        private void BuildCollection()
        {
            var player = PlayerDataManager.Instance;
            if (player == null || collectionContainer == null || cardViewPrefab == null) return;

            var owned = player.GetOwnedCards();
            owned.Sort((a, b) =>
            {
                int byRarity = b.rarity.CompareTo(a.rarity);
                if (byRarity != 0) return byRarity;
                return string.CompareOrdinal(a.cardName, b.cardName);
            });

            ViewList.Rebuild(_collectionViews, cardViewPrefab, collectionContainer, owned, (view, card) =>
            {
                view.Bind(card);
                view.OnClicked = OnCollectionCardClicked;
                view.OnLongPressed = OnCardPreviewRequested;
            });

            RefreshCollectionState();
        }

        private void RefreshCollectionState()
        {
            for (int i = 0; i < _collectionViews.Count; i++)
            {
                var view = _collectionViews[i];
                if (view == null || view.Card == null) continue;

                bool inDeck = _draft.Contains(view.Card.cardId);
                view.SetInteractable(!inDeck);
                view.SetSelected(inDeck);
            }
        }

        private void RefreshDeck()
        {
            if (deckContainer == null || cardViewPrefab == null) return;

            var config = GameConfig.Instance;
            var database = config != null ? config.cardDatabase : null;
            var draftCards = database != null ? database.Resolve(_draft) : new List<CardData>();

            ViewList.Rebuild(_deckViews, cardViewPrefab, deckContainer, draftCards, (view, card) =>
            {
                view.Bind(card);
                view.OnClicked = OnDeckCardClicked;
                view.OnLongPressed = OnCardPreviewRequested;
            });

            if (countLabel != null) countLabel.text = Loc.T("deck.count", _draft.Count);
            if (saveButton != null) saveButton.interactable = _draft.Count == DeckSlot.DeckSize;

            RefreshCollectionState();
        }

        // ------------------------------------------------------------------ edição

        /// <summary>
        /// Toque longo abre a carta em tela cheia. O toque curto já tem dono aqui — adiciona
        /// ou remove do deck — então inspecionar precisava de outro gesto.
        /// </summary>
        private void OnCardPreviewRequested(CardView view)
        {
            if (detailPanel != null && view != null && view.Card != null) detailPanel.Show(view.Card);
        }

        private void OnCollectionCardClicked(CardView view)
        {
            if (view == null || view.Card == null) return;

            if (_draft.Count >= DeckSlot.DeckSize)
            {
                messageLabel.SetLocalized("deck.error.size", CardVisualPalette.Danger);
                return;
            }

            if (_draft.Contains(view.Card.cardId))
            {
                messageLabel.SetLocalized("deck.error.duplicate", CardVisualPalette.Danger);
                return;
            }

            _draft.Add(view.Card.cardId);
            RefreshDeck();
        }

        private void OnDeckCardClicked(CardView view)
        {
            if (view == null || view.Card == null) return;

            _draft.Remove(view.Card.cardId);
            RefreshDeck();
        }

        private void OnSaveClicked()
        {
            var player = PlayerDataManager.Instance;
            if (player == null) return;

            string deckName = Loc.T("deck.slot", _currentSlot + 1);
            if (!player.SaveDeck(_currentSlot, deckName, _draft, out string errorKey))
            {
                messageLabel.SetLocalized(errorKey, CardVisualPalette.Danger);
                return;
            }

            messageLabel.SetLocalized("deck.saved", CardVisualPalette.Positive);
            RefreshSlotLabels();
        }

        private void OnSetActiveClicked()
        {
            var player = PlayerDataManager.Instance;
            if (player == null) return;

            // Só faz sentido ativar um deck já salvo e completo.
            if (_currentSlot >= player.Data.savedDecks.Count || !player.Data.savedDecks[_currentSlot].IsComplete)
            {
                messageLabel.SetLocalized("deck.error.size", CardVisualPalette.Danger);
                return;
            }

            player.SetActiveDeck(_currentSlot);
            RefreshSlotLabels();
            messageLabel.SetLocalized("deck.active", CardVisualPalette.Positive);
        }

#if UNITY_EDITOR
        public void EditorWire(RectTransform collection, RectTransform deck, CardView prefab,
            Button[] slots, TMP_Text[] labels, Button save, Button setActive, Button back,
            TMP_Text count, TMP_Text message, TMP_Text activeLabel, CardDetailPanel detail)
        {
            detailPanel = detail;
            collectionContainer = collection;
            deckContainer = deck;
            cardViewPrefab = prefab;
            slotButtons = slots;
            slotLabels = labels;
            saveButton = save;
            setActiveButton = setActive;
            backButton = back;
            countLabel = count;
            messageLabel = message;
            activeDeckLabel = activeLabel;
        }
#endif
    }
}

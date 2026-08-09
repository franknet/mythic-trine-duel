using System.Collections;
using MythicTrineDuel.Data;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MythicTrineDuel.UI
{
    /// <summary>
    /// Visual de uma carta. Usado na mão, no tabuleiro, na coleção e na loja — todas as telas
    /// mostram carta do mesmo jeito, então há um prefab só, com modos de exibição.
    /// </summary>
    public class CardView : MonoBehaviour,
        IPointerClickHandler, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        /// <summary>Tempo de pressão para valer como toque longo.</summary>
        private const float LongPressSeconds = 0.45f;

        [Header("Referências")]
        [SerializeField] private Image frame;
        [SerializeField] private Image artwork;
        [SerializeField] private Image ownerTint;
        [SerializeField] private Image selectionOutline;
        [SerializeField] private TMP_Text nameLabel;
        [SerializeField] private TMP_Text northLabel;
        [SerializeField] private TMP_Text southLabel;
        [SerializeField] private TMP_Text eastLabel;
        [SerializeField] private TMP_Text westLabel;
        [SerializeField] private TMP_Text footerLabel;
        [SerializeField] private Image dimOverlay;
        [SerializeField] private CanvasGroup canvasGroup;

        public CardData Card { get; private set; }

        /// <summary>Callback de toque. Quem monta a lista decide o que acontece ao clicar.</summary>
        public System.Action<CardView> OnClicked;

        /// <summary>
        /// Callback de toque longo. Só é observado quando alguém o atribui — sem isso a carta
        /// nem começa a contar o tempo, então mãos e tabuleiro não pagam nada por isto existir.
        /// </summary>
        public System.Action<CardView> OnLongPressed;

        private Coroutine _pressWatch;
        private bool _longPressFired;

        public void Bind(CardData card, Owner owner = Owner.None) => Bind(card, owner, revealed: true);

        /// <summary>Modo silhueta da loja: raridade e mitologia visíveis, arte e valores ocultos (GDD §8).</summary>
        public void BindSilhouette(CardData card) => Bind(card, Owner.None, revealed: false);

        private void Bind(CardData card, Owner owner, bool revealed)
        {
            Card = card;

            if (card == null)
            {
                SetVisible(false);
                return;
            }

            SetVisible(true);

            if (frame != null) frame.color = CardVisualPalette.ForRarity(card.rarity);
            if (nameLabel != null)
                nameLabel.text = revealed ? card.cardName : Localization.Loc.T("shop.locked");

            if (artwork != null)
            {
                artwork.sprite = revealed ? card.artwork : null;
                artwork.color = revealed
                    ? (card.artwork != null ? Color.white : CardVisualPalette.ForMythology(card.mythology))
                    : new Color(0.10f, 0.10f, 0.14f, 0.95f);
                artwork.enabled = true;
            }

            SetSideLabels(card, revealed);

            if (footerLabel != null)
                footerLabel.text = $"{Localization.Loc.Mythology(card.mythology)} · {Localization.Loc.Rarity(card.rarity)}";

            SetOwner(owner);
            SetSelected(false);
            SetDimmed(false);
        }

        /// <summary>
        /// Escurece a carta sem esconder nada. Na loja é assim que uma carta ainda não
        /// adquirida se distingue das que o jogador já tem: arte e atributos continuam
        /// legíveis, só a tonalidade muda.
        /// </summary>
        public void SetDimmed(bool dimmed)
        {
            if (dimOverlay != null) dimOverlay.enabled = dimmed;
        }

        private void SetSideLabels(CardData card, bool revealed)
        {
            string n = revealed ? CardData.FormatSideValue(card.north) : "?";
            string s = revealed ? CardData.FormatSideValue(card.south) : "?";
            string e = revealed ? CardData.FormatSideValue(card.east) : "?";
            string w = revealed ? CardData.FormatSideValue(card.west) : "?";

            if (northLabel != null) northLabel.text = n;
            if (southLabel != null) southLabel.text = s;
            if (eastLabel != null) eastLabel.text = e;
            if (westLabel != null) westLabel.text = w;
        }

        public void SetOwner(Owner owner)
        {
            if (ownerTint == null) return;

            if (owner == Owner.None)
            {
                ownerTint.enabled = false;
                return;
            }

            ownerTint.enabled = true;
            var color = CardVisualPalette.ForOwner(owner);
            color.a = 0.35f;
            ownerTint.color = color;
        }

        public void SetSelected(bool selected)
        {
            if (selectionOutline != null) selectionOutline.enabled = selected;
        }

        public void SetInteractable(bool interactable)
        {
            if (canvasGroup == null) return;
            canvasGroup.alpha = interactable ? 1f : 0.45f;
            canvasGroup.blocksRaycasts = true;
        }

        public void SetVisible(bool visible)
        {
            if (canvasGroup != null)
            {
                canvasGroup.alpha = visible ? 1f : 0f;
                canvasGroup.blocksRaycasts = visible;
            }
            else
            {
                gameObject.SetActive(visible);
            }
        }

        // ------------------------------------------------------------------ toque

        public void OnPointerDown(PointerEventData eventData)
        {
            if (OnLongPressed == null) return;

            _longPressFired = false;
            StopPressWatch();
            _pressWatch = StartCoroutine(WatchForLongPress(eventData));
        }

        public void OnPointerUp(PointerEventData eventData) => StopPressWatch();

        public void OnPointerExit(PointerEventData eventData) => StopPressWatch();

        public void OnPointerClick(PointerEventData eventData)
        {
            // Depois de um toque longo o clique não pode disparar também a ação curta —
            // senão segurar uma carta da coleção abriria o detalhe e ainda a adicionaria ao deck.
            if (_longPressFired)
            {
                _longPressFired = false;
                return;
            }

            OnClicked?.Invoke(this);
        }

        private IEnumerator WatchForLongPress(PointerEventData eventData)
        {
            float elapsed = 0f;
            while (elapsed < LongPressSeconds)
            {
                // Rolar a lista não pode virar toque longo: o EventSystem marca este mesmo
                // evento como "dragging" assim que o ScrollRect assume o arrasto.
                if (eventData.dragging) yield break;

                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            _pressWatch = null;
            _longPressFired = true;
            OnLongPressed?.Invoke(this);
        }

        private void StopPressWatch()
        {
            if (_pressWatch == null) return;
            StopCoroutine(_pressWatch);
            _pressWatch = null;
        }

        private void OnDisable()
        {
            StopPressWatch();
            _longPressFired = false;
        }

#if UNITY_EDITOR
        /// <summary>Usado pelo builder de prefab para ligar as referências sem passar pelo Inspector.</summary>
        public void EditorWire(Image frame, Image artwork, Image ownerTint, Image selectionOutline,
            TMP_Text nameLabel, TMP_Text north, TMP_Text south, TMP_Text east, TMP_Text west,
            TMP_Text footer, Image dim, CanvasGroup group)
        {
            dimOverlay = dim;
            this.frame = frame;
            this.artwork = artwork;
            this.ownerTint = ownerTint;
            this.selectionOutline = selectionOutline;
            this.nameLabel = nameLabel;
            northLabel = north;
            southLabel = south;
            eastLabel = east;
            westLabel = west;
            footerLabel = footer;
            canvasGroup = group;
        }
#endif
    }
}

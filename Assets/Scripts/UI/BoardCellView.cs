using MythicTrineDuel.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MythicTrineDuel.UI
{
    /// <summary>
    /// Uma casa do tabuleiro. Recebe o toque e hospeda a <see cref="CardView"/> da carta jogada.
    /// </summary>
    public class BoardCellView : MonoBehaviour, IPointerClickHandler
    {
        [SerializeField] private Image background;
        [SerializeField] private Image highlight;
        [SerializeField] private RectTransform cardAnchor;

        public CellPos Pos { get; private set; }
        public CardView CurrentCard { get; private set; }

        public System.Action<BoardCellView> OnClicked;

        public RectTransform CardAnchor => cardAnchor != null ? cardAnchor : (RectTransform)transform;

        public void Initialize(int row, int col)
        {
            Pos = new CellPos(row, col);
            if (background != null) background.color = CardVisualPalette.EmptyCell;
            SetHighlighted(false);
        }

        public void AttachCard(CardView card)
        {
            CurrentCard = card;
            if (card == null) return;

            var rect = card.transform as RectTransform;
            rect.SetParent(CardAnchor, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.localScale = Vector3.one;
        }

        public void Clear()
        {
            if (CurrentCard != null) Destroy(CurrentCard.gameObject);
            CurrentCard = null;
        }

        /// <summary>Destaca casas jogáveis quando o jogador já escolheu uma carta da mão.</summary>
        public void SetHighlighted(bool highlighted)
        {
            if (highlight != null) highlight.enabled = highlighted;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            OnClicked?.Invoke(this);
        }

#if UNITY_EDITOR
        public void EditorWire(Image background, Image highlight, RectTransform cardAnchor)
        {
            this.background = background;
            this.highlight = highlight;
            this.cardAnchor = cardAnchor;
        }
#endif
    }
}

using MythicTrineDuel.Data;
using UnityEngine;

namespace MythicTrineDuel.UI
{
    /// <summary>
    /// Cores da identidade visual, num lugar só. As molduras seguem o GDD §5
    /// (Normal cinza/bronze, Rara prata/azul, Épica roxa, Única dourada).
    /// </summary>
    public static class CardVisualPalette
    {
        public static readonly Color Background = new Color(0.07f, 0.06f, 0.10f);
        public static readonly Color Panel = new Color(0.13f, 0.12f, 0.18f);
        public static readonly Color PanelLight = new Color(0.20f, 0.19f, 0.27f);
        public static readonly Color Accent = new Color(0.85f, 0.72f, 0.35f);
        public static readonly Color TextPrimary = new Color(0.95f, 0.94f, 0.90f);
        public static readonly Color TextMuted = new Color(0.62f, 0.60f, 0.68f);
        public static readonly Color Danger = new Color(0.80f, 0.30f, 0.32f);
        public static readonly Color Positive = new Color(0.36f, 0.72f, 0.45f);

        public static readonly Color PlayerTint = new Color(0.30f, 0.55f, 0.90f);
        public static readonly Color OpponentTint = new Color(0.85f, 0.35f, 0.35f);
        public static readonly Color EmptyCell = new Color(0.18f, 0.17f, 0.24f);
        public static readonly Color HighlightCell = new Color(0.95f, 0.85f, 0.45f);

        public static Color ForRarity(Rarity rarity)
        {
            switch (rarity)
            {
                case Rarity.Rare: return new Color(0.65f, 0.75f, 0.90f);
                case Rarity.Epic: return new Color(0.66f, 0.42f, 0.88f);
                case Rarity.Unique: return new Color(0.94f, 0.78f, 0.30f);
                default: return new Color(0.70f, 0.66f, 0.60f);
            }
        }

        public static Color ForMythology(Mythology mythology)
        {
            switch (mythology)
            {
                case Mythology.Norse: return new Color(0.42f, 0.62f, 0.78f);
                case Mythology.Egyptian: return new Color(0.83f, 0.68f, 0.35f);
                default: return new Color(0.72f, 0.52f, 0.42f);
            }
        }

        public static Color ForOwner(Owner owner)
        {
            switch (owner)
            {
                case Owner.Player: return PlayerTint;
                case Owner.Opponent: return OpponentTint;
                default: return EmptyCell;
            }
        }
    }
}

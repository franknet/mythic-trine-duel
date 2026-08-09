using UnityEngine;

namespace MythicTrineDuel.Data
{
    /// <summary>
    /// Dados de uma carta. Apenas dados — as regras de captura vivem em
    /// <see cref="Core.CaptureResolver"/>, conforme convenção do TDD.
    /// </summary>
    [CreateAssetMenu(fileName = "NewCard", menuName = "MythicTrineDuel/Card")]
    public class CardData : ScriptableObject
    {
        /// <summary>Valor máximo de um lado. 10 é exibido como "A", igual ao Triple Triad.</summary>
        public const int MaxSideValue = 10;
        public const int MinSideValue = 1;

        public string cardId;
        public string cardName;
        public Mythology mythology;
        public Rarity rarity;
        public Sprite artwork;

        [Header("Valores de borda (N, S, L, O)")]
        [Range(MinSideValue, MaxSideValue)] public int north = 1;
        [Range(MinSideValue, MaxSideValue)] public int south = 1;
        [Range(MinSideValue, MaxSideValue)] public int east = 1;
        [Range(MinSideValue, MaxSideValue)] public int west = 1;

        [Header("Reservado para expansão futura (não usado no MVP)")]
        public int summonCost;
        [TextArea] public string effectDescription;

        public int GetSide(Side side)
        {
            switch (side)
            {
                case Side.North: return north;
                case Side.South: return south;
                case Side.East: return east;
                default: return west;
            }
        }

        public int TotalPower => north + south + east + west;

        /// <summary>Rótulo do valor: 10 vira "A", como no Triple Triad.</summary>
        public static string FormatSideValue(int value)
        {
            return value >= MaxSideValue ? "A" : value.ToString();
        }
    }
}

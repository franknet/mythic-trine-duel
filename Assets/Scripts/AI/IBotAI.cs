using MythicTrineDuel.Core;
using MythicTrineDuel.Data;

namespace MythicTrineDuel.AI
{
    /// <summary>Uma jogada escolhida pelo bot.</summary>
    public readonly struct BotMove
    {
        public readonly int HandIndex;
        public readonly int Row;
        public readonly int Col;
        public readonly bool IsValid;

        public BotMove(int handIndex, int row, int col)
        {
            HandIndex = handIndex;
            Row = row;
            Col = col;
            IsValid = true;
        }

        public static BotMove None => default;
    }

    /// <summary>
    /// Contrato do bot. Manter esta interface estável permite trocar a IA por estágio/dificuldade
    /// mais tarde sem tocar no <see cref="DuelEngine"/> nem na UI (TDD §4.4).
    /// </summary>
    public interface IBotAI
    {
        BotMove ChooseMove(BoardState board, System.Collections.Generic.IReadOnlyList<CardData> hand, Owner owner);
    }
}

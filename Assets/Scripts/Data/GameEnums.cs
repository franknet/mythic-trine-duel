namespace MythicTrineDuel.Data
{
    /// <summary>Mitologias disponíveis. Expandir conforme novas sessões de conteúdo entram.</summary>
    public enum Mythology
    {
        Greek = 0,
        Norse = 1,
        Egyptian = 2
    }

    public enum Rarity
    {
        Normal = 0,
        Rare = 1,
        Epic = 2,
        Unique = 3
    }

    public enum StageType
    {
        Normal = 0,
        SemiGod = 1,
        God = 2
    }

    /// <summary>Dono de uma carta em jogo. <see cref="None"/> representa casa vazia.</summary>
    public enum Owner
    {
        None = 0,
        Player = 1,
        Opponent = 2
    }

    /// <summary>Lados de uma carta, no sentido horário a partir do norte.</summary>
    public enum Side
    {
        North = 0,
        East = 1,
        South = 2,
        West = 3
    }

    public static class SideExtensions
    {
        /// <summary>Lado da carta vizinha que encosta neste lado.</summary>
        public static Side Opposite(this Side side)
        {
            switch (side)
            {
                case Side.North: return Side.South;
                case Side.South: return Side.North;
                case Side.East: return Side.West;
                default: return Side.East;
            }
        }

        /// <summary>Deslocamento (linha, coluna) do vizinho naquele lado. Linha 0 é o topo do tabuleiro.</summary>
        public static void Offset(this Side side, out int rowDelta, out int colDelta)
        {
            switch (side)
            {
                case Side.North: rowDelta = -1; colDelta = 0; break;
                case Side.South: rowDelta = 1; colDelta = 0; break;
                case Side.East: rowDelta = 0; colDelta = 1; break;
                default: rowDelta = 0; colDelta = -1; break;
            }
        }
    }
}

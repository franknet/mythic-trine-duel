using MythicTrineDuel.Data;

namespace MythicTrineDuel.Core
{
    /// <summary>Conteúdo de uma casa do tabuleiro.</summary>
    public struct BoardCell
    {
        public CardData Card;
        public Owner Owner;

        public bool IsEmpty => Card == null;
    }

    /// <summary>Coordenada de casa. Linha 0 é o topo do tabuleiro.</summary>
    public readonly struct CellPos
    {
        public readonly int Row;
        public readonly int Col;

        public CellPos(int row, int col)
        {
            Row = row;
            Col = col;
        }

        public override string ToString() => $"({Row},{Col})";
        public override bool Equals(object obj) => obj is CellPos other && other.Row == Row && other.Col == Col;
        public override int GetHashCode() => Row * 31 + Col;
    }

    /// <summary>
    /// Estado puro do tabuleiro 3x3 — sem MonoBehaviour, sem UI. Toda a apresentação
    /// observa esta classe; ela nunca observa a apresentação.
    /// </summary>
    public class BoardState
    {
        public const int Size = 3;
        public const int CellCount = Size * Size;

        private readonly BoardCell[,] _cells = new BoardCell[Size, Size];

        public static bool InBounds(int row, int col)
        {
            return row >= 0 && row < Size && col >= 0 && col < Size;
        }

        public BoardCell Get(int row, int col) => _cells[row, col];

        public BoardCell Get(CellPos pos) => _cells[pos.Row, pos.Col];

        public bool IsEmpty(int row, int col) => InBounds(row, col) && _cells[row, col].IsEmpty;

        /// <summary>Coloca a carta sem aplicar regra de captura — quem resolve capturas é o <see cref="CaptureResolver"/>.</summary>
        public void Place(int row, int col, CardData card, Owner owner)
        {
            _cells[row, col] = new BoardCell { Card = card, Owner = owner };
        }

        /// <summary>Vira a carta de uma casa para o novo dono.</summary>
        public void SetOwner(int row, int col, Owner owner)
        {
            _cells[row, col].Owner = owner;
        }

        public bool IsFull()
        {
            for (int r = 0; r < Size; r++)
            {
                for (int c = 0; c < Size; c++)
                {
                    if (_cells[r, c].IsEmpty) return false;
                }
            }
            return true;
        }

        public int CountOwned(Owner owner)
        {
            int count = 0;
            for (int r = 0; r < Size; r++)
            {
                for (int c = 0; c < Size; c++)
                {
                    if (!_cells[r, c].IsEmpty && _cells[r, c].Owner == owner) count++;
                }
            }
            return count;
        }

        public BoardState Clone()
        {
            var clone = new BoardState();
            for (int r = 0; r < Size; r++)
            {
                for (int c = 0; c < Size; c++)
                {
                    clone._cells[r, c] = _cells[r, c];
                }
            }
            return clone;
        }

        public void Clear()
        {
            for (int r = 0; r < Size; r++)
            {
                for (int c = 0; c < Size; c++)
                {
                    _cells[r, c] = default;
                }
            }
        }
    }
}

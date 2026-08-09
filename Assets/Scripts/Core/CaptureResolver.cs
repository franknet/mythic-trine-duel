using System.Collections.Generic;
using MythicTrineDuel.Data;

namespace MythicTrineDuel.Core
{
    /// <summary>
    /// Resultado de uma jogada: quais casas viraram, na ordem em que foram capturadas
    /// (a UI usa essa ordem para animar a cascata), e se a Regra Same disparou.
    /// </summary>
    public readonly struct CaptureResult
    {
        public readonly IReadOnlyList<CellPos> Flips;
        public readonly bool TriggeredSame;

        public CaptureResult(IReadOnlyList<CellPos> flips, bool triggeredSame)
        {
            Flips = flips;
            TriggeredSame = triggeredSame;
        }

        /// <summary>Total de cartas viradas nesta jogada — é o que alimenta o bônus de combo (GDD §7).</summary>
        public int ComboSize => Flips?.Count ?? 0;

        public static CaptureResult Empty => new CaptureResult(new List<CellPos>(), false);
    }

    /// <summary>
    /// Regras de captura do GDD §3.
    ///
    /// Ordem de resolução (fiel ao Triple Triad):
    ///   1. Regra Same — se 2+ lados encostam em cartas com valor IGUAL e ao menos uma delas
    ///      é do adversário, todas as adversárias entre elas viram de uma vez.
    ///   2. Cadeia (combo) — cada carta virada pelo Same aplica a Regra Básica nos próprios
    ///      vizinhos, recursivamente. É daqui que saem os combos grandes.
    ///   3. Regra Básica — a carta jogada compara cada lado com o vizinho adversário;
    ///      valor maior captura. Capturas por Regra Básica NÃO iniciam cadeia.
    ///
    /// A Regra Plus está fora do MVP (GDD §3).
    /// </summary>
    public static class CaptureResolver
    {
        /// <summary>
        /// Aplica as capturas de uma carta recém-colocada em (row, col). O tabuleiro é
        /// modificado no lugar; retorna as viradas na ordem de resolução.
        /// </summary>
        public static CaptureResult Resolve(BoardState board, int row, int col)
        {
            var flips = new List<CellPos>();
            var placed = board.Get(row, col);
            if (placed.IsEmpty) return CaptureResult.Empty;

            Owner attacker = placed.Owner;
            bool triggeredSame = ResolveSame(board, row, col, attacker, flips);
            ResolveBasic(board, row, col, attacker, flips, chainDepth: 0);

            return new CaptureResult(flips, triggeredSame);
        }

        /// <summary>Regra Same: exige 2+ lados com valores iguais e ao menos uma carta adversária entre eles.</summary>
        private static bool ResolveSame(BoardState board, int row, int col, Owner attacker, List<CellPos> flips)
        {
            var placed = board.Get(row, col);
            var matches = new List<CellPos>(4);
            int matchCount = 0;

            for (int s = 0; s < 4; s++)
            {
                var side = (Side)s;
                side.Offset(out int dr, out int dc);
                int nr = row + dr;
                int nc = col + dc;
                if (!BoardState.InBounds(nr, nc)) continue;

                var neighbor = board.Get(nr, nc);
                if (neighbor.IsEmpty) continue;

                if (placed.Card.GetSide(side) != neighbor.Card.GetSide(side.Opposite())) continue;

                // Cartas próprias contam para atingir o mínimo de 2 lados, mas não são viradas.
                matchCount++;
                if (neighbor.Owner != attacker) matches.Add(new CellPos(nr, nc));
            }

            if (matchCount < 2 || matches.Count == 0) return false;

            // Vira todas as adversárias de uma vez...
            for (int i = 0; i < matches.Count; i++)
            {
                var pos = matches[i];
                board.SetOwner(pos.Row, pos.Col, attacker);
                flips.Add(pos);
            }

            // ...e só então cada uma inicia a cadeia, para que a cascata veja o tabuleiro já atualizado.
            for (int i = 0; i < matches.Count; i++)
            {
                var pos = matches[i];
                ResolveBasic(board, pos.Row, pos.Col, attacker, flips, chainDepth: 1);
            }

            return true;
        }

        /// <summary>
        /// Regra Básica a partir da carta em (row, col). Com <paramref name="chainDepth"/> maior que zero
        /// esta é uma passagem de combo, e as viradas resultantes continuam a cadeia.
        /// </summary>
        private static void ResolveBasic(BoardState board, int row, int col, Owner attacker,
            List<CellPos> flips, int chainDepth)
        {
            var source = board.Get(row, col);
            if (source.IsEmpty) return;

            var chained = new List<CellPos>(4);

            for (int s = 0; s < 4; s++)
            {
                var side = (Side)s;
                side.Offset(out int dr, out int dc);
                int nr = row + dr;
                int nc = col + dc;
                if (!BoardState.InBounds(nr, nc)) continue;

                var neighbor = board.Get(nr, nc);
                if (neighbor.IsEmpty || neighbor.Owner == attacker) continue;

                if (source.Card.GetSide(side) <= neighbor.Card.GetSide(side.Opposite())) continue;

                board.SetOwner(nr, nc, attacker);
                flips.Add(new CellPos(nr, nc));

                // Só capturas dentro de uma cadeia propagam; a jogada inicial não encadeia sozinha.
                if (chainDepth > 0) chained.Add(new CellPos(nr, nc));
            }

            for (int i = 0; i < chained.Count; i++)
            {
                ResolveBasic(board, chained[i].Row, chained[i].Col, attacker, flips, chainDepth + 1);
            }
        }

        /// <summary>
        /// Simula a jogada sem alterar o tabuleiro real. Usado pelo bot para avaliar opções
        /// e pelo tutorial para destacar jogadas.
        /// </summary>
        public static int SimulateCaptureCount(BoardState board, int row, int col, CardData card, Owner owner)
        {
            if (!board.IsEmpty(row, col)) return -1;

            var copy = board.Clone();
            copy.Place(row, col, card, owner);
            return Resolve(copy, row, col).ComboSize;
        }
    }
}

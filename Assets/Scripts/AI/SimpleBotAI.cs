using System;
using System.Collections.Generic;
using MythicTrineDuel.Core;
using MythicTrineDuel.Data;

namespace MythicTrineDuel.AI
{
    /// <summary>
    /// Bot do MVP (TDD §4.4): avalia toda carta da mão × toda casa vazia e escolhe a jogada
    /// que captura mais cartas no turno, com desempate aleatório entre as melhores.
    ///
    /// A dificuldade só muda a agressividade da heurística, nunca as regras:
    ///   0 — só capturas imediatas (usado no treino e nos primeiros estágios);
    ///   1 — desempata protegendo os lados fracos da carta contra a borda do tabuleiro;
    ///   2 — além disso, penaliza jogadas que deixam uma captura fácil para o adversário no turno seguinte.
    /// </summary>
    public class SimpleBotAI : IBotAI
    {
        private readonly int _difficulty;
        private readonly Random _rng;

        public SimpleBotAI(int difficulty = 0, Random rng = null)
        {
            _difficulty = Math.Max(0, difficulty);
            _rng = rng ?? new Random();
        }

        public BotMove ChooseMove(BoardState board, IReadOnlyList<CardData> hand, Owner owner)
        {
            if (board == null || hand == null || hand.Count == 0) return BotMove.None;

            var best = new List<BotMove>();
            float bestScore = float.NegativeInfinity;

            for (int h = 0; h < hand.Count; h++)
            {
                var card = hand[h];
                if (card == null) continue;

                for (int r = 0; r < BoardState.Size; r++)
                {
                    for (int c = 0; c < BoardState.Size; c++)
                    {
                        if (!board.IsEmpty(r, c)) continue;

                        float score = ScoreMove(board, card, r, c, owner);

                        if (score > bestScore + 0.0001f)
                        {
                            bestScore = score;
                            best.Clear();
                            best.Add(new BotMove(h, r, c));
                        }
                        else if (score > bestScore - 0.0001f)
                        {
                            best.Add(new BotMove(h, r, c));
                        }
                    }
                }
            }

            if (best.Count == 0) return BotMove.None;
            return best[_rng.Next(best.Count)];
        }

        private float ScoreMove(BoardState board, CardData card, int row, int col, Owner owner)
        {
            var simulated = board.Clone();
            simulated.Place(row, col, card, owner);
            var captures = CaptureResolver.Resolve(simulated, row, col);

            // Capturar domina qualquer consideração posicional.
            float score = captures.ComboSize * 10f;

            if (_difficulty >= 1)
            {
                // Encostar o lado fraco da carta na borda do tabuleiro deixa menos superfície exposta.
                score += CountProtectedWeakSides(card, row, col) * 0.5f;
            }

            if (_difficulty >= 2)
            {
                score -= EstimateOpponentReply(simulated, owner) * 3f;
            }

            return score;
        }

        /// <summary>Lados fracos (valor baixo) que ficam contra a borda do tabuleiro, onde ninguém pode atacá-los.</summary>
        private static int CountProtectedWeakSides(CardData card, int row, int col)
        {
            int protectedSides = 0;
            int average = card.TotalPower / 4;

            for (int s = 0; s < 4; s++)
            {
                var side = (Side)s;
                side.Offset(out int dr, out int dc);
                if (BoardState.InBounds(row + dr, col + dc)) continue;
                if (card.GetSide(side) <= average) protectedSides++;
            }
            return protectedSides;
        }

        /// <summary>Maior captura que o adversário conseguiria na resposta, considerando as cartas que ele já mostrou.</summary>
        private static int EstimateOpponentReply(BoardState board, Owner owner)
        {
            Owner rival = owner == Owner.Player ? Owner.Opponent : Owner.Player;

            // Sem conhecer a mão adversária, usamos as cartas dele já em jogo como amostra da força esperada.
            var sample = new List<CardData>();
            for (int r = 0; r < BoardState.Size; r++)
            {
                for (int c = 0; c < BoardState.Size; c++)
                {
                    var cell = board.Get(r, c);
                    if (!cell.IsEmpty && cell.Owner == rival) sample.Add(cell.Card);
                }
            }
            if (sample.Count == 0) return 0;

            int worst = 0;
            for (int i = 0; i < sample.Count; i++)
            {
                for (int r = 0; r < BoardState.Size; r++)
                {
                    for (int c = 0; c < BoardState.Size; c++)
                    {
                        if (!board.IsEmpty(r, c)) continue;
                        int captured = CaptureResolver.SimulateCaptureCount(board, r, c, sample[i], rival);
                        if (captured > worst) worst = captured;
                    }
                }
            }
            return worst;
        }
    }
}

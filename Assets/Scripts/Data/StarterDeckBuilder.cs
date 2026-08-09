using System;
using System.Collections.Generic;

namespace MythicTrineDuel.Data
{
    /// <summary>
    /// Monta o deck inicial de um jogador novo (GDD §4): 5 cartas Normais sorteadas entre
    /// todas as mitologias, com um piso de força total para ninguém começar com uma mão
    /// impossível de jogar.
    /// </summary>
    public static class StarterDeckBuilder
    {
        public static List<CardData> Build(CardDatabase database, int minTotalPower, Random rng = null)
        {
            var deck = new List<CardData>();
            if (database == null) return deck;

            rng = rng ?? new Random();

            var pool = database.GetByRarity(Rarity.Normal);
            if (pool.Count == 0) return deck;

            // Embaralha para que dois jogadores novos não recebam sempre o mesmo deck.
            Shuffle(pool, rng);

            // Primeira passada favorece diversidade de mitologia — o deck inicial é a vitrine do jogo.
            var usedMythologies = new HashSet<Mythology>();
            for (int i = 0; i < pool.Count && deck.Count < DeckSlot.DeckSize; i++)
            {
                if (usedMythologies.Add(pool[i].mythology)) deck.Add(pool[i]);
            }

            // Completa com o que sobrou, sem repetir cartas.
            for (int i = 0; i < pool.Count && deck.Count < DeckSlot.DeckSize; i++)
            {
                if (!deck.Contains(pool[i])) deck.Add(pool[i]);
            }

            EnforceMinimumPower(deck, pool, minTotalPower);
            return deck;
        }

        /// <summary>Troca as cartas mais fracas por cartas fora do deck até atingir o piso de força.</summary>
        private static void EnforceMinimumPower(List<CardData> deck, List<CardData> pool, int minTotalPower)
        {
            if (deck.Count == 0) return;

            int guard = pool.Count + 1;
            while (TotalPower(deck) < minTotalPower && guard-- > 0)
            {
                int weakestIndex = 0;
                for (int i = 1; i < deck.Count; i++)
                {
                    if (deck[i].TotalPower < deck[weakestIndex].TotalPower) weakestIndex = i;
                }

                CardData upgrade = null;
                for (int i = 0; i < pool.Count; i++)
                {
                    var candidate = pool[i];
                    if (deck.Contains(candidate)) continue;
                    if (candidate.TotalPower <= deck[weakestIndex].TotalPower) continue;
                    if (upgrade == null || candidate.TotalPower > upgrade.TotalPower) upgrade = candidate;
                }

                if (upgrade == null) break; // O pool não dá para atingir o piso; segue com o melhor possível.
                deck[weakestIndex] = upgrade;
            }
        }

        public static int TotalPower(IList<CardData> deck)
        {
            int total = 0;
            for (int i = 0; i < deck.Count; i++)
            {
                if (deck[i] != null) total += deck[i].TotalPower;
            }
            return total;
        }

        private static void Shuffle<T>(IList<T> list, Random rng)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}

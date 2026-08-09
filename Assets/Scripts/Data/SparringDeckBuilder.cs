using System.Collections.Generic;

namespace MythicTrineDuel.Data
{
    /// <summary>
    /// Deck do oponente no Treinamento. É uma regra de conteúdo — "contra quem se treina" —
    /// e não de apresentação, então mora aqui e não nas telas que iniciam o duelo.
    /// </summary>
    public static class SparringDeckBuilder
    {
        /// <summary>
        /// Cartas Normais que o jogador não está usando, para o treino não virar espelho.
        /// Se a coleção for pequena demais, completa com o que houver.
        /// </summary>
        public static List<string> Build(CardDatabase database, IList<string> playerCardIds)
        {
            var ids = new List<string>();
            if (database == null) return ids;

            var normals = database.GetByRarity(Rarity.Normal);

            for (int i = 0; i < normals.Count && ids.Count < DeckSlot.DeckSize; i++)
            {
                string id = normals[i].cardId;
                if (playerCardIds == null || !playerCardIds.Contains(id)) ids.Add(id);
            }

            for (int i = 0; i < normals.Count && ids.Count < DeckSlot.DeckSize; i++)
            {
                if (!ids.Contains(normals[i].cardId)) ids.Add(normals[i].cardId);
            }

            return ids;
        }
    }
}

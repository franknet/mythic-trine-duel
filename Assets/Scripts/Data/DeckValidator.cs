using System.Collections.Generic;

namespace MythicTrineDuel.Data
{
    /// <summary>Resultado de uma validação de deck: válido ou motivo da recusa (chave de localização).</summary>
    public readonly struct DeckValidation
    {
        public readonly bool IsValid;
        public readonly string ErrorKey;

        private DeckValidation(bool isValid, string errorKey)
        {
            IsValid = isValid;
            ErrorKey = errorKey;
        }

        public static DeckValidation Valid() => new DeckValidation(true, null);
        public static DeckValidation Invalid(string errorKey) => new DeckValidation(false, errorKey);
    }

    /// <summary>
    /// Regras de deck do GDD §4: exatamente 5 cartas, sem repetição, e todas na coleção do jogador.
    /// Função pura para poder ser testada sem cena.
    /// </summary>
    public static class DeckValidator
    {
        public static DeckValidation Validate(IList<string> cardIds, PlayerData player)
        {
            if (cardIds == null || cardIds.Count != DeckSlot.DeckSize)
                return DeckValidation.Invalid("deck.error.size");

            var seen = new HashSet<string>();
            for (int i = 0; i < cardIds.Count; i++)
            {
                string id = cardIds[i];
                if (string.IsNullOrEmpty(id))
                    return DeckValidation.Invalid("deck.error.size");

                if (!seen.Add(id))
                    return DeckValidation.Invalid("deck.error.duplicate");

                if (player != null && !player.OwnsCard(id))
                    return DeckValidation.Invalid("deck.error.notowned");
            }

            return DeckValidation.Valid();
        }
    }
}

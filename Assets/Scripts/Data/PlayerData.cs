using System;
using System.Collections.Generic;

namespace MythicTrineDuel.Data
{
    /// <summary>
    /// Save do jogador. Classe serializável comum (não ScriptableObject) — é gravada em JSON
    /// por <see cref="Managers.PlayerDataManager"/>.
    /// </summary>
    [Serializable]
    public class PlayerData
    {
        public const int CurrentSaveVersion = 1;
        public const int MaxDeckSlots = 3;

        public int saveVersion = CurrentSaveVersion;

        public int totalXP;
        public int coins;

        public List<string> ownedCardIds = new List<string>();
        public List<DeckSlot> savedDecks = new List<DeckSlot>();
        public int activeDeckIndex;

        public List<string> unlockedStageIds = new List<string>();
        public List<string> clearedStageIds = new List<string>();
        public bool tutorialCompleted;

        public bool OwnsCard(string cardId)
        {
            return !string.IsNullOrEmpty(cardId) && ownedCardIds.Contains(cardId);
        }

        public bool IsStageUnlocked(string stageId)
        {
            return !string.IsNullOrEmpty(stageId) && unlockedStageIds.Contains(stageId);
        }

        public bool IsStageCleared(string stageId)
        {
            return !string.IsNullOrEmpty(stageId) && clearedStageIds.Contains(stageId);
        }

        public DeckSlot GetActiveDeck()
        {
            if (savedDecks.Count == 0) return null;
            int index = Math.Max(0, Math.Min(activeDeckIndex, savedDecks.Count - 1));
            return savedDecks[index];
        }
    }

    /// <summary>Um slot de deck salvo: nome + exatamente 5 cartas, sem repetição.</summary>
    [Serializable]
    public class DeckSlot
    {
        public const int DeckSize = 5;

        public string deckName = "";
        public List<string> cardIds = new List<string>();

        public DeckSlot() { }

        public DeckSlot(string name, IEnumerable<string> cards)
        {
            deckName = name;
            cardIds = new List<string>(cards);
        }

        public bool IsComplete => cardIds.Count == DeckSize;
    }
}

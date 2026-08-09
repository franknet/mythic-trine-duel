using System;
using System.Collections.Generic;
using MythicTrineDuel.Data;
using UnityEngine;

namespace MythicTrineDuel.Managers
{
    /// <summary>
    /// Único ponto de acesso ao save (TDD §4.5). Nenhum outro script lê ou escreve
    /// <see cref="PlayerData"/> diretamente — assim o autosave e os eventos ficam num lugar só.
    /// </summary>
    public class PlayerDataManager : MonoBehaviour
    {
        public static PlayerDataManager Instance { get; private set; }

        public PlayerData Data { get; private set; }

        /// <summary>Disparado sempre que moedas ou XP mudam — a HUD escuta para atualizar o saldo.</summary>
        public event Action OnCurrencyChanged;
        public event Action<CardData> OnCardAdded;
        public event Action OnDecksChanged;

        private GameConfig _config;
        private bool _dirty;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            _config = GameConfig.Instance;
            Load();
        }

        private void LateUpdate()
        {
            // Uma vitória no Arcade muda XP, moedas, estágio vencido, estágio desbloqueado e
            // possivelmente a coleção. Marcar sujo e gravar uma vez por frame troca cinco
            // serializações + escritas em disco por uma só, no fim do frame.
            if (_dirty) Save();
        }

        private void OnApplicationPause(bool paused)
        {
            // Em mobile o app pode nunca receber OnApplicationQuit — salvar ao pausar é o que garante o progresso.
            if (paused) Save();
        }

        private void OnApplicationQuit() => Save();

        public void Load()
        {
            Data = SaveSystem.Load();
            if (Data == null)
            {
                Data = CreateNewProfile();
                Save();
            }
        }

        /// <summary>Grava imediatamente. Use <see cref="MarkDirty"/> para agendar a gravação do frame.</summary>
        public void Save()
        {
            _dirty = false;
            SaveSystem.Save(Data);
        }

        /// <summary>Agenda a gravação para o fim do frame, agrupando várias alterações numa escrita só.</summary>
        public void MarkDirty() => _dirty = true;

        /// <summary>Perfil de jogador novo: deck inicial multi-mitologia, moedas iniciais e primeiro estágio aberto.</summary>
        private PlayerData CreateNewProfile()
        {
            var data = new PlayerData { coins = _config != null ? _config.startingCoins : 300 };

            if (_config != null && _config.cardDatabase != null)
            {
                int minPower = _config.minStartingDeckPower;
                var starter = StarterDeckBuilder.Build(_config.cardDatabase, minPower);

                var ids = new List<string>();
                for (int i = 0; i < starter.Count; i++)
                {
                    ids.Add(starter[i].cardId);
                    data.ownedCardIds.Add(starter[i].cardId);
                }

                data.savedDecks.Add(new DeckSlot("Deck 1", ids));
                data.activeDeckIndex = 0;
            }

            if (_config != null && _config.stageDatabase != null)
            {
                var first = _config.stageDatabase.GetFirstStage();
                if (first != null) data.unlockedStageIds.Add(first.stageId);
            }

            return data;
        }

        // ---------------------------------------------------------------- moedas e XP

        public void AddXP(int amount)
        {
            if (amount == 0) return;
            Data.totalXP = Mathf.Max(0, Data.totalXP + amount);
            OnCurrencyChanged?.Invoke();
            MarkDirty();
        }

        public void AddCoins(int amount)
        {
            if (amount == 0) return;
            Data.coins = Mathf.Max(0, Data.coins + amount);
            OnCurrencyChanged?.Invoke();
            MarkDirty();
        }

        public bool TrySpendCoins(int amount)
        {
            if (amount <= 0 || Data.coins < amount) return false;
            Data.coins -= amount;
            OnCurrencyChanged?.Invoke();
            MarkDirty();
            return true;
        }

        // ---------------------------------------------------------------- coleção

        /// <summary>Adiciona a carta à coleção. Retorna false se o jogador já a possuía (sem duplicatas, GDD §5).</summary>
        public bool AddCardToCollection(CardData card)
        {
            if (card == null || Data.OwnsCard(card.cardId)) return false;

            Data.ownedCardIds.Add(card.cardId);
            OnCardAdded?.Invoke(card);
            MarkDirty();
            return true;
        }

        public List<CardData> GetOwnedCards()
        {
            var database = _config != null ? _config.cardDatabase : null;
            return database != null ? database.Resolve(Data.ownedCardIds) : new List<CardData>();
        }

        // ---------------------------------------------------------------- decks

        /// <summary>Salva um deck num slot (0..2). Recusa decks inválidos e devolve a chave do erro.</summary>
        public bool SaveDeck(int slotIndex, string deckName, IList<string> cardIds, out string errorKey)
        {
            errorKey = null;
            if (slotIndex < 0 || slotIndex >= PlayerData.MaxDeckSlots)
            {
                errorKey = "deck.error.size";
                return false;
            }

            var validation = DeckValidator.Validate(cardIds, Data);
            if (!validation.IsValid)
            {
                errorKey = validation.ErrorKey;
                return false;
            }

            while (Data.savedDecks.Count <= slotIndex)
            {
                Data.savedDecks.Add(new DeckSlot($"Deck {Data.savedDecks.Count + 1}", new List<string>()));
            }

            Data.savedDecks[slotIndex] = new DeckSlot(deckName, cardIds);
            OnDecksChanged?.Invoke();
            MarkDirty();
            return true;
        }

        public void SetActiveDeck(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= Data.savedDecks.Count) return;
            Data.activeDeckIndex = slotIndex;
            OnDecksChanged?.Invoke();
            MarkDirty();
        }

        /// <summary>Deck ativo já resolvido em cartas, ou null se ainda não houver um deck completo.</summary>
        public List<CardData> GetActiveDeckCards()
        {
            var deck = Data.GetActiveDeck();
            if (deck == null || !deck.IsComplete) return null;

            var database = _config != null ? _config.cardDatabase : null;
            if (database == null) return null;

            var cards = database.Resolve(deck.cardIds);
            return cards.Count == DeckSlot.DeckSize ? cards : null;
        }

        /// <summary>
        /// Ids do deck ativo, com o mesmo contrato de <see cref="GetActiveDeckCards"/>:
        /// null enquanto o deck não estiver completo e resolvível. É o que os iniciadores
        /// de duelo precisam, sem ter que converter cartas de volta em ids.
        /// </summary>
        public List<string> GetActiveDeckIds()
        {
            return GetActiveDeckCards() == null ? null : new List<string>(Data.GetActiveDeck().cardIds);
        }

        // ---------------------------------------------------------------- progressão

        public void MarkTutorialCompleted()
        {
            if (Data.tutorialCompleted) return;
            Data.tutorialCompleted = true;
            MarkDirty();
        }

        public void UnlockStage(string stageId)
        {
            if (string.IsNullOrEmpty(stageId) || Data.unlockedStageIds.Contains(stageId)) return;
            Data.unlockedStageIds.Add(stageId);
            MarkDirty();
        }

        public void MarkStageCleared(string stageId)
        {
            if (string.IsNullOrEmpty(stageId) || Data.clearedStageIds.Contains(stageId)) return;
            Data.clearedStageIds.Add(stageId);
            MarkDirty();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}

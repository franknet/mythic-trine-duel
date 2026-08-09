using System;
using System.Collections.Generic;
using MythicTrineDuel.Core;
using MythicTrineDuel.Data;
using UnityEngine;

namespace MythicTrineDuel.Managers
{
    /// <summary>O que aconteceu ao vencer um estágio — a tela pós-duelo mostra isto.</summary>
    public class StageClearOutcome
    {
        public StageData stage;
        public StageData unlockedStage;
        public CardData droppedCard;
        public bool rolledForDrop;
    }

    /// <summary>
    /// Progressão do Arcade (TDD §4.7): desbloqueio sequencial e rolagem de drop dos bosses.
    /// O drop é chance fixa por tentativa, sem pity — farmável de propósito (GDD §6).
    /// </summary>
    public class ArcadeProgressManager : MonoBehaviour
    {
        public static ArcadeProgressManager Instance { get; private set; }

        public event Action<StageClearOutcome> OnStageCleared;

        private GameConfig _config;
        private System.Random _rng;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            _config = GameConfig.Instance;
            _rng = new System.Random();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public StageDatabase Stages => _config != null ? _config.stageDatabase : null;

        public List<StageData> GetSession(Mythology mythology, int sessionNumber)
        {
            return Stages != null ? Stages.GetSession(mythology, sessionNumber) : new List<StageData>();
        }

        public bool IsUnlocked(StageData stage)
        {
            var player = PlayerDataManager.Instance;
            return stage != null && player != null && player.Data.IsStageUnlocked(stage.stageId);
        }

        public bool IsCleared(StageData stage)
        {
            var player = PlayerDataManager.Instance;
            return stage != null && player != null && player.Data.IsStageCleared(stage.stageId);
        }

        /// <summary>
        /// Aplica o resultado de um duelo de Arcade: marca o estágio como vencido, desbloqueia o
        /// próximo e rola o drop se for semi-deus ou deus. Só tem efeito em vitória.
        /// </summary>
        public StageClearOutcome ResolveStageResult(StageData stage, DuelResult result)
        {
            var outcome = new StageClearOutcome { stage = stage };
            if (stage == null || result == null || !result.playerWon || result.isDraw) return outcome;

            var player = PlayerDataManager.Instance;
            if (player == null) return outcome;

            player.MarkStageCleared(stage.stageId);

            var next = Stages != null ? Stages.GetNextStage(stage) : null;
            if (next != null && !player.Data.IsStageUnlocked(next.stageId))
            {
                player.UnlockStage(next.stageId);
                outcome.unlockedStage = next;
            }

            if (stage.HasDrop)
            {
                outcome.rolledForDrop = true;
                if (RollDrop(stage.dropChancePercent) && !player.Data.OwnsCard(stage.dropCard.cardId))
                {
                    player.AddCardToCollection(stage.dropCard);
                    outcome.droppedCard = stage.dropCard;
                }
            }

            OnStageCleared?.Invoke(outcome);
            return outcome;
        }

        private bool RollDrop(float chancePercent)
        {
            if (chancePercent <= 0f) return false;
            if (chancePercent >= 100f) return true;
            return _rng.NextDouble() * 100.0 < chancePercent;
        }

        /// <summary>Prepara o <see cref="DuelSetup"/> de um estágio e devolve false se o jogador não tiver deck válido.</summary>
        public bool TryBuildDuelSetup(StageData stage, out DuelSetup setup)
        {
            setup = null;
            var player = PlayerDataManager.Instance;
            if (stage == null || player == null) return false;

            var deck = player.GetActiveDeckCards();
            if (deck == null) return false;

            var playerIds = new List<string>();
            for (int i = 0; i < deck.Count; i++) playerIds.Add(deck[i].cardId);

            setup = new DuelSetup
            {
                mode = DuelMode.Arcade,
                playerCardIds = playerIds,
                opponentCardIds = new List<string>(stage.opponentDeckCardIds),
                stageData = stage,
                botDifficulty = stage.botDifficulty
            };
            return true;
        }
    }
}

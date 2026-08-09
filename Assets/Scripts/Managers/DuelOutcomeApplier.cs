using MythicTrineDuel.Core;
using MythicTrineDuel.Data;

namespace MythicTrineDuel.Managers
{
    /// <summary>Tudo que um duelo encerrado produziu — é o que a tela pós-duelo precisa exibir.</summary>
    public class DuelOutcome
    {
        public DuelResult result;
        public RewardBreakdown reward;
        public StageClearOutcome stage;

        /// <summary>Falso no Treinamento e no Tutorial: os números são mostrados, mas não creditados.</summary>
        public bool rewardsGranted;
    }

    /// <summary>
    /// Aplica o resultado de um duelo à economia e à progressão. Fica fora da UI porque
    /// creditar XP, moedas e drops é regra de jogo — a tela pós-duelo só desenha o relatório.
    /// </summary>
    public static class DuelOutcomeApplier
    {
        public static DuelOutcome Apply(DuelSetup setup, DuelResult result)
        {
            var outcome = new DuelOutcome
            {
                result = result,
                reward = RewardCalculator.Calculate(result, GameConfig.Instance),
                rewardsGranted = setup != null && setup.GrantsRewards
            };

            if (!outcome.rewardsGranted) return outcome;

            var player = PlayerDataManager.Instance;
            if (player != null)
            {
                player.AddXP(outcome.reward.TotalXP);
                player.AddCoins(outcome.reward.TotalCoins);
            }

            if (setup.stageData != null && ArcadeProgressManager.Instance != null)
                outcome.stage = ArcadeProgressManager.Instance.ResolveStageResult(setup.stageData, result);

            return outcome;
        }
    }
}

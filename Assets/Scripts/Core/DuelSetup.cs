using System.Collections.Generic;
using MythicTrineDuel.Data;

namespace MythicTrineDuel.Core
{
    public enum DuelMode
    {
        Training,
        Arcade,
        Tutorial
    }

    /// <summary>
    /// Parâmetros de um duelo. Uma única cena <c>Duel</c> atende Treinamento, Arcade e Tutorial
    /// (TDD §5) — o que muda é este objeto, entregue pelo <see cref="DuelSetupHolder"/>.
    /// </summary>
    public class DuelSetup
    {
        public DuelMode mode = DuelMode.Training;
        public List<string> playerCardIds = new List<string>();
        public List<string> opponentCardIds = new List<string>();
        public StageData stageData;
        public int botDifficulty;

        /// <summary>No treino e no tutorial não há ganho de recompensa nem desbloqueio de estágio.</summary>
        public bool GrantsRewards => mode == DuelMode.Arcade;
    }

    /// <summary>Ponte estática entre cenas — evita PlayerPrefs e singletons pesados só para carregar um duelo.</summary>
    public static class DuelSetupHolder
    {
        public static DuelSetup Pending { get; private set; }

        public static void Set(DuelSetup setup) => Pending = setup;

        /// <summary>Consome o setup pendente. Retorna null se nenhum duelo foi preparado.</summary>
        public static DuelSetup Consume()
        {
            var setup = Pending;
            Pending = null;
            return setup;
        }

        public static void Clear() => Pending = null;
    }
}

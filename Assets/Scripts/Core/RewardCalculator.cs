using MythicTrineDuel.Data;
using UnityEngine;

namespace MythicTrineDuel.Core
{
    /// <summary>Recompensa detalhada — a tela pós-duelo mostra o breakdown, então guardamos as parcelas.</summary>
    public readonly struct RewardBreakdown
    {
        public readonly int BaseXP;
        public readonly int BaseCoins;
        public readonly float ComboBonus;
        public readonly float PerfectBonus;
        public readonly int TotalXP;
        public readonly int TotalCoins;

        public RewardBreakdown(int baseXP, int baseCoins, float comboBonus, float perfectBonus)
        {
            BaseXP = baseXP;
            BaseCoins = baseCoins;
            ComboBonus = comboBonus;
            PerfectBonus = perfectBonus;

            float multiplier = 1f + comboBonus + perfectBonus;
            TotalXP = Mathf.RoundToInt(baseXP * multiplier);
            TotalCoins = Mathf.RoundToInt(baseCoins * multiplier);
        }

        public int BonusXP => TotalXP - BaseXP;
        public int BonusCoins => TotalCoins - BaseCoins;
    }

    /// <summary>
    /// Fórmula de recompensa do GDD §7 / TDD §4.3. Função pura e sem estado — os números
    /// vêm do <see cref="GameConfig"/> para poder balancear sem recompilar.
    /// </summary>
    public static class RewardCalculator
    {
        public static RewardBreakdown Calculate(DuelResult result, GameConfig config)
        {
            if (result == null) return new RewardBreakdown(0, 0, 0f, 0f);

            // Abandonar não paga nada. A recompensa reduzida de derrota (GDD §7) existe para
            // não desmotivar quem jogou e perdeu — desistir em série não pode virar farm.
            if (result.wasSurrender) return new RewardBreakdown(0, 0, 0f, 0f);

            config = config != null ? config : GameConfig.Instance;

            // Empate paga como derrota: reduzido, mas não zero, para não desmotivar (GDD §7).
            bool won = result.playerWon && !result.isDraw;

            int baseXP = config != null ? (won ? config.winBaseXP : config.lossBaseXP) : (won ? 50 : 15);
            int baseCoins = config != null ? (won ? config.winBaseCoins : config.lossBaseCoins) : (won ? 20 : 6);

            float comboBonus = GetComboBonusMultiplier(result.maxComboSize, config);
            float perfectBonus = result.wasPerfectWin ? (config != null ? config.perfectWinBonus : 0.5f) : 0f;

            return new RewardBreakdown(baseXP, baseCoins, comboBonus, perfectBonus);
        }

        /// <summary>Bônus por maior combo da partida: 1 carta = 0%, 2 = 20%, 3 = 40%, 4+ = 75%.</summary>
        public static float GetComboBonusMultiplier(int comboSize, GameConfig config)
        {
            if (comboSize < 2) return 0f;

            float[] table = config != null && config.comboBonusByCombo != null && config.comboBonusByCombo.Length > 0
                ? config.comboBonusByCombo
                : new[] { 0.20f, 0.40f, 0.75f };

            int index = Mathf.Clamp(comboSize - 2, 0, table.Length - 1);
            return table[index];
        }
    }
}

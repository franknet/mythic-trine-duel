using MythicTrineDuel.Core;
using MythicTrineDuel.Data;
using NUnit.Framework;
using UnityEngine;

namespace MythicTrineDuel.Tests
{
    /// <summary>Fórmula de recompensa do GDD §7: base por resultado + bônus por combo + vitória perfeita.</summary>
    public class RewardCalculatorTests
    {
        private GameConfig _config;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<GameConfig>();
            _config.winBaseXP = 50;
            _config.winBaseCoins = 20;
            _config.lossBaseXP = 15;
            _config.lossBaseCoins = 6;
            _config.comboBonusByCombo = new[] { 0.20f, 0.40f, 0.75f };
            _config.perfectWinBonus = 0.5f;
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        private static DuelResult Result(bool won, int maxCombo, bool perfect = false, bool draw = false)
        {
            return new DuelResult
            {
                playerWon = won,
                isDraw = draw,
                maxComboSize = maxCombo,
                wasPerfectWin = perfect
            };
        }

        [Test]
        public void Vitoria_SemCombo_PagaApenasABase()
        {
            var reward = RewardCalculator.Calculate(Result(true, 1), _config);

            Assert.AreEqual(50, reward.TotalXP);
            Assert.AreEqual(20, reward.TotalCoins);
            Assert.AreEqual(0, reward.BonusXP);
        }

        [Test]
        public void Derrota_PagaRecompensaReduzida()
        {
            // Derrota ainda concede algo para não desmotivar o aprendizado (GDD §7).
            var reward = RewardCalculator.Calculate(Result(false, 0), _config);

            Assert.AreEqual(15, reward.TotalXP);
            Assert.AreEqual(6, reward.TotalCoins);
        }

        [Test]
        public void Empate_PagaComoDerrota()
        {
            var reward = RewardCalculator.Calculate(Result(true, 0, draw: true), _config);

            Assert.AreEqual(15, reward.TotalXP);
            Assert.AreEqual(6, reward.TotalCoins);
        }

        [TestCase(2, 0.20f)]
        [TestCase(3, 0.40f)]
        [TestCase(4, 0.75f)]
        [TestCase(5, 0.75f)] // combos acima de 4 usam o topo da tabela
        public void Combo_AplicaOBonusDaFaixa(int comboSize, float expectedBonus)
        {
            var reward = RewardCalculator.Calculate(Result(true, comboSize), _config);

            Assert.AreEqual(expectedBonus, reward.ComboBonus, 0.001f);
            Assert.AreEqual(Mathf.RoundToInt(50 * (1f + expectedBonus)), reward.TotalXP);
        }

        [Test]
        public void Combo_DeUmaCartaSo_NaoDaBonus()
        {
            Assert.AreEqual(0f, RewardCalculator.GetComboBonusMultiplier(1, _config), 0.001f);
            Assert.AreEqual(0f, RewardCalculator.GetComboBonusMultiplier(0, _config), 0.001f);
        }

        [Test]
        public void VitoriaPerfeita_SomaAoBonusDeCombo()
        {
            var reward = RewardCalculator.Calculate(Result(true, 3, perfect: true), _config);

            // 1 + 0.40 (combo) + 0.50 (perfeita) = 1.90
            Assert.AreEqual(Mathf.RoundToInt(50 * 1.90f), reward.TotalXP);
            Assert.AreEqual(Mathf.RoundToInt(20 * 1.90f), reward.TotalCoins);
        }

        [Test]
        public void Breakdown_SeparaBaseEBonus()
        {
            var reward = RewardCalculator.Calculate(Result(true, 4), _config);

            Assert.AreEqual(50, reward.BaseXP);
            Assert.AreEqual(reward.TotalXP - reward.BaseXP, reward.BonusXP);
            Assert.Greater(reward.BonusXP, 0);
        }

        [Test]
        public void ResultadoNulo_NaoQuebra()
        {
            var reward = RewardCalculator.Calculate(null, _config);
            Assert.AreEqual(0, reward.TotalXP);
        }

        [Test]
        public void Desistencia_NaoPagaNada()
        {
            // Derrota jogada paga reduzido; desistir não paga — senão desistir em série vira farm.
            var surrendered = Result(false, 0);
            surrendered.wasSurrender = true;

            var reward = RewardCalculator.Calculate(surrendered, _config);

            Assert.AreEqual(0, reward.TotalXP);
            Assert.AreEqual(0, reward.TotalCoins);
        }

        [Test]
        public void Desistencia_IgnoraComboJaFeito()
        {
            // Mesmo tendo feito um combo grande antes de abandonar, não leva nada.
            var surrendered = Result(false, 4);
            surrendered.wasSurrender = true;

            var reward = RewardCalculator.Calculate(surrendered, _config);

            Assert.AreEqual(0, reward.TotalXP);
            Assert.AreEqual(0, reward.TotalCoins);
        }
    }
}

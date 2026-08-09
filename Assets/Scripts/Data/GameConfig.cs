using MythicTrineDuel.Localization;
using UnityEngine;

namespace MythicTrineDuel.Data
{
    /// <summary>
    /// Ponto único de entrada de dados em runtime. Fica em Resources/ e é carregado uma vez
    /// pelo bootstrap — evita <c>Resources.Load</c> espalhado e <c>FindObjectOfType</c> em runtime.
    /// Também concentra os números de balanceamento (GDD §11: ajustar sem tocar em código).
    /// </summary>
    [CreateAssetMenu(fileName = "GameConfig", menuName = "MythicTrineDuel/Game Config")]
    public class GameConfig : ScriptableObject
    {
        public const string ResourcePath = "GameConfig";

        [Header("Catálogos")]
        public CardDatabase cardDatabase;
        public StageDatabase stageDatabase;
        public LocalizationTable localization;

        [Header("Preços da Shop (moedas)")]
        public int normalCardPrice = 150;
        public int rareCardPrice = 500;

        [Header("Recompensas — base")]
        public int winBaseXP = 50;
        public int winBaseCoins = 20;
        [Tooltip("Derrota/empate ainda concedem recompensa reduzida (GDD §7).")]
        public int lossBaseXP = 15;
        public int lossBaseCoins = 6;

        [Header("Recompensas — bônus")]
        [Tooltip("Bônus por maior combo da partida: índice 0 = combo de 2, 1 = combo de 3, 2 = combo de 4+.")]
        public float[] comboBonusByCombo = { 0.20f, 0.40f, 0.75f };
        [Tooltip("Bônus fixo por vitória perfeita (capturar as 5 cartas do oponente).")]
        public float perfectWinBonus = 0.5f;

        [Header("Progressão inicial")]
        public int startingCoins = 300;
        [Tooltip("Soma mínima de valores do deck inicial sorteado, para não nascer com mão fraca (GDD §4).")]
        public int minStartingDeckPower = 80;

        private static GameConfig _instance;

        /// <summary>Instância global, carregada de Resources na primeira chamada.</summary>
        public static GameConfig Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = Resources.Load<GameConfig>(ResourcePath);
                    if (_instance == null)
                        Debug.LogError($"GameConfig não encontrado em Resources/{ResourcePath}. Rode Mythic Trine Duel > Regenerar Projeto.");
                }
                return _instance;
            }
        }

        /// <summary>Usado pelos testes para injetar uma configuração sintética sem depender de Resources.</summary>
        public static void OverrideInstance(GameConfig config) => _instance = config;

        public int GetPrice(CardData card)
        {
            if (card == null) return 0;
            return card.rarity == Rarity.Rare ? rareCardPrice : normalCardPrice;
        }
    }
}

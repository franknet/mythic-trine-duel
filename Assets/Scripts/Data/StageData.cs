using System.Collections.Generic;
using UnityEngine;

namespace MythicTrineDuel.Data
{
    /// <summary>Um estágio do modo Arcade. 10 estágios formam uma sessão; 5 sessões formam uma mitologia.</summary>
    [CreateAssetMenu(fileName = "NewStage", menuName = "MythicTrineDuel/Stage")]
    public class StageData : ScriptableObject
    {
        public string stageId;
        public string stageName;
        public Mythology mythology;

        [Range(1, 5)] public int sessionNumber = 1;
        [Range(1, 10)] public int stageNumberInSession = 1;
        public StageType stageType = StageType.Normal;

        [Tooltip("Exatamente 5 cardIds — o deck do oponente.")]
        public List<string> opponentDeckCardIds = new List<string>();

        [Header("Drop exclusivo (apenas semi-deus e deus)")]
        public CardData dropCard;
        [Range(0f, 100f)] public float dropChancePercent;

        /// <summary>Dificuldade do bot: estágios avançados olham mais à frente.</summary>
        [Range(0, 2)] public int botDifficulty;

        public bool HasDrop => dropCard != null && stageType != StageType.Normal;
    }
}

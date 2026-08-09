using System.Collections.Generic;
using UnityEngine;

namespace MythicTrineDuel.Data
{
    /// <summary>Catálogo de estágios do Arcade, ordenado por mitologia → sessão → posição.</summary>
    [CreateAssetMenu(fileName = "StageDatabase", menuName = "MythicTrineDuel/Stage Database")]
    public class StageDatabase : ScriptableObject
    {
        [SerializeField] private List<StageData> stages = new List<StageData>();

        private Dictionary<string, StageData> _byId;

        public IReadOnlyList<StageData> AllStages => stages;

        private void OnEnable() => _byId = null;

        public StageData GetById(string stageId)
        {
            if (string.IsNullOrEmpty(stageId)) return null;

            if (_byId == null)
            {
                _byId = new Dictionary<string, StageData>(stages.Count);
                for (int i = 0; i < stages.Count; i++)
                {
                    var stage = stages[i];
                    if (stage != null && !string.IsNullOrEmpty(stage.stageId))
                        _byId[stage.stageId] = stage;
                }
            }
            return _byId.TryGetValue(stageId, out var found) ? found : null;
        }

        /// <summary>Estágios de uma sessão, na ordem de jogo (1 a 10).</summary>
        public List<StageData> GetSession(Mythology mythology, int sessionNumber)
        {
            var result = new List<StageData>();
            for (int i = 0; i < stages.Count; i++)
            {
                var stage = stages[i];
                if (stage != null && stage.mythology == mythology && stage.sessionNumber == sessionNumber)
                    result.Add(stage);
            }
            result.Sort((a, b) => a.stageNumberInSession.CompareTo(b.stageNumberInSession));
            return result;
        }

        /// <summary>Primeiro estágio jogável do jogo — o que já nasce desbloqueado num save novo.</summary>
        public StageData GetFirstStage()
        {
            StageData best = null;
            for (int i = 0; i < stages.Count; i++)
            {
                var stage = stages[i];
                if (stage == null) continue;
                if (best == null || Compare(stage, best) < 0) best = stage;
            }
            return best;
        }

        /// <summary>Estágio imediatamente seguinte na progressão sequencial, ou null se for o último.</summary>
        public StageData GetNextStage(StageData current)
        {
            if (current == null) return null;

            StageData best = null;
            for (int i = 0; i < stages.Count; i++)
            {
                var candidate = stages[i];
                if (candidate == null || candidate == current) continue;
                if (Compare(candidate, current) <= 0) continue;
                if (best == null || Compare(candidate, best) < 0) best = candidate;
            }
            return best;
        }

        private static int Compare(StageData a, StageData b)
        {
            int byMythology = a.mythology.CompareTo(b.mythology);
            if (byMythology != 0) return byMythology;
            int bySession = a.sessionNumber.CompareTo(b.sessionNumber);
            if (bySession != 0) return bySession;
            return a.stageNumberInSession.CompareTo(b.stageNumberInSession);
        }

#if UNITY_EDITOR
        public void EditorSetStages(List<StageData> newStages)
        {
            stages = newStages;
            _byId = null;
        }
#endif
    }
}

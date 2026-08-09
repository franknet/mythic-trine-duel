using System;
using System.Collections.Generic;
using UnityEngine;

namespace MythicTrineDuel.Localization
{
    /// <summary>
    /// Tabela chave → texto. Gerada por script de Editor a partir de <c>LocalizationSource</c>,
    /// para que nenhuma chave fique órfã e nenhuma string de UI fique hardcoded nas telas.
    /// </summary>
    [CreateAssetMenu(fileName = "LocalizationTable", menuName = "MythicTrineDuel/Localization Table")]
    public class LocalizationTable : ScriptableObject
    {
        [Serializable]
        public struct Entry
        {
            public string key;
            [TextArea] public string value;
        }

        [SerializeField] private string languageCode = "pt-BR";
        [SerializeField] private List<Entry> entries = new List<Entry>();

        private Dictionary<string, string> _lookup;

        public string LanguageCode => languageCode;
        public IReadOnlyList<Entry> Entries => entries;

        private void OnEnable() => _lookup = null;

        public bool TryGet(string key, out string value)
        {
            if (_lookup == null)
            {
                _lookup = new Dictionary<string, string>(entries.Count, StringComparer.Ordinal);
                for (int i = 0; i < entries.Count; i++)
                {
                    if (!string.IsNullOrEmpty(entries[i].key))
                        _lookup[entries[i].key] = entries[i].value;
                }
            }
            return _lookup.TryGetValue(key, out value);
        }

#if UNITY_EDITOR
        public void EditorSetEntries(string language, List<Entry> newEntries)
        {
            languageCode = language;
            entries = newEntries;
            _lookup = null;
        }
#endif
    }
}

using MythicTrineDuel.Data;

namespace MythicTrineDuel.Localization
{
    /// <summary>Acesso estático aos textos de interface. Uso: <c>Loc.T("menu.arcade")</c>.</summary>
    public static class Loc
    {
        private static LocalizationTable _table;

        /// <summary>Tabela ativa. Injetável para testes ou para trocar de idioma em runtime.</summary>
        public static LocalizationTable Table
        {
            get
            {
                if (_table == null && GameConfig.Instance != null)
                    _table = GameConfig.Instance.localization;
                return _table;
            }
            set => _table = value;
        }

        public static string T(string key)
        {
            if (string.IsNullOrEmpty(key)) return string.Empty;

            var table = Table;
            if (table != null && table.TryGet(key, out string value)) return value;

            // Fallback: dicionário compilado. Mantém a UI legível mesmo se o asset não foi gerado.
            if (LocalizationSource.Strings.TryGetValue(key, out string fallback)) return fallback;

            return key;
        }

        public static string T(string key, params object[] args)
        {
            string template = T(key);
            if (args == null || args.Length == 0) return template;

            try
            {
                return string.Format(template, args);
            }
            catch (System.FormatException)
            {
                return template;
            }
        }

        public static string Mythology(Mythology mythology)
        {
            switch (mythology)
            {
                case Data.Mythology.Norse: return T("mythology.norse");
                case Data.Mythology.Egyptian: return T("mythology.egyptian");
                default: return T("mythology.greek");
            }
        }

        public static string Rarity(Rarity rarity)
        {
            switch (rarity)
            {
                case Data.Rarity.Rare: return T("rarity.rare");
                case Data.Rarity.Epic: return T("rarity.epic");
                case Data.Rarity.Unique: return T("rarity.unique");
                default: return T("rarity.normal");
            }
        }
    }
}

using System.Collections.Generic;
using System.IO;
using MythicTrineDuel.Data;
using MythicTrineDuel.Localization;
using UnityEditor;
using UnityEngine;

namespace MythicTrineDuel.EditorTools
{
    /// <summary>
    /// Gera os assets agregadores: tabela de localização, catálogos de cartas/estágios e o
    /// <see cref="GameConfig"/> em Resources, que é o único ponto de carga de dados em runtime.
    /// </summary>
    public static class ContentAssetGenerator
    {
        public const string ConfigFolder = "Assets/ScriptableObjects/Config";
        public const string ResourcesFolder = "Assets/Resources";

        public const string CardDatabasePath = ConfigFolder + "/CardDatabase.asset";
        public const string StageDatabasePath = ConfigFolder + "/StageDatabase.asset";
        public const string LocalizationPath = ConfigFolder + "/LocalizationTable_ptBR.asset";
        public const string GameConfigPath = ResourcesFolder + "/GameConfig.asset";

        /// <summary>Tabela PT-BR gerada a partir do dicionário compilado — nenhuma chave fica órfã.</summary>
        public static LocalizationTable GenerateLocalization()
        {
            Directory.CreateDirectory(ConfigFolder);

            var table = LoadOrCreate<LocalizationTable>(LocalizationPath);

            var entries = new List<LocalizationTable.Entry>(LocalizationSource.Strings.Count);
            foreach (var pair in LocalizationSource.Strings)
            {
                entries.Add(new LocalizationTable.Entry { key = pair.Key, value = pair.Value });
            }
            entries.Sort((a, b) => string.CompareOrdinal(a.key, b.key));

            table.EditorSetEntries(LocalizationSource.DefaultLanguage, entries);
            EditorUtility.SetDirty(table);
            return table;
        }

        public static CardDatabase GenerateCardDatabase(List<CardData> cards)
        {
            Directory.CreateDirectory(ConfigFolder);

            var database = LoadOrCreate<CardDatabase>(CardDatabasePath);
            database.EditorSetCards(new List<CardData>(cards));
            EditorUtility.SetDirty(database);
            return database;
        }

        public static StageDatabase GenerateStageDatabase(List<StageData> stages)
        {
            Directory.CreateDirectory(ConfigFolder);

            var database = LoadOrCreate<StageDatabase>(StageDatabasePath);
            database.EditorSetStages(new List<StageData>(stages));
            EditorUtility.SetDirty(database);
            return database;
        }

        /// <summary>
        /// Cria (ou atualiza) o GameConfig, religando os catálogos. Os números de balanceamento
        /// vêm dos inicializadores de campo em <see cref="GameConfig"/> na criação, e regerar
        /// não os toca — ajustes feitos no Inspector sobrevivem.
        /// </summary>
        public static GameConfig GenerateGameConfig(CardDatabase cards, StageDatabase stages, LocalizationTable localization)
        {
            Directory.CreateDirectory(ResourcesFolder);

            var config = LoadOrCreate<GameConfig>(GameConfigPath);
            config.cardDatabase = cards;
            config.stageDatabase = stages;
            config.localization = localization;

            EditorUtility.SetDirty(config);
            return config;
        }

        /// <summary>Carrega o asset do caminho, criando-o vazio se ainda não existir.</summary>
        public static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;

            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }
    }
}

using System;
using System.IO;
using MythicTrineDuel.Data;
using UnityEngine;

namespace MythicTrineDuel.Managers
{
    /// <summary>
    /// Leitura e escrita do save em JSON. A escrita é atômica (arquivo temporário + troca) para
    /// que um fechamento abrupto do app no meio do salvamento não corrompa o progresso — algo
    /// bastante comum em mobile, onde o SO mata o processo em background.
    ///
    /// Separado do <see cref="PlayerDataManager"/> para poder ser testado sem cena.
    /// </summary>
    public static class SaveSystem
    {
        public const string FileName = "player_save.json";

        private static string _overrideDirectory;

        /// <summary>Redireciona o save para uma pasta temporária. Usado pelos testes.</summary>
        public static void OverrideDirectory(string directory) => _overrideDirectory = directory;

        public static string Directory =>
            string.IsNullOrEmpty(_overrideDirectory) ? Application.persistentDataPath : _overrideDirectory;

        public static string FilePath => Path.Combine(Directory, FileName);

        public static bool SaveExists() => File.Exists(FilePath);

        public static void Save(PlayerData data)
        {
            if (data == null) return;

            try
            {
                System.IO.Directory.CreateDirectory(Directory);

                string json = JsonUtility.ToJson(data, true);
                string tempPath = FilePath + ".tmp";
                File.WriteAllText(tempPath, json);

                if (File.Exists(FilePath))
                {
                    File.Replace(tempPath, FilePath, null);
                }
                else
                {
                    File.Move(tempPath, FilePath);
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"Falha ao salvar o progresso: {e.Message}");
            }
        }

        /// <summary>Carrega o save. Retorna null se não existir ou se o arquivo estiver ilegível.</summary>
        public static PlayerData Load()
        {
            if (!SaveExists()) return null;

            try
            {
                string json = File.ReadAllText(FilePath);
                var data = JsonUtility.FromJson<PlayerData>(json);

                // JsonUtility devolve null em JSON inválido e listas nulas em saves de versões antigas.
                if (data == null) return null;
                data.ownedCardIds = data.ownedCardIds ?? new System.Collections.Generic.List<string>();
                data.savedDecks = data.savedDecks ?? new System.Collections.Generic.List<DeckSlot>();
                data.unlockedStageIds = data.unlockedStageIds ?? new System.Collections.Generic.List<string>();
                data.clearedStageIds = data.clearedStageIds ?? new System.Collections.Generic.List<string>();
                return data;
            }
            catch (Exception e)
            {
                // Save corrompido: preservamos o arquivo para diagnóstico em vez de apagar o progresso.
                Debug.LogError($"Save ilegível ({e.Message}). Mantido em disco como .corrupt.");
                TryBackupCorruptSave();
                return null;
            }
        }

        private static void TryBackupCorruptSave()
        {
            try
            {
                string backup = FilePath + ".corrupt";
                if (File.Exists(backup)) File.Delete(backup);
                File.Move(FilePath, backup);
            }
            catch
            {
                // Sem recuperação possível — o jogo segue com um save novo.
            }
        }

        public static void Delete()
        {
            try
            {
                if (File.Exists(FilePath)) File.Delete(FilePath);
            }
            catch (Exception e)
            {
                Debug.LogError($"Falha ao apagar o save: {e.Message}");
            }
        }
    }
}

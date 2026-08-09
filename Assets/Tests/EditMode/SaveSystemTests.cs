using System.IO;
using MythicTrineDuel.Data;
using MythicTrineDuel.Managers;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace MythicTrineDuel.Tests
{
    /// <summary>
    /// Persistência do save. Roda numa pasta temporária para não tocar no progresso real
    /// de quem estiver com o jogo instalado na mesma máquina.
    /// </summary>
    public class SaveSystemTests
    {
        private string _tempDirectory;

        [SetUp]
        public void SetUp()
        {
            _tempDirectory = Path.Combine(Path.GetTempPath(), "mtd_tests_" + Path.GetRandomFileName());
            Directory.CreateDirectory(_tempDirectory);
            SaveSystem.OverrideDirectory(_tempDirectory);
        }

        [TearDown]
        public void TearDown()
        {
            SaveSystem.OverrideDirectory(null);
            if (Directory.Exists(_tempDirectory)) Directory.Delete(_tempDirectory, true);
        }

        [Test]
        public void SemArquivo_LoadRetornaNulo()
        {
            Assert.IsFalse(SaveSystem.SaveExists());
            Assert.IsNull(SaveSystem.Load());
        }

        [Test]
        public void SalvarECarregar_PreservaTodosOsCampos()
        {
            var data = new PlayerData
            {
                totalXP = 1234,
                coins = 567,
                activeDeckIndex = 2,
                tutorialCompleted = true
            };
            data.ownedCardIds.AddRange(new[] { "greek_zeus", "norse_fenrir" });
            data.unlockedStageIds.Add("greek_s1_01");
            data.clearedStageIds.Add("greek_s1_01");
            data.savedDecks.Add(new DeckSlot("Meu Deck", new[] { "a", "b", "c", "d", "e" }));

            SaveSystem.Save(data);
            var loaded = SaveSystem.Load();

            Assert.IsNotNull(loaded);
            Assert.AreEqual(1234, loaded.totalXP);
            Assert.AreEqual(567, loaded.coins);
            Assert.AreEqual(2, loaded.activeDeckIndex);
            Assert.IsTrue(loaded.tutorialCompleted);
            Assert.AreEqual(2, loaded.ownedCardIds.Count);
            Assert.IsTrue(loaded.OwnsCard("greek_zeus"));
            Assert.IsTrue(loaded.IsStageUnlocked("greek_s1_01"));
            Assert.IsTrue(loaded.IsStageCleared("greek_s1_01"));
            Assert.AreEqual(1, loaded.savedDecks.Count);
            Assert.AreEqual("Meu Deck", loaded.savedDecks[0].deckName);
            Assert.AreEqual(5, loaded.savedDecks[0].cardIds.Count);
        }

        [Test]
        public void SalvarDuasVezes_SobrescreveSemCorromper()
        {
            SaveSystem.Save(new PlayerData { coins = 100 });
            SaveSystem.Save(new PlayerData { coins = 250 });

            Assert.AreEqual(250, SaveSystem.Load().coins);
            // A escrita atômica usa um arquivo temporário que não pode ficar para trás.
            Assert.IsFalse(File.Exists(SaveSystem.FilePath + ".tmp"));
        }

        [Test]
        public void SaveCorrompido_NaoQuebraEPreservaOArquivoParaDiagnostico()
        {
            File.WriteAllText(SaveSystem.FilePath, "{ isso não é json válido ][");

            LogAssert.ignoreFailingMessages = true;
            var loaded = SaveSystem.Load();
            LogAssert.ignoreFailingMessages = false;

            Assert.IsNull(loaded, "Um save ilegível deve resultar em perfil novo, não em exceção.");
            Assert.IsTrue(File.Exists(SaveSystem.FilePath + ".corrupt"),
                "O save corrompido deveria ter sido preservado para diagnóstico.");
        }

        [Test]
        public void Delete_RemoveOArquivo()
        {
            SaveSystem.Save(new PlayerData());
            Assert.IsTrue(SaveSystem.SaveExists());

            SaveSystem.Delete();

            Assert.IsFalse(SaveSystem.SaveExists());
        }

        [Test]
        public void SaveComVersao_GravaAVersaoAtual()
        {
            SaveSystem.Save(new PlayerData());
            Assert.AreEqual(PlayerData.CurrentSaveVersion, SaveSystem.Load().saveVersion);
        }
    }
}

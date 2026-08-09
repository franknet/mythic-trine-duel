using System.Collections.Generic;
using System.IO;
using MythicTrineDuel.Managers;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace MythicTrineDuel.EditorTools
{
    /// <summary>
    /// Ponto único de (re)geração do projeto: arte de placeholder, cartas, estágios, tutorial,
    /// localização, prefabs, cenas e as configurações de Android e iOS.
    ///
    /// Pode rodar pelo menu do Editor ou headless:
    ///   Unity -quit -batchmode -nographics -projectPath . \
    ///         -executeMethod MythicTrineDuel.EditorTools.ProjectSetup.RunAll
    /// </summary>
    public static class ProjectSetup
    {
        public const string ScenesFolder = "Assets/Scenes";
        public const string BundleIdentifier = "com.mythictrine.duel";

        private static readonly string[] RequiredFolders =
        {
            "Assets/Art/Placeholders",
            "Assets/Prefabs/Cards",
            "Assets/Prefabs/Board",
            "Assets/Prefabs/UI",
            "Assets/ScriptableObjects/Cards",
            "Assets/ScriptableObjects/Stages",
            "Assets/ScriptableObjects/Tutorial",
            "Assets/ScriptableObjects/Config",
            "Assets/Resources",
            "Assets/Scenes"
        };

        [MenuItem("Mythic Trine Duel/Regenerar Projeto Completo", priority = 0)]
        public static void RunAll()
        {
            Debug.Log("[MTD] Regenerando o projeto...");

            EnsureFolders();

            if (!ImportTextMeshProEssentials())
            {
                Debug.LogError("[MTD] TextMesh Pro Essentials ausente. Rode ProjectSetup.ImportTMP " +
                               "numa execução separada antes de RunAll — o Unity só reconhece os " +
                               "recursos do TMP após recarregar o domínio.");
                return;
            }

            UIFactory.ResetCache();

            PlaceholderArtGenerator.GenerateAll();

            var cards = CardGenerator.GenerateAll();
            var stages = StageGenerator.GenerateAll(cards);
            var tutorialSteps = TutorialGenerator.GenerateAll(cards);

            var localization = ContentAssetGenerator.GenerateLocalization();
            var cardDatabase = ContentAssetGenerator.GenerateCardDatabase(cards);
            var stageDatabase = ContentAssetGenerator.GenerateStageDatabase(stages);
            ContentAssetGenerator.GenerateGameConfig(cardDatabase, stageDatabase, localization);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            PrefabBuilder.GenerateAll();
            BuildScenes(tutorialSteps);

            ConfigurePlayerSettings();
            ConfigureBuildSettings();
            ConfigureQualitySettings();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[MTD] Concluído: {cards.Count} cartas, {stages.Count} estágios, " +
                      $"{tutorialSteps.Count} passos de tutorial, 7 cenas.");
        }

        [MenuItem("Mythic Trine Duel/Importar TextMesh Pro Essentials", priority = 20)]
        public static void ImportTMP()
        {
            ImportTextMeshProEssentials();
        }

        // ------------------------------------------------------------------ pastas e TMP

        private static void EnsureFolders()
        {
            for (int i = 0; i < RequiredFolders.Length; i++)
            {
                Directory.CreateDirectory(RequiredFolders[i]);
            }
            AssetDatabase.Refresh();
        }

        /// <summary>
        /// Garante que os recursos essenciais do TMP (fonte e shaders padrão) estejam no projeto.
        ///
        /// Eles vivem em <c>Assets/TextMesh Pro/</c> e fazem parte do repositório, então
        /// normalmente já estão presentes e este método não faz nada. Se faltarem, dispara a
        /// importação — que é <b>assíncrona</b>: o Unity só enxerga os assets depois de recarregar
        /// o domínio, por isso é preciso rodar de novo numa segunda execução.
        /// </summary>
        private static bool ImportTextMeshProEssentials()
        {
            if (TMPro.TMP_Settings.instance != null && TMPro.TMP_Settings.defaultFontAsset != null) return true;

            Debug.Log("[MTD] TextMesh Pro Essentials ausente — importando...");
            TMPro.TMP_PackageResourceImporter.ImportResources(true, false, false);
            AssetDatabase.Refresh();

            return TMPro.TMP_Settings.instance != null && TMPro.TMP_Settings.defaultFontAsset != null;
        }

        // ------------------------------------------------------------------ cenas

        private static void BuildScenes(List<MythicTrineDuel.Tutorial.TutorialStepData> tutorialSteps)
        {
            Directory.CreateDirectory(ScenesFolder);

            MenuSceneBuilders.BuildBoot(ScenePath(SceneNames.Boot));
            MenuSceneBuilders.BuildMainMenu(ScenePath(SceneNames.MainMenu));
            MenuSceneBuilders.BuildTraining(ScenePath(SceneNames.Training));
            MenuSceneBuilders.BuildArcade(ScenePath(SceneNames.Arcade));
            MenuSceneBuilders.BuildDeck(ScenePath(SceneNames.Deck));
            MenuSceneBuilders.BuildShop(ScenePath(SceneNames.Shop));
            DuelSceneBuilder.Build(ScenePath(SceneNames.Duel), tutorialSteps);
        }

        public static string ScenePath(string sceneName) => $"{ScenesFolder}/{sceneName}.unity";

        private static void ConfigureBuildSettings()
        {
            // A cena Boot precisa ser a primeira: é ela que instancia os managers persistentes.
            string[] order =
            {
                SceneNames.Boot, SceneNames.MainMenu, SceneNames.Training,
                SceneNames.Arcade, SceneNames.Deck, SceneNames.Shop, SceneNames.Duel
            };

            var scenes = new List<EditorBuildSettingsScene>(order.Length);
            for (int i = 0; i < order.Length; i++)
            {
                string path = ScenePath(order[i]);
                if (File.Exists(path)) scenes.Add(new EditorBuildSettingsScene(path, true));
                else Debug.LogWarning($"[MTD] Cena ausente ao configurar o build: {path}");
            }

            EditorBuildSettings.scenes = scenes.ToArray();

            // A SampleScene do template não faz mais parte do jogo.
            string sample = $"{ScenesFolder}/SampleScene.unity";
            if (File.Exists(sample)) AssetDatabase.DeleteAsset(sample);
        }

        // ------------------------------------------------------------------ plataformas

        /// <summary>Configurações de Player para Android e iOS — o alvo do projeto é mobile retrato.</summary>
        private static void ConfigurePlayerSettings()
        {
            PlayerSettings.companyName = "Mythic Trine";
            PlayerSettings.productName = "Mythic Trine Duel";
            PlayerSettings.bundleVersion = "0.1.0";

            // Retrato travado: o tabuleiro 3x3 e a mão foram desenhados para uma coluna só.
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;

            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, BundleIdentifier);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, BundleIdentifier);

            ConfigureAndroid();
            ConfigureIOS();
        }

        private static void ConfigureAndroid()
        {
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;

            // ARM64 + IL2CPP é o requisito da Google Play para publicação.
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetApiCompatibilityLevel(NamedBuildTarget.Android, ApiCompatibilityLevel.NET_Standard);

            PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.Android.forceInternetPermission = false;
            PlayerSettings.Android.forceSDCardPermission = false;

            // O save é JSON local: nada de rede, nenhuma permissão extra necessária.
            PlayerSettings.SetIl2CppCompilerConfiguration(NamedBuildTarget.Android, Il2CppCompilerConfiguration.Release);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { UnityEngine.Rendering.GraphicsDeviceType.Vulkan, UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3 });
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
        }

        private static void ConfigureIOS()
        {
            PlayerSettings.iOS.targetOSVersionString = "13.0";
            PlayerSettings.iOS.targetDevice = iOSTargetDevice.iPhoneAndiPad;
            PlayerSettings.iOS.appleEnableAutomaticSigning = true;
            PlayerSettings.iOS.requiresFullScreen = true;
            PlayerSettings.iOS.buildNumber = "1";

            PlayerSettings.SetScriptingBackend(NamedBuildTarget.iOS, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetApiCompatibilityLevel(NamedBuildTarget.iOS, ApiCompatibilityLevel.NET_Standard);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.iOS, new[] { UnityEngine.Rendering.GraphicsDeviceType.Metal });
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.iOS, false);
        }

        private static void ConfigureQualitySettings()
        {
            // Jogo de UI 2D: sem sombras, sem anti-aliasing, vsync desligado (o frame rate é
            // travado em 60 por código). Poupa bateria sem custo visual nenhum aqui.
            QualitySettings.vSyncCount = 0;
            QualitySettings.antiAliasing = 0;
            QualitySettings.shadows = ShadowQuality.Disable;
            QualitySettings.skinWeights = SkinWeights.OneBone;
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace MythicTrineDuel.EditorTools
{
    /// <summary>
    /// Builds de Android e iOS por linha de comando:
    ///   Unity -quit -batchmode -nographics -projectPath . \
    ///         -executeMethod MythicTrineDuel.EditorTools.BuildRunner.BuildAndroid
    ///
    /// O build sai em <c>Builds/</c>, fora de Assets, para não entrar no AssetDatabase.
    /// </summary>
    public static class BuildRunner
    {
        public const string OutputFolder = "Builds";

        [MenuItem("Mythic Trine Duel/Build/Android (APK)", priority = 40)]
        public static void BuildAndroid()
        {
            string output = Path.Combine(OutputFolder, "Android", "MythicTrineDuel.apk");
            Run(BuildTarget.Android, BuildTargetGroup.Android, output, BuildOptions.None);
        }

        [MenuItem("Mythic Trine Duel/Build/Android (AAB para a Play Store)", priority = 41)]
        public static void BuildAndroidBundle()
        {
            // O AAB é o formato exigido pela Google Play; o APK serve para instalar direto no aparelho.
            EditorUserBuildSettings.buildAppBundle = true;
            try
            {
                string output = Path.Combine(OutputFolder, "Android", "MythicTrineDuel.aab");
                Run(BuildTarget.Android, BuildTargetGroup.Android, output, BuildOptions.None);
            }
            finally
            {
                EditorUserBuildSettings.buildAppBundle = false;
            }
        }

        /// <summary>
        /// Gera o projeto Xcode do iOS. O .ipa assinado é produzido depois pelo Xcode,
        /// e exige um Apple Developer Team ID configurado nos Player Settings.
        /// </summary>
        [MenuItem("Mythic Trine Duel/Build/iOS (projeto Xcode)", priority = 42)]
        public static void BuildIOS()
        {
            string output = Path.Combine(OutputFolder, "iOS");
            Run(BuildTarget.iOS, BuildTargetGroup.iOS, output, BuildOptions.None);
        }

        private static void Run(BuildTarget target, BuildTargetGroup group, string outputPath, BuildOptions options)
        {
            var scenes = GetEnabledScenes();
            if (scenes.Length == 0)
            {
                Fail("Nenhuma cena habilitada no Build Settings. Rode ProjectSetup.RunAll antes.");
                return;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outputPath)) ?? OutputFolder);

            if (EditorUserBuildSettings.activeBuildTarget != target)
            {
                Debug.Log($"[MTD] Trocando a plataforma ativa para {target}...");
                if (!EditorUserBuildSettings.SwitchActiveBuildTarget(group, target))
                {
                    Fail($"Não foi possível trocar para {target}. O módulo da plataforma está instalado?");
                    return;
                }
            }

            var playerOptions = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = outputPath,
                target = target,
                targetGroup = group,
                options = options
            };

            Debug.Log($"[MTD] Iniciando build {target} → {outputPath}");
            BuildReport report = BuildPipeline.BuildPlayer(playerOptions);
            var summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                // summary.totalSize conta os dados descompactados; o que interessa é o artefato final.
                string size = File.Exists(summary.outputPath)
                    ? $"{new FileInfo(summary.outputPath).Length / (1024f * 1024f):F1} MB"
                    : "pasta";

                Debug.Log($"[MTD] Build {target} concluído: {summary.outputPath} " +
                          $"({size}, {summary.totalTime.TotalSeconds:F0}s)");
                return;
            }

            LogBuildErrors(report);
            Fail($"Build {target} falhou: {summary.result} ({summary.totalErrors} erros).");
        }

        private static void LogBuildErrors(BuildReport report)
        {
            foreach (var step in report.steps)
            {
                foreach (var message in step.messages)
                {
                    if (message.type == LogType.Error || message.type == LogType.Exception)
                        Debug.LogError($"[MTD][{step.name}] {message.content}");
                }
            }
        }

        private static string[] GetEnabledScenes()
        {
            var scenes = new List<string>();
            foreach (var scene in EditorBuildSettings.scenes)
            {
                if (scene.enabled && File.Exists(scene.path)) scenes.Add(scene.path);
            }
            return scenes.ToArray();
        }

        /// <summary>Em batchmode, sair com código diferente de zero é o que faz o script de shell falhar.</summary>
        private static void Fail(string message)
        {
            Debug.LogError($"[MTD] {message}");
            if (Application.isBatchMode) EditorApplication.Exit(1);
            else throw new Exception(message);
        }
    }
}

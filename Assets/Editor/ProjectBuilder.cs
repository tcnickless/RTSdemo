using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Riverhold.EditorTools
{
    /// <summary>Editor automation: project settings, resources, empty boot scene and WebGL build.</summary>
    public static class ProjectBuilder
    {
        const string ScenePath = "Assets/Scenes/Main.unity";
        const string OpaquePath = "Assets/Resources/MatOpaque.mat";
        const string TransparentPath = "Assets/Resources/MatTransparent.mat";

        [MenuItem("Riverhold/Setup Project")]
        public static void SetupProject()
        {
            Directory.CreateDirectory("Assets/Scenes");
            Directory.CreateDirectory("Assets/Resources");

            if (!File.Exists(ScenePath))
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                EditorSceneManager.SaveScene(scene, ScenePath);
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

            PlayerSettings.companyName = "Riverhold Games";
            PlayerSettings.productName = "Riverhold";
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.colorSpace = ColorSpace.Gamma;

            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.FullWithStacktrace;
            PlayerSettings.WebGL.template = "PROJECT:Riverhold";
            // All scene content is instantiated at runtime with AddComponent; keeping engine classes avoids
            // native stripping issues (e.g. MonoScript / collider classes needed by primitive helpers).
            PlayerSettings.stripEngineCode = false;
            PlayerSettings.SplashScreen.show = false;

            EnsureMaterials();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Riverhold] Project setup complete.");
        }

        static void EnsureMaterials()
        {
            var standard = Shader.Find("Standard");
            if (standard == null) throw new Exception("Standard shader not found.");

            if (!File.Exists(OpaquePath))
            {
                var m = new Material(standard);
                m.name = "MatOpaque";
                m.color = Color.white;
                m.SetFloat("_Glossiness", 0.15f);
                m.SetFloat("_Metallic", 0f);
                AssetDatabase.CreateAsset(m, OpaquePath);
            }
            if (!File.Exists(TransparentPath))
            {
                var m = new Material(standard);
                m.name = "MatTransparent";
                m.color = Color.white;
                m.SetFloat("_Glossiness", 0.1f);
                m.SetFloat("_Metallic", 0f);
                m.SetFloat("_Mode", 3f);
                m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                m.SetInt("_ZWrite", 0);
                m.DisableKeyword("_ALPHATEST_ON");
                m.EnableKeyword("_ALPHABLEND_ON");
                m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                m.renderQueue = 3000;
                AssetDatabase.CreateAsset(m, TransparentPath);
            }
        }

        [MenuItem("Riverhold/Build WebGL (itch.io)")]
        public static void BuildWebGL()
        {
            SetupProject();

            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Builds", "WebGL"));
            if (Directory.Exists(outDir)) Directory.Delete(outDir, true);
            Directory.CreateDirectory(outDir);

            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = outDir,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(options);
            Debug.Log("[Riverhold] WebGL build result: " + report.summary.result + " | bytes=" + report.summary.totalSize + " | time=" + report.summary.totalTime);
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
                throw new Exception("WebGL build failed: " + report.summary.result);
        }
    }
}

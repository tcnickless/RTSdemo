using System;
using System.IO;
using System.Text;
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

        [MenuItem("Riverhold/Build WebGL + Deploy to itch.io")]
        public static void BuildWebGL()
        {
            BuildWebGLInternal(true);
        }

        [MenuItem("Riverhold/Build WebGL (no deploy)")]
        public static void BuildWebGLNoDeploy()
        {
            BuildWebGLInternal(false);
        }

        static void BuildWebGLInternal(bool deployToItch)
        {
            SetupProject();

            string repoRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string outDir = Path.Combine(repoRoot, "Builds", "WebGL");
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

            if (deployToItch) DeployToItch(repoRoot);
        }

        /// <summary>
        /// Runs tools/publish-itch.ps1 after a successful build: repackages the zip and pushes it to
        /// neomordred/riverhold:html5 with butler. A missing butler/credentials skips the deploy cleanly;
        /// a real packaging or upload failure is logged and fails batch-mode builds.
        /// </summary>
        static void DeployToItch(string repoRoot)
        {
            string script = Path.Combine(repoRoot, "tools", "publish-itch.ps1");
            if (!File.Exists(script))
            {
                Debug.LogWarning("[Riverhold] tools/publish-itch.ps1 not found; skipping itch.io deployment.");
                return;
            }

            Debug.Log("[Riverhold] Publishing WebGL build to itch.io...");
            var psi = new System.Diagnostics.ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = "-NoProfile -ExecutionPolicy Bypass -File \"" + script + "\"",
                WorkingDirectory = repoRoot,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8
            };

            string stdout, stderr;
            int exitCode;
            try
            {
                using (var process = new System.Diagnostics.Process { StartInfo = psi })
                {
                    process.Start();
                    stdout = process.StandardOutput.ReadToEnd();
                    stderr = process.StandardError.ReadToEnd();
                    process.WaitForExit();
                    exitCode = process.ExitCode;
                }
            }
            catch (Exception e)
            {
                Debug.LogError("[Riverhold] Could not launch tools/publish-itch.ps1: " + e.Message);
                if (Application.isBatchMode) throw;
                return;
            }

            if (!string.IsNullOrEmpty(stdout))
            {
                foreach (string line in stdout.Replace("\r", "").Split('\n'))
                    if (line.Trim().Length > 0) Debug.Log("[itch] " + line);
            }
            if (!string.IsNullOrEmpty(stderr))
            {
                foreach (string line in stderr.Replace("\r", "").Split('\n'))
                    if (line.Trim().Length > 0) Debug.LogWarning("[itch] " + line);
            }

            if (exitCode == 0)
            {
                Debug.Log("[Riverhold] itch.io deployment finished: https://neomordred.itch.io/riverhold");
            }
            else if (exitCode == 3)
            {
                Debug.LogWarning("[Riverhold] itch.io deployment skipped: butler or its credentials are not available on this machine. The build is still in Builds/WebGL and dist/.");
            }
            else
            {
                string message = "[Riverhold] itch.io deployment failed (exit code " + exitCode + "). The WebGL build itself succeeded, but it was NOT published.";
                Debug.LogError(message);
                if (Application.isBatchMode) throw new Exception(message);
            }
        }
    }
}

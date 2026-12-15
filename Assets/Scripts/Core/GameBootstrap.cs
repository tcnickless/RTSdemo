using UnityEngine;

namespace Riverhold
{
    /// <summary>Scene entry point. Safe to drop on an empty scene; everything else is built at runtime.</summary>
    public class GameBootstrap : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoBoot()
        {
            if (FindFirstObjectByType<GameBootstrap>() != null) return;
            var go = new GameObject("GameBootstrap");
            go.AddComponent<GameBootstrap>();
        }

        void Awake()
        {
            if (GameManager.I != null) return;
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 1;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            var gm = gameObject.AddComponent<GameManager>();
            gm.Bootstrap();
        }

        // Called from the browser test harness; harmless in normal play.
        public void DebugCommand(string command)
        {
            if (GameManager.I != null && GameManager.I.debugBridge != null)
                GameManager.I.debugBridge.Execute(command);
        }
    }
}

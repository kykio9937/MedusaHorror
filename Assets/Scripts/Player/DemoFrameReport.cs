using System;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Profiling;

namespace MedusaHorror.Player
{
    // 按场景采集，切场景或退出时才写文件。直方图以毫秒为单位。
    public sealed class DemoFrameReport : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void StartCapture()
        {
            var args = Environment.GetCommandLineArgs();
            if (Array.IndexOf(args, "-demoPerf") < 0 && Array.IndexOf(args, "-handsCheck") < 0) return;
            var go = new GameObject("DemoFrameReport");
            DontDestroyOnLoad(go);
            go.AddComponent<DemoFrameReport>();
        }

        readonly int[] bins = new int[1002];
        int count, slow;
        double elapsed;
        float worst;
        long peak;
        string scene, path;

        void Awake()
        {
            path = Path.Combine(Application.persistentDataPath, "DemoPerf_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".csv");
            scene = SceneManager.GetActiveScene().name;
            SceneManager.activeSceneChanged += Changed;
            Debug.Log("[DemoPerf] " + path + " GPU=" + SystemInfo.graphicsDeviceName);
        }

        void Update()
        {
            if (!Application.isFocused && !Application.runInBackground) return;
            float ms = Time.unscaledDeltaTime * 1000f;
            if (ms <= 0f) return;
            bins[Mathf.Min(1001, Mathf.CeilToInt(ms))]++;
            count++;
            elapsed += ms;
            if (ms > 33.33334f) slow++;
            worst = Mathf.Max(worst, ms);
            if (count == 1 || count % 30 == 0)
                peak = Math.Max(peak, Profiler.GetTotalAllocatedMemoryLong());
        }

        void Changed(Scene oldScene, Scene next)
        {
            Flush();
            scene = next.name;
        }

        void OnDestroy()
        {
            SceneManager.activeSceneChanged -= Changed;
            Flush();
        }

        void Flush()
        {
            if (count == 0) return;
            int sum = 0, p95 = 0;
            for (; p95 < bins.Length; p95++)
            {
                sum += bins[p95];
                if (sum >= count * .95) break;
            }
            string row = FormattableString.Invariant($"\"{scene}\",{count},{1000*count/elapsed:F1},{p95},{worst:F2},{slow},{peak/1048576.0:F1}");
            Debug.Log("[DemoPerf] " + row);
            try
            {
                string header = File.Exists(path) ? "" : "scene,frames,avgFPS,p95ms_capped1001,maxMs,over33ms,sampledUnityMB\n";
                File.AppendAllText(path, header + row + "\n");
            }
            catch (Exception e) { Debug.LogWarning("[DemoPerf] " + e.Message); }
            Array.Clear(bins,0,bins.Length);
            elapsed = worst = count = slow = 0;
            peak = 0;
        }
    }
}

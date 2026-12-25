using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class WalkBoot
{
    static WalkBoot()
    {
        EditorApplication.playModeStateChanged += state =>
        {
            if (!SessionState.GetBool("walk", false)) return;
            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
                    SceneManager.sceneLoaded += DisableRealtimeProbes;
                var go = new GameObject("WalkCheck");
                Object.DontDestroyOnLoad(go);
                go.AddComponent<NeonWalkCheck>();
            }
            if (state == PlayModeStateChange.EnteredEditMode)
            {
                SceneManager.sceneLoaded -= DisableRealtimeProbes;
                SessionState.SetBool("walk", false);
                EditorApplication.Exit(SessionState.GetInt("walk.code", 2));
            }
        };
    }

    // 仅无图形设备的批处理检查禁用反射，游戏及正常 Play Mode 保留。
    static void DisableRealtimeProbes(Scene scene, LoadSceneMode mode)
    {
        foreach (var probe in Object.FindObjectsOfType<ReflectionProbe>(true))
        {
            if (probe.mode != UnityEngine.Rendering.ReflectionProbeMode.Realtime) continue;
            probe.enabled = false;
            probe.mode = UnityEngine.Rendering.ReflectionProbeMode.Baked;
        }
    }

    public static void Run()
    {
        SessionState.SetBool("walk", true);
        EditorApplication.isPlaying = true;
    }
}

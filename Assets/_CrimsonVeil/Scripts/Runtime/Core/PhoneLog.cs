using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CrimsonVeil.Core
{
    /// <summary>
    /// A phone's development build sends its log to the computer that built it, over the Wi-Fi (v0.205.5: the game
    /// stood on the menu's last picture on the phone, its sounds playing, and there was no cable to read the log by).
    /// Every line the game logs, and once a second how it runs - the scene, the frames drawn since, how long they took -
    /// so a stuck main thread shows as the beats stopping, a slow one as their numbers. The address is written into the
    /// build by <c>AndroidBuild.Development</c> (Resources/PhoneLogHost); a release build has none and sends nothing.
    /// </summary>
    public sealed class PhoneLog : MonoBehaviour
    {
        static readonly ConcurrentQueue<string> lines = new ConcurrentQueue<string>();
        static string url;
        static Thread sender;
        static volatile int frames;
        static volatile string scene = "";
        static float worst, sum;
        static int beat;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            if (!Debug.isDebugBuild) return;
            var host = Resources.Load<TextAsset>("PhoneLogHost");
            if (host == null || string.IsNullOrWhiteSpace(host.text)) return;
            url = "http://" + host.text.Trim() + "/log";
            Application.logMessageReceivedThreaded += (msg, stack, type) =>
            {
                var s = $"[{type}] {msg}";
                if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) s += "\n" + stack;
                lines.Enqueue(s);
            };
            lines.Enqueue($"[boot] {SystemInfo.deviceModel} | {SystemInfo.graphicsDeviceName} | {SystemInfo.graphicsDeviceType} {SystemInfo.graphicsDeviceVersion} | " +
                          $"shader {SystemInfo.graphicsShaderLevel} | mem {SystemInfo.systemMemorySize} MB | screen {Screen.width}x{Screen.height} | " +
                          $"quality {QualitySettings.GetQualityLevel()} {(QualitySettings.names.Length > 0 ? QualitySettings.names[QualitySettings.GetQualityLevel()] : "-")} | " +
                          $"pipeline {(QualitySettings.renderPipeline != null ? QualitySettings.renderPipeline.name : "none")}");
            SceneManager.sceneLoaded += (s, m) => { scene = s.name; lines.Enqueue("[scene] loaded " + s.name); };
            var go = new GameObject("PhoneLog");
            DontDestroyOnLoad(go);
            go.hideFlags = HideFlags.HideInHierarchy;
            go.AddComponent<PhoneLog>();
            sender = new Thread(Send) { IsBackground = true, Name = "PhoneLog" };
            sender.Start();
        }

        float next;

        void Update()
        {
            frames++;
            float dt = Time.unscaledDeltaTime * 1000f;
            sum += dt; worst = Mathf.Max(worst, dt);
            if (Time.realtimeSinceStartup < next) return;
            next = Time.realtimeSinceStartup + 1f;
            int n = Mathf.Max(1, frames);
            var cam = Camera.main;
            lines.Enqueue($"[beat {beat++}] {SceneManager.GetActiveScene().name} | {n} frames, avg {sum / n:F0} ms, worst {worst:F0} ms | " +
                          $"cameras {Camera.allCamerasCount}, main {(cam != null ? cam.name + (cam.enabled ? "" : " (off)") : "none")} | timeScale {Time.timeScale:F2}");
            frames = 0; sum = 0f; worst = 0f;
        }

        static void Send()
        {
            int lastFrames = -1, still = 0;
            while (true)
            {
                Thread.Sleep(500);
                // (the main thread's own beats stop if it is stuck: say so from here)
                if (frames == lastFrames) { if (++still == 6) lines.Enqueue("[watch] no frame for 3 s (main thread stuck?) in " + scene); }
                else still = 0;
                lastFrames = frames;
                if (lines.IsEmpty) continue;
                var sb = new StringBuilder();
                while (sb.Length < 60000 && lines.TryDequeue(out var l)) sb.Append(l).Append('\n');
                try
                {
                    var req = (HttpWebRequest)WebRequest.Create(url);
                    req.Method = "POST";
                    req.Timeout = 3000;
                    req.ContentType = "text/plain; charset=utf-8";
                    var bytes = Encoding.UTF8.GetBytes(sb.ToString());
                    using (var s = req.GetRequestStream()) s.Write(bytes, 0, bytes.Length);
                    using (req.GetResponse()) { }
                }
                catch (Exception)
                {
                    // (the computer not listening: the lines are dropped, the game goes on)
                }
            }
        }
    }
}

using System;
using System.Net.Sockets;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace CrimsonVeil.EditorTools
{
    /// <summary>
    /// Keeps the editor joined to the local MCP server Claude works through. MCP for Unity starts and joins it once, as
    /// the editor opens; a server that came up later (or came back after a restart) waited for a click on Connect in
    /// its window. Here, every few seconds: the server is up on 127.0.0.1:8080 and the bridge is not running - it is
    /// started (the same call as that Connect button). Reached through reflection, so the game's code does not depend
    /// on the plugin.
    /// </summary>
    [InitializeOnLoad]
    static class McpAutoReconnect
    {
        const string Host = "127.0.0.1";
        const int Port = 8080;
        const double Every = 5.0;
        static double next;
        static bool starting;

        static McpAutoReconnect()
        {
            if (Application.isBatchMode) return;
            next = EditorApplication.timeSinceStartup + 3.0;
            EditorApplication.update += Tick;
        }

        static void Tick()
        {
            if (starting || EditorApplication.timeSinceStartup < next) return;
            next = EditorApplication.timeSinceStartup + Every;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            try
            {
                var locator = Type.GetType("MCPForUnity.Editor.Services.MCPServiceLocator, MCPForUnity.Editor");
                if (locator == null) return;
                if (Running(locator) || !ServerUp()) return;
                var bridge = locator.GetProperty("Bridge", BindingFlags.Public | BindingFlags.Static)?.GetValue(null);
                var start = bridge?.GetType().GetMethod("StartAsync", Type.EmptyTypes);
                if (start == null) return;
                starting = true;
                Debug.Log("[mcp] the server is up and the editor not joined to it: joining");
                var task = start.Invoke(bridge, null) as System.Threading.Tasks.Task;
                if (task == null) { starting = false; return; }
                task.ContinueWith(_ => starting = false);
            }
            catch (Exception e)
            {
                starting = false;
                Debug.LogWarning("[mcp] auto-join failed: " + e.Message);
                next = EditorApplication.timeSinceStartup + 60.0;
            }
        }

        static bool Running(Type locator)
        {
            var manager = locator.GetProperty("TransportManager", BindingFlags.Public | BindingFlags.Static)?.GetValue(null);
            var modeType = Type.GetType("MCPForUnity.Editor.Services.Transport.TransportMode, MCPForUnity.Editor")
                           ?? FindType("TransportMode");
            if (manager == null || modeType == null) return true;   // (can't tell: leave it alone)
            var isRunning = manager.GetType().GetMethod("IsRunning", new[] { modeType });
            if (isRunning == null) return true;
            return (bool)isRunning.Invoke(manager, new[] { Enum.Parse(modeType, "Http") });
        }

        static Type FindType(string name)
        {
            foreach (var a in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (a.GetName().Name != "MCPForUnity.Editor") continue;
                foreach (var t in a.GetTypes()) if (t.Name == name && t.IsEnum) return t;
            }
            return null;
        }

        static bool ServerUp()
        {
            try
            {
                using var c = new TcpClient();
                var r = c.BeginConnect(Host, Port, null, null);
                bool ok = r.AsyncWaitHandle.WaitOne(150) && c.Connected;
                if (ok) c.EndConnect(r);
                return ok;
            }
            catch { return false; }
        }
    }
}

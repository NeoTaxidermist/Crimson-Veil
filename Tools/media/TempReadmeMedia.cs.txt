using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using CrimsonVeil.Combat;
using CrimsonVeil.Player;
using CrimsonVeil.Veil;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace CrimsonVeil.Tests
{
    /// <summary>TEMPORARY (do not commit): the README's pictures - the moves as frame folders (for GIFs), a portrait of
    /// every creature and boss, the hero and the world - through the game's own camera look.</summary>
    public class TempReadmeMedia
    {
        public static string Root = Path.Combine(Path.GetTempPath(), "cv_media", "readme");
        const string Prefabs = "Assets/_CrimsonVeil/LevelKit/Prefabs/";
        const int Fps = 30;

        GameObject player, props;
        ScriptedInput input;
        PlayerController controller;
        VeilController veil;
        PlayerHealth health;
        Camera cam;
        float camDist, ground, x0;
        Material ink;
        float follow = 0.15f;

        [TearDown]
        public void TearDown()
        {
            Time.captureFramerate = 0;
            DormancyWatch.Enabled = true;
            if (cam != null) Object.Destroy(cam.gameObject);
        }

        IEnumerator Room(string scene = "ButcherRoom", bool keepCreatures = false)
        {
            Application.runInBackground = true;
            DormancyWatch.Enabled = false;
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/_CrimsonVeil/Scenes/" + scene + ".unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            controller = Object.FindAnyObjectByType<PlayerController>();
            player = controller.gameObject;
            var reader = player.GetComponent<PlayerInputReader>();
            if (reader != null) Object.Destroy(reader);
            input = player.AddComponent<ScriptedInput>();
            controller.InputSource = input;
            veil = player.GetComponent<VeilController>();
            var f = typeof(VeilController).GetField("input", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (f != null && f.FieldType.IsAssignableFrom(typeof(ScriptedInput))) f.SetValue(veil, input);
            foreach (VeilForm v in Enum.GetValues(typeof(VeilForm))) if (v != VeilForm.Flow) veil.Unlock(v);
            health = player.GetComponent<PlayerHealth>();
            if (!keepCreatures)
            {
                foreach (var c in Object.FindObjectsByType<CreatureBase>(FindObjectsSortMode.None)) Object.Destroy(c.gameObject);
                foreach (var c in Object.FindObjectsByType<Enemy>(FindObjectsSortMode.None)) Object.Destroy(c.gameObject);
                foreach (var c in Object.FindObjectsByType<ButcherCarcass>(FindObjectsSortMode.None)) Object.Destroy(c.gameObject);
            }
            var main = Camera.main;
            var go = Object.Instantiate(main.gameObject);
            foreach (var mb in go.GetComponents<MonoBehaviour>()) mb.enabled = false;
            foreach (var l in go.GetComponents<AudioListener>()) l.enabled = false;
            cam = go.GetComponent<Camera>();
            cam.enabled = false;
            camDist = Mathf.Abs(main.transform.position.z - player.transform.position.z);
            ink = AssetDatabase.LoadAssetAtPath<Material>("Assets/_CrimsonVeil/Materials/InkPlay.mat");
            props = new GameObject("Props");
            float end = Time.realtimeSinceStartup + 1.5f;
            while (Time.realtimeSinceStartup < end) yield return null;
            ground = player.transform.position.y;
            x0 = player.transform.position.x;
        }

        GameObject Box(Vector3 centre, Vector3 size)
        {
            var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
            b.transform.SetParent(props.transform);
            b.transform.position = centre;
            b.transform.localScale = size;
            if (ink != null) b.GetComponent<Renderer>().sharedMaterial = ink;
            return b;
        }

        GameObject Spawn(string prefab, Vector3 at)
        {
            var holder = new GameObject("Holder"); holder.SetActive(false);
            var go = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + prefab + ".prefab"), holder.transform);
            go.transform.position = at;
            go.transform.SetParent(null, true);
            Object.Destroy(holder);
            go.SetActive(true);
            return go;
        }

        IEnumerator Teleport(Vector3 at)
        {
            controller.Teleport(at);
            input.moveX = 0f; input.aimY = 0f; input.stand = false; input.held = null;
            float end = Time.realtimeSinceStartup + 0.6f;
            while (Time.realtimeSinceStartup < end) yield return null;
        }

        Vector3 Hero() => player.transform.position;

        static void Add(List<(float, Action)> c, float t, Action a) => c.Add((t, a));

        void Render(int w, int h, Vector3 at, float zoom, float yaw, string file, bool jpg)
        {
            float d = camDist * zoom;
            var rot = Quaternion.Euler(0f, yaw, 0f);
            cam.transform.SetPositionAndRotation(at + rot * new Vector3(0f, 0f, -d), rot);
            var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default, 4);
            cam.targetTexture = rt;
            cam.Render();
            cam.targetTexture = null;
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            File.WriteAllBytes(file, jpg ? tex.EncodeToJPG(92) : tex.EncodeToPNG());
            Object.Destroy(tex);
        }

        /// <summary>Records a clip's frames (800x450) for a GIF; the camera follows <paramref name="focus"/>.</summary>
        IEnumerator Clip(string name, float seconds, Func<Vector3> focus, float zoom, List<(float t, Action a)> cues, Action tick = null, float yaw = 0f)
        {
            string dir = Path.Combine(Root, "moves", name);
            if (Directory.Exists(dir)) foreach (var old in Directory.GetFiles(dir, "*.png")) File.Delete(old);
            Directory.CreateDirectory(dir);
            cues.Sort((x, y) => x.t.CompareTo(y.t));
            int next = 0, frames = Mathf.RoundToInt(seconds * Fps);
            Vector3 at = focus();
            var waitEnd = new WaitForEndOfFrame();
            Time.captureFramerate = Fps;
            for (int fr = 0; fr < frames; fr++)
            {
                float t = fr / (float)Fps;
                while (next < cues.Count && cues[next].t <= t) { cues[next].a(); next++; }
                tick?.Invoke();
                if (health.Model != null && health.Model.Current < health.Model.Max) health.Model.Restore();
                yield return waitEnd;
                at = fr == 0 ? focus() : Vector3.Lerp(at, focus(), follow);
                Render(800, 450, at + Vector3.up * 0.9f, zoom, yaw, Path.Combine(dir, $"f{fr:0000}.png"), false);
            }
            Time.captureFramerate = 0;
            input.moveX = 0f; input.held = null; input.aimY = 0f; input.jumpHeld = false; input.stand = false;
            Debug.Log($"README clip {name} {frames}");
        }

        // ---- the moves --------------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator M01_Moves()
        {
            yield return Room();
            var c = new List<(float, Action)>();
            // beh: a walk into a run
            yield return Teleport(new Vector3(x0 - 4f, ground + 0.05f, 0f));
            Add(c, 0.2f, () => input.moveX = 0.35f);
            Add(c, 1.9f, () => input.moveX = 1f);
            Add(c, 3.6f, () => input.moveX = 0f);
            yield return Clip("beh", 4.4f, Hero, 0.45f, c);
            // otocka: a run, then round
            yield return Teleport(new Vector3(x0 - 4f, ground + 0.05f, 0f));
            c = new List<(float, Action)>();
            Add(c, 0.1f, () => input.moveX = 1f);
            Add(c, 1.2f, () => input.moveX = -1f);
            Add(c, 2.6f, () => input.moveX = 0f);
            yield return Clip("otocka", 3.4f, Hero, 0.45f, c);
            // skok: the double jump with its somersault
            yield return Teleport(new Vector3(x0 - 4f, ground + 0.05f, 0f));
            c = new List<(float, Action)>();
            Add(c, 0.1f, () => input.moveX = 0.8f);
            Add(c, 0.4f, () => { input.jump = true; input.jumpHeld = true; });
            Add(c, 0.75f, () => input.jumpHeld = false);
            Add(c, 0.95f, () => { input.jump = true; input.jumpHeld = true; });
            Add(c, 1.4f, () => input.jumpHeld = false);
            Add(c, 2.2f, () => input.moveX = 0f);
            yield return Clip("skok", 3.0f, Hero, 0.55f, c);
            // dash
            yield return Teleport(new Vector3(x0 - 5f, ground + 0.05f, 0f));
            c = new List<(float, Action)>();
            Add(c, 0.1f, () => input.moveX = 1f);
            Add(c, 0.7f, () => input.dash = true);
            Add(c, 1.8f, () => input.moveX = 0f);
            yield return Clip("dash", 2.6f, Hero, 0.55f, c);
            // sala: the scarf at rest
            yield return Teleport(new Vector3(x0, ground + 0.05f, 0f));
            yield return Clip("sala", 4f, () => Hero() + Vector3.left * 1.2f, 0.4f, new List<(float, Action)>());
        }

        [UnityTest]
        public IEnumerator M02_Drops()
        {
            yield return Room();
            // a deck 10 m up where nothing is overhead (the room has a ceiling over part of it)
            float best = x0, bestRun = 0f, run = 0f;
            var log = new System.Text.StringBuilder();
            for (float x = x0 - 25f; x <= x0 + 25f; x += 1f)
            {
                bool clear = !Physics.Raycast(new Vector3(x, ground + 0.5f, 0f), Vector3.up, out var hit, 13f, ~0, QueryTriggerInteraction.Ignore);
                log.Append(clear ? '.' : '#');
                run = clear ? run + 1f : 0f;
                if (run > bestRun) { bestRun = run; best = x; }
            }
            Debug.Log($"README overhead {log} best end {best - x0:F0} run {bestRun}");
            float deckR = best - 1f, deckL = deckR - 5f, top = ground + 10f;
            Box(new Vector3((deckL + deckR) * 0.5f, top - 0.5f, 0f), new Vector3(deckR - deckL, 1f, 4f));
            // dopad: stepping off the deck's edge - 10 m down, the knees take it
            yield return Teleport(new Vector3(deckL + 0.6f, top + 0.05f, 0f));
            Debug.Log($"README deck {deckL - x0:F0}..{deckR - x0:F0} hero at {Hero().y - ground:F1} m");
            var c = new List<(float, Action)>();
            Add(c, 0.3f, () => input.moveX = -0.3f);
            Add(c, 0.9f, () => input.moveX = 0f);
            follow = 0.6f;
            yield return Clip("dopad", 4.4f, Hero, 1.0f, c);
            // kotoul: off the deck at a run - he rolls out of it
            yield return Teleport(new Vector3(deckL + 1.5f, top + 0.05f, 0f));
            c = new List<(float, Action)>();
            Add(c, 0.1f, () => input.moveX = -0.7f);
            Add(c, 3.4f, () => input.moveX = 0f);
            yield return Clip("kotoul", 4.2f, Hero, 1.0f, c);
            follow = 0.15f;
        }

        [UnityTest]
        public IEnumerator M03_LedgeTunnelSlide()
        {
            yield return Room();
            // a block higher than a jump to his right; a low tunnel to his left
            float bl = x0 + 3.5f, br = x0 + 7f, bt = ground + 4.2f;
            Box(new Vector3((bl + br) * 0.5f, ground + 2.1f, 0f), new Vector3(br - bl, 4.2f, 4f));
            float tl = x0 - 12f, tr = x0 - 6f, tb = ground + 1.35f;
            Box(new Vector3((tl + tr) * 0.5f, tb + 0.75f, 0f), new Vector3(tr - tl, 1.5f, 4f));
            // hrana: run at the block, jump, catch the lip, climb up
            yield return Teleport(new Vector3(bl - 3f, ground + 0.05f, 0f));
            var c = new List<(float, Action)>();
            Add(c, 0.1f, () => input.moveX = 0.6f);
            Add(c, 0.4f, () => { input.jump = true; input.jumpHeld = true; });
            Add(c, 1.0f, () => { input.jumpHeld = false; input.moveX = 0f; });
            Add(c, 1.9f, () => input.aimY = 1f);
            Add(c, 3.2f, () => input.aimY = 0f);
            yield return Clip("hrana", 3.8f, Hero, 0.6f, c);
            // krceni: crouched, crawling into the tunnel
            yield return Teleport(new Vector3(tr + 2.5f, ground + 0.05f, 0f));
            c = new List<(float, Action)>();
            Add(c, 0.2f, () => input.aimY = -1f);
            Add(c, 0.6f, () => input.moveX = -1f);
            Add(c, 3.2f, () => input.moveX = 0f);
            yield return Clip("krceni", 3.6f, Hero, 0.45f, c);
            // skluz: from a run, down + dash, into the tunnel
            yield return Teleport(new Vector3(tr + 8f, ground + 0.05f, 0f));
            c = new List<(float, Action)>();
            Add(c, 0.1f, () => input.moveX = -1f);
            Add(c, 0.8f, () => { input.aimY = -1f; input.dash = true; });
            Add(c, 2.2f, () => input.moveX = 0f);
            yield return Clip("skluz", 2.8f, Hero, 0.5f, c);
        }

        [UnityTest]
        public IEnumerator M04_Weapons()
        {
            yield return Room();
            var c = new List<(float, Action)>();
            // kombo: two sword cuts and the spear's finisher on a wraith
            yield return Teleport(new Vector3(x0, ground + 0.05f, 0f));
            var w = Spawn("Wraith", new Vector3(x0 + 1.9f, ground, 0f));
            w.GetComponent<Enemy>().Brain.Settings.windupTime = 10f;
            Add(c, 0.6f, () => input.cast = VeilForm.Sword);
            int step = 0;
            Action tick = () =>
            {
                if (step >= 2) return;
                if (veil.Combo.Current.step == step && (veil.IsAttacking || veil.Recovering) && veil.FreeIn() <= VeilController.FollowWindow - 0.03f)
                {
                    step++;
                    input.cast = step == 1 ? VeilForm.Sword : VeilForm.Spear;
                }
            };
            yield return Clip("kombo", 3.2f, () => Hero() + Vector3.right * 1.2f, 0.55f, c, tick);
            if (w != null) Object.Destroy(w);
            // bic: two lashes, the second low
            yield return Teleport(new Vector3(x0 - 3f, ground + 0.05f, 0f));
            c = new List<(float, Action)>();
            Add(c, 0.3f, () => input.cast = VeilForm.Whip);
            Add(c, 1.0f, () => input.cast = VeilForm.Whip);
            yield return Clip("bic", 3.0f, () => Hero() + Vector3.right * 2f, 0.65f, c);
            yield return Teleport(new Vector3(x0 - 3f, ground + 0.05f, 0f));
            veil.SetForm(VeilForm.Flow);
            // luk: loosed on the press, then overhead from the spot
            c = new List<(float, Action)>();
            Add(c, 0.3f, () => { input.held = VeilForm.Bow; input.cast = VeilForm.Bow; });
            Add(c, 0.8f, () => input.held = null);
            Add(c, 1.6f, () => { input.stand = true; input.aimY = 1f; });
            Add(c, 1.8f, () => input.cast = VeilForm.Bow);
            Add(c, 2.8f, () => { input.stand = false; input.aimY = 0f; });
            yield return Clip("luk", 3.6f, () => Hero() + Vector3.right * 1.5f, 0.6f, c);
            veil.SetForm(VeilForm.Flow);
            // stit: raised while held, melts back on release
            yield return Teleport(new Vector3(x0 - 3f, ground + 0.05f, 0f));
            c = new List<(float, Action)>();
            Add(c, 0.3f, () => { input.held = VeilForm.Shield; input.cast = VeilForm.Shield; });
            Add(c, 2.2f, () => input.held = null);
            yield return Clip("stit", 3.4f, Hero, 0.5f, c);
            // mireni: a cut up, a blow under the feet from a leap, a thrust up
            yield return Teleport(new Vector3(x0 - 3f, ground + 0.05f, 0f));
            c = new List<(float, Action)>();
            Add(c, 0.2f, () => input.aimY = 1f);
            Add(c, 0.3f, () => input.cast = VeilForm.Sword);
            Add(c, 0.9f, () => input.aimY = 0f);
            Add(c, 1.3f, () => { input.jump = true; input.jumpHeld = true; });
            Add(c, 1.6f, () => { input.aimY = -1f; input.cast = VeilForm.Sword; });
            Add(c, 2.0f, () => { input.aimY = 0f; input.jumpHeld = false; });
            Add(c, 2.7f, () => input.aimY = 1f);
            Add(c, 2.8f, () => input.cast = VeilForm.Spear);
            Add(c, 3.4f, () => input.aimY = 0f);
            yield return Clip("mireni", 4.2f, Hero, 0.6f, c);
            veil.SetForm(VeilForm.Flow);
            // telo: from three-quarters, a walk and a cut
            yield return Teleport(new Vector3(x0 - 3f, ground + 0.05f, 0f));
            c = new List<(float, Action)>();
            Add(c, 0.2f, () => input.moveX = 0.35f);
            Add(c, 1.6f, () => input.moveX = 0f);
            Add(c, 1.9f, () => input.cast = VeilForm.Sword);
            Add(c, 2.5f, () => input.cast = VeilForm.Sword);
            yield return Clip("telo", 3.6f, Hero, 0.45f, c, null, -35f);
        }

        [UnityTest]
        public IEnumerator M05_SwingAndWraith()
        {
            yield return Room();
            // houpani: the whip catches a ring, he swings on it and lets go with a jump
            var ring = Spawn("GrapplePoint", new Vector3(x0 + 3f, ground + 7.5f, 0f));
            yield return Teleport(new Vector3(x0 + 0.5f, ground + 0.05f, 0f));
            var c = new List<(float, Action)>();
            Add(c, 0.2f, () => { input.jump = true; input.jumpHeld = true; });
            Add(c, 0.45f, () => input.cast = VeilForm.Whip);
            Add(c, 0.9f, () => input.jumpHeld = false);
            Add(c, 1.3f, () => input.moveX = 1f);
            Add(c, 2.0f, () => input.moveX = -1f);
            Add(c, 2.7f, () => input.moveX = 1f);
            Add(c, 3.4f, () => input.moveX = -1f);
            Add(c, 4.0f, () => input.moveX = 1f);
            Add(c, 4.4f, () => { input.jump = true; input.jumpHeld = true; });
            Add(c, 4.8f, () => input.jumpHeld = false);
            Add(c, 5.3f, () => input.moveX = 0f);
            yield return Clip("houpani", 6.0f, () => new Vector3((Hero().x + ring.transform.position.x) * 0.5f, (Hero().y + ring.transform.position.y) * 0.5f - 1f, 0f), 0.85f, c);
            Object.Destroy(ring);
            // zjev: a wraith closes in, winds up and strikes - the hero reels
            yield return Teleport(new Vector3(x0, ground + 0.05f, 0f));
            var w = Spawn("Wraith", new Vector3(x0 + 4.5f, ground, 0f));
            w.GetComponent<Enemy>().Brain.Settings.windupTime = 0.5f;
            yield return Clip("zjev", 3.6f, () => (Hero() + w.transform.position) * 0.5f, 0.55f, new List<(float, Action)>());
        }

        // ---- portraits --------------------------------------------------------------------------------------------

        IEnumerator Portrait(string prefab, float y, float fit, float wait = 1.2f, float dx = 2f)
        {
            yield return Room();
            yield return Teleport(new Vector3(x0 - 9f, ground + 0.05f, 0f));
            var go = Spawn(prefab, new Vector3(x0 + dx, ground + y, 0f));
            float end = Time.realtimeSinceStartup + wait;
            while (Time.realtimeSinceStartup < end) yield return null;
            Directory.CreateDirectory(Path.Combine(Root, "enemies"));
            Framed(go, prefab == "HangedMan" ? 2.6f : 4f, 720, 720, Path.Combine(Root, "enemies", prefab + ".png"), fit);
        }

        /// <summary>Frames the thing by its renderers' bounds (ignoring anything taller than <paramref name="maxH"/>,
        /// such as a hanged man's rope) from a three-quarter view, with a margin.</summary>
        void Framed(GameObject go, float maxH, int w, int h, string file, float fit)
        {
            Bounds b = default; bool any = false;
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled || r is ParticleSystemRenderer || r.bounds.size.y > maxH || r.bounds.size.x > maxH * 1.5f) continue;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            if (!any) b = new Bounds(go.transform.position, Vector3.one);
            float aspect = w / (float)h, half = Mathf.Max(b.extents.y, b.extents.x / aspect) * 1.25f * fit;
            float d = half / Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            Debug.Log($"README portrait {go.name} {b.size}");
            Render(w, h, b.center, d / camDist, -25f, file, false);
        }

        [UnityTest] public IEnumerator P01_Wraith() { yield return Portrait("Wraith", 0f, 0.62f); }
        [UnityTest] public IEnumerator P02_ShieldMonk() { yield return Portrait("ShieldMonk", 0f, 0.62f); }
        [UnityTest] public IEnumerator P03_HangedMan() { yield return Portrait("HangedMan", 0f, 2.3f, 3f); }
        [UnityTest] public IEnumerator P04_RootCrawler() { yield return Portrait("RootCrawler", 0f, 0.9f); }
        [UnityTest] public IEnumerator P05_AshMoth() { yield return Portrait("AshMoth", 2f, 1.3f, 1.2f, 6f); }
        [UnityTest] public IEnumerator P06_LanternWisp() { yield return Portrait("LanternWisp", 2f, 1.0f); }
        [UnityTest] public IEnumerator P07_CrowSwarm() { yield return Portrait("CrowSwarm", 2.5f, 1.7f, 0.2f, 6f); }
        [UnityTest] public IEnumerator P08_ShadowDouble() { yield return Portrait("ShadowDouble", 0f, 0.62f); }
        [UnityTest] public IEnumerator P09_PaperKite() { yield return Portrait("PaperKite", 2f, 1.0f); }

        IEnumerator BossPortrait(string scene, string file, float fit)
        {
            yield return Room(scene, true);
            GameObject bossGo = null;
            foreach (var mb in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
                if (mb is IBoss) { bossGo = mb.gameObject; break; }
            yield return Teleport(new Vector3(bossGo.transform.position.x - 14f, ground + 0.05f, 0f));
            float end = Time.realtimeSinceStartup + 0.8f;
            while (Time.realtimeSinceStartup < end) yield return null;
            Directory.CreateDirectory(Path.Combine(Root, "enemies"));
            Framed(bossGo, 14f, 960, 720, Path.Combine(Root, "enemies", file + ".png"), fit);
        }

        [UnityTest] public IEnumerator Q01_Butcher() { yield return BossPortrait("ButcherRoom", "Butcher", 0.68f); }
        [UnityTest] public IEnumerator Q02_Ent() { yield return BossPortrait("EntRoom", "Ent", 0.95f); }
        [UnityTest] public IEnumerator Q03_Executioner() { yield return BossPortrait("ExecutionerRoom", "Executioner", 0.85f); }
        [UnityTest] public IEnumerator Q04_Jester() { yield return BossPortrait("JesterRoom", "Jester", 0.72f); }
        [UnityTest] public IEnumerator Q05_Plague() { yield return BossPortrait("PlagueRoom", "PlagueDoctor", 0.72f); }
        [UnityTest] public IEnumerator Q06_Reaper() { yield return BossPortrait("ReaperRoom", "Reaper", 0.85f); }

        // ---- the hero and the world -------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator W01_World()
        {
            yield return Room("Prototype_Ruins", true);
            Directory.CreateDirectory(Path.Combine(Root, "world"));
            // the hero at the start, near the wraith
            var h = Hero();
            Render(1280, 720, h + new Vector3(0.8f, 1.6f, 0f), 0.55f, 0f, Path.Combine(Root, "world", "hero.png"), false);
            // the level from end to end: four places along it (where the level's floor runs, from its renderers)
            float minX = float.MaxValue, maxX = float.MinValue;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                var b = r.bounds;
                if (b.size.x > 60f || Mathf.Abs(b.center.z) > 3f) continue;
                minX = Mathf.Min(minX, b.min.x); maxX = Mathf.Max(maxX, b.max.x);
            }
            Debug.Log($"README world x {minX:F1}..{maxX:F1}");
            for (int i = 0; i < 4; i++)
            {
                float x = Mathf.Lerp(h.x + 2f, maxX - 12f, i / 3f);
                yield return Teleport(new Vector3(x, h.y + 6f, 0f));
                float end = Time.realtimeSinceStartup + 1.5f;
                while (Time.realtimeSinceStartup < end) yield return null;
                Render(1280, 720, Hero() + new Vector3(1.5f, 2f, 0f), 1.0f, 0f, Path.Combine(Root, "world", (i + 1) + ".png"), false);
            }
        }
    }
}

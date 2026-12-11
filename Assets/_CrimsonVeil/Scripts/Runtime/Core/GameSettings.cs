using System;
using System.Collections.Generic;
using UnityEngine;

namespace CrimsonVeil.Core
{
    /// <summary>
    /// The player's sound and picture settings: the volumes (overall, music, effects), the resolution, the window mode,
    /// vertical sync and the quality. Applied at start and whenever one changes, kept between sessions.
    /// <para>The game has no music or sounds yet: the overall volume drives the listener, and music and effects are
    /// read by whatever plays them (<see cref="MusicLevel"/>, <see cref="EffectsLevel"/>, <see cref="Changed"/>).</para>
    /// </summary>
    public static class GameSettings
    {
        public enum WindowMode { Window, Borderless, Fullscreen }

        public const float DefaultMaster = 1f, DefaultMusic = 0.8f, DefaultEffects = 0.8f;

        /// <summary>
        /// How loud a slider at <paramref name="v"/> (0..1) is played: its square, as the ear hears - a slider
        /// that scaled the sound straight took only 6 dB off at half way, and all the quiet end was crowded into its last
        /// tenth.
        /// </summary>
        public static float Heard(float v) => v * v;

        /// <summary>What the saved volumes mean: 2 since they are heard as <see cref="Heard"/>.</summary>
        public const int VolumesVersion = 2;
        const string Prefix = "CrimsonVeil.Settings.";

        public static float Master { get; private set; } = DefaultMaster;
        public static float Music { get; private set; } = DefaultMusic;
        public static float Effects { get; private set; } = DefaultEffects;
        public static WindowMode Mode { get; private set; } = WindowMode.Borderless;
        public static Vector2Int Resolution { get; private set; }
        public static bool VSync { get; private set; } = true;
        public static int Quality { get; private set; } = -1;
        /// <summary>
        /// Vlastní's items (<see cref="QualityPresets.Detail"/>). Picking a preset copies its items here, so the menu
        /// shows what that preset does and Vlastní starts from it.
        /// </summary>
        public static QualityPresets.Detail Custom { get; private set; } = QualityPresets.Preset(QualityPresets.High);

        /// <summary>
        /// (v0.250.0, for trying the look) Grass over the floor of the bosses' halls (<see cref="CrimsonVeil.World.HallGrass"/>).
        /// Not on the settings' pages: switched in a hall's pause menu and kept at once (<see cref="SetBossGrass"/>).
        /// </summary>
        public static bool BossGrass { get; private set; }

        /// <summary>The halls' grass on or off: in effect at once (<see cref="Changed"/>) and kept for the next time.</summary>
        public static void SetBossGrass(bool on)
        {
            BossGrass = on;
            if (Persist) { PlayerPrefs.SetInt(Prefix + "BossGrass", on ? 1 : 0); PlayerPrefs.Save(); }
            Changed?.Invoke();
        }

        /// <summary>Music's level with the overall volume in it (0..1), for whatever plays music.</summary>
        public static float MusicLevel => Heard(Music);
        /// <summary>The effects' level (0..1); the overall volume is applied by the listener.</summary>
        public static float EffectsLevel => Heard(Effects);

        /// <summary>Something was changed (the volumes, the picture).</summary>
        public static event Action Changed;

        /// <summary>Whether changes are written to the player's settings and applied to the screen (off in tests).</summary>
        public static bool Persist { get; set; } = true;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            Load();
            Apply();
        }

        public static void SetMaster(float v) { Master = Clamp01(v); Commit(); }
        public static void SetMusic(float v) { Music = Clamp01(v); Commit(); }
        public static void SetEffects(float v) { Effects = Clamp01(v); Commit(); }
        public static void SetMode(WindowMode m) { Mode = m; Commit(); }
        public static void SetResolution(Vector2Int r) { Resolution = r; Commit(); }
        public static void SetVSync(bool on) { VSync = on; Commit(); }
        public static void SetQuality(int q)
        {
            Quality = Mathf.Clamp(q, 0, Mathf.Max(0, QualitySettings.names.Length - 1));
            string name = LevelName(Quality);
            if (name != QualityPresets.Custom) Custom = QualityPresets.Preset(name);
            Commit();
        }

        /// <summary>One item changed by the player: the quality becomes Vlastní, with <paramref name="d"/>.</summary>
        public static void SetDetail(QualityPresets.Detail d)
        {
            Custom = QualityPresets.Sanitize(d);
            int c = QualityPresets.IndexOf(QualityPresets.Custom);
            if (c >= 0) Quality = c;
            Commit();
        }

        /// <summary>The items the chosen quality has (shown in the menu): Vlastní's own, or the preset's.</summary>
        public static QualityPresets.Detail ChosenDetail
        {
            get
            {
                string name = LevelName(Quality);
                return name == QualityPresets.Custom ? QualityPresets.Sanitize(Custom) : QualityPresets.Preset(name);
            }
        }

        /// <summary>The menu's name of level <paramref name="q"/> ("" when there is none).</summary>
        public static string LevelName(int q)
        {
            var names = QualitySettings.names;
            return q >= 0 && q < names.Length ? QualityPresets.Label(names[q]) : "";
        }

        public static void ResetSound()
        {
            Master = DefaultMaster; Music = DefaultMusic; Effects = DefaultEffects;
            Commit();
        }

        public static void ResetPicture()
        {
            Mode = WindowMode.Borderless;
            Resolution = Native();
            VSync = true;
            Quality = RecommendedIndex();
            Custom = QualityPresets.Preset(LevelName(Quality));
            Commit();
        }

        /// <summary>The index of the level this computer is offered first (<see cref="QualityPresets.Recommended"/>).</summary>
        public static int RecommendedIndex()
        {
            int i = QualityPresets.IndexOf(QualityPresets.Recommended);
            return i >= 0 ? i : Mathf.Max(0, QualitySettings.names.Length - 1);
        }

        /// <summary>
        /// The saved level, by name (the levels' order may change): a save from before v0.106 held only an index into a
        /// single level, the high one; nothing saved yet - the level this computer is recommended.
        /// </summary>
        public static int SavedQuality(string savedName, bool oldIndexSaved)
        {
            if (!string.IsNullOrEmpty(savedName))
            {
                int i = QualityPresets.IndexOf(savedName);
                if (i >= 0) return i;
            }
            if (oldIndexSaved)
            {
                int high = QualityPresets.IndexOf(QualityPresets.High);
                if (high >= 0) return high;
            }
            return RecommendedIndex();
        }

        static float Clamp01(float v) => float.IsNaN(v) ? 0f : Mathf.Clamp01(v);

        /// <summary>
        /// A setting was changed in the settings: the sound is heard at once (the volume can be tried); the picture and
        /// the saving wait for <see cref="Save"/> (the settings' Uložit), and <see cref="Restore"/> takes it all back.
        /// </summary>
        static void Commit()
        {
            AudioListener.volume = Heard(Master);
            Changed?.Invoke();
        }

        /// <summary>Every setting at one moment (what the settings are opened with, to go back to on Zrušit).</summary>
        public struct Snapshot
        {
            public float master, music, effects;
            public WindowMode mode;
            public Vector2Int resolution;
            public bool vsync;
            public int quality;
            public QualityPresets.Detail custom;
        }

        public static Snapshot Capture() => new Snapshot
        {
            master = Master, music = Music, effects = Effects, mode = Mode, resolution = Resolution, vsync = VSync, quality = Quality, custom = Custom,
        };

        /// <summary>Back to <paramref name="s"/> (nothing is saved).</summary>
        public static void Restore(Snapshot s)
        {
            Master = s.master; Music = s.music; Effects = s.effects;
            Mode = s.mode; Resolution = s.resolution; VSync = s.vsync; Quality = s.quality; Custom = s.custom;
            Commit();
        }

        /// <summary>Keeps the settings (Uložit): saved for the next time and the picture put into effect.</summary>
        public static void Keep()
        {
            Save();
            Apply();
            Changed?.Invoke();
        }

        /// <summary>Puts the settings into effect.</summary>
        public static void Apply()
        {
            AudioListener.volume = Heard(Master);
            // The picture only in the built game: in the editor the quality and vertical sync are the project's own
            // settings, and set from here they were written into it (ProjectSettings/QualitySettings.asset).
            if (!Persist || Application.isEditor) return;
            if (Quality >= 0 && Quality < QualitySettings.names.Length && QualitySettings.GetQualityLevel() != Quality)
                QualitySettings.SetQualityLevel(Quality, true);
            // (Vlastní's own asset, every time: its items may change while the level stays the same)
            if (QualityPresets.Current == QualityPresets.Custom)
                QualityPresets.ApplyDetail(QualitySettings.renderPipeline as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset, Custom);
            QualityPresets.ApplyToCameras();
            QualitySettings.vSyncCount = VSync ? 1 : 0;
            // (not on a phone: its screen is its own - 1920 x 1080 forced on a wider one stretched the whole picture, v0.205.3)
            if (Resolution.x > 0 && Resolution.y > 0 && !Application.isMobilePlatform)
                Screen.SetResolution(Resolution.x, Resolution.y, ToUnity(Mode));
            // (a phone runs a game at 30 frames a second unless the game asks for more; it ignores vSyncCount -
            // the phone's log showed exactly 33 ms a frame, v0.205.6)
            if (Application.isMobilePlatform) Application.targetFrameRate = PhoneFrameRate;
        }

        /// <summary>The frames a second a phone is asked for (its display may do more; 60 keeps it cooler).</summary>
        public const int PhoneFrameRate = 60;

        public static FullScreenMode ToUnity(WindowMode m)
            => m == WindowMode.Window ? FullScreenMode.Windowed
             : m == WindowMode.Fullscreen ? FullScreenMode.ExclusiveFullScreen
             : FullScreenMode.FullScreenWindow;

        public static string Label(WindowMode m)
            => m == WindowMode.Window ? "V okně" : m == WindowMode.Fullscreen ? "Celá obrazovka" : "Celá obrazovka bez okraje";

        public static string Label(Vector2Int r) => r.x + " × " + r.y;

        /// <summary>"80 %".</summary>
        public static string Percent(float v) => Mathf.RoundToInt(Clamp01(v) * 100f) + " %";

        /// <summary>The screen's own resolution (the largest it offers).</summary>
        public static Vector2Int Native()
        {
            var list = Resolutions();
            return list.Count > 0 ? list[list.Count - 1] : new Vector2Int(Screen.currentResolution.width, Screen.currentResolution.height);
        }

        /// <summary>The resolutions the screen offers, each once (not once per refresh rate), smallest first.</summary>
        public static List<Vector2Int> Resolutions()
        {
            var seen = new HashSet<Vector2Int>();
            var list = new List<Vector2Int>();
            foreach (var r in Screen.resolutions)
            {
                var v = new Vector2Int(r.width, r.height);
                if (seen.Add(v)) list.Add(v);
            }
            list.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
            return list;
        }

        /// <summary>The next item round from <paramref name="current"/> (<paramref name="step"/> +1 / -1), wrapping.</summary>
        public static int Cycle(int current, int count, int step)
        {
            if (count <= 0) return 0;
            int i = (current + step) % count;
            return i < 0 ? i + count : i;
        }

        public static void Save()
        {
            if (!Persist) return;
            PlayerPrefs.SetFloat(Prefix + "Master", Master);
            PlayerPrefs.SetFloat(Prefix + "Music", Music);
            PlayerPrefs.SetFloat(Prefix + "Effects", Effects);
            PlayerPrefs.SetInt(Prefix + "Volumes", VolumesVersion);
            PlayerPrefs.SetInt(Prefix + "Mode", (int)Mode);
            PlayerPrefs.SetInt(Prefix + "Width", Resolution.x);
            PlayerPrefs.SetInt(Prefix + "Height", Resolution.y);
            PlayerPrefs.SetInt(Prefix + "VSync", VSync ? 1 : 0);
            var names = QualitySettings.names;
            if (Quality >= 0 && Quality < names.Length) PlayerPrefs.SetString(Prefix + "QualityName", QualityPresets.Label(names[Quality]));
            PlayerPrefs.SetInt(Prefix + "Custom.AO", Custom.ambientOcclusion ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "Custom.AA", (int)Custom.antiAliasing);
            PlayerPrefs.SetFloat(Prefix + "Custom.Scale", Custom.renderScale);
            PlayerPrefs.SetInt(Prefix + "Custom.Shadows", Custom.shadows);
            PlayerPrefs.Save();
        }

        public static void Load()
        {
            if (!Persist) { Defaults(); return; }
            Master = Clamp01(PlayerPrefs.GetFloat(Prefix + "Master", DefaultMaster));
            Music = Clamp01(PlayerPrefs.GetFloat(Prefix + "Music", DefaultMusic));
            Effects = Clamp01(PlayerPrefs.GetFloat(Prefix + "Effects", DefaultEffects));
            // (saved before the sliders followed the ear and the effects were turned down by default: those levels
            // meant something else - full effects were too loud - so the effects and music start again from the defaults)
            if (PlayerPrefs.GetInt(Prefix + "Volumes", 1) < VolumesVersion) { Effects = DefaultEffects; Music = DefaultMusic; }
            Mode = (WindowMode)Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "Mode", (int)WindowMode.Borderless), 0, 2);
            var native = Native();
            Resolution = new Vector2Int(PlayerPrefs.GetInt(Prefix + "Width", native.x), PlayerPrefs.GetInt(Prefix + "Height", native.y));
            VSync = PlayerPrefs.GetInt(Prefix + "VSync", 1) == 1;
            BossGrass = PlayerPrefs.GetInt(Prefix + "BossGrass", 0) == 1;
            Quality = SavedQuality(PlayerPrefs.GetString(Prefix + "QualityName", ""), PlayerPrefs.HasKey(Prefix + "Quality"));
            // Vlastní's items; nothing saved yet (or saved before v0.107) - the chosen preset's
            var preset = QualityPresets.Preset(LevelName(Quality));
            Custom = QualityPresets.Sanitize(new QualityPresets.Detail
            {
                ambientOcclusion = PlayerPrefs.GetInt(Prefix + "Custom.AO", preset.ambientOcclusion ? 1 : 0) == 1,
                antiAliasing = (UnityEngine.Rendering.Universal.AntialiasingMode)PlayerPrefs.GetInt(Prefix + "Custom.AA", (int)preset.antiAliasing),
                renderScale = PlayerPrefs.GetFloat(Prefix + "Custom.Scale", preset.renderScale),
                shadows = PlayerPrefs.GetInt(Prefix + "Custom.Shadows", preset.shadows),
            });
        }

        static void Defaults()
        {
            Master = DefaultMaster; Music = DefaultMusic; Effects = DefaultEffects;
            Mode = WindowMode.Borderless; Resolution = new Vector2Int(1920, 1080); VSync = true; Quality = 0;
            Custom = QualityPresets.Preset(QualityPresets.High);
            BossGrass = false;
        }

        /// <summary>Tests: defaults, nothing read or written, the screen left alone; <see cref="EndTests"/> undoes it.</summary>
        public static void BeginTests() { Persist = false; Defaults(); }
        public static void EndTests() { Persist = true; Load(); Apply(); }
    }
}

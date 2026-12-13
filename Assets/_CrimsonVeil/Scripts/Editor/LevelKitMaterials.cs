using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using CrimsonVeil.World;

namespace CrimsonVeil.EditorTools
{
    /// <summary>All shared materials, textures and render settings of the look (greys + crimson).</summary>
    public sealed class LevelKitMaterials
    {
        public const string Root = "Assets/_CrimsonVeil";
        public const string MatDir = Root + "/Materials";

        public Material inkFG, inkPlay, inkNear, inkMid, inkFar, inkSky, grass, banner, leaf, hero, wraith, wraithEyes;
        /// <summary>(v0.257.0) The ivy's leaves: the grass's ink (the mesh gives the tones) with the leaf's round shape
        /// cut out of each card.</summary>
        public Material ivyLeaf;
        /// <summary>Solid crimson for the "Crimson" slot of modelled set pieces (fallen leaves, cloth on ruins).</summary>
        public Material crimson;
        /// <summary>The hero's collar and trim: the scarf's crimson (the ruins' brighter one didn't match the scarf at the neck).</summary>
        public Material heroCrimson;
        /// <summary>The bosses' crimson (cloth, blood, paint): painted in the scarf's shades, shaded by the moon.</summary>
        public Material bossCrimson;
        /// <summary>Pure ink for the hero's shadow double (the creatures themselves are shaded grey: <see cref="wraith"/>).</summary>
        public Material shadowInk;
        /// <summary>The whites of the hero's eyes and his teeth: ink in the game (the silhouette stays whole), lit pale by
        /// <see cref="CrimsonVeil.Player.HeroFace"/>'s cutscene look.</summary>
        public Material heroPale;
        public Material mistBand, mistLow, waterfall, shaft, moon;
        public Material veil, wisp, leafParticle, inkGrade;
        /// <summary>Simple particle materials (hit bursts, ropes) — the veil shader is for cloth only.</summary>
        public Material burst, rope;
        /// <summary>The test room: plain grey blocks and a plain grey wall behind them (no stone, no grain).</summary>
        public Material testBlock, testBackdrop;

        static LevelKitMaterials cached;

        public static LevelKitMaterials Get(bool refresh = false)
        {
            if (cached != null && !refresh && cached.inkPlay != null) return cached;
            cached = Create();
            return cached;
        }

        public Material ForLayer(LevelLayer layer)
        {
            switch (layer)
            {
                case LevelLayer.Foreground: return inkFG;
                case LevelLayer.Playfield: return inkPlay;
                case LevelLayer.Near: return inkNear;
                case LevelLayer.Mid: return inkMid;
                case LevelLayer.Far: return inkFar;
                default: return inkSky;
            }
        }

        static LevelKitMaterials Create()
        {
            var sil = Shader.Find("CrimsonVeil/Silhouette");
            var mist = Shader.Find("CrimsonVeil/Mist");
            var unlit = Shader.Find("Universal Render Pipeline/Unlit");
            var particles = Shader.Find("Universal Render Pipeline/Particles/Unlit");

            Material Ink(string n, float v, float mistStrength, float grain, float cracks) =>
                Cracks(Sil(n, sil, new Color(v, v, v * 1.04f), mistStrength, grain), cracks);

            var maple = SpriteTexture("Maple", 128, MapleLeaf);
            var ivyShape = SpriteTexture("IvyLeaf", 256, ProceduralMeshes.IvyLeafAlpha, ProceduralMeshes.IvyLeafVeins);
            var m = new LevelKitMaterials
            {
                inkFG = Ink("InkForeground", 0.025f, 0f, 0.3f, 0f),
                // The walkable rock: dark grey stone with grain, cracks and a moonlit top edge (key art), not a black slab.
                // Relief: carved stones, voussoirs and strata catch the moon on top and shade on their sides,
                // strongest up close and fading into the mist with distance.
                // (v0.252.0) and the ground's stone look on the terrain's bodies: washes, beds in relief, a moonlit lip
                inkPlay = Ground(Relief(Edge(Ink("InkPlay", 0.075f, 0.55f, 0.5f, 0.55f), 0.16f), 1.1f), PlayGround),
                inkNear = Relief(Edge(Ink("InkNear", 0.26f, 1.2f, 0.5f, 0.55f), 0.06f), 0.75f),
                inkMid = Relief(Ink("InkMid", 0.46f, 1.2f, 0.45f, 0.45f), 0.45f),
                inkFar = Relief(Ink("InkFar", 0.6f, 1.1f, 0.4f, 0.3f), 0.25f),
                inkSky = Ink("InkSky", 0.7f, 0.6f, 0.3f, 0f),
                // (v0.252.0) the blades' tones come from the mesh (dark root, lighter tip, a lit edge): this is the
                // palest blade's tip; until then the whole clump was one black (0.02)
                grass = Tinted(Wind(Sil("GrassInk", sil, GrassTip, 0.4f, 0.2f), 1f, false)),
                // (v0.257.0) the ivy's leaves: the same ink, a round leaf cut out of each card, its veins painted on
                ivyLeaf = Painted(Clip(Tinted(Wind(Sil("IvyLeafInk", sil, GrassTip, 0.4f, 0.2f), 1f, false)), ivyShape), ivyShape),
                // Cloth tones (folds, hem, woven band, scorched end) and the ink emblem come from the mesh.
                banner = Tinted(Wind(Sil("BannerCrimson", sil, new Color(0.66f, 0.015f, 0.03f), 0.3f, 0.6f), 1.6f, true)),
                crimson = Sil("RuinCrimson", sil, new Color(0.7f, 0.02f, 0.035f), 0.25f, 0.6f),
                // (hardly any mist: it greyed the collar beside the scarf, which has none)
                heroCrimson = Albedo(InkStreaks(Sil("HeroCrimson", sil, HeroCrimson, 0.03f, 0.6f)), HeroAlbedoPath, HeroAlbedoMix),
                leaf = Clip(Wind(Sil("LeafCrimson", sil, new Color(0.78f, 0.02f, 0.035f), 0.2f, 0.7f), 0.6f, false), maple),
                hero = Albedo(HeroLook(Sil("HeroInk", sil, new Color(0.012f, 0.012f, 0.014f), 0.12f, 0.15f)), HeroAlbedoPath, HeroAlbedoMix),
                heroPale = Albedo(HeroLook(Sil("HeroPale", sil, new Color(0.012f, 0.012f, 0.014f), 0.12f, 0.05f)), HeroAlbedoPath, HeroAlbedoMix),
                // Creatures: dark grey, modelled by the moonlight, with a pale rim so they read on any background.
                wraith = Creature(Sil("WraithInk", sil, new Color(0.075f, 0.075f, 0.082f), 0.15f, 0.3f), 0.8f, 0.55f, 3f, 0.6f),
                shadowInk = Creature(Sil("ShadowInk", sil, new Color(0.006f, 0.006f, 0.008f), 0.15f, 0.25f), 0f, 0.22f, 4f, 0f),
                wraithEyes = Sil("WraithEyes", sil, new Color(1f, 0.02f, 0.04f), 0f, 0f),
                // The bosses' crimson cloth, blood and paint: the scarf's deep-to-light strokes, modelled by the moon like
                // their ink - not one flat glowing red (that stays for their eyes)
                bossCrimson = BossCrimson(InkStreaks(Sil("BossCrimson", sil, HeroCrimson, 0.05f, 0.6f))),

                mistBand = MistMat("MistBand", mist, "_MODE_MIST", 0, new Color(0.8f, 0.8f, 0.8f), 0.55f, new Vector2(3f, 1.2f), new Vector2(0.025f, 0f), new Vector2(0.15f, 0.45f)),
                mistLow = MistMat("MistLow", mist, "_MODE_MIST", 0, new Color(0.78f, 0.78f, 0.78f), 0.4f, new Vector2(18f, 1.5f), new Vector2(0.01f, 0f), new Vector2(0.05f, 0.5f)),
                waterfall = MistMat("Waterfall", mist, "_MODE_WATERFALL", 2, new Color(0.88f, 0.88f, 0.88f), 0.85f, new Vector2(6f, 8f), new Vector2(0f, 1.1f), new Vector2(0.25f, 0.1f)),
                shaft = MistMat("LightShaft", mist, "_MODE_SHAFT", 1, Color.white, 0.16f, new Vector2(2f, 4f), new Vector2(0.01f, -0.02f), new Vector2(0.35f, 0.3f)),
                moon = Mat("Moon", unlit, new Color(3.4f, 3.4f, 3.3f)),

                veil = VeilMat("Veil", 0.45f, 0.75f, 0.6f, cloth: true, volume: true),
                wisp = VeilMat("VeilSmoke", 0.9f, 0.95f, 0.5f, cloth: true), // red brush filaments, not grey smoke
                burst = Transparent(Mat("InkBurst", particles, new Color(1.1f, 0.05f, 0.06f, 1f))),
                rope = Transparent(Mat("Rope", particles, new Color(1.1f, 0.04f, 0.05f, 1f))),
                leafParticle = Transparent(Mat("Leaf", particles, new Color(0.9f, 0.03f, 0.05f, 1f))),
                inkGrade = Mat("InkGrade", Shader.Find("CrimsonVeil/InkGrade"), Color.white),
                // (v0.252.0 - the user: "Prijde mi to takove ploche. Tim myslim i v te testovaci mistnosti") the test
                // room's and the halls' blocks are stone too - grain, fitted stones, moonlit tops and shaded left sides, the
                // ground look on every face - and their backdrop a wall with washes and streaks, not one flat grey
                testBlock = Ground(Relief(Cracks(Sil("TestBlock", sil, new Color(0.34f, 0.34f, 0.35f), 0f, 0.3f), 0f), 0.8f), TestGround),
                testBackdrop = Ground(Sil("TestBackdrop", sil, new Color(0.62f, 0.62f, 0.63f), 0f, 0.2f), TestWall),
            };
            m.shaft.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.shaft.SetFloat("_DstBlend", (float)BlendMode.One);
            m.burst.SetTexture("_BaseMap", SpriteTexture("SoftDot", 64, SoftDot));
            m.leafParticle.SetTexture("_BaseMap", maple);
            AssetDatabase.SaveAssets();
            return m;
        }

        // ------------------------------------------------------------------ material helpers

        static Material Sil(string name, Shader shader, Color color, float mist, float grain)
        {
            var m = Mat(name, shader, color);
            m.SetFloat("_MistStrength", mist);
            m.SetFloat("_GrainStrength", grain);
            m.SetFloat("_EdgeLight", color.grayscale > 0.15f && color.r - color.g < 0.1f ? 0.03f : 0f);
            return m;
        }

        /// <summary>The hero's generated texture (ArtSource/hero_ai_fit.py writes it): his leather, buckles, folds and skin.</summary>
        public const string HeroAlbedoPath = Root + "/Art/Hero/HeroAlbedo.png";
        public const float HeroAlbedoMix = 1f;
        /// <summary>A creature's generated texture (v0.163, the AI base meshes: Art/Enemy/&lt;Name&gt;Albedo.png).</summary>
        public static string CreatureAlbedoPath(string name) => Root + "/Art/Enemy/" + name + "Albedo.png";
        public const float CreatureAlbedoMix = 1f;
        /// <summary>How far a character's texture goes into the ink (Silhouette's _AlbedoInk): 1 - only its light and
        /// shade, on the ink's own colour. Its colours (the hero's brown skin, the butcher's and the ent's grey) broke
        /// the dark, almost silhouette look the game had before the AI models (the user).</summary>
        public const float AlbedoInk = 1f;

        readonly System.Collections.Generic.Dictionary<string, Material> creatureAlbedo = new System.Collections.Generic.Dictionary<string, Material>();

        /// <summary>The body of a creature made from an AI base mesh (v0.163): its own texture (bone, rope, leather, blood)
        /// under the creature ink, or - for its crimson slot - under the boss crimson. Null when it has no texture.</summary>
        public Material CreatureAlbedo(string name, bool crimson)
        {
            // ("...Body", not "...Ink": for the wraith that would be the level kit's own WraithInk, worn by every creature)
            string key = name + (crimson ? "BodyCrimson" : "Body");
            if (creatureAlbedo.TryGetValue(key, out var m) && m != null) return m;
            if (AssetDatabase.LoadAssetAtPath<Texture2D>(CreatureAlbedoPath(name)) == null) return null;
            var sil = Shader.Find("CrimsonVeil/Silhouette");
            m = crimson ? BossCrimson(InkStreaks(Sil(key, sil, HeroCrimson, 0.05f, 0.6f)))
                        : Creature(Sil(key, sil, new Color(0.075f, 0.075f, 0.082f), 0.15f, 0.3f), 0.8f, 0.55f, 3f, 0.6f);
            m = Albedo(m, CreatureAlbedoPath(name), CreatureAlbedoMix);
            // (its crimson keeps the texture's own: put on the ink, the ent's leaves and the blood went black)
            if (crimson) m.SetFloat("_AlbedoInk", 0f);
            creatureAlbedo[key] = m;
            return m;
        }

        /// <summary>The character's own texture under the ink (Silhouette's _ALBEDO_ON); no texture there - left flat.</summary>
        static Material Albedo(Material m, string texturePath, float mix, float gain = 1f)
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            if (tex == null) return m;
            m.SetTexture("_AlbedoMap", tex);
            m.SetFloat("_AlbedoMix", mix);
            m.SetFloat("_AlbedoGain", gain);
            m.SetFloat("_AlbedoInk", AlbedoInk);
            m.EnableKeyword("_ALBEDO_ON");
            return m;
        }

        /// <summary>The hero stays ink-black, but the moon picks out his form a little and a faint rim edges him.</summary>
        public const float HeroFormLift = 0.03f, HeroRim = 0.06f;

        static Material HeroLook(Material m)
        {
            m.SetFloat("_FormLift", HeroFormLift);
            m.SetFloat("_RimLight", HeroRim);
            m.SetFloat("_RimWidth", 4f);
            m.SetColor("_RimColor", new Color(0.5f, 0.52f, 0.56f));
            return m;
        }

        /// <summary>Creature look on the silhouette shader: moonlight form shading, a pale rim, darker feet.</summary>
        static Material Creature(Material m, float formShade, float rim, float rimWidth, float footShade)
        {
            m.SetFloat("_FormShade", formShade);
            m.SetFloat("_RimLight", rim);
            m.SetFloat("_RimWidth", rimWidth);
            m.SetColor("_RimColor", new Color(0.6f, 0.6f, 0.64f));
            m.SetFloat("_FootShade", footShade);
            m.SetFloat("_FootHeight", 2f);
            m.SetFloat("_EdgeLight", 0.05f);
            return m;
        }

        /// <summary>The hero's collar and trim, matched to the scarf where it leaves the collar (measured in the game).</summary>
        public static readonly Color HeroCrimson = new Color(0.48f, 0.008f, 0.008f);

        /// <summary>The scarf's painted strokes on the hero's collar (Silhouette _InkStreaks), in the scarf's own deep and
        /// light crimson as they come out in the game.</summary>
        public static readonly Color HeroStreakDeep = new Color(0.27f, 0.003f, 0.003f), HeroStreakLight = new Color(0.8f, 0.025f, 0.02f);

        static Material BossCrimson(Material m)
        {
            m.SetFloat("_FormShade", 0.55f);
            m.SetFloat("_RimLight", 0.12f);
            m.SetFloat("_RimWidth", 4f);
            m.SetColor("_RimColor", new Color(0.9f, 0.3f, 0.3f));
            m.SetFloat("_FootShade", 0.4f);
            m.SetFloat("_FootHeight", 2f);
            return m;
        }

        static Material InkStreaks(Material m)
        {
            m.SetFloat("_InkStreaks", 1f);
            m.SetColor("_StreakDeep", HeroStreakDeep);
            m.SetColor("_StreakLight", HeroStreakLight);
            return m;
        }

        /// <summary>The scarf's ink, from the key art.</summary>
        public static readonly Color ClothDeep = new Color(0.26f, 0.035f, 0.035f), ClothMid = new Color(0.55f, 0.065f, 0.06f),
                                     ClothLight = new Color(0.82f, 0.11f, 0.09f);

        /// <summary>How much of the ink wash the weapons take (0 a glossy solid, 1 all ink).</summary>
        public const float WeaponWash = 0.85f;
        /// <summary>How dense the loose scarf's ink is (the concept's layers are translucent veils).</summary>
        public const float WashDensity = 0.72f;
        /// <summary>The ink wash of the loose scarf (linear): its deep core, its crimson and its pale pink edge.</summary>
        public static readonly Color WashDeep = new Color(0.3f, 0f, 0.008f), WashMid = new Color(0.78f, 0.006f, 0.016f),
                                     WashLight = new Color(1f, 0.09f, 0.09f);

        static Material VeilMat(string name, float edgeSoftness, float erosion, float flowSpeed, bool cloth = false, bool volume = false)
        {
            var m = Mat(name, Shader.Find("CrimsonVeil/Veil"), Color.white);
            m.SetColor("_Deep", cloth ? new Color(0.34f, 0.0f, 0.025f) : new Color(0.6f, 0.02f, 0.04f)); // smoke: wine red, never grey
            m.SetColor("_Mid", new Color(0.78f, 0.02f, 0.04f));
            m.SetColor("_Glow", new Color(1.45f, 0.1f, 0.07f));
            m.SetFloat("_EdgeSoftness", edgeSoftness);
            m.SetFloat("_Erosion", erosion);
            m.SetFloat("_FlowSpeed", flowSpeed);
            // The loose scarf as in its animation sheet: pure crimson ink (sRGB ~0.80/0.02/0.03, light 1.0/0.04/0.04,
            // dark 0.36/0/0.01) - lighter only where it is translucent, never orange;
            // the smoke threads keep the fire look.
            m.SetFloat("_Cloth", cloth ? 1f : 0f);
            // (the key art's palette, measured: deep crimson ~75, the body ~120, its light ~190 in sRGB red - a deep,
            // not a pure red)
            m.SetColor("_ClothDeep", ClothDeep);
            m.SetColor("_ClothMid", ClothMid);
            m.SetColor("_ClothLight", ClothLight);
            // The scarf is cloth in three dimensions: two-sided, lit across its folds (the smoke threads stay flat washes).
            m.SetFloat("_Volume", volume ? 1f : 0f);
            m.SetFloat("_SolidDepth", volume ? 1f : 0f);
            m.SetFloat("_LightAmount", 0.15f);   // painted ink: the light only hints at its folds (more read as rubber)
            // The loose scarf as the concept (ArtSource/ref/veil/veil_forms_v1.png): translucent red ink brushed in water,
            // flat, deeper down the middle of each stroke and paler, pinker at its edges - and the weapons the same ink
            // (the concept's panels 2-6), mostly: they keep a little of their solid cloth's form.
            m.SetFloat("_InkWash", volume ? 1f : 0f);
            m.SetFloat("_WeaponWash", volume ? WeaponWash : 0f);
            m.SetFloat("_WeaponSolid", volume ? 1f : 0f);   // (the concept's weapons: bold solid strokes)
            m.SetColor("_WashDeep", WashDeep);
            m.SetColor("_WashMid", WashMid);
            m.SetColor("_WashLight", WashLight);
            m.SetFloat("_WashDensity", WashDensity);   // (translucent as the concept's washes)
            // the concept's shades: deeper cores, wine under-layers, brighter upper washes, a deeper heart mid-scarf
            m.SetFloat("_StrokeContrast", 1.35f);
            m.SetFloat("_StrokeWine", 0.35f);
            m.SetFloat("_StrokeBright", 0.5f);
            m.SetFloat("_StrokeHeart", 0.25f);
            m.renderQueue = (int)RenderQueue.Transparent;
            return m;
        }

        /// <summary>Moonlight catching the upper surfaces (cliff tops, ledges, cornices).</summary>
        /// <summary>The ground's stone look (Silhouette's _GROUND_ON, v0.252.0).</summary>
        public struct GroundLook
        {
            /// <summary>On every face of whatever wears the material (plain cubes), or only on meshes that flag
            /// themselves with <see cref="World.ProceduralMeshes.GroundFlag"/> (a TerrainBlock's body; with
            /// <see cref="World.ProceduralMeshes.GroundPlainFlag"/> where it is one stone already and takes no joints).</summary>
            public bool everyFace;
            /// <summary>The top in the mesh's own space (a terrain body 0, a unit cube 0.5).</summary>
            public float topY;
            public float scale;
            /// <summary>The stones' stretch on a face: under 1 along x and over 1 across makes them long and flat, like beds of rock.</summary>
            public Vector2 beds;
            /// <summary>The stones' relief (0: none, only washes) and their bevel as a share of a stone.</summary>
            public float emboss, bevel;
            public float wash, glint, lip, lipDepth, lipTail, deep, deepDepth;
        }

        /// <summary>The walkable rock: near-black, so its light is added (the lip under the top edge, the beds' lit edges).</summary>
        public static readonly GroundLook PlayGround = new GroundLook
        { everyFace = false, topY = 0f, scale = 1f, beds = new Vector2(0.75f, 1.5f), wash = 0.4f, emboss = 1f, bevel = 0.07f, glint = 0.06f, lip = 0.14f, lipDepth = 0.3f, lipTail = 0.4f, deep = 0.45f, deepDepth = 3f };
        /// <summary>The test room's and the halls' blocks (unit cubes, scaled).</summary>
        public static readonly GroundLook TestGround = new GroundLook
        { everyFace = true, topY = 0.5f, scale = 1.2f, beds = new Vector2(0.75f, 1.5f), wash = 0.3f, emboss = 0.9f, bevel = 0.07f, glint = 0.05f, lip = 0.12f, lipDepth = 0.35f, lipTail = 0.3f, deep = 0.35f, deepDepth = 4f };
        /// <summary>Their backdrop: a wall of great stones, faint - soft washes, no lip and no shade with depth.</summary>
        public static readonly GroundLook TestWall = new GroundLook
        { everyFace = true, topY = 0.5f, scale = 0.35f, beds = new Vector2(1f, 1f), wash = 0.25f, emboss = 0.3f, bevel = 0.04f, glint = 0f, lip = 0f, lipDepth = 0.3f, lipTail = 0f, deep = 0f, deepDepth = 3f };
        /// <summary>The grass: its palest blade's tip (the blades' own tones, all darker, are in the mesh).</summary>
        public static readonly Color GrassTip = new Color(0.3f, 0.3f, 0.312f);

        static Material Ground(Material m, GroundLook g)
        {
            m.SetFloat("_Ground", 1f);
            m.EnableKeyword("_GROUND_ON"); // (only this variant pays for it: one more read of the baked grain and two of the baked cracks)
            m.SetFloat("_GroundAll", g.everyFace ? 1f : 0f);
            m.SetFloat("_GroundTopY", g.topY);
            m.SetFloat("_GroundScale", g.scale);
            m.SetVector("_GroundBeds", new Vector4(g.beds.x, g.beds.y, 0f, 0f));
            m.SetFloat("_GroundWash", g.wash);
            m.SetFloat("_GroundEmboss", g.emboss);
            m.SetFloat("_GroundBevel", g.bevel);
            m.SetFloat("_GroundGlint", g.glint);
            m.SetFloat("_GroundLip", g.lip);
            m.SetFloat("_GroundLipDepth", g.lipDepth);
            m.SetFloat("_GroundLipTail", g.lipTail);
            m.SetFloat("_GroundDeep", g.deep);
            m.SetFloat("_GroundDeepDepth", g.deepDepth);
            return m;
        }

        static Material Edge(Material m, float amount)
        {
            m.SetFloat("_EdgeLight", amount);
            return m;
        }

        /// <summary>Stone relief: moonlit tops and shaded sides of carved detail; flat camera-facing faces unchanged.</summary>
        static Material Relief(Material m, float amount)
        {
            m.SetFloat("_Relief", amount);
            m.SetFloat("_VertexTint", 1f); // masonry: stone shades and dark mortar come from the mesh
            return m;
        }

        static Material Tinted(Material m)
        {
            m.SetFloat("_VertexTint", 1f);
            return m;
        }

        static Material Cracks(Material m, float amount)
        {
            m.SetFloat("_Cracks", amount);
            m.SetFloat("_CrackScale", 1.1f);
            return m;
        }

        /// <summary>A texture's light and shade laid on the ink, none of its colour (Silhouette's _ALBEDO_ON with
        /// _AlbedoInk 1): the veins of the ivy's leaves.</summary>
        static Material Painted(Material m, Texture2D tones)
        {
            m.SetTexture("_AlbedoMap", tones);
            m.SetFloat("_AlbedoMix", 1f);
            m.SetFloat("_AlbedoGain", 1f);
            m.SetFloat("_AlbedoInk", 1f);
            m.EnableKeyword("_ALBEDO_ON");
            return m;
        }

        /// <summary>What Silhouette makes of a texture laid on the ink (_AlbedoInk 1): the ink times
        /// lerp(<see cref="InkedDark"/>, <see cref="InkedLight"/>, saturate(luminance * <see cref="InkedGain"/>)).</summary>
        public const float InkedDark = 0.45f, InkedLight = 1.8f, InkedGain = 1.6f;

        /// <summary>The grey to write into a texture (as it is saved: sRGB) for the ink to come out
        /// <paramref name="multiple"/> times as light there.</summary>
        public static float InkedGrey(float multiple) =>
            Mathf.LinearToGammaSpace(Mathf.Clamp01(Mathf.InverseLerp(InkedDark, InkedLight, multiple) / InkedGain));

        static Material Clip(Material m, Texture2D shape)
        {
            m.SetTexture("_MainTex", shape);
            m.SetFloat("_AlphaClip", 1f);
            m.EnableKeyword("_ALPHACLIP_ON"); // (the shader cuts the shape out only in this variant)
            m.SetFloat("_Cutoff", 0.5f);
            return m;
        }

        static Material Wind(Material m, float weight, bool pinTop)
        {
            m.SetFloat("_Wind", 1f);
            m.EnableKeyword("_WIND_ON");
            m.SetFloat("_WindWeight", weight);
            m.SetFloat("_PinTop", pinTop ? 1f : 0f);
            m.SetFloat("_Cull", 0f);
            return m;
        }

        static Material MistMat(string name, Shader shader, string keyword, int mode, Color color, float opacity, Vector2 scale, Vector2 scroll, Vector2 edge)
        {
            var m = Mat(name, shader, color);
            m.SetColor("_Color", color);
            m.SetFloat("_Mode", mode);
            foreach (var k in new[] { "_MODE_MIST", "_MODE_SHAFT", "_MODE_WATERFALL" }) m.DisableKeyword(k);
            m.EnableKeyword(keyword);
            m.SetFloat("_Opacity", opacity);
            m.SetVector("_NoiseScale", scale);
            m.SetVector("_Scroll", scroll);
            m.SetVector("_EdgeSoftness", edge);
            m.renderQueue = (int)RenderQueue.Transparent;
            return m;
        }

        static Material Mat(string name, Shader shader, Color color)
        {
            string path = $"{MatDir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, path);
            }
            m.shader = shader;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material Transparent(Material m)
        {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_Cull", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(m);
            return m;
        }

        // ------------------------------------------------------------------ textures

        static float SoftDot(float x, float y)
        {
            float d = Mathf.Sqrt(x * x + y * y);
            return Mathf.Clamp01(1f - d) * Mathf.Clamp01(1f - d);
        }

        /// <summary>Five-lobed maple leaf with serrated edges and a short stem (like the key art).</summary>
        public static float MapleLeaf(float x, float y)
        {
            // leaf points up; stem at the bottom
            y += 0.12f;
            float a = Mathf.Atan2(x, y);              // 0 = up
            float r = Mathf.Sqrt(x * x + y * y);
            float lobes = Mathf.Pow(Mathf.Abs(Mathf.Cos(a * 2.5f)), 0.6f);    // 5 lobes over the circle
            float side = Mathf.Clamp01(1f - Mathf.Abs(a) / 2.6f);           // no lobes at the stem
            float serr = 0.035f * Mathf.Abs(Mathf.Sin(a * 22f));
            float edge = (0.32f + 0.55f * lobes * side) - serr;
            float leafA = Mathf.Clamp01((edge - r) * 30f);
            float stem = (Mathf.Abs(x) < 0.025f && y < 0.05f && y > -0.25f) ? 1f : 0f;
            return Mathf.Max(leafA, stem);
        }

        /// <summary>A cut-out shape as a texture: its alpha from <paramref name="alpha"/> over x and y -1..1. Its
        /// colours are white, or - with <paramref name="tone"/> - the grey that makes the ink so many times as light
        /// there (<see cref="InkedGrey"/>), for a material that lays the texture on the ink (<see cref="Painted"/>).</summary>
        static Texture2D SpriteTexture(string name, int size, System.Func<float, float, float> alpha, System.Func<float, float, float> tone = null)
        {
            string path = $"{MatDir}/{name}.png";
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size * 2f - 1f, v = (y + 0.5f) / size * 2f - 1f;
                float grey = tone == null ? 1f : InkedGrey(tone(u, v));
                tex.SetPixel(x, y, new Color(grey, grey, grey, alpha(u, v)));
            }
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            if (AssetImporter.GetAtPath(path) is TextureImporter ti)
            {
                ti.alphaIsTransparency = true;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.mipmapEnabled = true;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // ------------------------------------------------------------------ rendering setup

        public static void InstallInkGrade(Material material)
        {
            // the scarf's translucent ink keeps its red at its pale edges (veil_forms_v1)
            material.SetFloat("_RedRamp", 0.3f);
            foreach (var guid in AssetDatabase.FindAssets("t:UniversalRendererData", new[] { "Assets/Settings" }))
            {
                var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(AssetDatabase.GUIDToAssetPath(guid));
                if (data == null) continue;
                var feature = data.rendererFeatures.OfType<FullScreenPassRendererFeature>().FirstOrDefault(f => f != null && f.name == "InkGrade");
                if (feature == null)
                {
                    feature = ScriptableObject.CreateInstance<FullScreenPassRendererFeature>();
                    feature.name = "InkGrade";
                    AssetDatabase.AddObjectToAsset(feature, data);
                    AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out string _, out long localId);
                    var so = new SerializedObject(data);
                    var list = so.FindProperty("m_RendererFeatures");
                    var map = so.FindProperty("m_RendererFeatureMap");
                    list.arraySize++;
                    list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = feature;
                    map.arraySize++;
                    map.GetArrayElementAtIndex(map.arraySize - 1).longValue = localId;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
                feature.passMaterial = material;
                feature.injectionPoint = FullScreenPassRendererFeature.InjectionPoint.AfterRenderingPostProcessing;
                feature.fetchColorBuffer = true;
                feature.SetActive(true);
                EditorUtility.SetDirty(feature);
                EditorUtility.SetDirty(data);
            }
            AssetDatabase.SaveAssets();
        }

        public static VolumeProfile VolumeProfile()
        {
            string path = Root + "/Settings/CrimsonVeil_Volume.asset";
            var existing = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (existing != null) return existing;

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
            Add<Tonemapping>(profile).mode.Override(TonemappingMode.Neutral);
            var bloom = Add<Bloom>(profile);
            bloom.threshold.Override(0.95f);
            bloom.intensity.Override(1.1f);
            bloom.scatter.Override(0.75f);
            Add<ColorAdjustments>(profile).contrast.Override(10f);
            var vignette = Add<Vignette>(profile);
            vignette.intensity.Override(0.42f);
            vignette.smoothness.Override(0.55f);
            vignette.color.Override(Color.black);
            var grain = Add<FilmGrain>(profile);
            grain.type.Override(FilmGrainLookup.Medium4);
            grain.intensity.Override(0.22f);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        static T Add<T>(VolumeProfile profile) where T : VolumeComponent
        {
            var c = profile.Add<T>(true);
            c.name = typeof(T).Name;
            c.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
            AssetDatabase.AddObjectToAsset(c, profile);
            return c;
        }
    }
}

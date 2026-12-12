using CrimsonVeil.CameraSystem;
using CrimsonVeil.Combat;
using CrimsonVeil.Player;
using CrimsonVeil.Veil;
using CrimsonVeil.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CrimsonVeil.EditorTools
{
    /// <summary>
    /// Builds every level-kit object from code. Used to (re)generate the prefabs the Level Editor places,
    /// and by the prototype scene builder — one source of truth for the look.
    /// </summary>
    public static class LevelKitFactory
    {
        public const string HeroPath = LevelKitMaterials.Root + "/Art/Hero/Hero.fbx";
        public const string WraithPath = LevelKitMaterials.Root + "/Art/Enemy/Wraith.fbx";
        public static readonly Color FogColor = new Color(0.76f, 0.76f, 0.76f);

        static LevelKitMaterials M => LevelKitMaterials.Get();

        // ================================================================== scene setup

        public static void ApplyRenderSettings()
        {
            RenderSettings.skybox = null;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = FogColor;
            RenderSettings.fogStartDistance = 14f;
            RenderSettings.fogEndDistance = 170f;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.55f, 0.55f, 0.55f);
            LevelKitMaterials.InstallInkGrade(M.inkGrade);
        }

        /// <summary>Camera, light, post-processing, atmosphere, combat FX and the moon.</summary>
        public static GameObject Essentials()
        {
            var root = new GameObject("Level Essentials");

            var light = new GameObject("Moonlight").AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 0.4f;
            light.transform.SetParent(root.transform, false);
            light.transform.rotation = Quaternion.Euler(35f, -30f, 0f);

            var volume = new GameObject("Global Volume").AddComponent<Volume>();
            volume.transform.SetParent(root.transform, false);
            volume.isGlobal = true;
            volume.sharedProfile = LevelKitMaterials.VolumeProfile();

            var atmosphere = new GameObject("Atmosphere").AddComponent<AtmosphereController>();
            atmosphere.transform.SetParent(root.transform, false);
            atmosphere.mistColor = FogColor;
            atmosphere.mistTop = 1.5f;
            atmosphere.mistFade = 9f;
            atmosphere.mistDistance = 55f;

            var fx = new GameObject("CombatFx").AddComponent<CombatFx>();
            fx.transform.SetParent(root.transform, false);
            SetRef(fx, "burstMaterial", M.burst);

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            camGo.transform.SetParent(root.transform, false);
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 32f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 400f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = FogColor;
            camGo.AddComponent<AudioListener>();
            var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            camGo.AddComponent<CameraFollow25D>();
            camGo.transform.position = new Vector3(0f, 2.4f, -13f);

            var moon = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            moon.name = "Moon";
            Object.DestroyImmediate(moon.GetComponent<Collider>());
            moon.transform.SetParent(root.transform, false);
            moon.transform.position = new Vector3(16f, 30f, 130f);
            moon.transform.localScale = Vector3.one * 46f;
            moon.GetComponent<Renderer>().sharedMaterial = M.moon;
            return root;
        }

        // ================================================================== gameplay

        /// <summary>The hero mesh's material slots: submesh 0 is the ink body, submesh 1 the crimson scarf and trim,
        /// submesh 2 the whites of the eyes and the teeth (<paramref name="pale"/>; ink when not given).</summary>
        public static Material[] HeroMaterials(SkinnedMeshRenderer smr, Material ink, Material crimson, Material pale = null)
        {
            int n = smr.sharedMesh != null ? Mathf.Max(1, smr.sharedMesh.subMeshCount) : 1;
            var mats = new Material[n];
            for (int i = 0; i < n; i++) mats[i] = i == 1 ? crimson : i == 2 && pale != null ? pale : ink;
            return mats;
        }

        public static GameObject Player(Vector3 pos)
        {
            var player = new GameObject("Player");
            player.transform.position = pos;
            var cc = player.AddComponent<CharacterController>();
            cc.height = 1.8f; cc.radius = 0.28f; cc.center = new Vector3(0f, 0.9f, 0f);
            cc.skinWidth = 0.03f; cc.stepOffset = 0.3f; cc.slopeLimit = 50f;

            var visual = new GameObject("Visual").transform;
            visual.SetParent(player.transform, false);
            var anchor = new GameObject("VeilAnchor").transform;
            anchor.SetParent(player.transform, false);
            anchor.localPosition = new Vector3(0f, 1.5f, 0f);

            player.AddComponent<PlayerInputReader>();
            var pc = player.AddComponent<PlayerController>();
            SetRef(pc, "visualRoot", visual);
            var veil = player.AddComponent<VeilController>();
            veil.startUnlocked = new[] { VeilForm.Sword }; // the rest are found as relics in the level
            SetRef(veil, "anchor", anchor);
            SetRef(veil, "player", pc);
            SetRef(veil, "arrowMaterial", M.rope);
            SetRef(player.AddComponent<VeilRenderer>(), "material", M.veil);
            SetRef(player.AddComponent<VeilWisps>(), "material", M.wisp);
            player.AddComponent<VeilCombat>();
            SetRef(player.AddComponent<PlayerHealth>(), "visualRoot", visual);

            var heroAsset = AssetDatabase.LoadAssetAtPath<GameObject>(HeroPath);
            if (heroAsset != null)
            {
                var hero = (GameObject)PrefabUtility.InstantiatePrefab(heroAsset);
                hero.name = "Hero";
                hero.transform.SetParent(visual, false);
                foreach (var smr in hero.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    smr.sharedMaterials = HeroMaterials(smr, M.hero, M.heroCrimson, M.heroPale); // ink body, crimson scarf and trim, eyes and teeth
                    smr.updateWhenOffscreen = true;
                    smr.shadowCastingMode = ShadowCastingMode.Off;
                }
                var anim = player.AddComponent<HeroAnimator>();
                SetRef(anim, "player", pc);
                SetRef(anim, "veil", veil);
                SetRef(anim, "model", hero.transform);
                SetRef(anim, "veilAnchor", anchor);
                var hair = player.AddComponent<SpringBones>();
                SetRef(hair, "root", hero.transform);
                HeroHair(hair);
                HeroCloth(player, hero.transform);
                SetRef(player.AddComponent<HeroFace>(), "model", hero.transform);   // the face (cutscenes)
                // motion capture over the procedural animation (when the baked clips are there)
                var mocapLib = AssetDatabase.LoadAssetAtPath<HeroMocapLibrary>(HeroMocapBaker.LibraryPath);
                if (mocapLib != null)
                {
                    var mocap = player.AddComponent<HeroMocap>();
                    SetRef(mocap, "library", mocapLib);
                    SetRef(mocap, "model", hero.transform);
                }
                var handBone = CrimsonVeil.Core.RigJoint.FindDeep(hero.transform, "Hand.R");
                if (handBone != null) SetRef(veil, "hand", handBone);
                var drawBone = CrimsonVeil.Core.RigJoint.FindDeep(hero.transform, "Hand.L");
                if (drawBone != null) SetRef(veil, "drawHand", drawBone);
                SetRef(veil, "stringMaterial", M.rope);
            }
            return player;
        }

        /// <summary>
        /// The hero's hair (Hair.N chains): each lock firm where it grows and loose at its tip, leaning with the wind
        /// of his motion and fluttering, kept out of the skull. (With the springs' defaults - soft, no limit, a force
        /// for the wind - the locks were flung about by every step and the head changed its shape as he ran.)
        /// </summary>
        public static void HeroHair(SpringBones hair)
        {
            var so = new SerializedObject(hair);
            so.FindProperty("prefix").stringValue = "Hair.";
            so.FindProperty("stiffness").floatValue = 20f;
            so.FindProperty("tipStiffness").floatValue = 8f;
            so.FindProperty("damping").floatValue = 0.84f;
            so.FindProperty("gravity").vector3Value = new Vector3(0f, -2f, 0f);
            so.FindProperty("drag").floatValue = 0f;        // (the wind leans the locks: lean, below)
            so.FindProperty("maxBend").floatValue = 12f;
            so.FindProperty("tipBend").floatValue = 40f;
            so.FindProperty("lean").floatValue = 7f;
            so.FindProperty("maxLean").floatValue = 50f;
            so.FindProperty("flutter").floatValue = 1.6f;
            so.FindProperty("flutterPerSpeed").floatValue = 0.9f;
            so.FindProperty("maxFlutter").floatValue = 9f;
            so.FindProperty("coreRadius").floatValue = 0.1f;
            so.FindProperty("coreOffset").floatValue = 0.11f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// The hero's loose cloth on springs: the tunic's free panels (Cloth.N, stiff, kept off the legs) and the
        /// two ends of the crimson sash (Sash.N, light, swinging wide).
        /// </summary>
        public static void HeroCloth(GameObject player, Transform hero)
        {
            var cloth = player.AddComponent<SpringBones>();
            var so = new SerializedObject(cloth);
            so.FindProperty("root").objectReferenceValue = hero;
            so.FindProperty("prefix").stringValue = "Cloth.";
            so.FindProperty("stiffness").floatValue = 18f;
            so.FindProperty("tipStiffness").floatValue = 9f;
            so.FindProperty("maxBend").floatValue = 32f;   // a panel swings, it never flips up into a tail
            so.FindProperty("damping").floatValue = 0.82f;
            so.FindProperty("gravity").vector3Value = new Vector3(0f, -3f, 0f);
            so.FindProperty("drag").floatValue = 0.35f;
            var legs = so.FindProperty("colliderBones");
            var names = new[] { "UpperLeg.L", "UpperLeg.R", "LowerLeg.L", "LowerLeg.R" };
            legs.arraySize = names.Length;
            for (int i = 0; i < names.Length; i++) legs.GetArrayElementAtIndex(i).stringValue = names[i];
            so.FindProperty("colliderRadius").floatValue = 0.08f;
            so.ApplyModifiedPropertiesWithoutUndo();

            var sash = player.AddComponent<SpringBones>();
            so = new SerializedObject(sash);
            so.FindProperty("root").objectReferenceValue = hero;
            so.FindProperty("prefix").stringValue = "Sash.";
            so.FindProperty("stiffness").floatValue = 6f;
            so.FindProperty("tipStiffness").floatValue = 1.5f;
            so.FindProperty("damping").floatValue = 0.9f;
            so.FindProperty("gravity").vector3Value = new Vector3(0f, -6f, 0f);
            so.FindProperty("drag").floatValue = 0.7f;
            legs = so.FindProperty("colliderBones");
            names = new[] { "UpperLeg.L", "UpperLeg.R" };
            legs.arraySize = names.Length;
            for (int i = 0; i < names.Length; i++) legs.GetArrayElementAtIndex(i).stringValue = names[i];
            so.FindProperty("colliderRadius").floatValue = 0.11f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static GameObject Spawn(Vector3 pos)
        {
            var go = new GameObject("PlayerSpawn");
            go.transform.position = pos;
            go.AddComponent<PlayerSpawn>();
            return go;
        }

        public static GameObject Terrain(Vector3 top, float width, float height, TerrainStyle style = TerrainStyle.Rock, int seed = 1, bool grass = true)
        {
            var go = new GameObject(height > width * 1.5f ? "Wall" : "Platform");
            go.transform.position = top;
            var t = go.AddComponent<TerrainBlock>();
            t.width = width; t.height = height; t.style = style; t.seed = seed;
            t.grassOnTop = grass;
            t.hangingRoots = height < 6f;
            t.bodyMaterial = M.inkPlay;
            t.grassMaterial = M.grass;
            t.ivyLeafMaterial = M.ivyLeaf;
            t.Rebuild();
            return go;
        }

        public static GameObject Urn(Vector3 pos, int seed = 1)
        {
            var u = Prop<UrnProp>(null, "Urn", pos, seed, new[] { M.inkPlay });
            u.height = 0.65f + (seed % 3) * 0.12f;
            u.Rebuild();
            var box = u.gameObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = new Vector3(0f, u.height * 0.5f, 0f);
            box.size = new Vector3(0.6f, u.height, 0.6f);
            u.gameObject.AddComponent<Breakable>();
            return u.gameObject;
        }

        public static GameObject Wraith(Vector3 pos)
        {
            var go = new GameObject("Wraith");
            go.transform.position = pos;
            var cap = go.AddComponent<CapsuleCollider>();
            cap.isTrigger = true; cap.center = new Vector3(0f, 1.05f, 0f); cap.height = 2f; cap.radius = 0.4f;
            go.AddComponent<Enemy>();
            var visual = new GameObject("Visual").transform;
            visual.SetParent(go.transform, false);
            Renderer eyes = null;
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(WraithPath);
            if (asset != null)
            {
                var model = (GameObject)PrefabUtility.InstantiatePrefab(asset);
                model.name = "Model";
                model.transform.SetParent(visual, false);
                foreach (var smr in model.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    // (v0.164) the body from TRELLIS shows its own texture under the ink; the crimson rag still glows
                    smr.sharedMaterials = new[] { M.CreatureAlbedo("Wraith", false) ?? M.wraith, M.wraithEyes };
                    smr.updateWhenOffscreen = true;
                    smr.shadowCastingMode = ShadowCastingMode.Off;
                    eyes = smr;
                }
            }
            var anim = go.AddComponent<EnemyAnimator>();
            SetRef(anim, "visualRoot", visual);
            if (eyes != null) SetRef(anim, "eyes", eyes);
            anim.Captured = MotionBaker.BakeCreature("wraith", MotionBaker.Body);   // (v0.223.0) its captured moves
            WraithStrips(go, visual);
            return go;
        }

        /// <summary>The wraith's torn shroud: its strips (Tatter.N.k bones) swing like the hero's hair, looser and heavier.</summary>
        public static SpringBones WraithStrips(GameObject wraith, Transform visual)
        {
            var springs = wraith.GetComponent<SpringBones>();
            if (springs == null) springs = wraith.AddComponent<SpringBones>();
            var so = new SerializedObject(springs);
            so.FindProperty("root").objectReferenceValue = visual;
            so.FindProperty("prefix").stringValue = "Tatter.";
            so.FindProperty("stiffness").floatValue = 5f;
            so.FindProperty("tipStiffness").floatValue = 1.2f;
            so.FindProperty("damping").floatValue = 0.9f;
            so.FindProperty("gravity").vector3Value = new Vector3(0f, -3f, 0f);
            so.FindProperty("drag").floatValue = 1.1f;
            so.ApplyModifiedPropertiesWithoutUndo();
            return springs;
        }

        // ------------------------------------------------------------------ bestiary

        static GameObject Creature(string name, Vector3 pos)
        {
            var go = new GameObject(name);
            go.transform.position = pos;
            return go;
        }

        static CapsuleCollider Capsule(GameObject go, Vector3 center, float height, float radius)
        {
            var c = go.AddComponent<CapsuleCollider>();
            c.isTrigger = true; c.center = center; c.height = height; c.radius = radius;
            return c;
        }

        static SphereCollider Sphere(GameObject go, float radius)
        {
            var c = go.AddComponent<SphereCollider>();
            c.isTrigger = true; c.radius = radius;
            return c;
        }

        public const string CreatureArt = LevelKitMaterials.Root + "/Art/Enemy/";

        /// <summary>
        /// Instantiates a creature model from Blender (Art/Enemy/&lt;fbx&gt;.fbx) under <paramref name="parent"/> as
        /// <paramref name="name"/>, painting "Crimson" material slots with the crimson accent and the rest with ink.
        /// Returns null when the model is missing (the caller falls back to the primitive silhouette).
        /// </summary>
        public static Transform CreatureModel(Transform parent, string fbx, string name)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(CreatureArt + fbx + ".fbx");
            if (asset == null) return null;
            var model = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            model.name = name;
            model.transform.SetParent(parent, false);
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                // (v0.165) a creature made from an AI base mesh shows its own texture under the ink; its crimson still glows
                var body = M.CreatureAlbedo(fbx, false);
                for (int i = 0; i < mats.Length; i++)
                    mats[i] = mats[i] != null && mats[i].name.Contains("Crimson") ? M.wraithEyes : body ?? M.wraith;
                r.sharedMaterials = mats;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            return model.transform;
        }

        /// <summary>
        /// A rigged, skinned creature model (built like the hero, facing Unity +z) under a "Visual" group that the
        /// creature's script turns and moves: the model sits in it turned to face +x, as the bestiary is authored.
        /// Its Tatter.N.k chains (cloth ends, loose limbs) swing on SpringBones.
        /// </summary>
        public static Transform RiggedCreature(GameObject go, string fbx, float stiffness, float tipStiffness, float gravity, bool boss = false,
            System.Func<Renderer, string, Material> pick = null)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(CreatureArt + fbx + ".fbx");
            if (asset == null) return null;
            var visual = new GameObject("Visual").transform;
            visual.SetParent(go.transform, false);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            model.name = "Model";
            model.transform.SetParent(visual, false);
            model.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    string n = mats[i] != null ? mats[i].name : "";
                    // a boss's crimson is painted like the scarf (v0.123); only his "Eyes" slot glows
                    // (v0.163) a body made from an AI base mesh shows its own texture under the ink (the body is the
                    // renderer named as the model; weapons and props beside it keep the plain ink)
                    // (v0.167: and each weapon or prop from TRELLIS its own, Art/Enemy/<Model><Part>Albedo.png)
                    // (a common creature's crimson keeps glowing like its eyes: only its ink shows the texture)
                    var albedo = n.Contains("Eyes") || (!boss && n.Contains("Crimson")) ? null
                        : M.CreatureAlbedo(r.name == fbx ? fbx : fbx + r.name, n.Contains("Crimson"));
                    mats[i] = pick?.Invoke(r, n) ?? albedo ?? (n.Contains("Eyes") ? M.wraithEyes : n.Contains("Crimson") ? (boss ? M.bossCrimson : M.wraithEyes) : M.wraith);
                }
                r.sharedMaterials = mats;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
                if (r is SkinnedMeshRenderer smr) smr.updateWhenOffscreen = true;
            }
            var springs = go.AddComponent<SpringBones>();
            var so = new SerializedObject(springs);
            so.FindProperty("root").objectReferenceValue = visual;
            so.FindProperty("prefix").stringValue = "Tatter.";
            so.FindProperty("stiffness").floatValue = stiffness;
            so.FindProperty("tipStiffness").floatValue = tipStiffness;
            so.FindProperty("damping").floatValue = 0.9f;
            so.FindProperty("gravity").vector3Value = new Vector3(0f, -gravity, 0f);
            so.FindProperty("drag").floatValue = 0.8f;
            so.ApplyModifiedPropertiesWithoutUndo();
            return visual;
        }

        /// <summary>The Plague Doctor, the second boss (v0.120): his rigged model, the coat's hem on SpringBones, his cane
        /// and censer as parts the script puts in his fists.</summary>
        public static GameObject PlagueDoctor(Vector3 pos)
        {
            var go = Creature("PlagueDoctor", pos);
            Capsule(go, new Vector3(0f, 1.35f, 0f), 2.7f, 0.42f);
            if (RiggedCreature(go, "PlagueDoctor", 14f, 6f, 5f, boss: true) == null)
                CrimsonVeil.Combat.ShieldMonk.BuildVisual(go.transform, M.wraith, M.wraithEyes);   // (a stand-in without the model)
            var doc = go.AddComponent<CrimsonVeil.Combat.PlagueDoctor>();
            doc.Captured = MotionBaker.BakeCreature("plaguedoctor", MotionBaker.Body);   // (v0.222.0) his captured moves
            // (v0.219.0) held by their handles: the cane by its skull (v0.219.1), the censer by the top of its chain
            BakeHandle(doc, "caneHandle", "Cane", nearButt: true, gripShare: CrimsonVeil.Combat.PlagueDoctor.CaneGrip);
            {   // (v0.219.1) the shaft's way as measured, the fist on the skull knob
                var so = new SerializedObject(doc);
                so.FindProperty("caneHandle").FindPropertyRelative("grip").vector3Value = CrimsonVeil.Combat.PlagueDoctor.CaneKnob;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            BakeHandle(doc, "censerHandle", "Censer", nearButt: true, gripShare: CrimsonVeil.Combat.PlagueDoctor.CenserGrip);
            // (v0.122) the crow swarm he lets out of his coat: the level kit's own prefab
            var crows = LevelKitCatalog.Entries.Find(e => e.id == "CrowSwarm");
            if (crows != null) doc.CrowSwarmPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(crows.PrefabPath);
            // (v0.240.0) his rats: their own prefab beside his (not a level kit piece of its own)
            var rat = PlagueRat();
            if (rat != null)
            {
                System.IO.Directory.CreateDirectory(LevelKitCatalog.PrefabDir);
                PrefabUtility.SaveAsPrefabAsset(rat, PlagueRatPath);
                Object.DestroyImmediate(rat);
                doc.RatPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlagueRatPath);
            }
            return go;
        }

        public const string PlagueRatPath = LevelKitCatalog.PrefabDir + "/PlagueRat.prefab";

        /// <summary>(v0.240.0) The Plague Doctor's rat: the TRELLIS model rigged by Meshy (Art/Enemy/Rat.fbx from
        /// ArtSource/rat_fit.py), its nose along +x as his packs run it, moved by its bones (<see cref="CrimsonVeil.Combat.RatGait"/>).
        /// Null without the model (his packs are plain shapes then).</summary>
        public static GameObject PlagueRat()
        {
            var go = new GameObject("PlagueRat");
            var model = CreatureModel(go.transform, "Rat", "Model");
            if (model == null) { Object.DestroyImmediate(go); return null; }
            model.localRotation = Quaternion.Euler(0f, 90f, 0f);   // (built facing Unity +z)
            foreach (var smr in model.GetComponentsInChildren<SkinnedMeshRenderer>(true)) smr.updateWhenOffscreen = true;
            foreach (var an in model.GetComponentsInChildren<Animator>(true)) Object.DestroyImmediate(an);
            go.AddComponent<CrimsonVeil.Combat.RatGait>();
            return go;
        }

        /// <summary>The Jester, the third boss (v0.122): his rigged model, his cap's points and tunic's tail on
        /// SpringBones, his marotte and knife as parts the script puts in his fists.</summary>
        public static GameObject Jester(Vector3 pos)
        {
            var go = Creature("Jester", pos);
            Capsule(go, new Vector3(0f, 1.2f, 0f), 2.4f, 0.38f);
            if (RiggedCreature(go, "Jester", 6f, 2f, 5f, boss: true) == null)
                CrimsonVeil.Combat.ShieldMonk.BuildVisual(go.transform, M.wraith, M.wraithEyes);   // (a stand-in without the model)
            var jester = go.AddComponent<CrimsonVeil.Combat.Jester>();
            jester.Captured = MotionBaker.BakeCreature("jester", MotionBaker.Body);   // (v0.222.0) his captured moves
            BakeHandle(jester, "marotteHandle", "Marotte");   // (v0.218.0: held by their handles)
            // (v0.218.1) the kunai laid by ArtSource/jester_knife.py: the grip's middle at its origin, the blade along +z, its
            // flat across x - measured, the narrow point of the blade was taken for the handle
            BakeHandleAt(jester, "knifeHandle", Vector3.zero, Vector3.forward, Vector3.right);
            return go;
        }

        /// <summary>The Executioner, the fourth boss (v0.138): his rigged model, his kilt's strips on SpringBones, his axe
        /// as a part the script puts in his fist.</summary>
        public static GameObject Executioner(Vector3 pos)
        {
            var go = Creature("Executioner", pos);
            Capsule(go, new Vector3(0f, 1.4f, 0f), 2.8f, 0.5f);
            if (RiggedCreature(go, "Executioner", 10f, 4f, 6f, boss: true) == null)
                CrimsonVeil.Combat.ShieldMonk.BuildVisual(go.transform, M.wraith, M.wraithEyes);   // (a stand-in without the model)
            // (v0.244.0) the blades and stakes of his waves (TRELLIS, ArtSource/ai_hazards.py) ride in his model beside him,
            // hidden: never seen there (the editor, the bestiary), only copied by his waves
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                if (r.name.StartsWith("Guillotine") || r.name.StartsWith("Stakes")) r.gameObject.SetActive(false);
            var exec = go.AddComponent<CrimsonVeil.Combat.Executioner>();
            BakeHandle(exec, "axeHandle", "Axe", nearButt: true, flipEdge: true);   // (v0.216.7: swung by the end of its long haft)
            exec.Moves = MotionBaker.BakeCreature("executioner", MotionBaker.Body);   // (v0.220.0) his captured moves (Meshy text-to-motion)
            return go;
        }

        /// <summary>The Ent, the fifth boss (v0.141): its rigged model; the hanged men it hangs from its boughs are the
        /// level kit's own HangedMan prefab.</summary>
        public static GameObject Ent(Vector3 pos)
        {
            var go = Creature("Ent", pos);
            Capsule(go, new Vector3(0f, 3.5f, 0f), 7f, 1f);   // (v0.143: built 1.6x - far bigger than the hero)
            if (RiggedCreature(go, "Ent", 8f, 3f, 4f, boss: true) == null)
                CrimsonVeil.Combat.ShieldMonk.BuildVisual(go.transform, M.wraith, M.wraithEyes);   // (a stand-in without the model)
            var ent = go.AddComponent<CrimsonVeil.Combat.Ent>();
            ent.Captured = MotionBaker.BakeCreature("ent", MotionBaker.Body);   // (v0.222.0) its captured moves
            var hanged = LevelKitCatalog.Entries.Find(e => e.id == "HangedMan");
            if (hanged != null) ent.HangedPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(hanged.PrefabPath);
            return go;
        }

        /// <summary>The Reaper, the sixth boss (v0.148): his rigged model, the robe's tatters on SpringBones, his scythe as
        /// a part the script puts in his fist; the souls he calls up are the level kit's own Wraith.</summary>
        public static GameObject Reaper(Vector3 pos)
        {
            var go = Creature("Reaper", pos);
            Capsule(go, new Vector3(0f, 1.5f, 0f), 3f, 0.45f);
            if (RiggedCreature(go, "Reaper", 7f, 2f, 3f, boss: true) == null)
                CrimsonVeil.Combat.ShieldMonk.BuildVisual(go.transform, M.wraith, M.wraithEyes);   // (a stand-in without the model)
            // (v0.249.0) the hands and gravestones of his waves (TRELLIS, ArtSource/ai_hazards.py) ride in his model beside
            // him, hidden: never seen there (the editor, the bestiary), only copied by his waves
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                if (r.name.StartsWith("GraveHand") || r.name.StartsWith("Gravestone")) r.gameObject.SetActive(false);
            var reaper = go.AddComponent<CrimsonVeil.Combat.Reaper>();
            var wraith = LevelKitCatalog.Entries.Find(e => e.id == "Wraith");
            if (wraith != null) reaper.SoulPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(wraith.PrefabPath);
            // (v0.217.0) his reap, captured (Meshy text-to-motion) and baked for his bones
            reaper.ReapMotion = MotionBaker.ReaperReap();
            reaper.Captured = MotionBaker.BakeCreature("reaper", MotionBaker.Body);   // (v0.222.0) his other captured moves
            BakeHandle(reaper, "scytheHandle", "Scythe", nearButt: true, gripShare: CrimsonVeil.Combat.Reaper.SnathGrip);
            return go;
        }

        public static GameObject ShieldMonk(Vector3 pos)
        {
            var go = Creature("ShieldMonk", pos);
            Capsule(go, new Vector3(0f, 1f, 0f), 2f, 0.45f);
            // (the model's shield sits inside the nested model prefab: the monk's script moves it under the Visual at runtime)
            if (RiggedCreature(go, "ShieldMonk", 7f, 2f, 4f) == null)
                CrimsonVeil.Combat.ShieldMonk.BuildVisual(go.transform, M.wraith, M.wraithEyes);
            var monk = go.AddComponent<CrimsonVeil.Combat.ShieldMonk>();
            monk.Captured = MotionBaker.BakeCreature("shieldmonk", MotionBaker.Body);   // (v0.222.0) his captured moves
            return go;
        }

        /// <summary>The Butcher, the first boss (v0.117): his rigged model, its apron and chains on SpringBones, his
        /// cleaver and hook as parts the script puts in his fists.</summary>
        public static GameObject Butcher(Vector3 pos)
        {
            var go = Creature("Butcher", pos);
            Capsule(go, new Vector3(0f, 1.65f, 0f), 3.3f, 0.82f);
            if (RiggedCreature(go, "Butcher", 9f, 3f, 5f, boss: true) == null)
                CrimsonVeil.Combat.ShieldMonk.BuildVisual(go.transform, M.wraith, M.wraithEyes);   // (a stand-in without the model)
            var butcher = go.AddComponent<CrimsonVeil.Combat.Butcher>();
            // (v0.216.0) his captured moves
            var moves = AssetDatabase.LoadAssetAtPath<HeroMocapLibrary>(BossMocapBaker.ButcherLibrary);
            if (moves != null)
            {
                var so = new SerializedObject(butcher);
                so.FindProperty("moves").objectReferenceValue = moves;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            butcher.Captured = MotionBaker.BakeCreature("butcher", MotionBaker.Body);   // (v0.221.0) his other captured moves
            // (v0.216.2) the handles measured here, where the model's mesh can be read - in the game it cannot
            BakeHandle(butcher, "cleaverHandle", "Cleaver");
            BakeHandle(butcher, "hookHandle", "MeatHook");
            return go;
        }

        /// <summary>(v0.218.1) A prop's handle as its model lays it, not measured.</summary>
        static void BakeHandleAt(Component owner, string field, Vector3 grip, Vector3 haft, Vector3 edge)
        {
            var so = new SerializedObject(owner);
            var p = so.FindProperty(field);
            p.FindPropertyRelative("grip").vector3Value = grip;
            p.FindPropertyRelative("haft").vector3Value = haft.normalized;
            p.FindPropertyRelative("edge").vector3Value = edge.normalized;
            p.FindPropertyRelative("found").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <param name="flipEdge">(v0.224.0, the user: "proc ma zase sekeru obracene") the edge is the other side: the
        /// Executioner's haft leans in the mesh, so measured from its line the spike behind the head reached further than the
        /// crescent - the spike was taken for the edge, and turned to the foe it held the crescent back.</param>
        static void BakeHandle(Component owner, string field, string prop, bool nearButt = false, float gripShare = 0f, bool flipEdge = false)
        {
            Transform t = null;
            foreach (var c in owner.GetComponentsInChildren<Transform>(true)) if (c.name == prop) { t = c; break; }
            var h = CrimsonVeil.Combat.HeldProp.HandleOf(t, nearButt, gripShare);
            if (!h.found) return;
            var so = new SerializedObject(owner);
            var p = so.FindProperty(field);
            p.FindPropertyRelative("grip").vector3Value = h.grip;
            p.FindPropertyRelative("haft").vector3Value = h.haft;
            p.FindPropertyRelative("edge").vector3Value = flipEdge ? -h.edge : h.edge;
            p.FindPropertyRelative("found").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static GameObject RootCrawler(Vector3 pos)
        {
            var go = Creature("RootCrawler", pos);
            Sphere(go, 0.4f);
            if (CreatureModel(go.transform, "RootCrawler", "Visual") == null)
                CrimsonVeil.Combat.RootCrawler.BuildVisual(go.transform, M.wraith, M.wraithEyes);
            go.AddComponent<CrimsonVeil.Combat.RootCrawler>();
            return go;
        }

        public static GameObject HangedMan(Vector3 pos)
        {
            var go = Creature("HangedMan", pos);
            Capsule(go, new Vector3(0f, 0.85f, 0f), 1.7f, 0.3f);
            // limp: the loose limbs and the head hang on soft chains, trailing the swing, flopping when he falls
            if (RiggedCreature(go, "HangedMan", 3f, 1f, 6f) != null) CrimsonVeil.Combat.HangedMan.BuildRope(go.transform, M.rope);
            else CrimsonVeil.Combat.HangedMan.BuildVisual(go.transform, M.wraith, M.wraithEyes, M.rope);
            go.AddComponent<CrimsonVeil.Combat.HangedMan>();
            return go;
        }

        public static GameObject ShadowDouble(Vector3 pos)
        {
            var go = Creature("ShadowDouble", pos);
            Capsule(go, new Vector3(0f, 0.9f, 0f), 1.8f, 0.3f);
            var visual = new GameObject("Visual").transform;
            visual.SetParent(go.transform, false);
            var heroAsset = AssetDatabase.LoadAssetAtPath<GameObject>(HeroPath);
            if (heroAsset != null)
            {
                var model = (GameObject)PrefabUtility.InstantiatePrefab(heroAsset);
                model.name = "Hero";
                model.transform.SetParent(visual, false);
                foreach (var smr in model.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    smr.sharedMaterials = HeroMaterials(smr, M.shadowInk, M.shadowInk); // pure ink: the hero's own shadow
                    smr.updateWhenOffscreen = true;
                    smr.shadowCastingMode = ShadowCastingMode.Off;
                }
            }
            go.AddComponent<CrimsonVeil.Combat.ShadowDouble>();
            return go;
        }

        public static GameObject CrowSwarm(Vector3 pos)
        {
            var go = Creature("CrowSwarm", pos);
            bool model = AssetDatabase.LoadAssetAtPath<GameObject>(CreatureArt + "Crow.fbx") != null;
            CrimsonVeil.Combat.CrowSwarm.BuildVisual(go.transform, M.wraith, M.wraithEyes, 8, model ? t => CreatureModel(t, "Crow", "Model") : (System.Action<Transform>)null);
            go.AddComponent<CrimsonVeil.Combat.CrowSwarm>();
            return go;
        }

        public static GameObject AshMoth(Vector3 pos)
        {
            var go = Creature("AshMoth", pos);
            Sphere(go, 0.6f);
            if (CreatureModel(go.transform, "AshMoth", "Visual") == null)
                CrimsonVeil.Combat.AshMoth.BuildVisual(go.transform, M.wraith, M.wraithEyes);
            go.AddComponent<CrimsonVeil.Combat.AshMoth>();
            return go;
        }

        public static GameObject LanternWisp(Vector3 pos)
        {
            var go = Creature("LanternWisp", pos);
            Sphere(go, 0.35f);
            var lantern = CreatureModel(go.transform, "LanternWisp", "Visual");
            if (lantern != null) CrimsonVeil.Combat.LanternWisp.BuildLight(lantern);
            else CrimsonVeil.Combat.LanternWisp.BuildVisual(go.transform, M.wraith, M.wraithEyes);
            go.AddComponent<CrimsonVeil.Combat.LanternWisp>();
            return go;
        }

        public static GameObject PaperKite(Vector3 pos)
        {
            var go = Creature("PaperKite", pos);
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true; box.size = new Vector3(0.9f, 0.9f, 0.4f);
            if (CreatureModel(go.transform, "PaperKite", "Visual") != null) CrimsonVeil.Combat.PaperKite.BuildStrings(go.transform, M.rope);
            else CrimsonVeil.Combat.PaperKite.BuildVisual(go.transform, M.wraith, M.wraithEyes, M.rope);
            go.AddComponent<CrimsonVeil.Combat.PaperKite>();
            return go;
        }

        public static GameObject Checkpoint(Vector3 pos)
        {
            var go = new GameObject("Checkpoint");
            go.transform.position = pos;
            go.AddComponent<Checkpoint>();
            DressCheckpoint(go);
            return go;
        }

        /// <summary>Name of the altar model under a checkpoint.</summary>
        public const string AltarName = "Altar";

        /// <summary>
        /// (v0.215, the user: "nejak jsi nevlozil do hry oltar, nema objekt") The checkpoint's altar - where he rests,
        /// saves and spends the crimson - as a stone altar (Art/Ruins/Altar.fbx) standing where it stands, just
        /// behind the path so he stands in front of it. Nothing happens if it has one already.
        /// </summary>
        public static GameObject DressCheckpoint(GameObject checkpoint)
        {
            var had = checkpoint.transform.Find(AltarName);
            if (had != null) return had.gameObject;
            Vector3 at = checkpoint.transform.position;   // (a checkpoint stands on the floor: placed, it is snapped onto it)
            at.z = AltarDepth;
            var altar = Ruin(AltarName, at, LevelLayer.Playfield);
            altar.transform.SetParent(checkpoint.transform, true);
            return altar;
        }

        /// <summary>How far behind the path (m) the altar stands: the hero passes in front of it.</summary>
        public const float AltarDepth = 1.1f;

        public static GameObject CameraZone(Vector3 pos, float width = 20f)
        {
            var go = new GameObject("CameraZone");
            go.transform.position = pos;
            var z = go.AddComponent<CameraZone>();
            z.minX = -width * 0.5f;
            z.maxX = width * 0.5f;
            z.offset = new Vector3(0f, 4f, -16.5f);
            return go;
        }

        /// <summary>Plank standing at <paramref name="hinge"/> that falls to the right when its crimson rope is cut.</summary>
        /// <summary>
        /// Grapple ring for the whip (pivot = the ring, where the whip wraps): iron ring on a chain under a broken
        /// beam, a crimson rag to read it by, and a crimson glint that lights when the whip would catch it.
        /// </summary>
        public static GameObject GrapplePoint(Vector3 ring)
        {
            var root = new GameObject("GrapplePoint");
            root.transform.position = new Vector3(ring.x, ring.y, 0f);
            var model = Ruin("GrappleRing", Vector3.zero, LevelLayer.Playfield);
            model.transform.SetParent(root.transform, false);
            model.transform.localPosition = Vector3.zero;
            model.transform.localScale = Vector3.one;
            Object.DestroyImmediate(model.GetComponent<DepthLayer>());
            if (model.transform.childCount == 0 && model.GetComponent<Renderer>() == null)
                Block(model.transform, "RingFallback", Vector3.zero, new Vector3(0.7f, 0.7f, 0.1f), M.inkPlay, false);
            var glint = Card(root.transform, "Glint", new Vector3(0f, 0f, -0.3f), new Vector2(1.4f, 1.4f), M.burst);
            glint.SetActive(false);
            root.AddComponent<CrimsonVeil.World.GrapplePoint>();
            return root;
        }

        /// <summary>
        /// Weapon relic: a worn stone plinth with the crimson outline of the weapon floating above it. The hero
        /// touches it and the veil learns the weapon.
        /// </summary>
        public static GameObject Relic(VeilForm form, Vector3 foot)
        {
            var root = new GameObject("Relic_" + form);
            root.transform.position = new Vector3(foot.x, foot.y, 0f);
            var plinth = Block(root.transform, "Plinth", Vector3.zero, new Vector3(0.7f, 0.85f, 0.7f), M.inkPlay, false);
            plinth.transform.localPosition = new Vector3(0f, 0.425f, 0.6f);
            var cap = Block(root.transform, "Cap", Vector3.zero, new Vector3(0.9f, 0.14f, 0.9f), M.inkPlay, false);
            cap.transform.localPosition = new Vector3(0f, 0.92f, 0.6f);
            var foot2 = Block(root.transform, "Foot", Vector3.zero, new Vector3(0.95f, 0.16f, 0.95f), M.inkPlay, false);
            foot2.transform.localPosition = new Vector3(0f, 0.08f, 0.6f);

            // The glyph: the weapon's own outline (as the veil forms it), drawn as a glowing crimson stroke.
            var glyph = new GameObject("Glyph");
            glyph.transform.SetParent(root.transform, false);
            glyph.transform.localPosition = new Vector3(0f, 1.75f, 0f);
            var pts = VeilFormLibrary.ControlPoints(form, out int start);
            var weapon = pts.GetRange(Mathf.Max(0, start - 1), pts.Count - Mathf.Max(0, start - 1));
            Vector2 min = weapon[0], max = weapon[0];
            foreach (var p in weapon) { min = Vector2.Min(min, p); max = Vector2.Max(max, p); }
            Vector2 centre = (min + max) * 0.5f;
            float size = Mathf.Max(max.x - min.x, max.y - min.y);
            float scale = 1.1f / Mathf.Max(0.3f, size);
            var line = glyph.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.positionCount = weapon.Count;
            for (int i = 0; i < weapon.Count; i++) line.SetPosition(i, (Vector3)((weapon[i] - centre) * scale));
            line.widthMultiplier = 0.09f;
            line.numCornerVertices = 3;
            line.numCapVertices = 3;
            line.sharedMaterial = M.rope;
            line.shadowCastingMode = ShadowCastingMode.Off;
            Card(root.transform, "Glint", new Vector3(0f, 1.75f, 0.1f), new Vector2(2.2f, 2.2f), M.burst);

            var col = root.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.center = new Vector3(0f, 1.2f, 0f);
            col.radius = 0.9f;
            root.AddComponent<VeilRelic>().form = form;
            return root;
        }

        /// <summary>A shard of a life (v0.110): four make one more life. Hide it in a secret place.</summary>
        public static GameObject HeartShard(Vector3 pos)
        {
            var go = new GameObject("HeartShard");
            go.transform.position = new Vector3(pos.x, pos.y, 0f);
            go.AddComponent<CrimsonVeil.Combat.HeartShard>();
            return go;
        }

        /// <summary>An invisible secret marker: near it, the loose scarf leans towards it.</summary>
        public static GameObject Hint(Vector3 pos)
        {
            var go = new GameObject("Secret");
            go.transform.position = new Vector3(pos.x, pos.y, 0f);
            go.AddComponent<CrimsonVeil.World.VeilHint>();
            return go;
        }

        public static GameObject RopeBridge(Vector3 hinge, float length = 11f)
        {
            var root = new GameObject("RopeBridge");
            root.transform.position = hinge;

            var pivot = new GameObject("BridgeHinge").transform;
            pivot.SetParent(root.transform, false);
            var plank = Block(pivot, "Plank", Vector3.zero, new Vector3(0.45f, length, 2.6f), M.inkPlay);
            plank.transform.localPosition = new Vector3(0f, length * 0.5f, 0f);
            var bridge = pivot.gameObject.AddComponent<HingedBridge>();
            bridge.Configure(0f, -90f, 0.9f);

            var top = new GameObject("RopeTop").transform;
            top.SetParent(pivot, false);
            top.localPosition = new Vector3(-0.2f, Mathf.Min(7.2f, length * 0.65f), 0f);

            Block(root.transform, "RopePost", Vector3.zero, new Vector3(0.4f, 7f, 0.4f), M.inkPlay, false).transform.localPosition = new Vector3(-4.4f, 3.5f, 0.7f);
            var post = new GameObject("RopePostTop").transform;
            post.SetParent(root.transform, false);
            post.localPosition = new Vector3(-4.2f, 6.8f, 0f);

            var rope = new GameObject("CrimsonRope").AddComponent<CuttableRope>();
            rope.transform.SetParent(root.transform, false);
            rope.Configure(post, top, bridge, M.rope);
            var so = new SerializedObject(rope);
            so.FindProperty("start").objectReferenceValue = post;
            so.FindProperty("end").objectReferenceValue = top;
            so.FindProperty("bridge").objectReferenceValue = bridge;
            so.FindProperty("material").objectReferenceValue = M.rope;
            so.ApplyModifiedPropertiesWithoutUndo();

            var zone = new GameObject("CameraZone").AddComponent<CameraZone>();
            zone.transform.SetParent(root.transform, false);
            zone.minX = -16f;
            zone.maxX = 4f;
            zone.offset = new Vector3(0f, 4f, -16.5f);
            return root;
        }

        // ================================================================== decoration (layered)

        public static GameObject Arch(Vector3 pos, LevelLayer layer, float span = 4f, float spring = 4.5f, float breakAmount = 0f, int seed = 0)
        {
            float scale = LayerScale(layer);
            var a = Prop<ArchProp>(null, breakAmount > 0f ? "BrokenArch" : "Arch", Layered(pos, layer), seed, new[] { M.ForLayer(layer) });
            a.span = span * scale; a.pillarWidth = 0.8f * scale; a.springHeight = spring * scale; a.crown = 0.9f * scale; a.depth = 1.2f * scale;
            a.breakAmount = breakAmount;
            a.Rebuild();
            Tag(a.gameObject, layer);
            return a.gameObject;
        }

        public static GameObject Column(Vector3 pos, LevelLayer layer, float height = 6f, bool broken = false, int seed = 0)
        {
            float scale = LayerScale(layer);
            var c = Prop<ColumnProp>(null, broken ? "BrokenColumn" : "Column", Layered(pos, layer), seed, new[] { M.ForLayer(layer) });
            c.height = height * scale; c.radius = 0.38f * scale; c.broken = broken;
            c.Rebuild();
            Tag(c.gameObject, layer);
            return c.gameObject;
        }

        public static GameObject Rubble(Vector3 pos, LevelLayer layer, int seed = 0, float width = 2.4f, float size = 0.6f)
        {
            float scale = LayerScale(layer);
            var r = Prop<RubbleProp>(null, "Rubble", Layered(pos, layer), seed, new[] { M.ForLayer(layer) });
            r.width = width * scale; r.maxSize = size * scale; r.blocks = 7 + seed % 5;
            r.Rebuild();
            Tag(r.gameObject, layer);
            return r.gameObject;
        }

        public static GameObject Banner(Vector3 top, LevelLayer layer, float width = 0.9f, float height = 2.8f, int seed = 1)
        {
            var b = Prop<BannerProp>(null, "Banner", Layered(top, layer), seed, new[] { M.banner });
            b.width = width; b.height = height;
            b.Rebuild();
            Tag(b.gameObject, layer);
            return b.gameObject;
        }

        public static GameObject Gallows(Vector3 foot, LevelLayer layer = LevelLayer.Playfield)
        {
            var root = new GameObject("Gallows");
            root.transform.position = Layered(foot, layer) + new Vector3(0f, 0f, layer == LevelLayer.Playfield ? 1.2f : 0f);
            var mat = M.ForLayer(layer);
            Block(root.transform, "Post", Vector3.zero, new Vector3(0.35f, 5.8f, 0.35f), mat, false).transform.localPosition = new Vector3(0f, 2.9f, 0f);
            Block(root.transform, "Beam", Vector3.zero, new Vector3(3.2f, 0.3f, 0.3f), mat, false).transform.localPosition = new Vector3(1.3f, 5.4f, 0f);
            Block(root.transform, "Brace", Vector3.zero, new Vector3(0.18f, 1.4f, 0.18f), mat, false).transform.localPosition = new Vector3(0.45f, 4.75f, 0f);
            root.transform.Find("Brace").localRotation = Quaternion.Euler(0f, 0f, -45f);
            var chain = Ruin("Chain", Vector3.zero, layer);
            chain.transform.SetParent(root.transform, false);
            chain.transform.localPosition = new Vector3(2.4f, 5.25f, 0f);
            chain.transform.localScale = Vector3.one;
            Object.DestroyImmediate(chain.GetComponent<DepthLayer>()); // the gallows root carries the layer
            var b1 = Banner(Vector3.zero, layer, 0.9f, 2.8f, 3); b1.transform.SetParent(root.transform, false); b1.transform.localPosition = new Vector3(0.5f, 5.25f, -0.2f);
            var b2 = Banner(Vector3.zero, layer, 0.7f, 2.0f, 4); b2.transform.SetParent(root.transform, false); b2.transform.localPosition = new Vector3(1.6f, 5.25f, -0.2f);
            Tag(root, layer);
            return root;
        }

        public static GameObject CrimsonTree(Vector3 foot, LevelLayer layer = LevelLayer.Playfield, int seed = 21, float height = 11f)
        {
            var t = Prop<TreeProp>(null, "CrimsonTree", Layered(foot, layer) + new Vector3(0f, 0f, layer == LevelLayer.Playfield ? 1.8f : 0f), seed, new[] { M.ForLayer(layer), M.leaf });
            t.height = height; t.trunkRadius = 0.55f * height / 11f; t.depth = 6; t.leavesPerTip = 26; t.leafSize = 0.32f;
            t.Rebuild();
            // A modelled drift of fallen maple leaves under the crown.
            var pile = Ruin("LeafPile", Vector3.zero, layer);
            pile.transform.SetParent(t.transform, false);
            pile.transform.localPosition = new Vector3(0.4f, 0f, -0.6f);
            pile.transform.localScale = new Vector3(2.2f, 1.4f, 1f);
            Object.DestroyImmediate(pile.GetComponent<DepthLayer>()); // the tree carries the layer
            // A carpet of fallen leaves around the roots.
            for (int i = 0; i < 6; i++)
            {
                var g = Grass(foot + new Vector3(-4f + i * 1.6f, 0f, 0f), layer, 300 + seed + i, 2f, new Vector2(0.04f, 0.16f), 30, M.leaf, 0.12f);
                g.transform.SetParent(t.transform, true);
                g.transform.position = new Vector3(g.transform.position.x, foot.y, t.transform.position.z - 1.2f + (i % 2));
            }
            Tag(t.gameObject, layer);
            return t.gameObject;
        }

        public static GameObject Grass(Vector3 pos, LevelLayer layer, int seed = 1, float width = 3f, Vector2? height = null, int blades = 30, Material mat = null, float bladeWidth = 0.06f)
        {
            var g = Prop<GrassProp>(null, "Grass", Layered(pos, layer), seed, new[] { mat != null ? mat : M.grass });
            g.width = width; g.heightRange = height ?? new Vector2(0.4f, 1.4f); g.blades = blades; g.bladeWidth = bladeWidth;
            g.Rebuild();
            Tag(g.gameObject, layer);
            return g.gameObject;
        }

        public const string RuinDir = LevelKitMaterials.Root + "/Art/Ruins/";

        /// <summary>Modelled ruin piece from Blender (RuinWall, Tower, RuinStairs), tinted for its layer.</summary>
        public static GameObject Ruin(string model, Vector3 pos, LevelLayer layer)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(RuinDir + model + ".fbx");
            GameObject go;
            if (asset != null)
            {
                go = (GameObject)PrefabUtility.InstantiatePrefab(asset);
                go.name = model;
            }
            else go = new GameObject(model);
            go.transform.position = Layered(pos, layer);
            go.transform.localScale = Vector3.one * LayerScale(layer);
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                // Stone takes the layer's ink; the modelled "Crimson" slot (leaves, cloth) stays crimson.
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                    mats[i] = mats[i] != null && mats[i].name.Contains("Crimson") ? M.crimson : M.ForLayer(layer);
                r.sharedMaterials = mats;
                r.shadowCastingMode = ShadowCastingMode.Off;
            }
            Tag(go, layer);
            return go;
        }

        /// <summary>Names of all modelled set pieces in Art/Ruins (Blender), for the catalog and tests.</summary>
        public static readonly string[] RuinModels =
            { "RuinWall", "Tower", "RuinStairs", "Aqueduct", "Castle", "CliffRuin", "Bramble", "Weeds", "Chain", "LeafPile",
              "DeadTree", "Statue", "Cage", "Spires", "Altar" };

        public static GameObject Fern(Vector3 pos, LevelLayer layer, int seed = 1, float size = 1.6f, int fronds = 9)
        {
            var f = Prop<FernProp>(null, "Fern", Layered(pos, layer), seed, new[] { M.grass });
            f.size = size; f.fronds = fronds;
            f.Rebuild();
            Tag(f.gameObject, layer);
            return f.gameObject;
        }

        public static GameObject Waterfall(Vector3 top, LevelLayer layer = LevelLayer.Mid, float width = 3.2f, float height = 22f)
        {
            var root = new GameObject("Waterfall");
            root.transform.position = Layered(top, layer);
            var fall = Card(root.transform, "Water", new Vector3(0f, -height * 0.5f, -0.4f), new Vector2(width, height), M.waterfall);
            Card(root.transform, "Spray", new Vector3(0f, -height, -0.8f), new Vector2(width * 4f, Mathf.Min(6f, height * 0.3f)), M.mistBand);
            Tag(root, layer);
            return root;
        }

        public static GameObject MistBand(Vector3 center, LevelLayer layer, float width = 120f, float height = 6f)
        {
            var go = Card(null, "MistBand", Layered(center, layer) + new Vector3(0f, 0f, -2f), new Vector2(width, height), layer == LevelLayer.Playfield ? M.mistLow : M.mistBand);
            Tag(go, layer);
            return go;
        }

        public static GameObject LightShaft(Vector3 center, LevelLayer layer = LevelLayer.Mid, float width = 6f, float height = 34f)
        {
            var go = Card(null, "LightShaft", Layered(center, layer), new Vector2(width, height), M.shaft);
            go.transform.rotation = Quaternion.Euler(0f, 0f, 22f);
            Tag(go, layer);
            return go;
        }

        public static GameObject FallingLeaves(Vector3 center, float width = 60f)
        {
            var leaves = new GameObject("FallingLeaves");
            leaves.transform.position = center;
            leaves.AddComponent<ParticleSystem>();
            leaves.GetComponent<ParticleSystemRenderer>().sharedMaterial = M.leafParticle;
            leaves.AddComponent<LeafFall>();
            var so = new SerializedObject(leaves.GetComponent<LeafFall>());
            so.FindProperty("area").vector3Value = new Vector3(width, 1f, 6f);
            so.FindProperty("rate").floatValue = width * 0.15f;
            so.ApplyModifiedPropertiesWithoutUndo();
            return leaves;
        }

        // ================================================================== helpers

        /// <summary>Further layers are drawn bigger so they read at distance.</summary>
        public static float LayerScale(LevelLayer layer)
        {
            switch (layer)
            {
                case LevelLayer.Mid: return 1.6f;
                case LevelLayer.Far: return 2.4f;
                case LevelLayer.Sky: return 3.5f;
                default: return 1f;
            }
        }

        public static Vector3 Layered(Vector3 pos, LevelLayer layer) => new Vector3(pos.x, pos.y, DepthLayer.Z(layer) + (layer == LevelLayer.Playfield ? pos.z : 0f));

        /// <summary>Moves an object to a layer: z position and ink value of all its silhouette renderers.</summary>
        public static void ApplyLayer(GameObject go, LevelLayer layer)
        {
            var tag = go.GetComponent<DepthLayer>();
            if (tag == null) tag = go.AddComponent<DepthLayer>();
            var from = tag.layer;
            tag.layer = layer;
            var p = go.transform.position;
            go.transform.position = new Vector3(p.x, p.y, DepthLayer.Z(layer));
            go.transform.localScale *= LayerScale(layer) / LayerScale(from);
            var fromMat = M.ForLayer(from);
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                    if (mats[i] == fromMat || mats[i] == M.inkFG || mats[i] == M.inkPlay || mats[i] == M.inkNear || mats[i] == M.inkMid || mats[i] == M.inkFar || mats[i] == M.inkSky)
                        mats[i] = M.ForLayer(layer);
                r.sharedMaterials = mats;
            }
            foreach (var pp in go.GetComponentsInChildren<ProceduralProp>()) pp.Rebuild();
        }

        static void Tag(GameObject go, LevelLayer layer)
        {
            var t = go.GetComponent<DepthLayer>();
            if (t == null) t = go.AddComponent<DepthLayer>();
            t.layer = layer;
        }

        public static GameObject Block(Transform parent, string name, Vector3 pos, Vector3 size, Material mat, bool collider = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = size;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        public static T Prop<T>(Transform parent, string name, Vector3 pos, int seed, Material[] mats) where T : ProceduralProp
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterials = mats;
            r.shadowCastingMode = ShadowCastingMode.Off;
            var p = go.AddComponent<T>();
            p.Configure(seed);
            return p;
        }

        public static GameObject Card(Transform parent, string name, Vector3 center, Vector2 size, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            if (parent != null) go.transform.SetParent(parent, false);
            if (parent != null) go.transform.localPosition = center; else go.transform.position = center;
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        public static void SetRef(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(field).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}

using CrimsonVeil.Player;
using UnityEngine;

namespace CrimsonVeil.Combat
{
    /// <summary>
    /// The Butcher, the first boss (v0.117, the user: "Udělej to a hlavně to popiš" - the first version of the fight I
    /// proposed). A giant of hell's shambles, slow and heavy, but every blow of his says itself before it comes and has
    /// its answer in what the hero can do; he punishes greed, not ignorance.
    /// <para><b>Attacks</b> (each with a wind-up and the crimson telegraph over the arm that strikes):</para>
    /// <list type="bullet">
    /// <item><b>Chop</b> (<see cref="State.ChopWindup"/>, <see cref="ChopWindupTime"/>): the cleaver raised high over his
    /// head, brought down in front of him with a step. A <see cref="DamageKind.Crush"/> blow - no shield holds it, it
    /// must be dodged - and its shock runs on along the floor a little. The cleaver bites into the floor and sticks
    /// (<see cref="State.Stuck"/>, <see cref="StuckTime"/>): the fight's main opening.</item>
    /// <item><b>Sweep</b> (<see cref="State.SweepWindup"/>, quicker): the cleaver drawn back and swung through at the
    /// height of his belt - jumped over, or held on the shield (which throws the hero back).</item>
    /// <item><b>Hook</b> (<see cref="State.HookWindup"/>, from afar): the meat hook thrown on its chain. Caught, the hero
    /// is torn to him and a quick chop follows; turned by the shield, the hook flies back; missed, it bites into the
    /// stone where it strikes and for a few seconds is a ring the whip can catch (<see cref="CrimsonVeil.World.GrapplePoint"/>)
    /// - a way over him, to his back - while he tugs it free.</item>
    /// <item><b>Belly</b> (<see cref="State.BellyWindup"/>): pressed close in front of him or behind him, or struck four
    /// times in a breath, he draws a breath and throws the hero off with his belly - he cannot be cornered nor hacked
    /// at without end.</item>
    /// </list>
    /// <para><b>Defence</b>:</para>
    /// <list type="bullet">
    /// <item><b>A heavy body</b>: blows do not stop him (no reel); they fill his <see cref="Poise"/> - spear thrusts and
    /// heavy blows most, a parry a lot - and full, he staggers (<see cref="State.Staggered"/>, <see cref="StaggerTime"/>),
    /// open to every blow.</item>
    /// <item><b>The apron</b>: from the front blows do half (<see cref="FrontShare"/>); his back is bare
    /// (<see cref="BackShare"/>); the sack on his head is the weak place - a blow or an arrow there does double
    /// (<see cref="HeadShare"/>). Stuck or staggered, he is open from the front too.</item>
    /// </list>
    /// He turns slowly (<see cref="TurnTime"/>): that, the stuck cleaver and the hook in the wall are the ways to his back.
    /// <para><b>v0.118</b> (the user: "Udělej to všechno"): the rest of the proposal. <b>Grab</b> - standing before him,
    /// his hook arm shoots out (no shield holds it, a roll or a dash slips it) and hangs the hero on the hook; struck
    /// three times or struggled out of (jump/dash pressed six times) he lets go, else he slams him down. <b>Meat</b> -
    /// a hero keeping out of the hook's reach (or above him) gets a lump of meat thrown at him, which leaves a slick
    /// where the feet hardly hold. <b>Cleaver guard</b> - arrows and spear thrusts from the front: he raises the cleaver
    /// before his face and walks into them; it turns them. <b>Feeding</b> - under 60 % of his life he goes to a side of
    /// meat hanging in his arena and feeds, healing; a blow to his head tears him from it and he staggers; cut the
    /// meat down first and there is nothing to feed on. <b>Phases</b> - under half his life he roars and rages: every
    /// wind-up quicker, the hook back sooner, hooks let fall from the rail above; under a fifth he roars again and
    /// spins with the cleaver held out, then reels dizzy - the last opening.</para>
    /// </summary>
    [RequireComponent(typeof(CapsuleCollider))]
    public sealed class Butcher : CreatureBase, IBoss
    {
        public string BossName => "Řezník";
        public float[] PhaseMarks => Marks;
        static readonly float[] Marks = { RageAt, FrenzyAt };
        public enum State
        {
            Walk, ChopWindup, Chop, Stuck, SweepWindup, Sweep, HookWindup, HookFly, HookPull, HookStuck, BellyWindup, Belly, Recover, Staggered,
            // v0.118
            GrabWindup, Grab, Hold, Slam, MeatWindup, MeatThrow, Guard, FeedWalk, Feed, Roar, SpinWindup, Spin, Dizzy,
            // v0.238
            Bellow,
        }

        // ---- the numbers of the fight, in one place
        public const float MaxHealth = 30f;
        public const float WalkSpeed = 1.2f, SightRange = 12f, TurnTime = 1.1f;
        public const float ChopWindupTime = 0.95f, ChopTime = 0.22f, StuckTime = 1.3f, ChopReach = 3.3f, ChopDamage = 1.5f;
        public const float SweepWindupTime = 0.6f, SweepTime = 0.32f, SweepReach = 2.85f, SweepDamage = 1f;
        public const float HookWindupTime = 0.6f, HookSpeed = 16f, HookRange = 10f, HookDamage = 0.5f, HookStuckTime = 3.2f, HookCooldown = 4f, RageHookCooldown = 2.5f;
        public const float BellyWindupTime = 0.35f, BellyTime = 0.22f, BellyReach = 1.75f, BellyNear = 1.45f, BellyDamage = 0.5f;
        // v0.118
        public const float GrabWindupTime = 0.45f, GrabTime = 0.3f, GrabReach = 2.1f, HoldTime = 2.6f, SlamTime = 0.35f, SlamDamage = 1.5f, GrabCooldown = 7f;
        public const int BreakHits = 3, BreakStruggles = 6;
        public const float MeatWindupTime = 0.7f, MeatThrowTime = 0.3f, MeatRange = 16f, MeatCooldown = 5f;
        public const float GuardTime = 1.4f, GuardCooldown = 3.5f, GuardWalk = 1.3f;
        public const float FeedBelow = 0.6f, FeedCooldown = 12f, FeedRate = 1.6f, FeedTime = 3.5f, FeedReach = 1.3f, FeedSeek = 14f;
        public const float RoarTime = 1.3f, RageAt = 0.5f, FrenzyAt = 0.2f, RageTempo = 1.25f, RainEvery = 3.6f, FrenzyRainEvery = 3f;
        // (v0.238.0) the shambles' waves: his bellow lets down a row of meat from the rail (a gap away from the hero) or sends
        // boiling blood out along the floor from his feet - by turns; raging, the blood follows the meat; in a frenzy the
        // blood that comes alone bursts every other cell in a beat
        // (v0.247.0, the user: "boss fight taky musí být hratelný ... někdy dokonce oboje pošle přímo proti sobě") fair play
        // (ArenaWaves): the hall rests between his waves - the count runs once the last is over; the blood that follows
        // the meat comes once the meat is hoisted again, never under it; the frenzy's beats leave time to step across
        public const float WaveFirst = 4f, WaveEvery = 6f, RageWaveEvery = 4.5f, FrenzyWaveEvery = 3.5f, BellowTime = 1.2f, BellowCall = 0.35f;
        public const float BloodSpeed = 11f, BloodSpacing = 0.9f, FrenzySpacing = 1.6f, FrenzyBeat = ArenaWaves.Warning + ArenaWaves.BeatAfter, BloodClear = 0.9f;
        public const int FrenzyBeats = 4;
        // (the meat a curtain: side by side closer than the hero is broad, so nowhere under the row but the gap stands clear)
        public const float MeatSpacing = 1.05f, MeatGapHalf = 1.6f, MeatGapReach = 3.4f, MeatClear = 1.4f;
        public const float SpinWindupTime = 0.55f, SpinTime = 2.2f, SpinReach = 2.9f, SpinDamage = 1f, SpinSpeed = 2.2f, DizzyTime = 1.6f, SpinCooldown = 6f;
        public const float RecoverTime = 0.65f, StaggerTime = 2.2f, PoiseMax = 7f;
        public const float FrontShare = 0.5f, BackShare = 1.25f, HeadShare = 2f, StaggeredShare = 1.25f;
        /// <summary>Hits within <see cref="ShrugWindow"/> s that make him throw the hero off.</summary>
        public const int ShrugHits = 4;
        public const float ShrugWindow = 2.2f;

        public int Facing { get; private set; } = 1;
        public State Current { get; private set; }
        /// <summary>1 calm; 2 raging (under <see cref="RageAt"/> of his life); 3 in a frenzy (under <see cref="FrenzyAt"/>).</summary>
        public int Phase { get; private set; } = 1;
        /// <summary>The Butcher in the scene, if any (the boss bar and his arena's meat look for him).</summary>
        public static Butcher Active { get; private set; }
        /// <summary>The side of meat and the lump he throws, as made with his model (hidden; cloned where needed).</summary>
        public Transform CarcassTemplate { get; private set; }
        public Transform MeatTemplate { get; private set; }
        public Material InkMaterial { get; private set; }
        public Material CrimsonMaterial { get; private set; }
        /// <summary>The hero hanging on his hook, while he holds him.</summary>
        public bool Holding => heldPc != null;
        /// <summary>The meat he is going to or feeding on.</summary>
        public ButcherCarcass FeedingOn => feedOn;
        /// <summary>Wind-ups run this much quicker (raging).</summary>
        public float Tempo => Phase >= 2 ? RageTempo : 1f;
        /// <summary>How near he is to staggering (0..<see cref="PoiseMax"/>).</summary>
        public float Poise { get; private set; }
        /// <summary>Where the hook is now (its point), and whether it is out of his fist.</summary>
        public Vector3 HookPosition => hookAt;
        public bool HookOut => Current == State.HookFly || Current == State.HookPull || Current == State.HookStuck;
        /// <summary>The ring the whip can catch on the hook stuck in the stone (null when there is none).</summary>
        public CrimsonVeil.World.GrapplePoint HookRing => hookRing;

        public override bool EngagedWithHero => !IsDead && HasTarget
            && (Current != State.Walk || (Mathf.Abs(target.Position.x - transform.position.x) < SightRange
                                          && Mathf.Abs(target.Position.y - transform.position.y) < 4f));

        public override int CrimsonWorth => 30;

        float stateTime, turnTimer, fall, hookTimer, lastX, moving, phase, stuckFor;
        float waveTimer = WaveFirst;
        int waveTurn;
        bool waveCalled, fightOn;
        readonly ArenaWaves.Schedule waves = new ArenaWaves.Schedule();
        /// <summary>(v0.247.0) What his waves hold the hall with: nothing of his comes against them.</summary>
        public ArenaWaves.Schedule Waves => waves;
        int nextHeavy;   // alternates chop / sweep at close range
        float grabTimer, meatTimer, guardTimer, feedTimer, spinTimer, rainTimer, arrowScan, spinAngle, spinSide;
        bool pendingRoar;
        /// <summary>The first roar of his rage tears a chain with its hook off his belt and flings it (v0.134).</summary>
        public bool ChainRipped => chainRipped;
        public const float RipAt = 0.3f;
        bool chainRipped;
        Transform beltChain;
        int holdHits, lastStepSign;
        CrimsonVeil.Player.PlayerController heldPc;
        ButcherCarcass feedOn;
        readonly float[] recentHits = new float[ShrugHits];
        int hitIndex;
        Vector3 hookAt, hookVel, hookFrom;
        bool hookReturning, hookWasOut;   // (v0.216.3) reeled home on the chain
        Quaternion hookChainRot = Quaternion.identity;
        CrimsonVeil.World.GrapplePoint hookRing;

        Transform visual, cleaver, hook;
        LineRenderer chainLine;
        BossRig rig = BossRig.Empty;
        CreaturePose posed;
        float legL, legR, kneeL, kneeR;
        // (v0.216.2) measured when the prefab is built (LevelKitFactory): in the game the model's mesh cannot be read
        [SerializeField] HeldProp.Handle cleaverHandle, hookHandle;
        HeldBlade blade;   // (v0.216.2) the edge leads the blade (v0.216.7: shared with the other bosses)
        Vector3 cleaverAxis, hookAxis, cleaverEdge, hookEdge;   // (v0.168: the edge from the blade's own shape - a fixed "back" lay along the haft, and the blade turned anyhow)
        CreatureTurn turn = new CreatureTurn(1);

        protected override void Awake()
        {
            maxHealth = MaxHealth;
            contactDamage = 0.5f;
            base.Awake();
            GetComponent<CapsuleCollider>().isTrigger = true;
            visual = CreatureParts.Find(transform, "Visual");
            cleaver = visual != null ? CreatureParts.Find(visual, "Cleaver") : null;
            hook = visual != null ? CreatureParts.Find(visual, "MeatHook") : null;
            if (cleaver != null) { cleaver.SetParent(visual, true); cleaverAxis = HeldProp.LongAxis(cleaver); cleaverEdge = HeldProp.BladeAxis(cleaver, cleaverAxis); }
            if (hook != null) { hook.SetParent(visual, true); hookAxis = HeldProp.LongAxis(hook); hookEdge = HeldProp.BladeAxis(hook, hookAxis); }
            if (!cleaverHandle.found) cleaverHandle = HeldProp.HandleOf(cleaver);   // (v0.216.1)
            blade = new HeldBlade(cleaver, cleaverHandle, ButcherPose.CleaverEdgeBack);
            blade.NoEdgeUp = true;   // (v0.218.3) between the blows never the edge up
            blade.TowardFoe = true;  // (v0.224.0, the user: "a tady je taky nekdy sekacek obracene") between the blows to the foe and the ground
            blade.KeepFistInPlace = true;   // (v0.218.5)
            if (!hookHandle.found) hookHandle = HeldProp.HandleOf(hook);
            CarcassTemplate = visual != null ? CreatureParts.Find(visual, "Carcass") : null;
            MeatTemplate = visual != null ? CreatureParts.Find(visual, "MeatChunk") : null;
            if (CarcassTemplate != null) { CarcassTemplate.SetParent(visual, true); CarcassTemplate.gameObject.SetActive(false); }
            if (MeatTemplate != null) { MeatTemplate.SetParent(visual, true); MeatTemplate.gameObject.SetActive(false); }
            if (hook != null && hook.GetComponent<Renderer>() is Renderer hr) InkMaterial = hr.sharedMaterial;
            if (visual != null)
                foreach (var r in visual.GetComponentsInChildren<Renderer>(true))
                    foreach (var m in r.sharedMaterials)
                        if (m != null && CrimsonMaterial == null && IsCrimson(m)) CrimsonMaterial = m;
            SetupRig();
            SetupChain();
            lastX = transform.position.x;
            for (int i = 0; i < recentHits.Length; i++) recentHits[i] = -99f;
        }

        /// <summary>His crimson (the stains, the meat): a material whose colour is a strong red, whatever it is called.</summary>
        static bool IsCrimson(Material m)
        {
            Color c = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : m.HasProperty("_Color") ? m.GetColor("_Color") : Color.black;
            return m.name.Contains("Crimson") || (c.r > 0.45f && c.g < 0.25f && c.b < 0.25f);
        }

        void SetupRig()
        {
            rig = BossRig.Build(visual);
            beltChain = rig.Bone("Tatter.3.0");   // (the outer chain on his hip, a hook at its end)
            // (v0.216.0) his captured moves over the procedural pose
            if (moves != null && rig.Model != null)
            {
                mocap = gameObject.AddComponent<HeroMocap>();
                mocap.styleLayer = false;
                mocap.Bind(moves, rig.Model);
                var list = new System.Collections.Generic.List<Transform>();
                foreach (var n in HeroMocap.BoneNames) { var t = rig.Bone(n); if (t != null) list.Add(t); }
                mocapBones = list.ToArray();
                mocapRest = new Quaternion[mocapBones.Length];
                for (int i = 0; i < mocapBones.Length; i++) mocapRest[i] = mocapBones[i].localRotation;
                mocapHips = rig.Bone("Hips");
                if (mocapHips != null) mocapHipsRest = mocapHips.localPosition;
            }
            if (Captured != null && Captured.Length > 0 && rig.Model != null)
                captured = new CapturedMoves(rig.Model, Captured, CapturedCues, 0.6f, 0.4f, nameof(State.Recover));
        }

        /// <summary>(v0.221.0, the user: "pokračuj u ostatních") His other captured moves (Meshy text-to-motion, baked by
        /// the level kit from Art/Mocap/meshy/butcher): the hook, the belly, the grab and slam, the meat, the guard, the
        /// feeding, the roar and the stagger - played as the Executioner's (v0.220.0), the hook arm's moves mirrored with
        /// the cleaver in his left hand. The chop, the sweep and the walk stay <see cref="ButcherMoves"/>'.</summary>
        public BakedMotion[] Captured;
        CapturedMoves captured;
        /// <summary>The captured move on him now (its name), and how much of it, 0-1.</summary>
        public string CapturedNow => captured?.Now;
        public float CapturedWeight => captured != null ? captured.Weight : 0f;

        static readonly MoveCue[] CapturedCues =
        {
            new MoveCue(nameof(State.HookWindup), "hook", Beat.Start, Beat.StrikeFrom),
            new MoveCue(nameof(State.HookFly), "hook", Beat.StrikeFrom, Beat.StrikeTo),
            new MoveCue(nameof(State.HookPull), "hook", Beat.StrikeTo, Beat.End),
            new MoveCue(nameof(State.HookStuck), "hook", Beat.StrikeTo, Beat.MoveTo),
            new MoveCue(nameof(State.BellyWindup), "belly", Beat.Start, Beat.StrikeFrom),
            new MoveCue(nameof(State.Belly), "belly", Beat.StrikeFrom, Beat.StrikeTo),
            new MoveCue(nameof(State.GrabWindup), "grab", Beat.Start, Beat.MoveFrom),
            new MoveCue(nameof(State.Grab), "grab", Beat.MoveFrom, Beat.StrikeFrom),
            new MoveCue(nameof(State.Hold), "grab", Beat.StrikeFrom, Beat.StrikeFrom),
            new MoveCue(nameof(State.Slam), "grab", Beat.StrikeFrom, Beat.StrikeTo),
            new MoveCue(nameof(State.MeatWindup), "meat", Beat.Start, Beat.StrikeFrom),
            new MoveCue(nameof(State.MeatThrow), "meat", Beat.StrikeFrom, Beat.StrikeTo),
            new MoveCue(nameof(State.Guard), "guard", Beat.LeadIn, Beat.End),
            new MoveCue(nameof(State.Feed), "feed", Beat.LeadIn, Beat.End),
            new MoveCue(nameof(State.Roar), "roar", Beat.LeadIn, Beat.End),
            new MoveCue(nameof(State.Bellow), "roar", Beat.LeadIn, Beat.End),
            new MoveCue(nameof(State.Staggered), "staggered", Beat.LeadIn, Beat.End),
        };

        Transform[] mocapBones;
        Quaternion[] mocapRest;
        Transform mocapHips;
        Vector3 mocapHipsRest;

        [Tooltip("(v0.216.0) His captured moves (Meshy's motions from text baked onto his bones: Editor BossMocapBaker).")]
        [SerializeField] HeroMocapLibrary moves;
        HeroMocap mocap;
        string lastBlow;
        /// <summary>How much of him his captured moves pose this frame (0: the procedural pose alone).</summary>
        public float MocapWeight => mocap != null ? mocap.Weight : 0f;

        void SetupChain()
        {
            var go = new GameObject("HookChain");
            go.transform.SetParent(transform, false);
            chainLine = go.AddComponent<LineRenderer>();
            chainLine.positionCount = 2;
            chainLine.widthMultiplier = 0.05f;
            chainLine.useWorldSpace = true;
            chainLine.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            chainLine.receiveShadows = false;
            var ink = visual != null ? visual.GetComponentInChildren<Renderer>() : null;
            if (ink != null) chainLine.sharedMaterial = ink.sharedMaterial;
            chainLine.enabled = false;
        }

        protected override void OnEnable() { base.OnEnable(); Active = this; }
        protected override void OnDisable() { base.OnDisable(); Release(false); if (Active == this) Active = null; }

        // ------------------------------------------------------------------ the fight

        protected override void Tick(float dt)
        {
            if (IsDead) { if (chainLine != null) chainLine.enabled = false; DropRing(); Release(false); return; }
            stateTime += dt;
            hookTimer = Mathf.Max(0f, hookTimer - dt);
            grabTimer -= dt; meatTimer -= dt; guardTimer -= dt; feedTimer -= dt; spinTimer -= dt; arrowScan -= dt;
            CheckPhase();   // (his life can fall by any way, not only a blow: looked at every frame)
            var pos = transform.position;
            float dx = HasTarget ? target.Position.x - pos.x : 0f;
            // (v0.238.0, the user: "teď víceméně můžu útočit na nepřátele lukem nebo bičem a nic moc se mi nestane": struck
            // from beyond his sight he stood and took it) once the fight is on he knows the hero anywhere in his hall
            bool sees = HasTarget && (Mathf.Abs(dx) < SightRange || (fightOn && Mathf.Abs(dx) < ArenaWaves.HallSight))
                        && Mathf.Abs(target.Position.y - pos.y) < 4f;

            // he turns slowly, and only while walking: the opening to get behind him
            int want = sees ? (dx >= 0f ? 1 : -1) : Facing;
            if (want != Facing && Current == State.Walk)
            {
                turnTimer += dt;
                if (turnTimer >= TurnTime) { Facing = want; turnTimer = 0f; }
            }
            else if (Current != State.FeedWalk) turnTimer = 0f;   // (going to his meat he turns on his own count)

            float vx = 0f;
            switch (Current)
            {
                case State.Walk:
                {
                    if (pendingRoar) { pendingRoar = false; Enter(State.Roar); break; }
                    if (fightOn && waveTimer <= 0f && HasTarget) { Enter(State.Bellow); break; }
                    bool behind = sees && want != Facing;
                    // low on life, he goes to feed (unless the hero is pressed against him)
                    if (!(sees && Mathf.Abs(dx) < BellyNear) && WantsToFeed(out var meat)) { feedOn = meat; Enter(State.FeedWalk); break; }
                    if (sees && want == Facing && ArrowComing()) { Enter(State.Guard); break; }
                    var sit = new ButcherLogic.Situation
                    {
                        facesHero = sees && want == Facing, heroBehind = behind, distance = Mathf.Abs(dx),
                        heroAbove = HasTarget ? target.Position.y - pos.y : 0f,
                        hookReady = hookTimer <= 0f && hook != null, grabReady = grabTimer <= 0f, meatReady = meatTimer <= 0f,
                        spinReady = spinTimer <= 0f, phase = Phase,
                    };
                    // (v0.247.0) while his wave is at the hero he starts no blow at him: one thing to answer at a time
                    var next = HasTarget && waves.Presses(target.Position.x) ? State.Walk : ButcherLogic.Choose(sit, ref nextHeavy);
                    if (next != State.Walk) Enter(next);
                    else if (turnTimer <= 0f && sees && Mathf.Abs(dx) > 1.9f) vx = Facing * WalkSpeed * (Phase >= 2 ? 1.3f : 1f);
                    break;
                }
                case State.ChopWindup:
                    if (stateTime >= ChopWindupTime * (pulled ? 0.6f : 1f) / Tempo) Enter(State.Chop);
                    break;
                case State.Chop:
                {
                    float t = stateTime / ChopTime;
                    vx = Facing * 3f * (1f - Mathf.Clamp01(t));
                    // the cleaver comes down in front of him; its shock runs on along the floor
                    if (t > 0.45f)
                    {
                        if (!TouchDamage(pos + new Vector3(Facing * ChopReach * 0.65f, 0.9f, 0f), 1.1f, ChopDamage, new Vector2(Facing * 8f, 6f), DamageKind.Crush))
                            TouchDamage(pos + new Vector3(Facing * (ChopReach + 0.6f), 0.3f, 0f), 0.8f, ChopDamage * 0.4f, new Vector2(Facing * 6f, 7f), DamageKind.Crush);
                    }
                    if (stateTime >= ChopTime)
                    {
                        CombatFx.Shake(0.55f);
                        CombatFx.Burst(pos + new Vector3(Facing * ChopReach * 0.75f, 0.05f, 0f), Vector2.up, CombatFx.Ink, 40, 6f);
                        GameSound.Play(Cue.BossChop);
                        Enter(State.Stuck);
                    }
                    break;
                }
                case State.Stuck:
                    // the cleaver bitten into the floor: he heaves at it - the opening
                    if (stateTime >= StuckTime) Enter(State.Recover);
                    break;
                case State.SweepWindup:
                    if (stateTime >= SweepWindupTime / Tempo) Enter(State.Sweep);
                    break;
                case State.Sweep:
                {
                    float t = stateTime / SweepTime;
                    vx = Facing * 2f * (1f - Mathf.Clamp01(t));
                    if (t > 0.25f && t < 0.85f)
                        TouchDamage(pos + new Vector3(Facing * SweepReach * 0.8f, 1.4f, 0f), 1.25f, SweepDamage, new Vector2(Facing * 9f, 3f), DamageKind.Slash);
                    if (stateTime >= SweepTime) Enter(State.Recover);
                    break;
                }
                case State.HookWindup:
                    if (stateTime >= HookWindupTime / Tempo) ThrowHook();
                    break;
                case State.HookFly:
                    FlyHook(dt);
                    break;
                case State.HookPull:
                {
                    // the hero torn to him on the chain; the hook comes home and the chop follows at once
                    hookAt = Vector3.MoveTowards(hookAt, HookHome(), HookReel((hookAt - HookHome()).magnitude, 1.3f) * dt);
                    if ((hookAt - HookHome()).sqrMagnitude < 0.05f || stateTime > 0.7f) { pulled = true; Enter(State.ChopWindup); }
                    break;
                }
                case State.HookStuck:
                    // the hook in the stone: a ring for the whip while he tugs it free, then it comes back
                    if (stateTime >= HookStuckTime) { DropRing(); Enter(State.Recover); }
                    break;
                case State.BellyWindup:
                    if (stateTime >= BellyWindupTime / Tempo) Enter(State.Belly);
                    break;
                case State.Belly:
                {
                    // a heave of the whole body: whoever is pressed against him, in front or behind, is thrown off
                    if (HasTarget && !shoved)
                    {
                        float away = Mathf.Sign(target.Position.x - pos.x);
                        if (away == 0f) away = Facing;
                        Vector3 d = TargetPos - (pos + new Vector3(away * 0.5f, 1.2f, 0f)); d.z = 0f;
                        if (d.sqrMagnitude < BellyReach * BellyReach)
                        {
                            // thrown off whatever takes the blow (the scarf, a shield): the heave is the point of it
                            TouchDamage(pos + new Vector3(away * 0.5f, 1.2f, 0f), BellyReach, BellyDamage, Vector2.zero, DamageKind.Bash);
                            Shove(new Vector2(away * 14f, 6f));
                            GameSound.Play(Cue.HitHeavy);
                            shoved = true;
                        }
                    }
                    if (stateTime >= BellyTime) Enter(State.Recover);
                    break;
                }
                case State.Recover:
                    if (stateTime >= RecoverTime) Enter(State.Walk);
                    break;
                case State.Staggered:
                    if (stateTime >= StaggerTime) { Poise = 0f; Enter(State.Walk); }
                    break;
                // ---- v0.118
                case State.GrabWindup:
                    if (stateTime >= GrabWindupTime / Tempo) Enter(State.Grab);
                    break;
                case State.Grab:
                    vx = Facing * 2.5f * (1f - Mathf.Clamp01(stateTime / GrabTime));
                    if (stateTime >= GrabTime * 0.45f && !Holding && TryGrab()) { Enter(State.Hold); break; }
                    if (stateTime >= GrabTime) Enter(State.Recover);
                    break;
                case State.Hold:
                    if (!HasTarget || heldPc == null) { Release(false); Enter(State.Recover); break; }
                    if (heldPc.Struggles >= BreakStruggles || holdHits >= BreakHits)
                    {
                        // he struggled free, or beat his way out: dropped, and the Butcher off balance a moment
                        Release(true);
                        Poise = Mathf.Min(PoiseMax - 0.01f, Poise + 1.5f);
                        Enter(State.Recover);
                        break;
                    }
                    if (stateTime >= HoldTime) Enter(State.Slam);
                    break;
                case State.Slam:
                    if (stateTime >= SlamTime * 0.7f && Holding)
                    {
                        // dashed against the floor before him
                        Release(false);
                        if (HasTarget)
                        {
                            target.Damageable.ReceiveHit(new DamageInfo { amount = SlamDamage, knockback = new Vector2(Facing * 4f, -3f), point = TargetPos, kind = DamageKind.Crush, source = gameObject });
                            Shove(new Vector2(Facing * 9f, 3f));
                        }
                        CombatFx.Shake(0.6f);
                        CombatFx.Burst(pos + new Vector3(Facing * 1.4f, 0.1f, 0f), Vector2.up, CombatFx.Ink, 30, 5f);
                        GameSound.Play(Cue.BossChop);
                    }
                    if (stateTime >= SlamTime) Enter(State.Recover);
                    break;
                case State.MeatWindup:
                    if (stateTime >= MeatWindupTime / Tempo) { ThrowMeat(); Enter(State.MeatThrow); }
                    break;
                case State.MeatThrow:
                    if (stateTime >= MeatThrowTime) Enter(State.Recover);
                    break;
                case State.Guard:
                    // the cleaver raised before his face, he walks into the shots
                    if (sees && Mathf.Abs(dx) > 2.2f && want == Facing) vx = Facing * GuardWalk;
                    if (stateTime >= GuardTime) Enter(State.Walk);
                    break;
                case State.FeedWalk:
                {
                    if (feedOn == null || !feedOn.CanFeed) { feedOn = null; feedTimer = FeedCooldown * 0.5f; Enter(State.Walk); break; }
                    float to = feedOn.transform.position.x - pos.x;
                    int wantMeat = to >= 0f ? 1 : -1;
                    if (wantMeat != Facing) { turnTimer += dt; if (turnTimer >= TurnTime * 0.6f) { Facing = wantMeat; turnTimer = 0f; } }
                    else if (Mathf.Abs(to) > FeedReach) vx = Facing * WalkSpeed * 1.3f;
                    else Enter(State.Feed);
                    if (sees && Mathf.Abs(dx) < BellyNear) Enter(State.BellyWindup);
                    break;
                }
                case State.Feed:
                {
                    if (feedOn == null || !feedOn.CanFeed || stateTime >= FeedTime || Health.Fraction >= 0.999f)
                    {
                        feedOn = null; feedTimer = FeedCooldown; Enter(State.Recover); break;
                    }
                    float got = feedOn.Eat(FeedRate * dt);
                    Health.Heal(got);
                    break;
                }
                case State.Bellow:
                    // he bellows at the rail and the floor: the shambles answer him
                    if (!waveCalled && stateTime >= BellowCall) { waveCalled = true; CallWave(); }
                    if (stateTime >= BellowTime) Enter(State.Walk);
                    break;
                case State.Roar:
                    if (!chainRipped && Phase >= 2 && stateTime >= RipAt) RipChain();
                    if (!shoved && stateTime >= 0.3f)
                    {
                        // the roar throws off whoever is near him
                        shoved = true;
                        CombatFx.Shake(0.7f);
                        CombatFx.Burst(pos + Vector3.up * 2.9f, Vector2.up, CombatFx.Crimson, 50, 6f);
                        if (HasTarget && Mathf.Abs(dx) < 3.2f) Shove(new Vector2(Mathf.Sign(dx == 0f ? Facing : dx) * 11f, 5f));
                    }
                    if (stateTime >= RoarTime) Enter(State.Walk);
                    break;
                case State.SpinWindup:
                    if (stateTime >= SpinWindupTime) Enter(State.Spin);
                    break;
                case State.Spin:
                    // round and round with the cleaver held out, dragging himself after the hero
                    if (HasTarget && Mathf.Abs(dx) > 0.3f) vx = Mathf.Sign(dx) * SpinSpeed;
                    TouchDamage(pos + Vector3.up * 1.5f, SpinReach, SpinDamage, new Vector2(Mathf.Sign(dx == 0f ? Facing : dx) * 9f, 4f), DamageKind.Slash);
                    if (stateTime >= SpinTime) { if (HasTarget) Facing = dx >= 0f ? 1 : -1; Enter(State.Dizzy); }
                    break;
                case State.Dizzy:
                    if (stateTime >= DizzyTime) Enter(State.Walk);
                    break;
            }
            if (EngagedWithHero) fightOn = true;
            // (v0.247.0) the hall rests between his waves: the count to the next runs once the last is over; and no hook
            // falls on the hero while a wave is in the hall, nor right after it
            waves.Tick(dt);
            if (fightOn && Current != State.Bellow && Current != State.Roar && !waves.Live) waveTimer -= dt;
            if (Phase >= 2 && EngagedWithHero && Current != State.Roar && Current != State.Staggered && waves.Quiet >= ArenaWaves.AloneAfter)
            {
                rainTimer -= dt;
                if (rainTimer <= 0f) { rainTimer = Phase >= 3 ? FrenzyRainEvery : RainEvery; RainHook(); }
            }
            if (Current != State.HookPull && Current != State.ChopWindup && Current != State.Chop) pulled = false;

            // he walks on the ground, never off a ledge, and his whole body stops at a wall, a ledge or a low ceiling
            if (vx != 0f)
            {
                int dir = vx > 0f ? 1 : -1;
                bool floor = !float.IsNaN(GroundBelow(pos + new Vector3(dir * 0.9f, 0.5f, 0f), 1.4f));
                if (floor) pos.x += BodyStep(pos, vx * dt);
            }
            float g = GroundBelow(pos + Vector3.up * 0.8f, 3f);
            if (!float.IsNaN(g) && pos.y - g < 0.15f) { pos.y = Mathf.MoveTowards(pos.y, g, 8f * dt); fall = 0f; }
            else { fall -= 25f * dt; pos.y += fall * dt; }
            transform.position = pos;

            Animate(dt);
            // his bulk hurts to run into, except while he hangs on his stuck cleaver or reels
            if (Current != State.Stuck && Current != State.Staggered && Current != State.Hold && Current != State.Dizzy && Current != State.Feed
                && Current != State.HookPull && !(pulled && Current == State.ChopWindup))   // (torn in on the chain he is not shoved off again before the chop)
                TouchDamage(pos + Vector3.up * 1.2f, 0.75f, contactDamage, new Vector2(Mathf.Sign(dx == 0f ? Facing : dx) * 6f, 3f));
        }

        bool pulled, shoved;

        /// <summary>Throws the hero along <paramref name="velocity"/> whatever took the blow.</summary>
        void Shove(Vector2 velocity)
        {
            if (!target.IsValid) return;
            var pc = target.Health.GetComponent<CrimsonVeil.Player.PlayerController>();
            if (pc != null && pc.Motor != null) pc.Motor.ApplyKnockback(velocity, 0.3f);
        }

        void Enter(State s)
        {
            if (heldPc != null && s != State.Hold && s != State.Slam) Release(false);
            if (s == State.Spin) spinSide = visual != null ? visual.TransformDirection(Vector3.right).x : Facing;
            if (s == State.Guard) guardTimer = GuardTime + GuardCooldown;
            if (s == State.GrabWindup) grabTimer = GrabCooldown;
            if (s == State.MeatWindup) meatTimer = MeatCooldown;
            if (s == State.SpinWindup) spinTimer = SpinCooldown;
            if (s == State.Hold) holdHits = 0;
            if (s == State.Roar) GameSound.Play(Cue.BossRoar);
            if (s == State.Bellow)
            {
                waveCalled = false;
                waveTimer = Phase >= 3 ? FrenzyWaveEvery : Phase >= 2 ? RageWaveEvery : WaveEvery;
                GameSound.Play(Cue.BossRoar, 0.7f);
            }
            if (s == State.Chop) lastBlow = ButcherMoves.Chop;
            else if (s == State.Sweep) lastBlow = ButcherMoves.Sweep;
            else if (s != State.Stuck && s != State.Recover) lastBlow = null;
            Current = s;
            stateTime = 0f;
            shoved = false;
            // every blow says itself the same way the bestiary's do: the crimson telegraph over the arm that strikes
            var p = transform.position;
            switch (s)
            {
                case State.ChopWindup: CombatFx.Telegraph(p + new Vector3(Facing * 0.45f, 3.75f, 0f)); break;
                case State.SweepWindup: CombatFx.Telegraph(p + new Vector3(-Facing * 1f, 1.75f, 0f)); break;
                case State.HookWindup: CombatFx.Telegraph(p + new Vector3(-Facing * 0.55f, 3.2f, 0f)); break;
                case State.BellyWindup: CombatFx.Telegraph(p + new Vector3(0f, 1.75f, 0f)); break;
                case State.GrabWindup: CombatFx.Telegraph(p + new Vector3(Facing * 0.9f, 2.2f, 0f)); break;
                case State.MeatWindup: CombatFx.Telegraph(p + new Vector3(-Facing * 0.8f, 1.2f, 0f)); break;
                case State.SpinWindup: CombatFx.Telegraph(p + new Vector3(0f, 3.4f, 0f)); break;
            }
        }

        /// <summary>Where the hook sits in his fist (its origin, as <see cref="hookAt"/> is kept): it is thrown from
        /// there and comes home there (v0.216.3 - from the wrist it leapt 0.7 m as it left the fist and as it came back).</summary>
        Vector3 HookHome()
        {
            var hand = HookHand(out _);
            if (hand == null) return transform.position + new Vector3(-Facing * 0.5f, 1.3f, 0f);
            if (hook != null && hookHandle.found && rig.HasFist(hand))
                return rig.Grip(hand) - HeldHookRotation(hand) * Vector3.Scale(hook.lossyScale, hookHandle.grip);
            return hand.position;
        }

        /// <summary>(v0.216.3) How fast the chain draws the hook home: slowing the last metre into the fist.</summary>
        static float HookReel(float left, float pace) => HookSpeed * pace * Mathf.Clamp(left / 1.2f, 0.3f, 1f);

        Quaternion HeldHookRotation(Transform hand) => HeldProp.Hold(rig.Fist(hand), hookHandle.haft, hookHandle.edge, ButcherPose.HookEdgeBack);

        /// <summary>(v0.216.3) The hook on its chain: its head along <paramref name="dir"/> (away from his fist - leading as it
        /// flies out, trailing as the chain draws it home), its curve upwards.</summary>
        Quaternion HookOnChain(Vector3 dir)
        {
            Vector3 up = Vector3.ProjectOnPlane(Vector3.up, dir);
            if (up.sqrMagnitude < 1e-4f) up = Vector3.ProjectOnPlane(Vector3.forward, dir);
            return Quaternion.LookRotation(dir, up) * Quaternion.Inverse(Quaternion.LookRotation(hookHandle.haft, hookHandle.edge));
        }

        /// <summary>The hook is out of his fist and on its way home on the chain after a miss or the stone (v0.216.3: it
        /// was back in his fist at once, from as far as the chain reaches).</summary>
        public bool HookReturning => hookReturning;

        void ThrowHook()
        {
            hookFrom = HookHome();
            hookAt = hookFrom;
            hookReturning = false;
            if (hook != null) hookChainRot = hook.rotation;   // (turned from the fist's hold, not flicked)
            Vector3 aim = HasTarget ? TargetPos : hookFrom + new Vector3(Facing * HookRange, 0f, 0f);
            Vector3 d = aim - hookFrom; d.z = 0f;
            if (d.sqrMagnitude < 0.01f) d = new Vector3(Facing, 0f, 0f);
            hookVel = d.normalized * HookSpeed;
            hookTimer = Phase >= 2 ? RageHookCooldown : HookCooldown;
            GameSound.Play(Cue.BossChain);
            Enter(State.HookFly);
        }

        void FlyHook(float dt)
        {
            Vector3 next = hookAt + hookVel * dt;
            // caught the hero: torn to him
            if (HasTarget)
            {
                Vector3 c = TargetPos - next; c.z = 0f;
                HitZones.Circle(next, 0.55f, HitZones.Foe);
                if (c.sqrMagnitude < 0.55f * 0.55f)
                {
                    Vector3 toMe = transform.position - target.Position; toMe.z = 0f;
                    float pull = Mathf.Clamp(Mathf.Abs(toMe.x) * 2.4f, 6f, 20f);
                    bool hit = target.Damageable.ReceiveHit(new DamageInfo
                    {
                        amount = HookDamage, knockback = new Vector2(Mathf.Sign(toMe.x) * pull, 4f), point = next,
                        kind = DamageKind.Pierce, source = gameObject,
                    });
                    hookAt = next;
                    // turned by the shield, Stagger has sent it back already; taken by the scarf (or on a hero just
                    // risen), it has caught him all the same: he is torn in
                    if (Current != State.HookFly) return;
                    Shove(new Vector2(Mathf.Sign(toMe.x) * pull, 4f));   // (torn in whatever the blow did: the chain is the point of it)
                    Enter(State.HookPull);
                    return;
                }
            }
            // missed: it bites into whatever it strikes - or falls back at the chain's end
            if (Physics.Linecast(hookAt, next, out var hitStone, ~0, QueryTriggerInteraction.Ignore))
            {
                hookAt = hitStone.point - hookVel.normalized * 0.05f;
                MakeRing();
                CombatFx.Burst(hookAt, -hookVel.normalized, CombatFx.Ink, 16, 4f);
                CombatFx.Shake(0.2f);
                Enter(State.HookStuck);
                return;
            }
            hookAt = next;
            if ((hookAt - hookFrom).sqrMagnitude > HookRange * HookRange) Enter(State.Recover);
        }

        /// <summary>The hero's chest is within his reach: he hangs him on the hook (a roll or a dash slips it).</summary>
        bool TryGrab()
        {
            if (!HasTarget) return false;
            var pc = target.Health.GetComponent<CrimsonVeil.Player.PlayerController>();
            if (pc == null || target.Health.Model.IsInvulnerable || pc.Motor.IsDashing || pc.Motor.IsRolling) return false;
            Vector3 hand = transform.position + new Vector3(Facing * 1.5f, 1.4f, 0f);
            Vector3 d = TargetPos - hand; d.z = 0f;
            HitZones.Circle(hand, GrabReach * 0.7071f, HitZones.Foe);
            if (d.sqrMagnitude > GrabReach * GrabReach * 0.5f) return false;
            heldPc = pc;
            pc.Holder = HoldPoint;
            CombatFx.Burst(TargetPos, Vector2.up, CombatFx.Crimson, 16, 3f);
            CombatFx.Shake(0.3f);
            GameSound.Play(Cue.BossChain);
            target.Damageable.ReceiveHit(new DamageInfo { amount = 0.25f, point = TargetPos, kind = DamageKind.Pierce, source = gameObject });
            return true;
        }

        /// <summary>Where the hero hangs while held: from the hook in his fist, held up before him.</summary>
        Vector3 HoldPoint()
        {
            // (at arm's length before him, whichever arm the camera sees: never hidden behind his bulk)
            var p = transform.position;
            return new Vector3(p.x + Facing * 1.45f, p.y + 1.15f, p.z);
        }

        /// <summary>Lets go of the hero (<paramref name="struggledFree"/>: he wrenched himself off, a little away).</summary>
        void Release(bool struggledFree)
        {
            if (heldPc == null) return;
            var pc = heldPc;
            heldPc = null;
            if (pc != null) pc.Holder = null;
            if (struggledFree) { Shove(new Vector2(Facing * 7f, 5f)); CombatFx.Burst(TargetPos, Vector2.up, CombatFx.Ink, 18, 4f); }
        }

        /// <summary>A lump of meat thrown in an arc at the hero.</summary>
        void ThrowMeat()
        {
            var hand = HookHand(out _);
            Vector3 from = hand != null ? hand.position : transform.position + new Vector3(Facing * 0.6f, 2.2f, 0f);
            Vector3 to = HasTarget ? target.Position + Vector3.up * 0.5f : from + new Vector3(Facing * 8f, -2f, 0f);
            from.z = to.z = transform.position.z;
            float time = Mathf.Clamp(Mathf.Abs(to.x - from.x) / 11f, 0.55f, 1.1f);
            ButcherMeat.Throw(MeatTemplate, from, ButcherMeat.Aim(from, to, time), gameObject, CrimsonMaterial);
            GameSound.Play(Cue.SwingShield);
        }

        /// <summary>
        /// (v0.238.0, the user: "ty mechaniky musí vynucovat pohyb po aréně ... můžou vyrážet i věci z podlahy nebo naopak
        /// padat ve vlnách ze stropu") His bellow sets the shambles going, by turns: a row of meat let down from the rail
        /// over the whole hall but for a gap some way from the hero (<see cref="HangingCarcass"/>: run to the gap, or crouch
        /// under; then it hangs at head height - slide under it), or boiling blood bursting out along the floor from his feet
        /// to both walls, quicker than a run (<see cref="BloodGeyser"/>: jump it, dash through it). Raging, the blood follows
        /// the meat - (v0.247.0) once the meat is hoisted again, never along the floor under it; in a frenzy the blood that
        /// comes alone bursts every other cell in a beat.
        /// </summary>
        void CallWave()
        {
            if (!HasTarget) return;
            var pos = transform.position;
            ArenaWaves.Hall(pos, out float left, out float right);
            float floor = GroundBelow(pos + Vector3.up * 0.5f, 6f);
            if (float.IsNaN(floor)) floor = pos.y;
            bool meat = waveTurn % 2 == 0, blood = !meat || Phase >= 2;
            waveTurn++;
            float bloodAt = 0f;
            if (meat)
            {
                float gap = ArenaWaves.GapFor(target.Position.x, left, right, MeatGapHalf, MeatGapReach, pos.x);
                var row = ArenaWaves.Comb(left, right, MeatSpacing, gap, MeatGapHalf);
                row.RemoveAll(c => Mathf.Abs(c.x - pos.x) < MeatClear);   // (not down on his own head)
                foreach (var c in row)
                {
                    float y = ArenaWaves.FloorAt(c.x, floor + 1f, floor);
                    float ceiling = Mathf.Min(ArenaWaves.CeilingAt(c.x, y + 1f, y + 9f), y + 9f) - 0.1f;
                    HangingCarcass.Drop(c.x, ceiling, y, c.delay, CarcassTemplate, InkMaterial, gameObject);
                }
                // (v0.247.0) the blood that follows comes once the meat is hoisted again - never along the floor under it
                bloodAt = waves.Add(row, HangingCarcass.HalfWidth, HangingCarcass.Warning, HangingCarcass.Lasts) + ArenaWaves.Breather;
            }
            if (!blood) return;
            var cells = Phase >= 3 && !meat ? ArenaWaves.Alternate(left, right, FrenzySpacing, FrenzyBeat, FrenzyBeats)
                                            : ArenaWaves.Run(left, right, pos.x, BloodSpacing, BloodSpeed, bloodAt);
            cells.RemoveAll(c => Mathf.Abs(c.x - pos.x) < BloodClear);   // (out from under his boots, not up through him)
            foreach (var c in cells)
                BloodGeyser.Raise(c.x, ArenaWaves.FloorAt(c.x, floor + 1f, floor), c.delay, gameObject, CrimsonMaterial);
            waves.Add(cells, BloodGeyser.HalfWidth, ArenaWaves.Warning, BloodGeyser.Lasts);
        }

        /// <summary>Raging, he lets a hook fall from the rail above where the hero stands.</summary>
        void RainHook()
        {
            if (!HasTarget) return;
            Vector3 h = target.Position;
            float ceiling = Physics.Raycast(h + Vector3.up * 1.2f, Vector3.up, out var up, 14f, ~0, QueryTriggerInteraction.Ignore) ? up.point.y - 0.15f : h.y + 9f;
            float floor = GroundBelow(h + Vector3.up * 0.5f, 6f);
            if (float.IsNaN(floor)) floor = h.y;
            FallingHook.Drop(h.x, transform.position.z, ceiling, floor, hook, InkMaterial, gameObject);
        }

        /// <summary>Low on life with his feeding not long past: the nearest meat still hanging, within his reach.</summary>
        bool WantsToFeed(out ButcherCarcass meat)
        {
            meat = null;
            if (feedTimer > 0f || Health.Fraction >= FeedBelow) return false;
            float best = FeedSeek;
            foreach (var c in ButcherCarcass.All)
            {
                if (c == null || !c.CanFeed) continue;
                float d = Mathf.Abs(c.transform.position.x - transform.position.x);
                if (d < best && Mathf.Abs(c.transform.position.y - transform.position.y) < 6f) { best = d; meat = c; }
            }
            return meat != null;
        }

        /// <summary>An arrow of the hero's is flying at him from in front (looked for a few times a second).</summary>
        bool ArrowComing()
        {
            if (guardTimer > 0f || arrowScan > 0f) return false;
            arrowScan = 0.12f;
            var me = transform.position;
            foreach (var a in Object.FindObjectsByType<CrimsonVeil.Veil.VeilArrow>(FindObjectsSortMode.None))
            {
                if (a == null || a.HasHit) continue;
                Vector3 d = a.transform.position - me;
                if (Mathf.Sign(d.x) != Facing || Mathf.Abs(d.x) > 8f || d.y < -1f || d.y > 4.5f) continue;
                if (a.Velocity.x * Facing < 0f) return true;
            }
            return false;
        }

        void MakeRing()
        {
            DropRing();
            var go = new GameObject("ButcherHookRing");
            go.transform.position = hookAt;
            hookRing = go.AddComponent<CrimsonVeil.World.GrapplePoint>();
        }

        void DropRing()
        {
            if (hookRing != null) Destroy(hookRing.gameObject);
            hookRing = null;
        }

        void OnDestroy() => DropRing();

        // ------------------------------------------------------------------ defence

        /// <summary>No blow makes him reel: a heavy body (blows fill his poise instead).</summary>
        protected override float HitReel => Current == State.Staggered ? HurtReel : 0f;

        bool FromFront(in DamageInfo info)
        {
            float attackerX = info.source != null ? info.source.transform.position.x : info.point.x;
            return ShieldMonkLogic.FromFront(Facing, transform.position.x, attackerX);
        }

        bool OnHead(in DamageInfo info)
            => info.point.y > transform.position.y + (Current == State.Feed ? ButcherLogic.FeedingHeadHeight : ButcherLogic.HeadHeight);

        /// <summary>Opened up: hanging on his stuck cleaver, reeling dizzy from his spin, or bent over his meat.</summary>
        bool Open => Current == State.Stuck || Current == State.Dizzy || Current == State.Feed;

        /// <summary>His cleaver raised turns every blow from the front.</summary>
        protected override bool AcceptHit(in DamageInfo info)
        {
            if (Current != State.Guard || !FromFront(info)) return true;
            CombatFx.Burst(info.point, new Vector2(-Facing, 0.4f), CombatFx.Spark, 14, 5f);
            GameSound.Play(Cue.Block);
            Deflection.Report(gameObject, info);
            return false;
        }

        protected override float DamageMultiplier(in DamageInfo info)
            => ButcherLogic.Share(FromFront(info), OnHead(info), Open, Current == State.Staggered);

        /// <summary>(v0.239.0) Felled, his shambles fall still: no blood, meat nor hook he let loose strikes after him.</summary>
        protected override void OnDeath()
        {
            BloodGeyser.Calm(gameObject);
            HangingCarcass.Calm(gameObject);
            waves.Clear();
            FallingHook.Calm(gameObject);
            base.OnDeath();
        }

        protected override void OnHurt(in DamageInfo info)
        {
            fightOn = true;   // (struck from afar, the shambles stir all the same: there is no standing off)
            if (CheckPhase()) return;   // (the blow that broke him into rage: he roars, it does not stagger him)
            if (Current == State.Hold) { holdHits++; return; }
            // a blow to his head tears him from his meat
            if (Current == State.Feed && info.point.y > transform.position.y + ButcherLogic.FeedingHeadHeight) { feedOn = null; feedTimer = FeedCooldown; StaggerNow(); return; }
            if (Current == State.Staggered) return;
            // shot at or thrust at from in front: up goes the cleaver
            if ((info.kind == DamageKind.Arrow || info.kind == DamageKind.Pierce) && FromFront(info) && guardTimer <= 0f
                && (Current == State.Walk || Current == State.Recover))
            {
                Poise += ButcherLogic.PoiseOf(info);
                Enter(State.Guard);
                return;
            }
            Poise += ButcherLogic.PoiseOf(info);
            if (Poise >= PoiseMax) { StaggerNow(); return; }
            // struck four times in a breath: he throws the hero off
            recentHits[hitIndex] = Time.time;
            hitIndex = (hitIndex + 1) % recentHits.Length;
            if (ButcherLogic.Shrugs(recentHits, Time.time) && (Current == State.Walk || Current == State.Recover))
            {
                for (int i = 0; i < recentHits.Length; i++) recentHits[i] = -99f;
                Enter(State.BellyWindup);
            }
        }

        /// <summary>Under half his life he rages, under a fifth he is in a frenzy: each begins with a roar.</summary>
        /// <summary>His hook hand, gone down to his hip, tears the chain off the belt and flings it at the hero.</summary>
        void RipChain()
        {
            chainRipped = true;
            var pos = transform.position;
            Vector3 from = beltChain != null ? beltChain.position : pos + Vector3.up * 1f;
            if (beltChain != null) beltChain.localScale = Vector3.one * 1e-3f;   // (gone from the belt: its links and hook with it)
            Vector3 to = HasTarget ? target.Position + Vector3.up * 0.9f : pos + new Vector3(Facing * 5f, 0f, 0f);
            FlungChain.Fling(from, to, gameObject, InkMaterial);
            GameSound.Play(Cue.BossChain, 1f);
            CombatFx.Burst(from, Vector2.up, CombatFx.Ink, 18, 4f);
        }

        bool CheckPhase()
        {
            int ph = ButcherLogic.PhaseAt(Health.Fraction);
            if (ph <= Phase || IsDead) return false;
            Phase = ph;
            rainTimer = 1.5f;
            if (Current == State.Walk || Current == State.Recover || Current == State.Guard) Enter(State.Roar);
            else pendingRoar = true;
            return true;
        }

        void StaggerNow()
        {
            Release(false);
            Poise = PoiseMax;
            if (HookOut) { DropRing(); }
            Enter(State.Staggered);
            CombatFx.HitStop(0.12f);
            CombatFx.Shake(0.5f);
            CombatFx.Burst(transform.position + Vector3.up * 2f, Vector2.up, CombatFx.Crimson, 40, 5f);
        }

        /// <summary>
        /// The hero's shield turned his blow (block or parry): a boss does not reel from it. The hook thrown on its
        /// chain flies back to his fist; any other blow fills his poise (a parry the more).
        /// </summary>
        public override void Stagger()
        {
            if (IsDead) return;
            if (Current == State.HookFly) { Enter(State.Recover); return; }
            if (Current == State.Staggered) return;
            Poise += 1.5f;
            if (Poise >= PoiseMax) StaggerNow();
        }

        // ------------------------------------------------------------------ the body

        /// <summary>The cleaver is in the arm on the camera's side (in front of his body whichever way he faces).</summary>
        /// <summary>(v0.216.4) Over how much of his turn (the visual's right side, -1..1 along x) the weapons pass from hand
        /// to hand: half a turn's worth either side of facing the camera.</summary>
        public const float HandOverBand = 0.9f;
        /// <summary>(v0.216.4) How far before him (towards the camera) the weapons pass from hand to hand, metres.</summary>
        public const float HandOverReach = 0.45f;

        /// <summary>(v0.216.4, the user: "ano" - the weapons leapt from hand to hand as he turned) How far the cleaver is in his
        /// right hand (and the hook in his left), 0-1, by how far he has turned: the cleaver is in the hand on the camera's
        /// side, and as he turns he passes both weapons across before him instead of their swapping hands in one frame.</summary>
        public float CleaverInRight => handOver >= 0f ? Mathf.SmoothStep(0f, 1f, handOver) : SideNow() >= 0f ? 1f : 0f;

        /// <summary>(v0.216.4) The least time the weapons take to pass from hand to hand, seconds: his turn crosses the
        /// camera in a tenth of a second, and they flew across him in six frames.</summary>
        public const float HandOverTime = 0.5f;   // (v0.218.6: 0.35 turned the cleaver 60 deg a frame in the pass)

        float handOver = -1f;

        float SideNow() => Current == State.Spin ? spinSide : visual != null ? visual.TransformDirection(Vector3.right).x : Facing;

        /// <summary>(v0.216.4) Follows his turn, but no faster than <see cref="HandOverTime"/> from hand to hand.</summary>
        void StepHandOver(float dt)
        {
            float side = SideNow();
            float want = PassesHands ? Mathf.InverseLerp(-HandOverBand, HandOverBand, side) : side >= 0f ? 1f : 0f;
            if (Mathf.Abs(want - handOver) > 1e-4f && handOver >= 0f) handOverTo = want > handOver ? 1f : 0f;
            handOver = handOver < 0f || !PassesHands ? want : Mathf.MoveTowards(handOver, want, dt / HandOverTime);
        }

        /// <summary>(v0.218.5) Which hand the weapons are passing to: 1 the cleaver to the right, 0 to the left.</summary>
        float handOverTo = 1f;

        /// <summary>(v0.216.4) Off only to show the weapons leaping from hand to hand as before, side by side.</summary>
        public static bool PassesHands = true;

        /// <summary>Whether the weapons are passing from hand to hand (v0.216.4).</summary>
        public bool HandingOver { get { float h = CleaverInRight; return h > 0.001f && h < 0.999f; } }

        Transform CleaverHand(out Transform forearm)
        {
            bool right = CleaverInRight >= 0.5f;   // (v0.216.4: as the weapons pass, not as he turns)
            forearm = right ? rig.LowerArmR : rig.LowerArmL;
            return right ? rig.HandR : rig.HandL;
        }

        Transform HookHand(out Transform forearm)
        {
            bool right = CleaverInRight < 0.5f;
            forearm = right ? rig.LowerArmR : rig.LowerArmL;
            return right ? rig.HandR : rig.HandL;
        }

        float Progress()
        {
            switch (Current)
            {
                case State.ChopWindup: return Mathf.Clamp01(stateTime / (ChopWindupTime * (pulled ? 0.6f : 1f) / Tempo));
                case State.Chop: return Mathf.Clamp01(stateTime / ChopTime);
                case State.Stuck: return Mathf.Clamp01(stateTime / StuckTime);
                case State.SweepWindup: return Mathf.Clamp01(stateTime / (SweepWindupTime / Tempo));
                case State.Sweep: return Mathf.Clamp01(stateTime / SweepTime);
                case State.HookWindup: return Mathf.Clamp01(stateTime / (HookWindupTime / Tempo));
                case State.HookFly: return Mathf.Clamp01(stateTime / (HookRange / HookSpeed));   // (v0.221.0) the throw's follow-through
                case State.HookPull: return Mathf.Clamp01(stateTime / 0.7f);
                case State.HookStuck: return Mathf.Clamp01(stateTime / HookStuckTime);
                case State.BellyWindup: return Mathf.Clamp01(stateTime / (BellyWindupTime / Tempo));
                case State.Belly: return Mathf.Clamp01(stateTime / BellyTime);
                case State.Recover: return Mathf.Clamp01(stateTime / RecoverTime);
                case State.Staggered: return Mathf.Clamp01(stateTime / StaggerTime);
                case State.GrabWindup: return Mathf.Clamp01(stateTime / (GrabWindupTime / Tempo));
                case State.Grab: return Mathf.Clamp01(stateTime / GrabTime);
                case State.Hold: return Mathf.Clamp01(stateTime / HoldTime);
                case State.Slam: return Mathf.Clamp01(stateTime / SlamTime);
                case State.MeatWindup: return Mathf.Clamp01(stateTime / (MeatWindupTime / Tempo));
                case State.MeatThrow: return Mathf.Clamp01(stateTime / MeatThrowTime);
                case State.Guard: return Mathf.Clamp01(stateTime / GuardTime);
                case State.Feed: return Mathf.Clamp01(stateTime / FeedTime);
                case State.Roar: return Mathf.Clamp01(stateTime / RoarTime);
                case State.Bellow: return Mathf.Clamp01(stateTime / BellowTime);
                case State.SpinWindup: return Mathf.Clamp01(stateTime / SpinWindupTime);
                case State.Spin: return Mathf.Clamp01(stateTime / SpinTime);
                case State.Dizzy: return Mathf.Clamp01(stateTime / DizzyTime);
                default: return 0f;
            }
        }

        void Animate(float dt)
        {
            float x = transform.position.x, moved = Mathf.Abs(x - lastX);
            lastX = x;
            moving = Mathf.Lerp(moving, dt > 0f ? Mathf.Clamp01(moved / dt / WalkSpeed) : 0f, 1f - Mathf.Exp(-6f * dt));
            phase = Mathf.Repeat(phase + moved / rig.GaitStride(ButcherPose.Stride), 1f);   // (v0.168: by his legs' length)
            // each heavy footfall is heard (and felt)
            int stepSign = Mathf.Sin(phase * Mathf.PI * 2f) >= 0f ? 1 : -1;
            if (stepSign != lastStepSign && moving > 0.4f) { GameSound.Play(Cue.BossStep, 0.9f); CombatFx.Shake(0.04f); }
            lastStepSign = stepSign;
            var pose = ButcherPose.Body(Current, Progress(), moving, phase, Time.time, out float thighL, out float thighR, out float knL, out float knR);
            // (v0.168) walking, the feet planted on the ground
            if (Current == State.Walk || Current == State.FeedWalk) rig.Gait(phase, moving, ref thighL, ref thighR, ref knL, ref knR, ref pose.lift);
            if (Current == State.Roar && Phase >= 2 && (!chainRipped || stateTime < RipAt + 0.35f))
            {
                // the roar that tears the chain off: the hook hand goes down to the hip, grips, and flings it up and out
                float reach = Mathf.Clamp01(stateTime / RipAt), fling = Mathf.Clamp01((stateTime - RipAt) / 0.35f);
                pose.armR = Mathf.Lerp(Mathf.Lerp(pose.armR, 12f, reach), -60f, fling);
                pose.elbowR = Mathf.Lerp(Mathf.Lerp(pose.elbowR, 55f, reach), 15f, fling);
            }
            bool snap = Current == State.Chop || Current == State.Sweep || Current == State.Belly;
            float k = 1f - Mathf.Exp(-(snap ? 30f : 11f) * dt);
            posed.spine = Mathf.Lerp(posed.spine, pose.spine, k); posed.chest = Mathf.Lerp(posed.chest, pose.chest, k);
            posed.head = Mathf.Lerp(posed.head, pose.head, k);
            posed.armL = Mathf.Lerp(posed.armL, pose.armL, k); posed.elbowL = Mathf.Lerp(posed.elbowL, pose.elbowL, k);
            posed.armR = Mathf.Lerp(posed.armR, pose.armR, k); posed.elbowR = Mathf.Lerp(posed.elbowR, pose.elbowR, k);
            posed.lift = Mathf.Lerp(posed.lift, pose.lift, k); posed.lunge = Mathf.Lerp(posed.lunge, pose.lunge, k);
            legL = Mathf.Lerp(legL, thighL, k); legR = Mathf.Lerp(legR, thighR, k);
            kneeL = Mathf.Lerp(kneeL, knL, k); kneeR = Mathf.Lerp(kneeR, knR, k);
            if (visual != null)
            {
                visual.localRotation = turn.Step(Facing, dt, 0.45f);
                if (Current == State.Spin) { spinAngle += 840f * dt; visual.localRotation = Quaternion.AngleAxis(spinAngle, Vector3.up) * visual.localRotation; }
                else spinAngle = 0f;
                // (v0.216.0) a captured move crouches him itself: the procedural rise and fall gives way to it
                visual.localPosition = new Vector3(posed.lunge * Facing, posed.lift * (1f - MocapWeight), 0f);
            }
            // (v0.216.0) every bone a clip moves back at its rest first: what the procedural pose does not set (the hips'
            // place, the neck, the shoulders, the feet) stayed where the last clip left it when it faded out
            if (mocapBones != null)
                for (int i = 0; i < mocapBones.Length; i++) mocapBones[i].localRotation = mocapRest[i];
            if (mocapHips != null) mocapHips.localPosition = mocapHipsRest;
            // armL/elbowL of the pose are the cleaver arm (on the camera's side), armR/elbowR the hook arm
            // (v0.216.4) blended as the weapons pass from hand to hand: the cleaver arm's pose passed to the other arm in one frame
            StepHandOver(dt);
            float inR = CleaverInRight;
            captured?.Restore();   // (v0.221.0)
            rig.Spine?.Set(posed.spine); rig.Chest?.Set(posed.chest); rig.Head?.Set(posed.head);
            rig.ArmR?.Set(Mathf.Lerp(posed.armR, posed.armL, inR)); rig.ElbowR?.Set(Mathf.Lerp(posed.elbowR, posed.elbowL, inR));
            rig.ArmL?.Set(Mathf.Lerp(posed.armL, posed.armR, inR)); rig.ElbowL?.Set(Mathf.Lerp(posed.elbowL, posed.elbowR, inR));
            rig.ThighL?.Set(legL); rig.ThighR?.Set(legR); rig.KneeL?.Set(-kneeL); rig.KneeR?.Set(-kneeR);
            // (v0.216.0) the wrists at their rest under the procedural pose (the captured moves turn them)
            var ch = CleaverHand(out var cf); var hh = HookHand(out var hf);
            rig.Wrist(ch, cf, 0f, 0f);
            rig.Wrist(hh, hf, 0f, 0f);
            // (v0.216.0) the captured move over all that (the cleaver in his left hand: the mirrored clip)
            if (mocap != null && mocap.IsReady)
                mocap.Apply(ButcherMoves.Choose(Current, Progress(), lastBlow, moving, dt > 0f ? moved / dt : 0f, ch == rig.HandL), dt);
            captured?.Play(Current.ToString(), Progress(), CleaverInRight < 0.5f, dt);   // (v0.221.0) his other captured moves
            rig.Hands?.Apply(1f, 1f, dt);
            MeetHands();
            PlaceWeapons(dt);
            // (last: the wrist turning the edge moves the arm too - the weapons kept as they lie in the fists)
            var cleaverIn = HeldIn(cleaver, HandingOver); var hookIn = HeldIn(hook, HookOut || hookReturning || HandingOver);   // (passing: as the pass placed them)
            Vector3 cp = default, hp = default; Quaternion cr = default, hr = default;
            // (passing: moved as the two fists move, the nearer more, and not turned with either - the pass turns them)
            bool passing = HandingOver && rig.HandL != null && rig.HandR != null;
            Vector3 gL0 = passing ? rig.Grip(rig.HandL) : default, gR0 = passing ? rig.Grip(rig.HandR) : default;
            if (cleaverIn != null) { cp = cleaverIn.InverseTransformPoint(cleaver.position); cr = Quaternion.Inverse(cleaverIn.rotation) * cleaver.rotation; }
            if (hookIn != null) { hp = hookIn.InverseTransformPoint(hook.position); hr = Quaternion.Inverse(hookIn.rotation) * hook.rotation; }
            SmoothArms(dt);
            if (cleaverIn != null && cleaverHandle.found) StandHaftOffForearm(cleaverIn, cr * cleaverHandle.haft);
            if (cleaverIn != null) cleaver.SetPositionAndRotation(cleaverIn.TransformPoint(cp), cleaverIn.rotation * cr);
            if (hookIn != null) hook.SetPositionAndRotation(hookIn.TransformPoint(hp), hookIn.rotation * hr);
            if (passing)
            {
                Vector3 dL = rig.Grip(rig.HandL) - gL0, dR = rig.Grip(rig.HandR) - gR0;
                if (cleaver != null) cleaver.position += Moved(cleaver.TransformPoint(cleaverHandle.grip), gL0, gR0, dL, dR);
                if (hook != null && !HookOut && !hookReturning) hook.position += Moved(hook.TransformPoint(hookHandle.grip), gL0, gR0, dL, dR);
            }
            // (the slower wrist may lag the turn that kept the edge from facing up: the least turn about the haft in the fist)
            if (cleaverIn != null && blade != null && cleaverHandle.found && Current != State.Stuck) blade.EdgeNotUp(cleaver.TransformPoint(cleaverHandle.grip));
        }

        /// <summary>(v0.218.6) The least the haft stands off the forearm's line, degrees, after the arms are slowed.</summary>
        public const float HaftOffForearmLeast = HeldBlade.HaftOffForearm;

        /// <summary>(v0.218.6) The forearm, slowed, turning after the fist that kept its turn laid the haft along it: the
        /// fist turned as little as stands it <see cref="HaftOffForearmLeast"/> off again.</summary>
        void StandHaftOffForearm(Transform hand, Vector3 haftInHand)
        {
            Transform fore = hand == rig.HandL ? rig.LowerArmL : rig.LowerArmR;
            if (fore == null) fore = hand.parent;
            if (fore == null) return;
            Vector3 arm = hand.position - fore.position;
            if (arm.sqrMagnitude < 1e-6f) return;
            arm.Normalize();
            Vector3 haft = hand.rotation * haftInHand;
            if (Vector3.Dot(haft, arm) < 0f) arm = -arm;   // (the line either way)
            float off = Vector3.Angle(arm, haft);
            if (off >= HaftOffForearmLeast) return;
            Vector3 axis = Vector3.Cross(arm, haft);
            if (axis.sqrMagnitude < 1e-8f) axis = Vector3.Cross(arm, Vector3.forward);
            hand.rotation = Quaternion.AngleAxis(HaftOffForearmLeast - off, axis.normalized) * hand.rotation;
            handLast[hand == rig.HandL ? 0 : 1] = hand.rotation;
        }

        static Vector3 Moved(Vector3 at, Vector3 gL, Vector3 gR, Vector3 dL, Vector3 dR)
        {
            float a = Vector3.Distance(at, gL), b = Vector3.Distance(at, gR);
            return Vector3.Lerp(dL, dR, a + b > 1e-4f ? a / (a + b) : 0.5f);
        }

        /// <summary>(v0.218.6) The hand a weapon is held in now: the nearer fist (null when it is out on its chain).</summary>
        Transform HeldIn(Transform prop, bool away)
        {
            if (prop == null || away || rig.HandL == null || rig.HandR == null) return null;
            return (rig.HandL.position - prop.position).sqrMagnitude < (rig.HandR.position - prop.position).sqrMagnitude ? rig.HandL : rig.HandR;
        }

        /// <summary>(v0.218.6) How fast his arms may turn, degrees a second: between the blows, and in them.</summary>
        public const float ArmTurnMax = 360f, ArmTurnMaxInBlow = 100000f, ArmTurnMaxPassing = 900f;   // (in the blows: as captured, unlimited)
        /// <summary>(v0.218.6) How fast his wrists may turn the weapons between the blows, degrees a second.</summary>
        public const float HandTurnMax = 540f;
        readonly Quaternion[] handLast = new Quaternion[2];

        readonly Transform[] smoothBones = new Transform[6];
        readonly Quaternion[] smoothLast = new Quaternion[6];
        bool smoothReady;

        /// <summary>(v0.218.6, the user: "oprav to" - the hand leapt with the cleaver as a state began) His arms turn no
        /// faster than <see cref="ArmTurnMax"/>: as one captured move gave way to the next, two poses far apart (the forearm
        /// before him, then behind him) were blended and the arm flipped 100 deg in a frame.</summary>
        void SmoothArms(float dt)
        {
            if (rig.HandL == null || rig.HandR == null || dt <= 0f) { smoothReady = false; return; }
            Quaternion keepL = rig.HandL.rotation, keepR = rig.HandR.rotation;
            // (the rig's own forearm and the bone above it: between the forearm and the hand there may be more)
            Transform foreL = rig.LowerArmL != null ? rig.LowerArmL : rig.HandL.parent, foreR = rig.LowerArmR != null ? rig.LowerArmR : rig.HandR.parent;
            smoothBones[0] = foreL != null ? foreL.parent : null;
            smoothBones[1] = foreL;
            smoothBones[2] = rig.HandL;
            smoothBones[3] = foreR != null ? foreR.parent : null;
            smoothBones[4] = foreR;
            smoothBones[5] = rig.HandR;
            float max = (Cuts(Current) || Current == State.Belly ? ArmTurnMaxInBlow : HandingOver ? ArmTurnMaxPassing : ArmTurnMax) * dt;   // (passing: the fists reach to meet, eased already)
            for (int i = 0; i < smoothBones.Length; i++)
            {
                var t = smoothBones[i];
                if (t == null) continue;
                // (the upper arm as it lies in the world: his chest twisting in the captured wind-up swung it on its own;
                // the forearm and the hand on it as they bend from it)
                bool world = i == 0 || i == 3;
                Quaternion now = world ? t.rotation : t.localRotation;
                if (smoothReady) now = Quaternion.RotateTowards(smoothLast[i], now, max);
                if (world) t.rotation = now; else t.localRotation = now;
                smoothLast[i] = now;
            }
            // (the fists keep the turn the weapons' placing gave them, as they lie in the world: the wrist turned to keep the
            // cleaver's edge from facing up, and turned back by the forearm's slower turn it faced up again)
            // (v0.218.6) and no faster than HandTurnMax: as the guard gave way to the walk the wrist flipped the cleaver from
            // standing up to hanging down in four frames, the arm hardly moving
            float maxHand = (Cuts(Current) || Current == State.Belly ? ArmTurnMaxInBlow : HandTurnMax) * dt;
            if (smoothReady)
            {
                keepL = Quaternion.RotateTowards(handLast[0], keepL, maxHand);
                keepR = Quaternion.RotateTowards(handLast[1], keepR, maxHand);
            }
            rig.HandL.rotation = handLast[0] = keepL; rig.HandR.rotation = handLast[1] = keepR;
            smoothReady = true;
        }

        /// <summary>(v0.218.3) Where the raised cleaver's blade stands from the fist: up, tipped a little forward (not back over
        /// his head, where an edge to the front faced his own head).</summary>
        public static Vector3 RaisedHaft(Vector3 front) => (Vector3.up + front * 0.25f).normalized;

        /// <summary>Is this a blow, where the cleaver cuts the air (v0.216.2)?</summary>
        public static bool Cuts(State s) => s == State.Chop || s == State.Sweep || s == State.Spin;

        /// <summary>The edge, as it now points (v0.216.2), for tests.</summary>
        public Vector3 CleaverEdgeNow => blade != null ? blade.EdgeNow : Vector3.zero;
        /// <summary>From the handle to the head, as it now points (v0.216.2), for tests.</summary>
        public Vector3 CleaverHaftNow => blade != null ? blade.HaftNow : Vector3.zero;
        /// <summary>Where the head of the cleaver travels, m/s (v0.216.2), for tests.</summary>
        public Vector3 CleaverHeadVelocity => blade != null ? blade.HeadVelocity : Vector3.zero;
        /// <summary>Where the wrist that holds it travels, m/s (v0.216.2), for tests.</summary>
        public Vector3 CleaverWristVelocity => blade != null ? blade.WristVelocity : Vector3.zero;
        /// <summary>How far the wrist snaps the cleaver into the blow, 0-1 (v0.216.2), for tests.</summary>
        public float CleaverSnap => blade != null ? blade.Snap : 0f;

        /// <summary>(v0.216.2) Off only to show the cleaver as it was held before, side by side.</summary>
        public static bool EdgeLeads = true;

        /// <summary>(v0.216.5) Off only to show the edge as it pointed before (forward and up, whatever the arm did), side by side.</summary>
        public static bool EdgeAway = true;

        Vector3 HeadPoint { get { Transform head = rig?.Head?.Transform; return head != null ? head.position : transform.position + Vector3.up * 2f; } }

        /// <summary>(v0.216.5, the user: "pořád bych řekl, že si ostřím sekáčku míří k hlavě a ne od sebe") Away from him,
        /// across the haft: from his head out to the cleaver's head, and a little forward - raised over his shoulder the
        /// edge faces up and back, never down at his own head; lowered at his side it faces down and forward.</summary>
        public Vector3 CleaverAwayNow => blade != null ? blade.AwayFrom(HeadPoint, Facing) : Vector3.zero;

        /// <summary>(v0.216.2) How far the wrist may snap the cleaver into the line of the blow, degrees.</summary>
        public const float WristSnapMax = HeldBlade.WristSnapMax;
        /// <summary>The least a held haft keeps off the forearm's line, degrees (v0.216.2): a wrist bends only so far.</summary>
        public const float HaftOffForearm = HeldBlade.HaftOffForearm;
        /// <summary>(v0.216.2) The haft's way in a blow (v0.216.7: <see cref="HeldBlade.BlowHaft"/>).</summary>
        public static Vector3 BlowHaft(Vector3 fromShoulder, Vector3 way, Vector3 forearm, Vector3 now) => HeldBlade.BlowHaft(fromShoulder, way, forearm, now);

        /// <summary>(v0.216.4) The prop on its way from one fist to the other as he turns: held in each, and placed between
        /// the two holds by <paramref name="inRight"/> (0 the left fist, 1 the right), swung out before him on the way
        /// (towards the camera) so it does not pass through his belly. False without two fists or a measured handle.</summary>
        bool PassAcross(Transform prop, in HeldProp.Handle h, float inRight, bool edgeBack, float dt, bool ease, float toward, out Vector3 between, out Transform holder)
        {
            between = default; holder = null;
            if (!h.found || rig.HandL == null || rig.HandR == null || !rig.HasFist(rig.HandL) || !rig.HasFist(rig.HandR)) return false;
            Quaternion before = prop.rotation;   // (as last placed: the prop is not the hand's child)
            HeldProp.HoldByHandle(prop, h, rig.Grip(rig.HandL), rig.Fist(rig.HandL), Vector3.forward, Vector3.up, edgeBack);
            Vector3 pL = prop.position; Quaternion rL = prop.rotation;
            HeldProp.HoldByHandle(prop, h, rig.Grip(rig.HandR), rig.Fist(rig.HandR), Vector3.forward, Vector3.up, edgeBack);
            Vector3 pR = prop.position; Quaternion rR = prop.rotation;
            // (v0.218.5, the user: "ano, udělej to" - the hands to meet) held fast in the one fist, and passed to the other
            // only while the two fists meet before him (MeetHands brings them there): it flew between them, 90 cm off both
            float t = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.5f - HandOverPass, 0.5f + HandOverPass, inRight));
            // (v0.218.5) turned on smoothly from how it was last held - as the pass began the hold changed from the wrist's
            // to the pass's and it leapt 70 deg a frame - and wholly in the fist's hold again as the pass ends, so it does
            // not leap as the fist's hold takes it back. (Not by turning the fists to it: as they swapped weapons in the
            // middle both turned at once, and the Butcher's grip, 40 cm out from his wrist, swung the hook a metre.)
            Quaternion cur = Quaternion.Slerp(rL, rR, t);
            float done = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.3f, 0f, Mathf.Abs(toward - inRight)));   // (only near the fist it goes to)
            if (ease) cur = Quaternion.Slerp(before, cur, Mathf.Max(1f - Mathf.Exp(-HandOverTurnRate * dt), done));
            holder = t < 0.5f ? rig.HandL : rig.HandR;
            between = Vector3.Lerp(rig.Grip(rig.HandL), rig.Grip(rig.HandR), t);
            prop.rotation = cur;
            prop.position = between - (prop.TransformPoint(h.grip) - prop.position);
            return true;
        }

        /// <summary>(v0.218.5) Over how much of the hand-over either side of its middle the weapons go from fist to fist
        /// (while the fists meet).</summary>
        public const float HandOverPass = 0.3f;
        /// <summary>(v0.218.5) How far apart the two fists are as they meet to pass the weapons, metres (grip to grip).</summary>
        public const float HandOverFistGap = 0.16f;

        /// <summary>(v0.218.5, the user: "ano, udělej to") As the weapons pass, both arms reach before him and the fists meet,
        /// side by side, a little towards the camera: the arms stayed as the captured move held them and the weapons flew
        /// between the hands.</summary>
        void MeetHands()
        {
            if (!PassesHands || !HandingOver || rig.HandL == null || rig.HandR == null || !rig.HasFist(rig.HandL) || !rig.HasFist(rig.HandR)) return;
            float inR = CleaverInRight;
            float w = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(Mathf.Sin(inR * Mathf.PI) * 1.6f));   // (v0.218.6: met for the whole, wider pass)   // (eased in and out: reached for at once, the weapons leapt half a metre)
            Vector3 gL = rig.Grip(rig.HandL), gR = rig.Grip(rig.HandR);
            Vector3 mid = Vector3.Lerp(gL, gR, 0.5f);
            var cam = Camera.main;
            Vector3 toCam = cam != null ? cam.transform.position - mid : Vector3.back;
            toCam.y = 0f;
            toCam = toCam.sqrMagnitude > 1e-4f ? toCam.normalized : Vector3.back;
            mid += toCam * HandOverReach * w;
            Vector3 side = gR - gL; side.y = 0f;
            side = side.sqrMagnitude > 1e-4f ? side.normalized : Vector3.right;
            Reach(rig.HandR, mid + side * (HandOverFistGap * 0.5f), w);
            Reach(rig.HandL, mid - side * (HandOverFistGap * 0.5f), w);
        }

        /// <summary>(v0.218.5) How fast the weapons turn as they pass from fist to fist, 1/s.</summary>
        public const float HandOverTurnRate = 8f;   // (v0.218.6: 20 turned it 60 deg in the pass's first frame)

        void Reach(Transform hand, Vector3 grip, float w)
        {
            Transform lower = hand.parent, upper = lower != null ? lower.parent : null;
            if (upper == null || w <= 0f) return;
            for (int pass = 0; pass < 3; pass++)
            {
                Vector3 wristOff = hand.position - rig.Grip(hand);
                CrimsonVeil.Player.LimbReach.Solve(upper, lower, hand, grip + wristOff, lower.position + Vector3.down * 0.4f, w);
            }
        }

        void PlaceWeapons(float dt)
        {
            Vector3 front = new Vector3(Facing, 0f, 0f);
            if (cleaver != null)
            {
                var hand = CleaverHand(out var fore);
                if (hand != null)
                {
                    Vector3 along = fore != null ? (hand.position - fore.position).normalized : Vector3.down;
                    // the cleaver held as the forearm runs on, its edge towards where the blow goes (forward and down)
                    Vector3 edge = Current == State.SweepWindup || Current == State.Sweep ? front : (front - Vector3.up * 0.6f).normalized;
                    if (Current == State.Stuck) edge = Vector3.down;
                    if (Current == State.Guard) edge = front;
                    if (Current == State.Spin || Current == State.SpinWindup) edge = front;
                    // (v0.216.0) in the fist, across it, turning with the wrist
                    // (v0.216.1) by its handle, not by its origin in the blade
                    if (HandingOver && PassAcross(cleaver, cleaverHandle, CleaverInRight, ButcherPose.CleaverEdgeBack, dt, true, handOverTo, out Vector3 between, out Transform holder))
                    {
                        // (v0.216.4) passing to the other hand: no wrist snap, no roll, and their measures start afresh
                        blade.Reset();
                        // (v0.218.4, the user: "žádný krátký záblesk nechci") turned between the two fists' holds it faced up
                        blade.EdgeNotUp(between);
                        HeldProp.KeepAbove(cleaver, between, transform.position.y, 0.02f);
                    }
                    else
                    {
                        // (v0.218.3, the user: "řezník pořád u některých útoků má sekáček čepelí nahoru") raised for the chop the
                        // fist held the cleaver hanging, blade down past it, and its edge - away from his head - faced up; in the
                        // guard it was turned up on purpose. Raised now, the blade stands up from the fist, the edge at the hero.
                        bool raised = Current == State.ChopWindup || Current == State.Guard;
                        // (v0.228.0) drawn back for the sweep it hangs from the fist straight down, so the swing starts square
                        // to its haft and the edge leads it: on his re-skinned arm (its forearm 0.43 m, was 0.29) the haft ran
                        // down and 30 degrees into the depth there, and the sweep's first frames pushed the cleaver along it
                        Vector3 aim = raised ? RaisedHaft(front) : Current == State.SweepWindup ? Vector3.down : Vector3.zero;
                        if (cleaverHandle.found && rig.HasFist(hand))
                            blade.AimHaft(rig, hand, fore, aim, ButcherPose.WristTurnMax, dt, Cuts(Current) ? 25f : 10f);
                        if (rig.HasFist(hand)) HeldProp.HoldByHandle(cleaver, cleaverHandle, rig.Grip(hand), rig.Fist(hand), cleaverAxis, cleaverEdge, ButcherPose.CleaverEdgeBack);
                        else cleaver.SetPositionAndRotation(rig.Grip(hand), HeldProp.Lay(cleaverAxis, along, cleaverEdge, edge));
                        if (cleaverHandle.found && EdgeLeads)
                            blade.Lead(rig, hand, fore, dt, front, Cuts(Current),
                                Current == State.Stuck ? Vector3.down : raised ? front : Vector3.zero, HeadPoint, Facing, EdgeAway);
                        HeldProp.KeepAbove(cleaver, rig.Grip(hand), transform.position.y, Current == State.Stuck ? 0.25f : 0.02f);
                        // (v0.218.4) lifted off the floor it turned up a frame as he raised it: never so
                        if (Current != State.Stuck) blade.EdgeNotUp(rig.Grip(hand));
                        if (rig.HasFist(hand)) rig.CloseOn(hand, cleaver, cleaverHandle, ButcherPose.FistRadius);
                    }
                }
            }
            if (hook != null)
            {
                var hand = HookHand(out var fore);
                if (hand == null) return;
                Vector3 along = fore != null ? (hand.position - fore.position).normalized : Vector3.down;
                bool fist = rig.HasFist(hand) && hookHandle.found;
                // (v0.216.3) back from a miss or the stone: reeled home on the chain, not back in the fist at once
                if (hookWasOut && !HookOut) hookReturning = (hookAt - HookHome()).sqrMagnitude > 0.0025f;
                hookWasOut = HookOut;
                if (!HookOut && hookReturning)
                {
                    hookAt = Vector3.MoveTowards(hookAt, HookHome(), HookReel((hookAt - HookHome()).magnitude, 1.4f) * dt);
                    if ((hookAt - HookHome()).sqrMagnitude < 0.01f) hookReturning = false;
                }
                if (HookOut || hookReturning)
                {
                    Vector3 from = fist ? rig.Grip(hand) : hand.position;
                    if (fist && HandingOver && rig.HasFist(rig.HandL) && rig.HasFist(rig.HandR))
                        from = Vector3.Lerp(rig.Grip(rig.HandR), rig.Grip(rig.HandL), CleaverInRight);   // (v0.216.4) in the hook's hand as it passes
                    Vector3 run = hookAt - from;
                    if (fist)
                    {
                        // (v0.216.3) head first along the chain, eased out of the fist and back into it - it flicked
                        // round handle first as it left, and leapt into the fist as it came home
                        Vector3 dir = run.sqrMagnitude > 0.36f ? run.normalized : hookVel.sqrMagnitude > 0.01f ? hookVel.normalized : front;
                        hookChainRot = Quaternion.Slerp(hookChainRot, HookOnChain(dir), 1f - Mathf.Exp(-20f * dt));
                        // turned into the fist's hold by how near home it is, not by time: it comes in fast
                        float home = Mathf.InverseLerp(2f, 0.05f, (hookAt - HookHome()).magnitude);
                        if (Current == State.HookFly) home = 0f;
                        hook.SetPositionAndRotation(hookAt, Quaternion.Slerp(hookChainRot, HeldHookRotation(hand), Mathf.SmoothStep(0f, 1f, home)));
                    }
                    else hook.SetPositionAndRotation(hookAt, HeldProp.Lay(hookAxis, run.sqrMagnitude > 1e-4f ? -run.normalized : Vector3.up, hookEdge, front));
                    chainLine.enabled = true;
                    chainLine.SetPosition(0, from);
                    // the chain on the hook's eye, at the end of its shank
                    chainLine.SetPosition(1, hookHandle.found ? hook.TransformPoint(hookHandle.grip - hookHandle.haft * 0.12f) : hookAt);
                }
                else
                {
                    if (HandingOver && PassAcross(hook, hookHandle, 1f - CleaverInRight, ButcherPose.HookEdgeBack, dt, true, 1f - handOverTo, out Vector3 between, out _))
                        HeldProp.KeepAbove(hook, between, transform.position.y);
                    else
                    {
                        if (rig.HasFist(hand)) HeldProp.HoldByHandle(hook, hookHandle, rig.Grip(hand), rig.Fist(hand), hookAxis, hookEdge, ButcherPose.HookEdgeBack);
                        else hook.SetPositionAndRotation(rig.Grip(hand), HeldProp.Lay(hookAxis, along, hookEdge, front));
                        HeldProp.KeepAbove(hook, rig.Grip(hand), transform.position.y);
                        if (rig.HasFist(hand)) rig.CloseOn(hand, hook, hookHandle, ButcherPose.FistRadius);
                    }
                    hookAt = hook.position;
                    chainLine.enabled = false;
                }
            }
        }
    }

    /// <summary>The Butcher's rules, engine independent.</summary>
    public static class ButcherLogic
    {
        /// <summary>Above this height over his feet a blow strikes the sack on his head.</summary>
        public const float HeadHeight = 2.7f;
        /// <summary>Bent over his meat, his head is this low: a blow above it strikes it.</summary>
        public const float FeedingHeadHeight = 1.9f;

        /// <summary>
        /// What he starts while walking: hugged close (in front or behind) the belly; in the cleaver's reach the chop
        /// and the sweep in turn; further off the hook (when it is back); else he walks on.
        /// </summary>
        public static Butcher.State Choose(bool facesHero, bool heroBehind, float distance, bool hookReady, ref int nextHeavy)
            => Choose(new Situation { facesHero = facesHero, heroBehind = heroBehind, distance = distance, hookReady = hookReady, phase = 1 }, ref nextHeavy);

        /// <summary>What he sees as he decides (v0.118).</summary>
        public struct Situation
        {
            public bool facesHero, heroBehind, hookReady, grabReady, meatReady, spinReady;
            public float distance, heroAbove;
            public int phase;
        }

        /// <summary>
        /// v0.118: hugged close the belly; in a frenzy, near enough, the spin; standing before him the grab (when it
        /// is ready); in the cleaver's reach the chop and the sweep in turn; further the hook; out of the hook's reach,
        /// or up above him, the meat; else he walks on.
        /// </summary>
        public static Butcher.State Choose(in Situation s, ref int nextHeavy)
        {
            float d = s.distance;
            if ((s.facesHero || s.heroBehind) && d < Butcher.BellyNear) return Butcher.State.BellyWindup;
            if (!s.facesHero) return Butcher.State.Walk;
            if (s.phase >= 3 && s.spinReady && d < 5f) return Butcher.State.SpinWindup;
            if (s.grabReady && d < Butcher.GrabReach && s.heroAbove < 1.2f) return Butcher.State.GrabWindup;
            if (d < Butcher.ChopReach && s.heroAbove < 2f)
            {
                nextHeavy = 1 - nextHeavy;
                return nextHeavy == 1 ? Butcher.State.ChopWindup : Butcher.State.SweepWindup;
            }
            if (d < Butcher.HookRange * 0.85f && d > 4f && s.hookReady && s.heroAbove < 2f) return Butcher.State.HookWindup;
            if (s.meatReady && d < Butcher.MeatRange && (d >= Butcher.HookRange * 0.85f || s.heroAbove >= 2f || (!s.hookReady && d > 4f)))
                return Butcher.State.MeatWindup;
            return Butcher.State.Walk;
        }

        /// <summary>His phase at a share <paramref name="life"/> of his life: 1 calm, 2 raging, 3 in a frenzy.</summary>
        public static int PhaseAt(float life) => life <= Butcher.FrenzyAt ? 3 : life <= Butcher.RageAt ? 2 : 1;

        /// <summary>How much of a blow he takes: the apron halves it from the front, his bare back more, the sack on his
        /// head double; stuck on his cleaver or staggering he is open from the front too.</summary>
        public static float Share(bool fromFront, bool head, bool stuck, bool staggered)
        {
            float s = fromFront && !stuck && !staggered ? Butcher.FrontShare : Butcher.BackShare;
            if (staggered) s = Mathf.Max(s, Butcher.StaggeredShare);
            if (head) s *= Butcher.HeadShare;
            return s;
        }

        /// <summary>How much a blow fills his poise: by its weight, a spear's thrust half again, a lash less.</summary>
        public static float PoiseOf(in DamageInfo info)
        {
            float k = info.kind == DamageKind.Pierce ? 1.5f : info.kind == DamageKind.Lash ? 0.6f : 1f;
            return Mathf.Max(0.25f, info.amount) * k;
        }

        /// <summary>Struck <see cref="Butcher.ShrugHits"/> times within <see cref="Butcher.ShrugWindow"/> s.</summary>
        public static bool Shrugs(float[] hitTimes, float now)
        {
            foreach (var t in hitTimes) if (now - t > Butcher.ShrugWindow) return false;
            return true;
        }
    }

    /// <summary>The Butcher's poses (angles in degrees, + = forward/up), engine independent. armL/elbowL are the
    /// cleaver arm, armR/elbowR the hook arm.</summary>
    public static class ButcherPose
    {
        /// <summary>Distance (m) of one step cycle of his heavy walk.</summary>
        public const float Stride = 1.7f;

        static float Ease(float t) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
        static float Snap(float t) { t = Mathf.Clamp01(t); return 1f - (1f - t) * (1f - t) * (1f - t); }

        /// <summary>(v0.216.0) Whether the cleaver's and the hook's edge face the back of the fist instead of the knuckles.</summary>
        public const bool CleaverEdgeBack = false, HookEdgeBack = false;
        /// <summary>(v0.218.3) How far his wrist turns the cleaver from the captured pose to raise it.</summary>
        public const float WristTurnMax = 120f;
        /// <summary>(v0.218.3) How far off a handle's line his closed fingers lie.</summary>
        public const float FistRadius = 0.05f;

        public static CreaturePose Body(Butcher.State s, float t, float moving, float phase, float time,
                                        out float thighL, out float thighR, out float kneeL, out float kneeR)
        {
            float step = Mathf.Sin(phase * Mathf.PI * 2f);
            float plant = Mathf.Abs(step);
            float breathe = Mathf.Sin(time * 1.1f);
            moving = Mathf.Clamp01(moving);
            var p = new CreaturePose
            {
                spine = 5f + breathe * 1.5f, chest = 2f, head = -3f + plant * 2f * moving,
                armL = 18f - step * 14f * moving, elbowL = 30f,
                armR = 6f + step * 18f * moving, elbowR = 20f,
                lift = (plant - 0.6f) * 0.09f * moving,
            };
            thighL = 22f * step * moving; thighR = -22f * step * moving;
            kneeL = 25f * Mathf.Max(0f, -step) * moving + 6f; kneeR = 25f * Mathf.Max(0f, step) * moving + 6f;
            switch (s)
            {
                case Butcher.State.ChopWindup:
                {
                    float w = Ease(t * 1.3f);
                    float tremble = Mathf.Sin(time * 40f) * 2.5f * Ease((t - 0.6f) / 0.3f);
                    p.spine = Mathf.Lerp(p.spine, -14f, w); p.chest = Mathf.Lerp(2f, -8f, w); p.head = Mathf.Lerp(-3f, 10f, w);
                    p.armL = Mathf.Lerp(p.armL, 168f, w) + tremble; p.elbowL = Mathf.Lerp(30f, 50f, w);
                    p.armR = Mathf.Lerp(p.armR, 40f, w); p.elbowR = Mathf.Lerp(20f, 50f, w);
                    p.lift = 0.06f * w; p.lunge = -0.25f * w;
                    thighL = Mathf.Lerp(thighL, 20f, w); thighR = Mathf.Lerp(thighR, -18f, w);
                    break;
                }
                case Butcher.State.Chop:
                {
                    float b = Snap(t / 0.8f);
                    p.spine = Mathf.Lerp(-14f, 34f, b); p.chest = Mathf.Lerp(-8f, 14f, b); p.head = Mathf.Lerp(10f, -12f, b);
                    p.armL = Mathf.Lerp(168f, 20f, b); p.elbowL = Mathf.Lerp(50f, 4f, b);
                    p.armR = Mathf.Lerp(40f, -20f, b); p.elbowR = 30f;
                    p.lift = Mathf.Lerp(0.06f, -0.22f, b); p.lunge = Mathf.Lerp(-0.25f, 0.55f, b);
                    thighL = Mathf.Lerp(20f, 38f, b); thighR = Mathf.Lerp(-18f, -24f, b); kneeL = Mathf.Lerp(6f, 40f, b); kneeR = 20f;
                    break;
                }
                case Butcher.State.Stuck:
                {
                    // bent over the cleaver bitten into the floor, heaving at it in jerks
                    float heave = Mathf.Max(0f, Mathf.Sin(t * Mathf.PI * 5f));
                    p.spine = 34f - 8f * heave; p.chest = 14f; p.head = -6f;
                    p.armL = 20f - 6f * heave; p.elbowL = 4f + 12f * heave;
                    p.armR = -10f; p.elbowR = 35f;
                    p.lift = -0.22f + 0.04f * heave; p.lunge = 0.55f;
                    thighL = 38f; thighR = -24f; kneeL = 40f; kneeR = 20f;
                    break;
                }
                case Butcher.State.SweepWindup:
                {
                    float w = Ease(t * 1.4f);
                    p.spine = Mathf.Lerp(p.spine, -6f, w); p.chest = Mathf.Lerp(2f, -6f, w);
                    p.armL = Mathf.Lerp(p.armL, -70f, w); p.elbowL = Mathf.Lerp(30f, 20f, w);
                    p.armR = Mathf.Lerp(p.armR, 30f, w);
                    p.lunge = -0.2f * w;
                    break;
                }
                case Butcher.State.Sweep:
                {
                    float b = Snap(t / 0.85f);
                    p.spine = Mathf.Lerp(-6f, 18f, b); p.chest = Mathf.Lerp(-6f, 8f, b);
                    p.armL = Mathf.Lerp(-70f, 95f, b); p.elbowL = Mathf.Lerp(20f, 6f, b);
                    p.armR = Mathf.Lerp(30f, -15f, b);
                    p.lunge = Mathf.Lerp(-0.2f, 0.4f, b);
                    thighL = Mathf.Lerp(thighL, 26f, b); kneeL = Mathf.Lerp(kneeL, 24f, b);
                    break;
                }
                case Butcher.State.HookWindup:
                {
                    float w = Ease(t * 1.3f);
                    p.spine = Mathf.Lerp(p.spine, -10f, w); p.chest = Mathf.Lerp(2f, -6f, w);
                    p.armR = Mathf.Lerp(p.armR, 150f, w) + Mathf.Sin(t * Mathf.PI * 4f) * 10f * w; p.elbowR = Mathf.Lerp(20f, 60f, w);
                    p.armL = Mathf.Lerp(p.armL, 25f, w);
                    p.lunge = -0.2f * w;
                    break;
                }
                case Butcher.State.HookFly:
                case Butcher.State.HookStuck:
                    p.spine = 14f; p.chest = 6f; p.armR = 80f; p.elbowR = 4f; p.armL = 20f; p.lunge = 0.2f;
                    if (s == Butcher.State.HookStuck) { float tug = Mathf.Max(0f, Mathf.Sin(t * Mathf.PI * 6f)); p.spine = 8f - 10f * tug; p.armR = 70f - 20f * tug; p.elbowR = 10f + 30f * tug; p.lunge = 0.1f - 0.15f * tug; }
                    break;
                case Butcher.State.HookPull:
                {
                    float b = Snap(t);
                    p.spine = Mathf.Lerp(14f, -10f, b); p.armR = Mathf.Lerp(80f, 10f, b); p.elbowR = Mathf.Lerp(4f, 90f, b);
                    p.armL = Mathf.Lerp(20f, 60f, b); p.lunge = Mathf.Lerp(0.2f, -0.25f, b);
                    break;
                }
                case Butcher.State.BellyWindup:
                {
                    float w = Ease(t);
                    p.spine = Mathf.Lerp(p.spine, -16f, w); p.chest = Mathf.Lerp(2f, -10f, w); p.head = Mathf.Lerp(-3f, 12f, w);
                    p.armL = Mathf.Lerp(p.armL, -30f, w); p.armR = Mathf.Lerp(p.armR, -30f, w);
                    p.lift = 0.08f * w;
                    break;
                }
                case Butcher.State.Belly:
                {
                    float b = Snap(t);
                    p.spine = Mathf.Lerp(-16f, 14f, b); p.chest = Mathf.Lerp(-10f, 8f, b); p.head = Mathf.Lerp(12f, -6f, b);
                    p.armL = Mathf.Lerp(-30f, 10f, b); p.armR = Mathf.Lerp(-30f, 10f, b);
                    p.lift = Mathf.Lerp(0.08f, -0.1f, b); p.lunge = Mathf.Lerp(0f, 0.35f, b);
                    break;
                }
                case Butcher.State.Recover:
                {
                    float back = Ease(t);
                    p.spine = Mathf.Lerp(28f, p.spine, back); p.chest = Mathf.Lerp(10f, 2f, back);
                    p.armL = Mathf.Lerp(30f, p.armL, back); p.elbowL = Mathf.Lerp(10f, 30f, back);
                    p.lift = Mathf.Lerp(-0.12f, 0f, back); p.lunge = Mathf.Lerp(0.35f, 0f, back);
                    break;
                }
                // ---- v0.118
                case Butcher.State.GrabWindup:
                {
                    float w = Ease(t * 1.2f);
                    p.spine = Mathf.Lerp(p.spine, -8f, w); p.armR = Mathf.Lerp(p.armR, -45f, w); p.elbowR = Mathf.Lerp(20f, 45f, w);
                    p.armL = Mathf.Lerp(p.armL, 35f, w); p.lunge = -0.18f * w; p.head = Mathf.Lerp(-3f, 6f, w);
                    break;
                }
                case Butcher.State.Grab:
                {
                    float b = Snap(t / 0.7f);
                    p.spine = Mathf.Lerp(-8f, 20f, b); p.armR = Mathf.Lerp(-45f, 100f, b); p.elbowR = Mathf.Lerp(45f, 8f, b);
                    p.armL = 30f; p.lunge = Mathf.Lerp(-0.18f, 0.5f, b);
                    thighL = Mathf.Lerp(thighL, 30f, b); kneeL = Mathf.Lerp(kneeL, 28f, b);
                    break;
                }
                case Butcher.State.Hold:
                {
                    // the hero held up on the hook before him, shaken; the cleaver drawn back, ready
                    float shake = Mathf.Sin(time * 7f) * 5f;
                    p.spine = 6f; p.chest = -6f; p.head = 8f;
                    p.armR = 98f + shake; p.elbowR = 14f; p.armL = 60f + 30f * t; p.elbowL = 70f;
                    p.lunge = 0.2f;
                    break;
                }
                case Butcher.State.Slam:
                {
                    float b = Snap(t / 0.7f);
                    p.spine = Mathf.Lerp(6f, 38f, b); p.chest = Mathf.Lerp(-6f, 12f, b); p.head = Mathf.Lerp(8f, -10f, b);
                    p.armR = Mathf.Lerp(98f, 5f, b); p.elbowR = Mathf.Lerp(14f, 4f, b); p.armL = Mathf.Lerp(90f, 20f, b);
                    p.lift = Mathf.Lerp(0f, -0.18f, b); p.lunge = Mathf.Lerp(0.2f, 0.45f, b);
                    thighL = 34f; kneeL = 36f;
                    break;
                }
                case Butcher.State.MeatWindup:
                {
                    float w = Ease(t * 1.2f);
                    p.spine = Mathf.Lerp(p.spine, -6f, w); p.armR = Mathf.Lerp(p.armR, -80f, w); p.elbowR = Mathf.Lerp(20f, 25f, w);
                    p.lunge = -0.15f * w;
                    break;
                }
                case Butcher.State.MeatThrow:
                {
                    float b = Snap(t);
                    p.spine = Mathf.Lerp(-6f, 16f, b); p.armR = Mathf.Lerp(-80f, 135f, b); p.elbowR = Mathf.Lerp(25f, 6f, b);
                    p.lunge = Mathf.Lerp(-0.15f, 0.25f, b);
                    break;
                }
                case Butcher.State.Guard:
                    // the cleaver's broad blade held up before his face
                    p.spine = 10f; p.chest = 4f; p.head = -6f;
                    p.armL = 108f; p.elbowL = 95f; p.armR = 30f; p.elbowR = 40f;
                    break;
                case Butcher.State.Feed:
                {
                    // bent over the hanging meat, tearing at it with both rig.Hands
                    float tear = Mathf.Sin(time * 9f);
                    p.spine = 26f + tear * 4f; p.chest = 10f; p.head = -16f + tear * 6f;
                    p.armL = 78f + tear * 10f; p.elbowL = 70f; p.armR = 84f - tear * 10f; p.elbowR = 75f;
                    break;
                }
                case Butcher.State.Roar:
                case Butcher.State.Bellow:
                {
                    float w = Ease(t * 3f), tremble = Mathf.Sin(time * 38f) * 3f * w;
                    p.spine = Mathf.Lerp(p.spine, -26f, w) + tremble; p.chest = Mathf.Lerp(2f, -20f, w); p.head = Mathf.Lerp(-3f, -30f, w);   // (thrown back, the head up)
                    p.armL = Mathf.Lerp(p.armL, -38f, w); p.elbowL = 10f; p.armR = Mathf.Lerp(p.armR, -38f, w); p.elbowR = 10f;
                    p.lift = 0.06f * w;
                    break;
                }
                case Butcher.State.SpinWindup:
                {
                    float w = Ease(t * 1.3f);
                    p.spine = Mathf.Lerp(p.spine, -10f, w); p.armL = Mathf.Lerp(p.armL, -90f, w); p.armR = Mathf.Lerp(p.armR, 60f, w);
                    p.lunge = -0.2f * w;
                    break;
                }
                case Butcher.State.Spin:
                    p.spine = 4f; p.chest = 0f; p.head = 4f; p.armL = 92f; p.elbowL = 4f; p.armR = 92f; p.elbowR = 10f;
                    break;
                case Butcher.State.Dizzy:
                {
                    float sway = Mathf.Sin(time * 3f);
                    p.spine = 18f + sway * 8f; p.head = -15f + Mathf.Sin(time * 2.3f) * 10f;
                    p.armL = 0f; p.elbowL = 10f; p.armR = -5f; p.elbowR = 12f; p.lunge = sway * 0.1f;
                    break;
                }
                case Butcher.State.Staggered:
                {
                    // reeling: sagged forward on his knees, gasping, the arms hanging - then heaving himself up
                    float up = Ease((t - 0.75f) / 0.25f);
                    float gasp = Mathf.Sin(time * 5f) * 3f;
                    p.spine = Mathf.Lerp(38f, 5f, up) + gasp; p.chest = Mathf.Lerp(16f, 2f, up); p.head = Mathf.Lerp(-18f, -3f, up);
                    p.armL = Mathf.Lerp(-5f, 18f, up); p.elbowL = Mathf.Lerp(10f, 30f, up);
                    p.armR = Mathf.Lerp(-5f, 6f, up); p.elbowR = 15f;
                    p.lift = Mathf.Lerp(-0.55f, 0f, up);
                    thighL = Mathf.Lerp(70f, 0f, up); thighR = Mathf.Lerp(-10f, 0f, up); kneeL = Mathf.Lerp(90f, 6f, up); kneeR = Mathf.Lerp(95f, 6f, up);
                    break;
                }
            }
            return p;
        }
    }
}

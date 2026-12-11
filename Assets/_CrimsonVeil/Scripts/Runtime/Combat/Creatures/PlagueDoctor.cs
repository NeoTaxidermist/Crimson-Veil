using UnityEngine;

namespace CrimsonVeil.Combat
{
    /// <summary>
    /// The Plague Doctor, the second boss (v0.120, the user: "postav ho ve vlastní testovací místnosti" - the first
    /// version of the fight proposed with his model in v0.119). Where the Butcher is weight, he is distance and space:
    /// he keeps the hero at arm's length, fills the room with miasma and is never where the hero struck.
    /// <para><b>Attacks</b> (each with the crimson telegraph):</para>
    /// <list type="bullet">
    /// <item><b>Cane thrust</b> (<see cref="State.CaneWindup"/>): a quick lunge with his cane to <see cref="CaneReach"/>.
    /// A held shield turns it and the cane bounces off - he reels open (<see cref="State.CaneBounced"/>).</item>
    /// <item><b>Miasma</b> (<see cref="State.MiasmaWindup"/>): the censer swung, a cloud let out before him
    /// (<see cref="MiasmaCloud"/>): the scarf withers in it and the hero wades. The whip or the shield scatters it.</item>
    /// <item><b>Vial</b> (<see cref="State.VialWindup"/>): a vial of crimson thrown in an arc at a hero keeping away; a
    /// pool of poison where it breaks (<see cref="PlaguePool"/>). An arrow breaks it in the air - near him, on him.</item>
    /// <item><b>Vanish</b> (<see cref="State.Vanish"/>): crowded close or got behind, he sinks into a puff of miasma and
    /// rises behind the hero (his crimson eyes glint there first), the cane already drawn back.</item>
    /// </list>
    /// <para><b>Defence</b>: a light body - two quick blows and he hops back out of reach (<see cref="State.Hop"/>); the
    /// beaked mask takes more (<see cref="HeadShare"/>); his censer can be broken (<see cref="CenserHits"/>) - then no
    /// more miasma.</para>
    /// </summary>
    [RequireComponent(typeof(CapsuleCollider))]
    public sealed class PlagueDoctor : CreatureBase, IBoss
    {
        public string BossName => "Morový doktor";
        public float[] PhaseMarks => Marks;
        /// <summary>1 at first; 2 his mask cracked (under <see cref="RageAt"/>); 3 the hall drowned in his miasma (under <see cref="FrenzyAt"/>).</summary>
        public int Phase { get; private set; } = 1;
        static readonly float[] Marks = { RageAt, FrenzyAt };
        public enum State
        {
            Walk, CaneWindup, Cane, CaneBounced, MiasmaWindup, Miasma, VialWindup, VialThrow, Vanish, Hidden, Appear, Hop, Recover,
            // v0.122
            CrowWindup, Crows, Cough,
            // v0.239.0: he calls his plague over the hall (rats, crows, his tide)
            Call,
        }

        /// <summary>(v0.239.0) His waves: what each <see cref="State.Call"/> lets loose.</summary>
        public enum Wave { Rats, Crows, RatsThenCrows, CrowsThenRats, Tide }

        // ---- the numbers of the fight, in one place
        public const float MaxHealth = 18f;
        public const float WalkSpeed = 1.7f, SightRange = 13f, TurnTime = 0.35f, PreferNear = 3.5f, PreferFar = 7f;
        public const float CaneWindupTime = 0.45f, QuickCaneWindup = 0.3f, CaneTime = 0.2f, CaneReach = 2.6f, CaneDamage = 1f, CaneCooldown = 1.2f, BounceTime = 1.1f;
        public const float MiasmaWindupTime = 0.8f, MiasmaTime = 0.4f, MiasmaReach = 6f, MiasmaCooldown = 7f;
        public const float VialWindupTime = 0.55f, VialThrowTime = 0.25f, VialCooldown = 3.5f, VialNear = 3f, VialFar = 12f;
        public const float VanishTime = 0.5f, HiddenTime = 0.9f, AppearTime = 0.35f, VanishCooldown = 10f, VanishCrowded = 1.6f, Behind = 2.2f;
        public const float HopTime = 0.45f, HopSpeed = 7.5f, HopCooldown = 2.5f, HopWindow = 1.2f, RecoverTime = 0.5f;
        public const float HeadHeight = 2.0f, HeadShare = 1.75f, BackShare = 1.25f, OpenShare = 1.5f, Reel = 0.18f;
        public const int HopHits = 2, CenserHits = 3;
        // v0.122 (the user: "dodělej havrany a další fáze")
        public const float CrowWindupTime = 0.8f, CrowTime = 0.5f, CrowCooldown = 12f;
        public const float RageAt = 0.5f, FrenzyAt = 0.2f, RageTempo = 1.25f, CoughTime = 1.3f, TrailEvery = 3.5f;
        /// <summary>The crow swarm he lets out of his coat (the level kit's own, set when his prefab is made).</summary>
        [SerializeField] GameObject crowSwarm;
        public GameObject CrowSwarmPrefab { get => crowSwarm; set => crowSwarm = value; }
        /// <summary>(v0.240.0) His rats' model (TRELLIS, rigged by Meshy, moved by <see cref="RatGait"/>; set when his
        /// prefab is made - none: plain shapes).</summary>
        [SerializeField] GameObject ratPrefab;
        public GameObject RatPrefab { get => ratPrefab; set => ratPrefab = value; }
        /// <summary>The swarm he let out, while it lives.</summary>
        public CrowSwarm Swarm { get; private set; }
        /// <summary>The miasma drowning the whole hall in his last phase.</summary>
        public MiasmaCloud HallMist { get; private set; }
        /// <summary>Wind-ups run this much quicker once his mask has cracked.</summary>
        public float Tempo => Phase >= 2 ? RageTempo : 1f;
        float crowTimer, trailTimer, dripTimer;
        bool pendingCough;
        // v0.239.0 (the user: "ty mechaniky musí vynucovat pohyb po aréně ... teď víceméně můžu útočit na nepřátele lukem
        // nebo bičem a nic moc se mi nestane"): his waves over the whole hall, once the fight is on
        // (v0.247.0, the user: "boss fight taky musí být hratelný ... někdy dokonce oboje pošle přímo proti sobě") fair play
        // (ArenaWaves): what follows comes once what went before has left the hall, never against it; the tide's next
        // strips well up only when the last have sunk and there has been time to step across
        public const float WaveFirst = 4f, CallTime = 1.0f, CallAt = 0.35f;
        public const float TideSpacing = 3.2f, TideStand = 1.0f, TideBeat = MiasmaTide.RiseTime + TideStand + ArenaWaves.Breather;
        public const int TideBeats = 4;
        float waveTimer = WaveFirst;
        int waveTurn;
        bool waveCalled, fightOn;
        readonly ArenaWaves.Schedule waves = new ArenaWaves.Schedule();
        /// <summary>(v0.247.0) What his waves hold the hall with: nothing of his comes against them.</summary>
        public ArenaWaves.Schedule Waves => waves;
        /// <summary>The wave his last call let loose.</summary>
        public Wave LastWave { get; private set; }

        public int Facing { get; private set; } = 1;
        public State Current { get; private set; }
        public bool CenserBroken { get; private set; }
        public int CenserDamage { get; private set; }
        /// <summary>He is out of the world (sunk into his miasma, not yet risen).</summary>
        public bool Hidden => Current == State.Hidden || (Current == State.Vanish && stateTime > VanishTime * 0.6f);

        public override bool EngagedWithHero => !IsDead && HasTarget
            && (Current != State.Walk || (Mathf.Abs(target.Position.x - transform.position.x) < SightRange
                                          && Mathf.Abs(target.Position.y - transform.position.y) < 4f));
        public override int CrimsonWorth => 25;

        float stateTime, turnTimer, fall, lastX, moving, phase;
        float caneTimer, miasmaTimer, vialTimer, vanishTimer, hopTimer;
        readonly float[] recentHits = new float[HopHits];
        int hitIndex;
        float appearX;
        bool quickCane, struck;

        Transform visual, cane, censer;
        Vector3 caneAxis, censerAxis, caneEdge;
        // (v0.219.0) the cane and the censer by their handles, measured from their meshes when the prefab is built
        [SerializeField] HeldProp.Handle caneHandle, censerHandle;
        HeldBlade caneHeld;
        /// <summary>(v0.219.0) The cane and the censer held in his fists by their handles (false: laid along the pose's
        /// way at the grip, as before - for comparing).</summary>
        public static bool HoldsByHandle = true;
        /// <summary>(v0.219.0) How far up the cane from its tip its shaft is measured from (the way it runs).</summary>
        public const float CaneGrip = 0.86f;
        /// <summary>(v0.219.1, the user: "hůl skutečně bude držet za tu hlavici (lebku) tak jako předtím") The fist on the
        /// skull knob - the cane's own origin, where it was held before v0.219.0 - not on the shaft under it.</summary>
        public static readonly Vector3 CaneKnob = Vector3.zero;
        /// <summary>(v0.219.1) How far from the cane's line the fingers close round the skull, metres.</summary>
        public const float KnobRadius = 0.08f;
        /// <summary>(v0.219.0) How far down the censer's chain from its top the fist holds it, a share of the whole length.</summary>
        public const float CenserGrip = 0.03f;
        public const float WristTurnMax = 120f, FistRadius = 0.04f, ChainRadius = 0.02f, PropDepth = 0.25f;
        /// <summary>(v0.219.0) The way from the cane's tip to its skull now (zero without it), for the tests.</summary>
        public Vector3 CaneUpNow => caneHeld != null && caneHeld.Ready ? caneHeld.HaftNow : Vector3.zero;
        Material crimson;
        BossRig rig = BossRig.Empty;
        CreaturePose posed;
        float legL, legR, kneeL, kneeR;
        CreatureTurn turn = new CreatureTurn(1);

        protected override void Awake()
        {
            maxHealth = MaxHealth;
            contactDamage = 0.25f;
            base.Awake();
            GetComponent<CapsuleCollider>().isTrigger = true;
            visual = CreatureParts.Find(transform, "Visual");
            cane = visual != null ? CreatureParts.Find(visual, "Cane") : null;
            censer = visual != null ? CreatureParts.Find(visual, "Censer") : null;
            if (cane != null) { cane.SetParent(visual, true); caneAxis = HeldProp.LongAxis(cane); caneEdge = HeldProp.BladeAxis(cane, caneAxis); }
            if (cane != null && !caneHandle.found) { caneHandle = HeldProp.HandleOf(cane, true, CaneGrip); caneHandle.grip = CaneKnob; }
            if (censer != null && !censerHandle.found) censerHandle = HeldProp.HandleOf(censer, true, CenserGrip);
            caneHeld = new HeldBlade(cane, caneHandle);
            if (censer != null)
            {
                censer.SetParent(visual, true);
                censerAxis = HeldProp.LongAxis(censer);
                // its cage can be struck: a small trigger round it, answering for the censer
                var mf = censer.GetComponent<MeshFilter>();
                var hit = new GameObject("CenserHit");
                hit.transform.SetParent(censer, false);
                if (mf != null && mf.sharedMesh != null) hit.transform.localPosition = mf.sharedMesh.bounds.center + Vector3.Scale(mf.sharedMesh.bounds.extents, censerAxis) * 0.6f;
                var sc = hit.AddComponent<SphereCollider>();
                sc.isTrigger = true;
                sc.radius = 0.2f / Mathf.Max(1e-3f, censer.lossyScale.x);
                hit.AddComponent<CenserTarget>().Doctor = this;
            }
            if (visual != null)
                foreach (var r in visual.GetComponentsInChildren<Renderer>(true))
                    foreach (var m in r.sharedMaterials)
                    {
                        if (m == null || crimson != null) continue;
                        Color c = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : m.HasProperty("_Color") ? m.GetColor("_Color") : Color.black;
                        if (m.name.Contains("Crimson") || (c.r > 0.45f && c.g < 0.25f && c.b < 0.25f)) crimson = m;
                    }
            SetupRig();
            lastX = transform.position.x;
            for (int i = 0; i < recentHits.Length; i++) recentHits[i] = -99f;
        }

        void SetupRig()
        {
            rig = BossRig.Build(visual);
            if (Captured != null && Captured.Length > 0 && rig.Model != null)
                captured = new CapturedMoves(rig.Model, Captured, CapturedCues, 0.6f, 0.4f, nameof(State.Recover));
        }

        /// <summary>(v0.222.0, the user: "pokračuj u ostatních") His captured moves (Meshy text-to-motion, baked by the
        /// level kit from Art/Mocap/meshy/plaguedoctor): the cane, its bounce, the censer's miasma, the vial, the vanishing,
        /// the crows and the cough - over his own pose, mirrored with the cane in his left hand.</summary>
        public BakedMotion[] Captured;
        CapturedMoves captured;
        /// <summary>The captured move on him now (its name), and how much of it, 0-1.</summary>
        public string CapturedNow => captured?.Now;
        public float CapturedWeight => captured != null ? captured.Weight : 0f;

        static readonly MoveCue[] CapturedCues =
        {
            new MoveCue(nameof(State.CaneWindup), "cane", Beat.Start, Beat.StrikeFrom),
            new MoveCue(nameof(State.Cane), "cane", Beat.StrikeFrom, Beat.StrikeTo),
            new MoveCue(nameof(State.CaneBounced), "bounced", Beat.LeadIn, Beat.End),
            new MoveCue(nameof(State.MiasmaWindup), "miasma", Beat.Start, Beat.StrikeFrom),
            new MoveCue(nameof(State.Miasma), "miasma", Beat.StrikeFrom, Beat.StrikeTo),
            new MoveCue(nameof(State.VialWindup), "vial", Beat.Start, Beat.StrikeFrom),
            new MoveCue(nameof(State.VialThrow), "vial", Beat.StrikeFrom, Beat.StrikeTo),
            new MoveCue(nameof(State.Vanish), "vanish", Beat.LeadIn, Beat.MoveTo),
            new MoveCue(nameof(State.Appear), "vanish", Beat.MoveTo, Beat.End),
            new MoveCue(nameof(State.CrowWindup), "crows", Beat.Start, Beat.StrikeFrom),
            new MoveCue(nameof(State.Crows), "crows", Beat.StrikeFrom, Beat.End),
            new MoveCue(nameof(State.Cough), "cough", Beat.LeadIn, Beat.End),
            new MoveCue(nameof(State.Call), "crows", Beat.Start, Beat.End),   // (v0.239.0: his coat flung open, calling)
        };

        // ------------------------------------------------------------------ the fight

        protected override void Tick(float dt)
        {
            if (IsDead) return;
            stateTime += dt;
            caneTimer -= dt; miasmaTimer -= dt; vialTimer -= dt; vanishTimer -= dt; hopTimer -= dt; crowTimer -= dt;
            CheckPhase();
            if (Swarm != null && Swarm.Alive == 0) Swarm = null;
            var pos = transform.position;
            float dx = HasTarget ? target.Position.x - pos.x : 0f;
            // (v0.239.0: struck from beyond his sight he stood and took it) once the fight is on he knows the hero anywhere
            // in his hall
            bool sees = HasTarget && (Mathf.Abs(dx) < SightRange || (fightOn && Mathf.Abs(dx) < ArenaWaves.HallSight))
                        && Mathf.Abs(target.Position.y - pos.y) < 4f;
            int want = sees ? (dx >= 0f ? 1 : -1) : Facing;
            if (want != Facing && Current == State.Walk)
            {
                turnTimer += dt;
                if (turnTimer >= TurnTime) { Facing = want; turnTimer = 0f; }
            }
            else turnTimer = 0f;

            float vx = 0f;
            switch (Current)
            {
                case State.Walk:
                {
                    if (pendingCough) { pendingCough = false; Enter(State.Cough); break; }
                    if (fightOn && waveTimer <= 0f && HasTarget) { Enter(State.Call); break; }
                    var s = new PlagueLogic.Situation
                    {
                        sees = sees, facesHero = sees && want == Facing, distance = Mathf.Abs(dx),
                        heroAbove = HasTarget ? target.Position.y - pos.y : 0f,
                        caneReady = caneTimer <= 0f, miasmaReady = miasmaTimer <= 0f && !CenserBroken && censer != null,
                        vialReady = vialTimer <= 0f, vanishReady = vanishTimer <= 0f,
                        crowsReady = crowTimer <= 0f && crowSwarm != null && Swarm == null,
                    };
                    var next = PlagueLogic.Choose(s, out int step);
                    // (v0.247.0) while his wave is at the hero he starts nothing else at him: one thing to answer at a time
                    if (HasTarget && waves.Presses(target.Position.x)) next = State.Walk;
                    if (next != State.Walk) { quickCane = false; Enter(next); break; }
                    if (turnTimer <= 0f && step != 0) vx = step * Facing * WalkSpeed * (Phase >= 2 ? 1.25f : 1f);   // (backing off, he keeps facing the hero)
                    break;
                }
                case State.CaneWindup:
                    if (stateTime >= (quickCane ? QuickCaneWindup : CaneWindupTime) / Tempo) Enter(State.Cane);
                    break;
                case State.Cane:
                {
                    float t = stateTime / CaneTime;
                    vx = Facing * 4f * (1f - Mathf.Clamp01(t));
                    if (!struck && t > 0.35f && TouchDamage(pos + new Vector3(Facing * CaneReach * 0.75f, 1.3f, 0f), 0.85f, CaneDamage,
                                                           new Vector2(Facing * 7f, 2f), DamageKind.Pierce))
                        struck = true;
                    if (stateTime >= CaneTime) { caneTimer = CaneCooldown; Enter(State.Recover); }
                    break;
                }
                case State.CaneBounced:
                    if (stateTime >= BounceTime) { caneTimer = CaneCooldown; Enter(State.Walk); }
                    break;
                case State.MiasmaWindup:
                    if (stateTime >= MiasmaWindupTime / Tempo) { LetOutMiasma(); Enter(State.Miasma); }
                    break;
                case State.Miasma:
                    if (stateTime >= MiasmaTime) Enter(State.Recover);
                    break;
                case State.VialWindup:
                    if (stateTime >= VialWindupTime / Tempo) { ThrowVial(); Enter(State.VialThrow); }
                    break;
                case State.VialThrow:
                    if (stateTime >= VialThrowTime) Enter(State.Recover);
                    break;
                case State.Vanish:
                    if (stateTime >= VanishTime) Enter(State.Hidden);
                    break;
                case State.Hidden:
                    // his eyes glint where he will rise, a breath before
                    if (!struck && stateTime >= HiddenTime - 0.5f)
                    {
                        struck = true;
                        appearX = AppearPlace();
                        CombatFx.Telegraph(new Vector3(appearX, pos.y + 2.3f, pos.z));
                    }
                    if (stateTime >= HiddenTime)
                    {
                        pos.x = appearX;
                        if (HasTarget) Facing = target.Position.x >= pos.x ? 1 : -1;
                        turn.progress = Facing > 0 ? 0f : 1f;   // (risen already turned to him)
                        Enter(State.Appear);
                    }
                    break;
                case State.Appear:
                    if (stateTime >= AppearTime) { quickCane = true; Enter(State.CaneWindup); }
                    break;
                case State.Hop:
                {
                    float t = stateTime / HopTime;
                    vx = -Facing * HopSpeed * (1f - t);
                    if (stateTime >= HopTime) Enter(State.Recover);
                    break;
                }
                case State.Recover:
                    if (stateTime >= RecoverTime) Enter(State.Walk);
                    break;
                // ---- v0.122
                case State.CrowWindup:
                    if (stateTime >= CrowWindupTime / Tempo) { ReleaseCrows(); Enter(State.Crows); }
                    break;
                case State.Crows:
                    if (stateTime >= CrowTime) Enter(State.Recover);
                    break;
                case State.Cough:
                    if (stateTime >= CoughTime) Enter(State.Walk);
                    break;
                // ---- v0.239.0
                case State.Call:
                    if (!waveCalled && stateTime >= CallAt) { waveCalled = true; CallWave(); }
                    if (stateTime >= CallTime) Enter(State.Walk);
                    break;
            }
            if (EngagedWithHero) fightOn = true;
            // (v0.247.0) the hall rests between his waves: the count to the next runs once the last is over
            waves.Tick(dt);
            if (fightOn && Current != State.Call && Current != State.Cough && !Hidden && !waves.Live) waveTimer -= dt;
            // his mask cracked, his plague leaks out of it: a crimson drip, and a puff of miasma left where he stands
            if (Phase >= 2 && !Hidden)
            {
                dripTimer -= dt;
                if (dripTimer <= 0f) { dripTimer = 0.35f; CombatFx.Burst(MaskPoint(), Vector2.down, CombatFx.Crimson, 2, 1f); }
                trailTimer -= dt;
                if (trailTimer <= 0f && EngagedWithHero) { trailTimer = TrailEvery; MiasmaCloud.Spawn(pos, 1.3f, 3f); }
            }

            // he walks on the ground, never off a ledge, and his whole body (hat and all) stops at a wall, a ledge or a
            // low ceiling
            if (vx != 0f)
            {
                int dir = vx > 0f ? 1 : -1;
                bool floor = !float.IsNaN(GroundBelow(pos + new Vector3(dir * 0.6f, 0.5f, 0f), 1.4f));
                if (floor) pos.x += BodyStep(pos, vx * dt);
            }
            float g = GroundBelow(pos + Vector3.up * 0.8f, 3f);
            if (!float.IsNaN(g) && pos.y - g < 0.15f) { pos.y = Mathf.MoveTowards(pos.y, g, 8f * dt); fall = 0f; }
            else { fall -= 25f * dt; pos.y += fall * dt; }
            transform.position = pos;

            Animate(dt);
            if (!Hidden && Current != State.CaneBounced)
                TouchDamage(pos + Vector3.up * 1.2f, 0.45f, contactDamage, new Vector2(Mathf.Sign(dx == 0f ? Facing : dx) * 5f, 2f));
        }

        void Enter(State s)
        {
            Current = s;
            stateTime = 0f;
            struck = false;
            var p = transform.position;
            switch (s)
            {
                case State.CaneWindup: CombatFx.Telegraph(p + new Vector3(Facing * 0.7f, 1.8f, 0f)); break;
                case State.Cane: GameSound.Play(Cue.DoctorCane); break;
                case State.MiasmaWindup: CombatFx.Telegraph(p + new Vector3(-Facing * 0.4f, 1.3f, 0f)); miasmaTimer = MiasmaCooldown; break;
                case State.VialWindup: CombatFx.Telegraph(p + new Vector3(-Facing * 0.3f, 2.0f, 0f)); vialTimer = VialCooldown; break;
                case State.Vanish:
                    vanishTimer = VanishCooldown;
                    GameSound.Play(Cue.DoctorVanish);
                    MiasmaCloud.Spawn(p, 1.3f, 1.8f);   // (a puff of his miasma he sinks into)
                    CombatFx.Burst(p + Vector3.up * 1.2f, Vector2.up, CombatFx.Ink, 26, 4f);
                    break;
                case State.Appear:
                    GameSound.Play(Cue.DoctorVanish, 0.7f);
                    MiasmaCloud.Spawn(p, 1.1f, 1.4f);
                    CombatFx.Burst(p + Vector3.up * 1.2f, Vector2.up, CombatFx.Ink, 20, 4f);
                    break;
                case State.Hop: hopTimer = HopCooldown; break;
                case State.CrowWindup: crowTimer = CrowCooldown; CombatFx.Telegraph(p + new Vector3(0f, 2.2f, 0f)); break;
                case State.Cough:
                    // the phase begins: he doubles up, his mask cracks (2) - or his plague pours out over the whole hall (3)
                    CombatFx.Shake(0.45f);
                    CombatFx.Burst(MaskPoint(), Vector2.up, CombatFx.Crimson, 40, 5f);
                    GameSound.Play(Cue.Cough);
                    if (Phase >= 3 && HallMist == null) HallMist = MiasmaCloud.SpawnHall(p, 22f);
                    break;
                case State.Call:
                    // (v0.239.0) his coat flung open, his cane raised: the plague comes at his call
                    waveCalled = false;
                    waveTimer = PlagueLogic.WaveEvery(Phase);
                    CombatFx.Telegraph(p + new Vector3(0f, 2.6f, 0f));
                    GameSound.Play(Cue.Cough, 0.6f);
                    break;
            }
            if (visual != null) visual.gameObject.SetActive(s != State.Hidden);
        }

        /// <summary>
        /// (v0.239.0, the user: "ty mechaniky musí vynucovat pohyb po aréně. Skrčování, uskakování, skrčený dash. Dash atd.")
        /// His call lets his plague loose over the whole hall, by turns (<see cref="PlagueLogic.WaveFor"/>): his rats pouring
        /// out from under his coat and running along the floor to both walls (<see cref="RatRun"/>: jump them, dash through
        /// them), or his crows gathering at the wall behind him and sweeping the hall at head height (<see cref="CrowSweep"/>:
        /// crouch or slide under them). His mask cracked, one follows the other; with the hall drowned, his miasma wells up in
        /// alternating strips besides (<see cref="MiasmaTide"/>: keep to the clear one).
        /// </summary>
        void CallWave()
        {
            if (!HasTarget) return;
            var pos = transform.position;
            ArenaWaves.Hall(pos, out float left, out float right);
            float floor = GroundBelow(pos + Vector3.up * 0.5f, 6f);
            if (float.IsNaN(floor)) floor = pos.y;
            LastWave = PlagueLogic.WaveFor(Phase, waveTurn);
            waveTurn++;
            switch (LastWave)
            {
                case Wave.Rats: LooseRats(pos.x, left, right, floor, 0f); break;
                case Wave.Crows: SendCrows(pos.x, left, right, floor, 0f); break;
                // (v0.247.0) the second sets off once the first has left the hall - never crows over the rats
                case Wave.RatsThenCrows: SendCrows(pos.x, left, right, floor, LooseRats(pos.x, left, right, floor, 0f) + ArenaWaves.Breather); break;
                case Wave.CrowsThenRats: LooseRats(pos.x, left, right, floor, SendCrows(pos.x, left, right, floor, 0f) + ArenaWaves.Breather); break;
                case Wave.Tide:
                {
                    var strips = ArenaWaves.Alternate(left, right, TideSpacing, TideBeat, TideBeats);
                    foreach (var c in strips)
                        MiasmaTide.Rise(c.x, TideSpacing * 0.5f, ArenaWaves.FloorAt(c.x, floor + 1f, floor), c.delay, TideStand, gameObject, crimson);
                    waves.Add(strips, TideSpacing * 0.5f, ArenaWaves.Warning, MiasmaTide.RiseTime + TideStand + MiasmaTide.Sink);
                    break;
                }
            }
        }

        /// <summary>Two packs out from under his coat, one to each wall. Gives when the last of them is at its wall, s from now.</summary>
        float LooseRats(float x, float left, float right, float floor, float delay)
        {
            var rat = ratPrefab != null ? ratPrefab.transform : null;
            float end = delay;
            foreach (float wall in new[] { left, right })
            {
                if (Mathf.Abs(wall - x) <= 0.5f) continue;
                RatRun.Loose(x, wall, floor, delay, gameObject, crimson, rat);
                end = Mathf.Max(end, waves.AddSweep(x, wall, RatRun.Speed, RatRun.HalfLength, delay + ArenaWaves.Warning));
            }
            return end;
        }

        /// <summary>A row from the wall behind him over the whole hall. Gives when it is at the far wall, s from now.</summary>
        float SendCrows(float x, float left, float right, float floor, float delay)
        {
            float from = PlagueLogic.CrowsFrom(x, target.Position.x, left, right), to = from <= left + 0.01f ? right : left;
            CrowSweep.Send(from, to, floor, delay, gameObject, crowSwarm, HazardPaint.Ink(crimson), HazardPaint.Blood(crimson));
            return waves.AddSweep(from, to, CrowSweep.Speed, CrowSweep.HalfLength, delay + CrowSweep.Gather);
        }

        /// <summary>Where he rises: behind the hero (the side he does not face), or before him if a wall is in the way.</summary>
        float AppearPlace()
        {
            if (!HasTarget) return transform.position.x;
            var pc = target.Health.GetComponent<CrimsonVeil.Player.PlayerController>();
            int heroFacing = pc != null ? pc.Motor.Facing : 1;
            Vector3 h = target.Position;
            foreach (int side in new[] { -heroFacing, heroFacing })
            {
                float x = h.x + side * Behind;
                bool wall = Physics.Raycast(new Vector3(h.x, h.y + 1.2f, h.z), new Vector3(side, 0f, 0f), Behind + 0.5f, ~0, QueryTriggerInteraction.Ignore);
                float g = GroundBelow(new Vector3(x, h.y + 1f, h.z), 3f);
                // (and room for all of him there: not rising with his hat through a ledge)
                if (!wall && !float.IsNaN(g) && Fits(new Vector3(x, g, h.z))) return x;
            }
            return transform.position.x;
        }

        /// <summary>The middle of his mask (the beak's root), for its crimson drips.</summary>
        Vector3 MaskPoint() => transform.position + new Vector3(Facing * 0.35f, 2.35f, 0f);

        /// <summary>His coat flung open: the crow swarm bursts out of it and goes for the hero.</summary>
        void ReleaseCrows()
        {
            if (crowSwarm == null) return;
            var go = Instantiate(crowSwarm, transform.position + new Vector3(Facing * 0.4f, 1.8f, 0f), Quaternion.identity);
            go.name = "PlagueCrows";
            go.SetActive(true);
            Swarm = go.GetComponent<CrowSwarm>();
            CombatFx.Burst(transform.position + Vector3.up * 1.6f, new Vector2(Facing, 0.6f), CombatFx.Ink, 30, 5f);
            GameSound.Play(Cue.CrowCaw); GameSound.Play(Cue.RopeSwoosh, 0.6f);
        }

        /// <summary>Under half his life his mask cracks, under a fifth his plague drowns the hall: each with a cough.</summary>
        bool CheckPhase()
        {
            if (IsDead) return false;
            int ph = PlagueLogic.PhaseAt(Health.Fraction);
            if (ph <= Phase) return false;
            Phase = ph;
            if (Current == State.Walk || Current == State.Recover) Enter(State.Cough);
            else pendingCough = true;
            return true;
        }

        protected override void OnDeath()
        {
            if (HallMist != null) HallMist.Scatter();
            // (v0.239.0) felled, his plague falls still: nothing he let loose strikes after him
            RatRun.Calm(gameObject);
            CrowSweep.Calm(gameObject);
            MiasmaTide.Calm(gameObject);
            waves.Clear();
            base.OnDeath();
        }

        void LetOutMiasma()
        {
            float d = HasTarget ? Mathf.Abs(target.Position.x - transform.position.x) : 3f;
            var p = transform.position + new Vector3(Facing * Mathf.Clamp(d, 1.5f, 4f), 0f, 0f);
            float g = GroundBelow(p + Vector3.up * 1.5f, 5f);
            if (!float.IsNaN(g)) p.y = g;
            MiasmaCloud.Spawn(p);
            CombatFx.Burst(CenserPoint(), new Vector2(Facing, 0.3f), new Color(0.3f, 0.02f, 0.05f, 0.7f), 30, 4f);
            GameSound.Play(Cue.CenserSwing);
        }

        void ThrowVial()
        {
            var hand = CaneHand(out _);
            Vector3 from = (hand != null ? hand.position : transform.position + new Vector3(Facing * 0.4f, 1.8f, 0f)) + Vector3.up * 0.3f;
            Vector3 to = HasTarget ? target.Position + Vector3.up * 0.2f : from + new Vector3(Facing * 6f, -1.5f, 0f);
            from.z = to.z = transform.position.z;
            float time = Mathf.Clamp(Mathf.Abs(to.x - from.x) / 9f, 0.5f, 1.1f);
            PlagueVial.Throw(from, PlagueVial.Aim(from, to, time), this, crimson);
            GameSound.Play(Cue.SwingWhip, 0.7f);
        }

        Vector3 CenserPoint()
        {
            if (censer == null) return transform.position + Vector3.up * 1f;
            return censer.position + censer.TransformDirection(censerAxis) * 0.45f;
        }

        // ------------------------------------------------------------------ defence

        protected override float HitReel => Hidden || Current == State.Hop ? 0f : Reel;

        protected override bool AcceptHit(in DamageInfo info) => !Hidden;

        protected override float DamageMultiplier(in DamageInfo info)
        {
            float attackerX = info.source != null ? info.source.transform.position.x : info.point.x;
            bool front = ShieldMonkLogic.FromFront(Facing, transform.position.x, attackerX);
            bool head = info.point.y > transform.position.y + HeadHeight;
            return PlagueLogic.Share(front, head, Current == State.CaneBounced);
        }

        protected override void OnHurt(in DamageInfo info)
        {
            fightOn = true;   // (v0.239.0: struck from afar, his plague stirs all the same - there is no standing off)
            // light: two quick blows and he hops back out of reach
            recentHits[hitIndex] = Time.time;
            hitIndex = (hitIndex + 1) % recentHits.Length;
            if (hopTimer <= 0f && Current != State.CaneBounced && PlagueLogic.Crowded(recentHits, Time.time))
            {
                for (int i = 0; i < recentHits.Length; i++) recentHits[i] = -99f;
                if (HasTarget) Facing = target.Position.x >= transform.position.x ? 1 : -1;
                Enter(State.Hop);
            }
        }

        /// <summary>The hero's shield turned his cane: it bounces off, and he reels open.</summary>
        public override void Stagger()
        {
            if (IsDead) return;
            if (Current == State.Cane || Current == State.CaneWindup)
            {
                Enter(State.CaneBounced);
                CombatFx.Burst(transform.position + new Vector3(Facing * 1.6f, 1.4f, 0f), new Vector2(-Facing, 0.5f), CombatFx.Spark, 12, 4f);
                return;
            }
            base.Stagger();
        }

        /// <summary>A blow on the censer's cage; the third breaks it.</summary>
        public bool HitCenser(in DamageInfo info)
        {
            if (CenserBroken || Hidden || IsDead) return false;
            CenserDamage++;
            CombatFx.Burst(CenserPoint(), Vector2.up, CombatFx.Crimson, 10, 3f);
            GameSound.Play(Cue.Block, 0.8f);
            if (CenserDamage >= CenserHits)
            {
                CenserBroken = true;
                CombatFx.Burst(CenserPoint(), Vector2.up, CombatFx.Crimson, 40, 5f);
                CombatFx.Shake(0.25f);
                if (censer != null) censer.gameObject.SetActive(false);
            }
            return true;
        }

        // ------------------------------------------------------------------ the body

        /// <summary>The cane is in the arm on the camera's side, the censer in the other (v0.219.3: as they pass, not as he turns).</summary>
        Transform CaneHand(out Transform forearm)
        {
            bool right = CaneInRight >= 0.5f;
            forearm = right ? rig.LowerArmR : rig.LowerArmL;
            return right ? rig.HandR : rig.HandL;
        }

        Transform CenserHand(out Transform forearm)
        {
            bool right = CaneInRight >= 0.5f;
            forearm = right ? rig.LowerArmL : rig.LowerArmR;
            return right ? rig.HandL : rig.HandR;
        }

        // ------------------------------------------------------------------ (v0.219.3) the hand-over as he turns

        /// <summary>(v0.219.3, the user: "ano" - the cane and the censer leapt from hand to hand in one frame as he turned)
        /// How far the cane is in his right hand (and the censer in his left), 0-1: the cane is in the hand on the camera's
        /// side, and as he turns his fists meet before him and pass both across, no faster than <see cref="HandOverTime"/>.</summary>
        public float CaneInRight => handOver >= 0f ? Mathf.SmoothStep(0f, 1f, handOver) : SideNow() >= 0f ? 1f : 0f;
        /// <summary>Whether the cane and the censer are passing from hand to hand (v0.219.3).</summary>
        public bool HandingOver { get { float h = CaneInRight; return h > 0.001f && h < 0.999f; } }
        /// <summary>(v0.219.3) Off only to show them leaping from hand to hand as before, side by side.</summary>
        public static bool PassesHands = true;
        /// <summary>(v0.219.3) Over how much of his turn (the visual's right side, -1..1 along x) they pass: as the Butcher's.</summary>
        public const float HandOverBand = Butcher.HandOverBand;
        /// <summary>(v0.219.3) The least time they take from hand to hand, seconds: as the Butcher's.</summary>
        public const float HandOverTime = Butcher.HandOverTime;
        /// <summary>(v0.219.3) Over how much of the hand-over either side of its middle they go from fist to fist.</summary>
        public const float HandOverPass = Butcher.HandOverPass;
        /// <summary>(v0.219.3) How far before him (towards the camera) the fists meet, metres: the long cane passes before his belly.</summary>
        public const float HandOverReach = 0.4f;
        /// <summary>(v0.219.3) How far apart the fists are as they meet, metres (grip to grip).</summary>
        public const float HandOverFistGap = 0.18f;
        /// <summary>(v0.219.3) How fast the cane turns as it passes, 1/s.</summary>
        public const float HandOverTurnRate = Butcher.HandOverTurnRate;

        float handOver = -1f;

        float SideNow() => visual != null ? visual.TransformDirection(Vector3.right).x : Facing;

        void StepHandOver(float dt)
        {
            float side = SideNow();
            float want = PassesHands ? Mathf.InverseLerp(-HandOverBand, HandOverBand, side) : side >= 0f ? 1f : 0f;
            // (vanished he turns unseen: no pass)
            bool snapNow = handOver < 0f || !PassesHands || Current == State.Vanish || Current == State.Appear;
            if (!snapNow && Mathf.Abs(want - handOver) > 1e-4f) handOverTo = want > handOver ? 1f : 0f;
            if (snapNow) settle = 0f;
            handOver = snapNow ? (side >= 0f ? 1f : 0f) : Mathf.MoveTowards(handOver, want, dt / HandOverTime);
        }

        /// <summary>(v0.219.3) Which hand the cane is passing to: 1 the right, 0 the left.</summary>
        float handOverTo = 1f;

        /// <summary>(v0.219.3) As they pass, both arms reach before him and the fists meet side by side, a little towards the camera.</summary>
        void MeetHands()
        {
            if (!PassesHands || !HandingOver || rig.HandL == null || rig.HandR == null || !rig.HasFist(rig.HandL) || !rig.HasFist(rig.HandR)) return;
            float w = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(Mathf.Sin(CaneInRight * Mathf.PI) * 1.15f));   // (eased over more of the pass than the Butcher's: the fists leapt 20 cm a frame)
            Vector3 gL = rig.Grip(rig.HandL), gR = rig.Grip(rig.HandR);
            Vector3 mid = Vector3.Lerp(gL, gR, 0.5f);
            var cam = Camera.main;
            Vector3 toCam = cam != null ? cam.transform.position - mid : Vector3.back;
            toCam.y = 0f;
            toCam = toCam.sqrMagnitude > 1e-4f ? toCam.normalized : Vector3.back;
            mid += toCam * HandOverReach * w;
            Vector3 across = gR - gL; across.y = 0f;
            across = across.sqrMagnitude > 1e-4f ? across.normalized : Vector3.right;
            Reach(rig.HandR, mid + across * (HandOverFistGap * 0.5f), w);
            Reach(rig.HandL, mid - across * (HandOverFistGap * 0.5f), w);
        }

        void Reach(Transform hand, Vector3 grip, float w)
        {
            Transform lower = hand.parent, upper = lower != null ? lower.parent : null;
            if (upper == null || w <= 0f) return;
            for (int pass = 0; pass < 3; pass++)
            {
                Vector3 wristOff = hand.position - rig.Grip(hand);
                Player.LimbReach.Solve(upper, lower, hand, grip + wristOff, lower.position + Vector3.down * 0.4f, w);
            }
        }

        /// <summary>(v0.219.3) Where a prop's grip is as it passes: in the one fist, then (while the fists meet) across to the
        /// other; <paramref name="inRight"/> 0 the left fist, 1 the right. Also the fist that holds it now.</summary>
        Vector3 PassGrip(float inRight, out Transform holder)
        {
            float t = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.5f - HandOverPass, 0.5f + HandOverPass, inRight));
            holder = t < 0.5f ? rig.HandL : rig.HandR;
            return Vector3.Lerp(rig.Grip(rig.HandL), rig.Grip(rig.HandR), t);
        }

        float Progress()
        {
            switch (Current)
            {
                case State.CaneWindup: return Mathf.Clamp01(stateTime / (quickCane ? QuickCaneWindup : CaneWindupTime));
                case State.Cane: return Mathf.Clamp01(stateTime / CaneTime);
                case State.CaneBounced: return Mathf.Clamp01(stateTime / BounceTime);
                case State.MiasmaWindup: return Mathf.Clamp01(stateTime / MiasmaWindupTime);
                case State.Miasma: return Mathf.Clamp01(stateTime / MiasmaTime);
                case State.VialWindup: return Mathf.Clamp01(stateTime / VialWindupTime);
                case State.VialThrow: return Mathf.Clamp01(stateTime / VialThrowTime);
                case State.Vanish: return Mathf.Clamp01(stateTime / VanishTime);
                case State.Appear: return Mathf.Clamp01(stateTime / AppearTime);
                case State.Hop: return Mathf.Clamp01(stateTime / HopTime);
                case State.Recover: return Mathf.Clamp01(stateTime / RecoverTime);
                case State.CrowWindup: return Mathf.Clamp01(stateTime / (CrowWindupTime / Tempo));
                case State.Crows: return Mathf.Clamp01(stateTime / CrowTime);
                case State.Cough: return Mathf.Clamp01(stateTime / CoughTime);
                case State.Call: return Mathf.Clamp01(stateTime / CallTime);
                default: return 0f;
            }
        }

        void Animate(float dt)
        {
            float x = transform.position.x, moved = Mathf.Abs(x - lastX);
            lastX = x;
            moving = Mathf.Lerp(moving, dt > 0f ? Mathf.Clamp01(moved / dt / WalkSpeed) : 0f, 1f - Mathf.Exp(-6f * dt));
            phase = Mathf.Repeat(phase + moved / rig.GaitStride(PlaguePose.Stride), 1f);   // (v0.168: by his legs' length)
            var pose = PlaguePose.Body(Current, Progress(), moving, phase, Time.time, out float thighL, out float thighR, out float knL, out float knR);
            // (v0.168) walking, the feet planted on the ground
            if (Current == State.Walk) rig.Gait(phase, moving, ref thighL, ref thighR, ref knL, ref knR, ref pose.lift);
            bool snap = Current == State.Cane || Current == State.Hop || Current == State.CaneBounced;
            float k = 1f - Mathf.Exp(-(snap ? 30f : 12f) * dt);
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
                visual.localPosition = new Vector3(posed.lunge * Facing, posed.lift, 0f);
            }
            // armL/elbowL of the pose are the cane arm (on the camera's side), armR/elbowR the censer arm
            // (v0.219.3: the arm holding the cane, which changes as the fists meet mid-pass)
            StepHandOver(dt);
            bool caneR = CaneInRight >= 0.5f;
            var cArm = caneR ? rig.ArmR : rig.ArmL; var cElbow = caneR ? rig.ElbowR : rig.ElbowL;
            var sArm = caneR ? rig.ArmL : rig.ArmR; var sElbow = caneR ? rig.ElbowL : rig.ElbowR;
            captured?.Restore();   // (v0.222.0)
            rig.Spine?.Set(posed.spine); rig.Chest?.Set(posed.chest); rig.Head?.Set(posed.head);
            cArm?.Set(posed.armL); cElbow?.Set(posed.elbowL);
            sArm?.Set(posed.armR); sElbow?.Set(posed.elbowR);
            rig.ThighL?.Set(legL); rig.ThighR?.Set(legR); rig.KneeL?.Set(-kneeL); rig.KneeR?.Set(-kneeR);
            captured?.Play(Current.ToString(), Progress(), !caneR, dt);   // (v0.222.0) his captured moves
            rig.Hands?.Apply(1f, 1f, dt);
            MeetHands();
            if (!HoldsByHandle || !HoldByHandles(dt)) PlaceProps();
        }

        /// <summary>
        /// (v0.219.0, the user: "pusť se do dalšího bosse"; v0.219.1: by the skull itself) The cane in his fist by its skull, the tip down ahead of him
        /// on the ground as he walks, levelled at the hero tip first to thrust, flung up as it bounces - the wrist turning
        /// it there; the censer hanging from his other fist by the top of its chain. Both were laid at the grip along a
        /// fixed way: the fist held the skull from its side, the arm stretched out level to it, and no finger closed.
        /// False without the fists or the cane's handle.
        /// </summary>
        bool HoldByHandles(float dt)
        {
            Transform cHand = CaneHand(out var cFore), sHand = CenserHand(out var sFore);
            if (cane == null || cHand == null || !rig.HasFist(cHand) || caneHeld == null || !caneHeld.Ready) return false;
            Vector3 front = new Vector3(Facing, 0f, 0f);
            float floor = transform.position.y;
            rig.OpenFingers(cHand);
            if (sHand != null && rig.HasFist(sHand)) rig.OpenFingers(sHand);
            // the way from the tip to the skull: the shaft runs the other way from the fist
            bool thrust = Current == State.CaneWindup || Current == State.Cane;
            Vector3 shaft = (front * 0.28f + Vector3.down).normalized;
            if (thrust) shaft = (front + Vector3.down * 0.15f).normalized;
            if (Current == State.CaneBounced) shaft = (Vector3.up + front * 0.4f).normalized;
            // (v0.219.3) where both were last frame (they are not the hands' children)
            Vector3 caneGrip0 = cane.TransformPoint(caneHandle.grip); Quaternion caneRot0 = cane.rotation;
            Vector3 censerGrip0 = censer != null && censerHandle.found ? censer.TransformPoint(censerHandle.grip) : Vector3.zero;
            Quaternion censerRot0 = censer != null ? censer.rotation : Quaternion.identity;
            if (PassesHands && HandingOver && rig.HandL != null && rig.HandR != null && rig.HasFist(rig.HandL) && rig.HasFist(rig.HandR))
            {
                // (v0.219.3) passing from fist to fist as he turns: the skull between the fists as they meet, the cane
                // turning on smoothly (its roll kept) to stand as it is walked with; the censer hanging from the other fist
                rig.OpenFingers(rig.HandL); rig.OpenFingers(rig.HandR);
                Quaternion before = cane.rotation;   // (as last placed: the cane is not the hand's child)
                // the wrist of the fist it is in (or going to) aimed on as when it holds it, so that the fist's own hold
                // waits for the cane as the pass ends (unaimed it took the cane back 150 deg in a frame)
                caneHeld.AimHaft(rig, cHand, cFore, -shaft, WristTurnMax, dt, 10f);
                HeldProp.HoldByHandle(cane, caneHandle, rig.Grip(cHand), rig.Fist(cHand), caneAxis, caneEdge);
                caneHeld.KeepInPlane(rig, cHand, PropDepth);
                Quaternion held = cane.rotation;
                cane.rotation = before;
                Vector3 g = PassGrip(CaneInRight, out Transform holder);
                Vector3 haft = cane.TransformDirection(caneHandle.haft).normalized;
                Quaternion free = Quaternion.FromToRotation(haft, -shaft) * before;
                // wholly in the fist's hold again as the pass ends, near the fist it goes to
                float done = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.3f, 0f, Mathf.Abs(handOverTo - CaneInRight)));
                cane.rotation = Quaternion.Slerp(before, Quaternion.Slerp(free, held, done), Mathf.Max(1f - Mathf.Exp(-HandOverTurnRate * dt), done));
                cane.position = g - (cane.TransformPoint(caneHandle.grip) - cane.position);
                HeldProp.KeepAbove(cane, g, floor);
                rig.CloseFingers(holder, cane.TransformPoint(caneHandle.grip), caneHeld.HaftNow, KnobRadius);
                if (censer != null && !CenserBroken && censerHandle.found)
                {
                    Vector3 down = CenserDown();
                    Vector3 s = PassGrip(1f - CaneInRight, out Transform sHolder);
                    censer.rotation = Quaternion.FromToRotation(censerHandle.haft, down);
                    censer.position = s - (censer.TransformPoint(censerHandle.grip) - censer.position);
                    rig.CloseFingers(sHolder, s, down, ChainRadius);
                }
                settle = SettleTime;
                FollowBoth(dt, caneGrip0, caneRot0, censerGrip0, censerRot0);
                return true;
            }
            caneHeld.AimHaft(rig, cHand, cFore, -shaft, WristTurnMax, dt, thrust ? 30f : 10f);
            HeldProp.HoldByHandle(cane, caneHandle, rig.Grip(cHand), rig.Fist(cHand), caneAxis, caneEdge);
            caneHeld.KeepInPlane(rig, cHand, PropDepth);
            HeldProp.KeepAbove(cane, rig.Grip(cHand), floor);
            rig.CloseFingers(cHand, cane.TransformPoint(caneHandle.grip), caneHeld.HaftNow, KnobRadius);
            if (censer != null && !CenserBroken && sHand != null)
            {
                Vector3 down = CenserDown();
                if (censerHandle.found && rig.HasFist(sHand))
                {
                    // hanging from the fist: the chain's top in it, the cage below, the way it swings
                    Vector3 g = rig.Grip(sHand);
                    censer.rotation = Quaternion.FromToRotation(censerHandle.haft, down);
                    censer.position = g - (censer.TransformPoint(censerHandle.grip) - censer.position);
                    rig.CloseFingers(sHand, g, down, ChainRadius);
                }
                else censer.SetPositionAndRotation(rig.Grip(sHand), Lay(censerAxis, down));
            }
            // (v0.219.3) just after a pass: caught up with the fists' holds at a hand's pace, not in a frame
            if (settle > 0f)
            {
                settle -= dt;
                if (FollowBoth(dt, caneGrip0, caneRot0, censerGrip0, censerRot0)) settle = 0f;
            }
            return true;
        }

        /// <summary>(v0.219.3) How fast the cane's skull and the censer's chain may move as they pass from fist to fist, m/s:
        /// as the wrists turned to take them, and as the arms swapped poses mid-pass, they leapt 20-30 cm a frame.</summary>
        public const float PassFollowSpeed = 5f;
        /// <summary>(v0.219.3) How fast the cane may turn as it passes, degrees a second (12 a frame).</summary>
        public const float PassFollowTurn = 720f;
        /// <summary>(v0.219.3) The longest it takes them to catch up with the fists' holds after a pass, seconds.</summary>
        public const float SettleTime = 0.4f;
        float settle;

        /// <summary>(v0.219.3) Both props moved from where they were last frame towards where they are placed now, no faster
        /// than <see cref="PassFollowSpeed"/> and <see cref="PassFollowTurn"/>. True once both are there.</summary>
        bool FollowBoth(float dt, Vector3 caneGrip0, Quaternion caneRot0, Vector3 censerGrip0, Quaternion censerRot0)
        {
            bool there = Follow(cane, caneHandle.grip, caneGrip0, caneRot0, dt);
            if (censer != null && !CenserBroken && censerHandle.found) there &= Follow(censer, censerHandle.grip, censerGrip0, censerRot0, dt);
            return there;
        }

        static bool Follow(Transform prop, Vector3 gripLocal, Vector3 lastGrip, Quaternion lastRot, float dt)
        {
            Vector3 g = prop.TransformPoint(gripLocal); Quaternion r = prop.rotation;
            Quaternion nr = Quaternion.RotateTowards(lastRot, r, PassFollowTurn * dt);
            Vector3 ng = Vector3.MoveTowards(lastGrip, g, PassFollowSpeed * dt);
            prop.rotation = nr;
            prop.position = ng - (prop.TransformPoint(gripLocal) - prop.position);
            return Quaternion.Angle(nr, r) < 2f && (ng - g).sqrMagnitude < 1e-4f;
        }

        /// <summary>Which way the censer hangs from his fist: swaying, swung round as he lets the miasma out.</summary>
        Vector3 CenserDown()
        {
            float swing = Mathf.Sin(Time.time * 2.1f) * 12f;
            if (Current == State.MiasmaWindup) swing = Mathf.Sin(Progress() * Mathf.PI * 4f) * 75f;
            if (Current == State.Miasma) swing = 80f * Facing;
            return Quaternion.AngleAxis(swing, Vector3.forward) * Vector3.down;
        }

        static Quaternion Lay(Vector3 axis, Vector3 dir) => Quaternion.FromToRotation(axis, dir);

        void PlaceProps()
        {
            Vector3 front = new Vector3(Facing, 0f, 0f);
            if (cane != null)
            {
                var hand = CaneHand(out _);
                if (hand != null)
                {
                    // a walking stick on the ground; levelled at the hero to thrust; flung up when it bounces
                    Vector3 dir = (front * 0.28f + Vector3.down).normalized;
                    if (Current == State.CaneWindup || Current == State.Cane) dir = (front + Vector3.down * 0.15f).normalized;
                    if (Current == State.CaneBounced) dir = (Vector3.up + front * 0.4f).normalized;
                    // (its knob above the fist: the grip is the part's origin, the shaft runs on along its axis)
                    cane.SetPositionAndRotation(rig.Grip(hand), Lay(caneAxis, dir));
                    HeldProp.KeepAbove(cane, rig.Grip(hand), transform.position.y);
                }
            }
            if (censer != null && !CenserBroken)
            {
                var hand = CenserHand(out _);
                if (hand != null)
                {
                    // hanging on its chain, swaying; swung round as he lets the miasma out
                    float swing = Mathf.Sin(Time.time * 2.1f) * 12f;
                    if (Current == State.MiasmaWindup) swing = Mathf.Sin(Progress() * Mathf.PI * 4f) * 75f;
                    if (Current == State.Miasma) swing = 80f * Facing;
                    Vector3 down = Quaternion.AngleAxis(swing, Vector3.forward) * Vector3.down;
                    censer.SetPositionAndRotation(rig.Grip(hand), Lay(censerAxis, down));
                }
            }
        }
    }

    /// <summary>A collider round the censer's cage: blows on it are blows on the censer.</summary>
    public sealed class CenserTarget : MonoBehaviour, IDamageable
    {
        public PlagueDoctor Doctor;
        public bool ReceiveHit(in DamageInfo info) => Doctor != null && Doctor.HitCenser(info);
    }

    /// <summary>The Plague Doctor's rules, engine independent.</summary>
    public static class PlagueLogic
    {
        public struct Situation
        {
            public bool sees, facesHero, caneReady, miasmaReady, vialReady, vanishReady, crowsReady;
            public float distance, heroAbove;
        }

        /// <summary>
        /// What he starts while walking, and (<paramref name="step"/>, -1 back / 0 / 1 on) how he walks if nothing:
        /// crowded close or got behind - he vanishes; in the cane's reach the thrust; near enough the miasma; further
        /// the vial; else he keeps the hero between <see cref="PlagueDoctor.PreferNear"/> and <see cref="PlagueDoctor.PreferFar"/>.
        /// </summary>
        public static PlagueDoctor.State Choose(in Situation s, out int step)
        {
            step = 0;
            if (!s.sees) return PlagueDoctor.State.Walk;
            float d = s.distance;
            if (s.vanishReady && (d < PlagueDoctor.VanishCrowded || (!s.facesHero && d < 4f))) return PlagueDoctor.State.Vanish;
            if (!s.facesHero) return PlagueDoctor.State.Walk;
            if (s.caneReady && d < PlagueDoctor.CaneReach && s.heroAbove < 1.5f) return PlagueDoctor.State.CaneWindup;
            if (s.miasmaReady && d < PlagueDoctor.MiasmaReach) return PlagueDoctor.State.MiasmaWindup;
            if (s.crowsReady && d >= 3f && d < 10f) return PlagueDoctor.State.CrowWindup;
            if (s.vialReady && d >= PlagueDoctor.VialNear && d < PlagueDoctor.VialFar) return PlagueDoctor.State.VialWindup;
            if (d < PlagueDoctor.PreferNear) step = -1;
            else if (d > PlagueDoctor.PreferFar) step = 1;
            return PlagueDoctor.State.Walk;
        }

        /// <summary>How much of a blow he takes: his back and his beaked mask more; reeling from a bounced cane, open.</summary>
        public static float Share(bool fromFront, bool head, bool open)
        {
            float s = fromFront && !open ? 1f : (open ? PlagueDoctor.OpenShare : PlagueDoctor.BackShare);
            if (head) s *= PlagueDoctor.HeadShare;
            return s;
        }

        /// <summary>His phase at a share <paramref name="life"/> of his life: 1, 2 the mask cracked, 3 the hall drowned.</summary>
        public static int PhaseAt(float life) => life <= PlagueDoctor.FrenzyAt ? 3 : life <= PlagueDoctor.RageAt ? 2 : 1;

        /// <summary>(v0.239.0) How long between his calls in <paramref name="phase"/> - (v0.247.0) counted once his last
        /// wave has left the hall (<see cref="ArenaWaves.Rest"/>).</summary>
        public static float WaveEvery(int phase) => ArenaWaves.Rest(phase);

        /// <summary>
        /// (v0.239.0) What his call number <paramref name="turn"/> lets loose in <paramref name="phase"/>: rats and crows by
        /// turns; his mask cracked, the one follows the other (a jump, then a crouch - or the other way); the hall drowned,
        /// rats-then-crows by turns with his tide.
        /// </summary>
        public static PlagueDoctor.Wave WaveFor(int phase, int turn)
        {
            bool even = turn % 2 == 0;
            if (phase >= 3) return even ? PlagueDoctor.Wave.RatsThenCrows : PlagueDoctor.Wave.Tide;
            if (phase >= 2) return even ? PlagueDoctor.Wave.RatsThenCrows : PlagueDoctor.Wave.CrowsThenRats;
            return even ? PlagueDoctor.Wave.Rats : PlagueDoctor.Wave.Crows;
        }

        /// <summary>
        /// (v0.239.0) Which end of the hall his crows gather at: the one behind him, away from the hero, so they cross the
        /// hall in sight of him (with the hero on top of him, the farther end).
        /// </summary>
        public static float CrowsFrom(float bossX, float heroX, float left, float right)
        {
            if (Mathf.Abs(heroX - bossX) > 0.5f) return heroX > bossX ? left : right;
            return bossX - left >= right - bossX ? left : right;
        }

        /// <summary>Struck <see cref="PlagueDoctor.HopHits"/> times within <see cref="PlagueDoctor.HopWindow"/> s.</summary>
        public static bool Crowded(float[] hitTimes, float now)
        {
            foreach (var t in hitTimes) if (now - t > PlagueDoctor.HopWindow) return false;
            return true;
        }
    }

    /// <summary>The Plague Doctor's poses (degrees, + = forward/up). armL/elbowL the cane arm, armR/elbowR the censer arm.</summary>
    public static class PlaguePose
    {
        public const float Stride = 0.95f;   // (v0.126: shorter, quicker steps under the long coat)
        static float Ease(float t) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
        static float Snap(float t) { t = Mathf.Clamp01(t); return 1f - (1f - t) * (1f - t) * (1f - t); }

        public static CreaturePose Body(PlagueDoctor.State s, float t, float moving, float phase, float time,
                                        out float thighL, out float thighR, out float kneeL, out float kneeR)
        {
            float step = Mathf.Sin(phase * Mathf.PI * 2f);
            float plant = Mathf.Abs(step);
            moving = Mathf.Clamp01(moving);
            var p = new CreaturePose
            {
                spine = 4f + Mathf.Sin(time * 0.9f) * 1.5f, chest = 2f, head = 0f,   // (v0.126: upright, not stooped over)
                armL = 28f + step * 10f * moving, elbowL = 38f,
                armR = 8f - step * 12f * moving, elbowR = 18f,
                lift = (plant - 0.6f) * 0.06f * moving,
            };
            // (v0.126: short strides - long swings of the leg kicked out of the coat, the user: "sukni nějak nepřirozeně")
            thighL = 15f * step * moving; thighR = -15f * step * moving;
            kneeL = 20f * Mathf.Max(0f, -step) * moving + 5f; kneeR = 20f * Mathf.Max(0f, step) * moving + 5f;
            switch (s)
            {
                case PlagueDoctor.State.CaneWindup:
                {
                    float w = Ease(t * 1.3f);
                    p.spine = Mathf.Lerp(p.spine, -4f, w); p.armL = Mathf.Lerp(p.armL, 20f, w); p.elbowL = Mathf.Lerp(38f, 95f, w);
                    p.lunge = -0.18f * w; thighL = Mathf.Lerp(thighL, -10f, w); thighR = Mathf.Lerp(thighR, 18f, w);
                    break;
                }
                case PlagueDoctor.State.Cane:
                {
                    float b = Snap(t / 0.7f);
                    p.spine = Mathf.Lerp(-4f, 22f, b); p.armL = Mathf.Lerp(20f, 88f, b); p.elbowL = Mathf.Lerp(95f, 4f, b);
                    p.lunge = Mathf.Lerp(-0.18f, 0.65f, b);
                    thighL = Mathf.Lerp(-10f, 42f, b); kneeL = Mathf.Lerp(5f, 30f, b); thighR = -20f;
                    break;
                }
                case PlagueDoctor.State.CaneBounced:
                {
                    // the cane flung up off the shield, he totters back, open
                    float back = Ease(t * 2.5f), up = Ease((t - 0.7f) / 0.3f);
                    p.spine = Mathf.Lerp(-16f, 10f, up); p.chest = Mathf.Lerp(-10f, 6f, up); p.head = Mathf.Lerp(-12f, 4f, up);
                    p.armL = Mathf.Lerp(150f * back, 28f, up); p.elbowL = 30f; p.armR = Mathf.Lerp(-35f, 8f, up);
                    p.lunge = Mathf.Lerp(-0.3f * back, 0f, up);
                    break;
                }
                case PlagueDoctor.State.MiasmaWindup:
                    p.spine = 6f; p.armR = 40f + Mathf.Sin(t * Mathf.PI * 4f) * 45f; p.elbowR = 15f; p.head = 0f;
                    break;
                case PlagueDoctor.State.Miasma:
                {
                    float b = Snap(t);
                    p.spine = Mathf.Lerp(6f, 18f, b); p.armR = Mathf.Lerp(40f, 115f, b); p.elbowR = 8f; p.lunge = 0.2f * b;
                    break;
                }
                case PlagueDoctor.State.VialWindup:
                {
                    float w = Ease(t * 1.3f);
                    p.spine = Mathf.Lerp(p.spine, -6f, w); p.armL = Mathf.Lerp(p.armL, 150f, w); p.elbowL = Mathf.Lerp(38f, 70f, w); p.lunge = -0.1f * w;
                    break;
                }
                case PlagueDoctor.State.VialThrow:
                {
                    float b = Snap(t);
                    p.spine = Mathf.Lerp(-6f, 16f, b); p.armL = Mathf.Lerp(150f, 70f, b); p.elbowL = Mathf.Lerp(70f, 10f, b); p.lunge = 0.15f * b;
                    break;
                }
                case PlagueDoctor.State.Vanish:
                {
                    float w = Ease(t);
                    p.spine = Mathf.Lerp(p.spine, 38f, w); p.head = Mathf.Lerp(4f, -15f, w); p.armL = 40f; p.armR = 45f; p.elbowR = 70f;
                    p.lift = -0.5f * w;
                    thighL = 40f * w; thighR = 30f * w; kneeL = 70f * w; kneeR = 65f * w;
                    break;
                }
                case PlagueDoctor.State.Appear:
                {
                    float w = Ease(t);
                    p.spine = Mathf.Lerp(30f, 10f, w); p.lift = Mathf.Lerp(-0.4f, 0f, w); p.armL = Mathf.Lerp(20f, 28f, w); p.elbowL = Mathf.Lerp(90f, 38f, w);
                    thighL = Mathf.Lerp(35f, 0f, w); thighR = Mathf.Lerp(25f, 0f, w); kneeL = Mathf.Lerp(60f, 5f, w); kneeR = Mathf.Lerp(55f, 5f, w);
                    break;
                }
                case PlagueDoctor.State.Hop:
                {
                    float arc = Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI);
                    p.spine = -8f; p.head = -6f; p.armL = 50f; p.armR = 60f; p.elbowR = 30f;
                    p.lift = 0.55f * arc;
                    thighL = 45f * arc; thighR = 30f * arc; kneeL = 80f * arc; kneeR = 70f * arc;
                    break;
                }
                case PlagueDoctor.State.CrowWindup:
                {
                    // the coat flung open, the arms thrown wide
                    float w = Ease(t * 1.4f);
                    p.spine = Mathf.Lerp(p.spine, -12f, w); p.chest = Mathf.Lerp(6f, -10f, w); p.head = Mathf.Lerp(4f, -12f, w);
                    p.armL = Mathf.Lerp(p.armL, -40f, w); p.elbowL = 20f; p.armR = Mathf.Lerp(p.armR, -40f, w); p.elbowR = 20f;
                    break;
                }
                case PlagueDoctor.State.Crows:
                    p.spine = -14f; p.chest = -12f; p.head = -16f; p.armL = -50f; p.armR = -50f; p.elbowL = p.elbowR = 15f;
                    break;
                case PlagueDoctor.State.Cough:
                {
                    // doubled up, coughing his plague out through the cracked mask
                    float heave = Mathf.Abs(Mathf.Sin(t * Mathf.PI * 4f));
                    p.spine = 30f + 10f * heave; p.chest = 14f; p.head = 10f + 8f * heave;
                    p.armR = 40f; p.elbowR = 80f; p.armL = 20f; p.lunge = -0.1f * heave;
                    break;
                }
                case PlagueDoctor.State.Recover:
                {
                    float w = Ease(t);
                    p.spine = Mathf.Lerp(18f, p.spine, w); p.lunge = Mathf.Lerp(0.3f, 0f, w);
                    break;
                }
            }
            return p;
        }
    }
}

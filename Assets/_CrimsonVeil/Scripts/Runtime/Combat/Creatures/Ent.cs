using System.Collections.Generic;
using UnityEngine;

namespace CrimsonVeil.Combat
{
    /// <summary>
    /// The Ent, the fifth boss (v0.141, the user: "udělej pak i toho enta" - "co kdyby z jeho větví viseli oběšenci?"):
    /// a walking tree of the wood of the suicides (Dante's seventh circle), rooted at first, the hanged swinging from its
    /// boughs.
    /// <para><b>Attacks</b> (each with a wind-up and the crimson telegraph):</para>
    /// <list type="bullet">
    /// <item><b>Roots</b> (<see cref="State.RootsWindup"/>): (v0.245.0, the Backlog: "Ent: kořeny jako běžící vlna a
    /// hřeben místo jednotlivých bodců; z koruny padají větve") it drives its arms into the earth, a great root bursts
    /// there (<see cref="RootSpike"/>), and its roots burst out across the whole hall (<see cref="RootSurge"/>): low ones
    /// running out from there to both walls, quicker than the hero runs (jump them or dash through) - under half its life
    /// coming back from the walls again; or a comb of tall ones with a gap away from the hero (run to it) - under half
    /// its life two, the second's gap a step on toward it. Its arms in the earth, its bark does not turn a blow.</item>
    /// <item><b>Shake</b> (<see cref="State.ShakeWindup"/>): (v0.245.0) its crown thrown back and shaken, it flings dead
    /// boughs out of it high over the whole hall, where they come down (<see cref="FallingBough"/>), every other place,
    /// then the others, in a beat - step from where they fall to where they fell. Shaking, it is open too.</item>
    /// <item><b>Sweep</b> (<see cref="State.SweepWindup"/>): a great bough swept low at its full reach - jump it.</item>
    /// <item><b>Summon</b> (<see cref="State.SummonWindup"/>): it raises its boughs and a hanged man is let down on his
    /// rope out of the dark above, beside the hero (at most <see cref="MaxSummoned"/> at once; the game's
    /// <see cref="HangedMan"/>, swinging at him - cut the rope and he drops).</item>
    /// <item><b>Noose</b> (<see cref="State.NooseWindup"/>): a noose let down from a bough over the hero; still under it
    /// when it falls, he is yanked up into the air (<see cref="DroppedNoose"/>).</item>
    /// </list>
    /// <para>(v0.168, the user: "na entovi nebudou viset ti oběšenci, to je moc komplikované, on je prostě bude
    /// vyvolávat") No hanged men hang from its boughs and none heals it any more: it calls them up.</para>
    /// <para><b>Defence</b>: its bark turns much of a blow from the front (<see cref="BarkShare"/>); but cut, it bleeds
    /// for a while (<see cref="BleedTime"/>), and a bleeding wound takes more (<see cref="BleedShare"/>).</para>
    /// <para><b>Phases</b>: under half its life its groan cuts down the hanged it has called and its roots burst out
    /// quicker; under a fifth it tears itself out of the earth and strides after the hero.</para>
    /// <para>(v0.145, the user: "čekal bych, že i ent bude schopný chůze. A když jsem daleko, můžu útočit z dálky a on
    /// mě nezraní") It lumbers after the hero from the start (<see cref="WalkSpeed"/>; striding when uprooted,
    /// <see cref="StrideSpeed"/>). Struck from beyond its sight it knows where the blow came from and stays after him
    /// (<see cref="AlertTime"/>, as far as <see cref="AlertRange"/>). (v0.245.0) Once the fight is on it knows him anywhere in
    /// its hall, and its waves (<see cref="EntLogic.WaveFor"/>, every <see cref="EntLogic.WaveEvery"/> s) reach every
    /// corner of it - there is no standing off to shoot it.</para>
    /// </summary>
    [RequireComponent(typeof(CapsuleCollider))]
    public sealed class Ent : CreatureBase, IBoss, CrimsonVeil.CameraSystem.ICameraSubject
    {
        public string BossName => "Ent";
        public float[] PhaseMarks => Marks;
        static readonly float[] Marks = { ShakeAt, UprootAt };
        public enum State { Walk, RootsWindup, Roots, SweepWindup, Sweep, SummonWindup, Summon, NooseWindup, Noose, Recover, Groan, ShakeWindup, Shake }

        /// <summary>(v0.245.0) Its waves: what its roots or its shaken crown let loose.</summary>
        public enum Wave { Run, Comb, Boughs, RunAndBack, CombThenRun, BoughsThenRun }

        // ---- the numbers of the fight, in one place
        public const float MaxHealth = 40f;
        public const float SightRange = 18f, TurnTime = 1.4f, WalkSpeed = 1.0f, StrideSpeed = 1.8f, KeepDistance = 4.5f;
        public const float AlertTime = 10f, AlertRange = 45f;
        /// <summary>(v0.245.0) Its roots: their wind-up, its arms held in the earth while they run, the great root's blow.</summary>
        public const float RootsWindupTime = 0.6f, RootsTime = 1.8f, RootDamage = 1f;
        /// <summary>(v0.245.0) Its waves: the first soon after the fight is on; where its arms go into the earth, before it.</summary>
        public const float WaveFirst = 2.5f, BiteAhead = 2.2f;
        /// <summary>(v0.245.0) The running roots: a clump every <see cref="RunSpacing"/> m at <see cref="RunSpeed"/> m/s
        /// (quicker than the hero runs), coming back <see cref="EchoPause"/> s after they reached the walls.</summary>
        public const float RunSpacing = 0.9f, RunSpeed = 10f, EchoPause = 1.4f;
        /// <summary>(v0.245.0) The comb: a thicket every <see cref="CombSpacing"/> m but for the gap, the next row's gap a
        /// step on toward it, never into its reach (a row after the last has stood and begun to sink: room to run between
        /// them); the running roots after it.</summary>
        /// <para>(v0.247.0, the user: "boss fight taky musí být hratelný ... někdy dokonce oboje pošle přímo proti sobě") fair
        /// play (<see cref="ArenaWaves"/>): a row's cracks show as the last row sinks, with time to run to its gap
        /// (<see cref="RowEvery"/>); what follows a wave comes once it is out of the hall.</para>
        public const float CombSpacing = 1.2f, GapHalf = 1.5f, GapReach = 3f, GapStep = 3.2f, GapNearHim = 4.5f, RowEvery = 2.4f;
        /// <summary>(v0.245.0) The boughs: every other place <see cref="BoughSpacing"/> m apart, then the others, a beat
        /// apart (v0.247.0: the next set flung only when the last has fallen, with time to step across); how many beats,
        /// and more under half its life.</summary>
        public const float BoughSpacing = 1.8f, BoughBeat = ArenaWaves.Warning + ArenaWaves.BeatAfter;
        public const int BoughBeats = 4, RagingBoughBeats = 5;
        /// <summary>(v0.245.0) How far about it nothing of its own bursts up or comes down.</summary>
        public const float RootClear = 1.6f, BoughClear = 1.8f;
        public const float ShakeWindupTime = 0.8f, ShakeTime = 1.6f;
        public const float SweepWindupTime = 0.85f, SweepTime = 0.5f, SweepReach = 6.6f, SweepDamage = 1f, SweepCooldown = 2.4f;
        public const float SummonWindupTime = 0.7f, SummonTime = 0.4f, SummonCooldown = 6f;
        /// <summary>How many hanged men it keeps called up at once, and the length of their ropes out of the dark.</summary>
        public const int MaxSummoned = 3;
        public const float SummonRope = 4f;
        public const float NooseWindupTime = 0.5f, NooseTime = 0.8f, NooseCooldown = 9f;
        public const float RecoverTime = 0.7f, GroanTime = 1.4f;
        public const float BarkShare = 0.6f, BackShare = 1f, BleedShare = 1.2f, BleedTime = 3f;
        public const float ShakeAt = 0.5f, UprootAt = 0.2f;
        /// <summary>The height of a hanged man's neck over the floor (his feet some 0.9 m off it).</summary>
        public const float HangedHeight = 2.6f;

        public int Facing { get; private set; } = -1;
        public State Current { get; private set; }
        public int Phase { get; private set; } = 1;
        public static Ent Active { get; private set; }
        /// <summary>Torn out of the earth (the last phase): it walks.</summary>
        public bool Uprooted => Phase >= 3;
        public bool Bleeding => bleedLeft > 0f;
        /// <summary>The hanged men it has called up (alive on their ropes or fallen).</summary>
        public IReadOnlyList<HangedMan> Hanged => hanged;
        public int StillHanging { get { int n = 0; foreach (var h in hanged) if (h != null && !h.Fallen) n++; return n; } }
        public Transform RootTemplate { get; private set; }
        public Material CrimsonMaterial { get; private set; }
        public Material InkMaterial { get; private set; }

        /// <summary>The HangedMan prefab it calls up (set by the level kit).</summary>
        public GameObject HangedPrefab;

        public override bool EngagedWithHero => !IsDead && HasTarget
            && Mathf.Abs(target.Position.x - transform.position.x) < (alertLeft > 0f ? AlertRange : SightRange)
            && Mathf.Abs(target.Position.y - transform.position.y) < (alertLeft > 0f ? 12f : 6f);
        /// <summary>Struck from where it did not see the hero: it knows where he is for a while.</summary>
        public bool Alerted => alertLeft > 0f;
        public override int CrimsonWorth => 40;
        /// <summary>(v0.245.0) The wave it let loose last, and where its arms went into the earth for it.</summary>
        public Wave LastWave { get; private set; }
        public float LastBite { get; private set; }
        /// <summary>(v0.245.0) Its arms in the earth or its crown shaken: its bark turns no blow.</summary>
        public bool Open => Current == State.Roots || Current == State.Shake;
        /// <summary>(v0.245.0) The middle of its crown, where its boughs are flung from.</summary>
        public Vector3 Crown => transform.position + new Vector3(Facing * 0.4f, CrownHeight, 0f);
        public const float CrownHeight = 7.2f;

        float stateTime, turnTimer, fall, lastX, moving, phase, bleedLeft, alertLeft;
        float rootsTimer = WaveFirst, sweepTimer, summonTimer = 3f, nooseTimer = 5f;
        int summoned, waveTurn;
        Wave pendingWave;
        readonly ArenaWaves.Schedule waves = new ArenaWaves.Schedule();
        /// <summary>(v0.247.0) What its waves hold the hall with: nothing of its comes against them.</summary>
        public ArenaWaves.Schedule Waves => waves;
        bool pendingGroan, struckThisMove, acted, fightOn;
        int lastStepSign;
        readonly List<HangedMan> hanged = new List<HangedMan>();

        Transform visual;
        BossRig rig = BossRig.Empty;
        CreaturePose posed;
        float legL, legR, kneeL, kneeR;
        // (v0.145: not readonly - a struct: Step ran on a copy and its body never turned round)
        CreatureTurn turn = new CreatureTurn(-1);

        protected override void Awake()
        {
            maxHealth = MaxHealth;
            contactDamage = 0.5f;
            base.Awake();
            GetComponent<CapsuleCollider>().isTrigger = true;
            visual = CreatureParts.Find(transform, "Visual");
            RootTemplate = visual != null ? CreatureParts.Find(visual, "RootSpike") : null;
            if (RootTemplate != null) { RootTemplate.SetParent(visual, true); RootTemplate.gameObject.SetActive(false); }
            if (visual != null)
                foreach (var r in visual.GetComponentsInChildren<Renderer>(true))
                    foreach (var m in r.sharedMaterials)
                    {
                        if (m == null) continue;
                        if (CrimsonMaterial == null && m.name.Contains("Crimson")) CrimsonMaterial = m;
                        if (InkMaterial == null && !m.name.Contains("Crimson") && !m.name.Contains("Eyes")) InkMaterial = m;
                    }
            SetupRig();
            lastX = transform.position.x;
        }

        void SetupRig()
        {
            rig = BossRig.Build(visual, chestTo: "Neck", headOnNeck: true);
            if (Captured != null && Captured.Length > 0 && rig.Model != null)
                captured = new CapturedMoves(rig.Model, Captured, CapturedCues, 0.6f, 0.4f, nameof(State.Recover));
        }

        /// <summary>(v0.222.0, the user: "pokračuj u ostatních") Its captured moves (Meshy text-to-motion, baked by the
        /// level kit from Art/Mocap/meshy/ent): the roots, the sweep, the summoning, the noose and the groan - over its own
        /// pose, mirrored with its front arm the left.</summary>
        public BakedMotion[] Captured;
        CapturedMoves captured;
        /// <summary>The captured move on it now (its name), and how much of it, 0-1.</summary>
        public string CapturedNow => captured?.Now;
        public float CapturedWeight => captured != null ? captured.Weight : 0f;

        static readonly MoveCue[] CapturedCues =
        {
            new MoveCue(nameof(State.RootsWindup), "roots", Beat.Start, Beat.StrikeFrom),
            new MoveCue(nameof(State.Roots), "roots", Beat.StrikeFrom, Beat.MoveTo),
            new MoveCue(nameof(State.SweepWindup), "sweep", Beat.Start, Beat.StrikeFrom),
            new MoveCue(nameof(State.Sweep), "sweep", Beat.StrikeFrom, Beat.StrikeTo),
            new MoveCue(nameof(State.SummonWindup), "summon", Beat.Start, Beat.StrikeFrom),
            new MoveCue(nameof(State.Summon), "summon", Beat.StrikeFrom, Beat.End),
            new MoveCue(nameof(State.NooseWindup), "noose", Beat.Start, Beat.StrikeFrom),
            new MoveCue(nameof(State.Noose), "noose", Beat.StrikeFrom, Beat.End),
            new MoveCue(nameof(State.Groan), "groan", Beat.LeadIn, Beat.End),
            // (v0.245.0) its crown shaken for the boughs: the groan's move
            new MoveCue(nameof(State.ShakeWindup), "groan", Beat.LeadIn, Beat.StrikeFrom),
            new MoveCue(nameof(State.Shake), "groan", Beat.StrikeFrom, Beat.End),
        };

        protected override void OnEnable() { base.OnEnable(); Active = this; CrimsonVeil.CameraSystem.CameraFraming.Join(this); }
        protected override void OnDisable() { base.OnDisable(); if (Active == this) Active = null; CrimsonVeil.CameraSystem.CameraFraming.Leave(this); }

        // (v0.145) the camera draws back near it to show it whole: its crown some 10 m up
        public bool WantsFrame => !IsDead;
        public Vector3 FrameBase => transform.position;
        public float FrameHeight => 10.2f;
        public float FrameRange => 22f;

        // ------------------------------------------------------------------ the fight

        protected override void Tick(float dt)
        {
            if (IsDead) return;
            stateTime += dt;
            // (v0.247.0) the hall rests between its waves: the count to the next runs once the last is over
            waves.Tick(dt);
            if (!waves.Live && Current != State.RootsWindup && Current != State.Roots && Current != State.ShakeWindup && Current != State.Shake) rootsTimer -= dt;
            sweepTimer -= dt; summonTimer -= dt; nooseTimer -= dt; alertLeft -= dt;
            if (bleedLeft > 0f)
            {
                bleedLeft -= dt;
                if (Random.value < dt * 10f) CombatFx.Burst(transform.position + new Vector3(Facing * 0.3f, 1.4f + Random.value * 1.4f, -0.3f), Vector2.down, CombatFx.Crimson, 2, 1.5f);
            }
            CheckPhase();

            var pos = transform.position;
            float dx = HasTarget ? target.Position.x - pos.x : 0f;
            // (v0.245.0, as the other bosses since v0.239.0) once the fight is on it knows the hero anywhere in its hall
            if (EngagedWithHero) fightOn = true;
            bool sees = EngagedWithHero || (fightOn && HasTarget && Mathf.Abs(dx) < ArenaWaves.HallSight && Mathf.Abs(target.Position.y - pos.y) < 12f);
            int want = sees ? (dx >= 0f ? 1 : -1) : Facing;
            if (want != Facing && Current == State.Walk)
            {
                turnTimer += dt;
                if (turnTimer >= TurnTime * (Uprooted ? 0.6f : 1f)) { Facing = want; turnTimer = 0f; }
            }
            else turnTimer = 0f;

            float vx = 0f;
            switch (Current)
            {
                case State.Walk:
                {
                    if (pendingGroan) { pendingGroan = false; Enter(State.Groan); break; }
                    var sit = new EntLogic.Situation
                    {
                        sees = sees, facesHero = sees && want == Facing, distance = Mathf.Abs(dx), heroAbove = HasTarget ? target.Position.y - pos.y : 0f,
                        rootsReady = rootsTimer <= 0f, sweepReady = sweepTimer <= 0f, summonReady = summonTimer <= 0f && StillHanging < MaxSummoned && HangedPrefab != null,
                        // (v0.247.0) no noose on the hero while a wave is in the hall, nor right after it
                        nooseReady = nooseTimer <= 0f && waves.Quiet >= ArenaWaves.AloneAfter,
                        shakeNext = EntLogic.Shaken(EntLogic.WaveFor(Phase, waveTurn)),
                    };
                    // (v0.247.0) while its wave is at the hero it starts nothing else at him: one thing to answer at a time
                    var next = HasTarget && waves.Presses(target.Position.x) ? State.Walk : EntLogic.Choose(sit);
                    if (next != State.Walk) Enter(next);
                    else if (turnTimer <= 0f && sees && Mathf.Abs(dx) > KeepDistance) vx = Facing * (Uprooted ? StrideSpeed : WalkSpeed);
                    break;
                }
                case State.RootsWindup:
                    if (stateTime >= RootsWindupTime) Enter(State.Roots);
                    break;
                case State.Roots:
                    if (!acted && stateTime >= 0.15f)
                    {
                        acted = true;
                        // (v0.245.0) its arms driven into the earth: its roots burst out across the hall
                        CombatFx.Shake(0.45f);
                        CallWave(pendingWave, pos.x + Facing * BiteAhead);
                    }
                    if (stateTime >= RootsTime) Enter(State.Recover);
                    break;
                case State.ShakeWindup:
                    if (stateTime >= ShakeWindupTime) Enter(State.Shake);
                    break;
                case State.Shake:
                    if (!acted && stateTime >= 0.1f)
                    {
                        acted = true;
                        // (v0.245.0) its crown shaken: it flings dead boughs out of it over the whole hall
                        CombatFx.Shake(0.4f);
                        CombatFx.Burst(Crown, Vector2.up, CombatFx.Crimson, 30, 5f);
                        CallWave(pendingWave, pos.x + Facing * 1.2f);
                    }
                    if (stateTime >= ShakeTime) Enter(State.Recover);
                    break;
                case State.SweepWindup:
                    if (stateTime >= SweepWindupTime) Enter(State.Sweep);
                    break;
                case State.Sweep:
                {
                    float t = stateTime / SweepTime;
                    if (t > 0.2f && t < 0.85f && !struckThisMove)
                        struckThisMove = TouchDamage(pos + new Vector3(Facing * SweepReach * 0.6f, 0.8f, 0f), 1.9f, SweepDamage, new Vector2(Facing * 11f, 4f), DamageKind.Crush)
                            || TouchDamage(pos + new Vector3(Facing * SweepReach * 0.3f, 0.8f, 0f), 1.4f, SweepDamage, new Vector2(Facing * 11f, 4f), DamageKind.Crush);
                    if (stateTime >= SweepTime) Enter(State.Recover);
                    break;
                }
                case State.SummonWindup:
                    if (stateTime >= SummonWindupTime) Enter(State.Summon);
                    break;
                case State.Summon:
                    if (!acted && stateTime >= 0.1f) { acted = true; SummonOne(); }
                    if (stateTime >= SummonTime) Enter(State.Recover);
                    break;
                case State.NooseWindup:
                    if (stateTime >= NooseWindupTime) Enter(State.Noose);
                    break;
                case State.Noose:
                    if (!acted) { acted = true; if (HasTarget) DroppedNoose.Drop(target.Position.x, target.Position.y, gameObject, CrimsonMaterial); }
                    if (stateTime >= NooseTime) Enter(State.Recover);
                    break;
                case State.Recover:
                    if (stateTime >= RecoverTime) Enter(State.Walk);
                    break;
                case State.Groan:
                    if (!acted && stateTime >= 0.4f)
                    {
                        acted = true;
                        CombatFx.Shake(0.8f);
                        CombatFx.Burst(pos + Vector3.up * 5.8f, Vector2.up, CombatFx.Ink, 60, 7f);
                        if (Phase == 2) ShakeOffTheHanged();
                        if (Phase >= 3) CombatFx.Burst(pos + Vector3.up * 0.2f, Vector2.up, CombatFx.Ink, 60, 7f);   // (torn out of the earth)
                    }
                    if (stateTime >= GroanTime) Enter(State.Walk);
                    break;
            }

            if (vx != 0f)
            {
                int dir = vx > 0f ? 1 : -1;
                bool floor = !float.IsNaN(GroundBelow(pos + new Vector3(dir * 1.8f, 0.5f, 0f), 1.4f));
                if (floor) pos.x += BodyStep(pos, vx * dt);
            }
            float g = GroundBelow(pos + Vector3.up * 0.8f, 3f);
            if (!float.IsNaN(g) && pos.y - g < 0.15f) { pos.y = Mathf.MoveTowards(pos.y, g, 8f * dt); fall = 0f; }
            else { fall -= 25f * dt; pos.y += fall * dt; }
            transform.position = pos;

            Animate(dt);
            TouchDamage(pos + Vector3.up * 1.5f, 1.15f, contactDamage, new Vector2(Mathf.Sign(dx == 0f ? Facing : dx) * 7f, 3f));
        }

        void Enter(State s)
        {
            if (s == State.RootsWindup || s == State.ShakeWindup)
            {
                // (v0.245.0) its wave, by turns
                rootsTimer = EntLogic.WaveEvery(Phase);
                pendingWave = EntLogic.WaveFor(Phase, waveTurn++);
            }
            if (s == State.ShakeWindup) GameSound.Play(Cue.TreeGroan, 0.75f);
            if (s == State.SweepWindup) sweepTimer = SweepCooldown;
            if (s == State.SummonWindup) summonTimer = SummonCooldown;
            if (s == State.NooseWindup) nooseTimer = NooseCooldown;
            if (s == State.Groan) GameSound.Play(Cue.TreeGroan);
            if (s == State.Sweep) GameSound.Play(Cue.BoughSweep);
            if (s == State.RootsWindup) GameSound.Play(Cue.TreeGroan, 0.45f);
            Current = s;
            stateTime = 0f;
            struckThisMove = false;
            acted = false;
            var p = transform.position;
            switch (s)
            {
                case State.RootsWindup: CombatFx.Telegraph(p + new Vector3(0f, 5.1f, 0f)); break;
                case State.SweepWindup: CombatFx.Telegraph(p + new Vector3(-Facing * 2.1f, 3.5f, 0f)); break;
                case State.SummonWindup: CombatFx.Telegraph(p + new Vector3(Facing * 1f, 6.4f, 0f)); break;
                case State.NooseWindup: CombatFx.Telegraph(p + new Vector3(Facing * 1.9f, 6f, 0f)); break;
                case State.ShakeWindup: CombatFx.Telegraph(p + new Vector3(0f, 7.2f, 0f)); break;
            }
        }

        /// <summary>
        /// (v0.245.0) Whether its own wave spares the place at <paramref name="x"/> (<paramref name="half"/> m wide each
        /// way): nothing of it bursts up under it or comes down on it - <paramref name="clear"/> m about it. Asked as each
        /// cell comes, so wherever it has walked meanwhile.
        /// </summary>
        public bool Spares(float x, float clear, float half) => Mathf.Abs(x - transform.position.x) < clear + half;

        /// <summary>
        /// (v0.245.0, the user: "ty mechaniky musí vynucovat pohyb po aréně"; the Backlog: "Ent: kořeny jako běžící vlna a
        /// hřeben místo jednotlivých bodců; z koruny padají větve") Its wave <paramref name="w"/>, its roots from where its
        /// arms went into the earth (<paramref name="bite"/>): a great root there, then low roots running out to both walls
        /// (and back), or tall ones in a comb with a gap; or boughs from above, by beats.
        /// </summary>
        void CallWave(Wave w, float bite)
        {
            var pos = transform.position;
            ArenaWaves.Hall(pos, out float left, out float right);
            float floor = pos.y;
            LastBite = bite = Mathf.Clamp(bite, left, right);
            LastWave = w;
            bool roots = !EntLogic.Shaken(w);
            if (roots) RootSpike.Raise(bite, floor, RootTemplate, gameObject, RootDamage);
            int rows = Phase >= 2 ? 2 : 1, beats = Phase >= 2 ? RagingBoughBeats : BoughBeats;
            switch (w)
            {
                case Wave.Run: RootRun(bite, left, right, floor, 0f, false); break;
                case Wave.RunAndBack: RootRun(bite, left, right, floor, 0f, true); break;
                case Wave.Comb: RootComb(bite, left, right, floor, 0f, rows); break;
                // (v0.247.0) the second sets off once the first is out of the hall - never its roots under its boughs
                case Wave.CombThenRun: RootRun(bite, left, right, floor, RootComb(bite, left, right, floor, 0f, rows) + ArenaWaves.Breather, false); break;
                case Wave.Boughs: Boughs(left, right, floor, 0f, beats); break;
                case Wave.BoughsThenRun: RootRun(bite, left, right, floor, Boughs(left, right, floor, 0f, beats) + ArenaWaves.Breather, false); break;
            }
        }

        /// <summary>Low roots bursting in a wave from <paramref name="bite"/> out to both walls (and, with
        /// <paramref name="back"/>, from the walls in again). Gives when the last of them has sunk, s from now (as the
        /// others here).</summary>
        float RootRun(float bite, float left, float right, float floor, float delay, bool back)
        {
            float Cells(List<ArenaWaves.Cell> cells, int row)
            {
                cells.RemoveAll(c => Mathf.Abs(c.x - bite) < RootSpike.HalfWidth + 0.1f || Spares(c.x, RootClear, RootSurge.LowHalf));   // (the great root; not up through its own feet)
                foreach (var c in cells)
                    RootSurge.Burst(c.x, ArenaWaves.FloorAt(c.x, floor + 1f, floor), c.delay, false, row, gameObject, CrimsonMaterial);
                return waves.Add(cells, RootSurge.LowHalf, RootSurge.WarningFor(false), RootSurge.Lasts(false));
            }
            float end = Cells(ArenaWaves.Run(left, right, bite, RunSpacing, RunSpeed, delay), 0);
            if (back) end = Mathf.Max(end, Cells(ArenaWaves.Echo(left, right, bite, RunSpacing, RunSpeed, EchoPause, delay), 1));
            return end;
        }

        /// <summary><paramref name="rows"/> combs of tall roots, each with its gap (<see cref="EntLogic.CombGaps"/>).</summary>
        float RootComb(float bite, float left, float right, float floor, float delay, int rows)
        {
            if (!HasTarget) return delay;
            var gaps = EntLogic.CombGaps(rows, target.Position.x, left, right, transform.position.x);
            float end = delay;
            for (int row = 0; row < gaps.Length; row++)
            {
                var cells = ArenaWaves.Comb(left, right, CombSpacing, gaps[row], GapHalf, delay + row * RowEvery);
                cells.RemoveAll(c => Mathf.Abs(c.x - bite) < RootSpike.HalfWidth + 0.1f || Spares(c.x, RootClear, RootSurge.HighHalf));
                foreach (var c in cells)
                    RootSurge.Burst(c.x, ArenaWaves.FloorAt(c.x, floor + 1f, floor), c.delay, true, row, gameObject, CrimsonMaterial);
                end = Mathf.Max(end, waves.Add(cells, RootSurge.HighHalf, RootSurge.WarningFor(true), RootSurge.Lasts(true)));
            }
            return end;
        }

        /// <summary>Dead boughs flung out of its crown, coming down every other place and then the others,
        /// <paramref name="beats"/> beats.</summary>
        float Boughs(float left, float right, float floor, float delay, int beats)
        {
            var cells = ArenaWaves.Alternate(left, right, BoughSpacing, BoughBeat, beats, delay);
            cells.RemoveAll(c => Spares(c.x, BoughClear, FallingBough.HalfWidth));   // (not down on its own crown)
            foreach (var c in cells)
            {
                float y = ArenaWaves.FloorAt(c.x, floor + 1f, floor);
                float top = Mathf.Min(ArenaWaves.CeilingAt(c.x, y + 1f, y + FallingBough.Highest), y + FallingBough.Highest) - 0.5f;
                FallingBough.Drop(c.x, top, y, c.delay, Mathf.RoundToInt((c.delay - delay) / BoughBeat), gameObject, CrimsonMaterial);
            }
            return waves.Add(cells, FallingBough.HalfWidth, ArenaWaves.Warning, FallingBough.Lasts);
        }

        /// <summary>A hanged man let down on his rope out of the dark above, beside the hero (by turns ahead of him,
        /// behind him, over him), his neck at a man's height over the ent's floor.</summary>
        void SummonOne()
        {
            if (HangedPrefab == null || !HasTarget) return;
            hanged.RemoveAll(h => h == null);
            float[] beside = { 2.2f, -2.2f, 0.8f };
            float x = target.Position.x + beside[summoned % beside.Length] * Facing;
            summoned++;
            float floor = transform.position.y;
            var anchor = new GameObject("Summoned rope " + summoned).transform;
            anchor.position = new Vector3(x, floor + HangedHeight + SummonRope, 0f);
            var go = Instantiate(HangedPrefab, anchor.position + Vector3.down * (SummonRope + 1.7f), Quaternion.identity);
            go.name = "Hanged " + summoned;
            var man = go.GetComponent<HangedMan>();
            if (man == null) { Destroy(go); Destroy(anchor.gameObject); return; }
            man.Hang(anchor, SummonRope, floor);
            hanged.Add(man);
            CombatFx.Burst(anchor.position, Vector2.down, CombatFx.Ink, 24, 3f);
            GameSound.Play(Cue.RopeSwoosh, 0.9f);
        }

        void ShakeOffTheHanged()
        {
            foreach (var h in hanged) if (h != null) h.CutDown();
        }

        bool FromFront(in DamageInfo info)
        {
            float attackerX = info.source != null ? info.source.transform.position.x : info.point.x;
            return ShieldMonkLogic.FromFront(Facing, transform.position.x, attackerX);
        }

        protected override float DamageMultiplier(in DamageInfo info) => EntLogic.Share(FromFront(info), Bleeding, Open);

        protected override void OnHurt(in DamageInfo info)
        {
            // struck from beyond its sight (an arrow, a thrown blade): it knows where he is now
            if (HasTarget && Mathf.Abs(target.Position.x - transform.position.x) >= SightRange * 0.6f) alertLeft = AlertTime;
            if (CheckPhase()) return;
            // cut, it bleeds - and the open wound takes more for a while
            bleedLeft = BleedTime;
            CombatFx.Burst(info.point, Vector2.down, CombatFx.Crimson, 18, 3f);
            GameSound.Play(Cue.BarkSplit, 0.8f);
        }

        /// <summary>A shield's block does not stagger a tree.</summary>
        public override void Stagger() { }

        bool CheckPhase()
        {
            int ph = EntLogic.PhaseAt(Health.Fraction);
            if (ph <= Phase || IsDead) return false;
            Phase = ph;
            if (Current == State.Walk || Current == State.Recover) Enter(State.Groan);
            else pendingGroan = true;
            return true;
        }

        protected override void OnDeath()
        {
            // (v0.245.0) felled, its waves die with it: nothing it let loose strikes after it
            RootSurge.Calm(gameObject);
            FallingBough.Calm(gameObject);
            waves.Clear();
            RootSpike.Calm(gameObject);
            base.OnDeath();
            ShakeOffTheHanged();
        }

        // ------------------------------------------------------------------ the body

        float Progress()
        {
            switch (Current)
            {
                case State.RootsWindup: return Mathf.Clamp01(stateTime / RootsWindupTime);
                case State.Roots: return Mathf.Clamp01(stateTime / RootsTime);
                case State.SweepWindup: return Mathf.Clamp01(stateTime / SweepWindupTime);
                case State.Sweep: return Mathf.Clamp01(stateTime / SweepTime);
                case State.SummonWindup: return Mathf.Clamp01(stateTime / SummonWindupTime);
                case State.Summon: return Mathf.Clamp01(stateTime / SummonTime);
                case State.NooseWindup: return Mathf.Clamp01(stateTime / NooseWindupTime);
                case State.Noose: return Mathf.Clamp01(stateTime / NooseTime);
                case State.Recover: return Mathf.Clamp01(stateTime / RecoverTime);
                case State.Groan: return Mathf.Clamp01(stateTime / GroanTime);
                case State.ShakeWindup: return Mathf.Clamp01(stateTime / ShakeWindupTime);
                case State.Shake: return Mathf.Clamp01(stateTime / ShakeTime);
                default: return 0f;
            }
        }

        void Animate(float dt)
        {
            float x = transform.position.x, moved = Mathf.Abs(x - lastX);
            lastX = x;
            moving = Mathf.Lerp(moving, dt > 0f ? Mathf.Clamp01(moved / dt / WalkSpeed) : 0f, 1f - Mathf.Exp(-6f * dt));
            if (moving > 0.3f && Random.value < dt * 3f)      // (its roots dragging through the earth)
                CombatFx.Burst(transform.position + new Vector3(-Facing * 1.2f, 0.1f, Random.Range(-0.6f, 0.6f)), Vector2.up, CombatFx.Ink, 4, 2f);
            phase = Mathf.Repeat(phase + moved / EntPose.Stride, 1f);
            int stepSign = Mathf.Sin(phase * Mathf.PI * 2f) >= 0f ? 1 : -1;
            if (stepSign != lastStepSign && moving > 0.4f) { GameSound.Play(Cue.BossStep, 1f); CombatFx.Shake(0.05f); }
            lastStepSign = stepSign;
            var pose = EntPose.Body(Current, Progress(), moving, phase, Time.time, Uprooted, out float thighL, out float thighR, out float knL, out float knR);
            bool snap = Current == State.Sweep || Current == State.Roots;
            float k = 1f - Mathf.Exp(-(snap ? 22f : 8f) * dt);
            posed.spine = Mathf.Lerp(posed.spine, pose.spine, k); posed.chest = Mathf.Lerp(posed.chest, pose.chest, k);
            posed.head = Mathf.Lerp(posed.head, pose.head, k);
            posed.armL = Mathf.Lerp(posed.armL, pose.armL, k); posed.elbowL = Mathf.Lerp(posed.elbowL, pose.elbowL, k);
            posed.armR = Mathf.Lerp(posed.armR, pose.armR, k); posed.elbowR = Mathf.Lerp(posed.elbowR, pose.elbowR, k);
            posed.lift = Mathf.Lerp(posed.lift, pose.lift, k); posed.lunge = Mathf.Lerp(posed.lunge, pose.lunge, k);
            legL = Mathf.Lerp(legL, thighL, k); legR = Mathf.Lerp(legR, thighR, k);
            kneeL = Mathf.Lerp(kneeL, knL, k); kneeR = Mathf.Lerp(kneeR, knR, k);
            if (visual != null)
            {
                visual.localRotation = turn.Step(Facing, dt, 0.8f);
                visual.localPosition = new Vector3(posed.lunge * Facing, posed.lift, 0f);
            }
            float side = visual != null ? visual.TransformDirection(Vector3.right).x : Facing;
            var fArm = side >= 0f ? rig.ArmR : rig.ArmL; var fElbow = side >= 0f ? rig.ElbowR : rig.ElbowL;
            var bArm = side >= 0f ? rig.ArmL : rig.ArmR; var bElbow = side >= 0f ? rig.ElbowL : rig.ElbowR;
            captured?.Restore();   // (v0.222.0)
            rig.Spine?.Set(posed.spine); rig.Chest?.Set(posed.chest); rig.Head?.Set(posed.head);
            fArm?.Set(posed.armL); fElbow?.Set(posed.elbowL);
            bArm?.Set(posed.armR); bElbow?.Set(posed.elbowR);
            rig.ThighL?.Set(legL); rig.ThighR?.Set(legR); rig.KneeL?.Set(-kneeL); rig.KneeR?.Set(-kneeR);
            captured?.Play(Current.ToString(), Progress(), side < 0f, dt);   // (v0.222.0) its captured moves
        }
    }

    /// <summary>The Ent's rules, engine independent.</summary>
    public static class EntLogic
    {
        public struct Situation
        {
            public bool sees, facesHero, rootsReady, sweepReady, summonReady, nooseReady;
            /// <summary>(v0.245.0) Its next wave is the boughs: its crown is shaken, not its arms driven into the earth.</summary>
            public bool shakeNext;
            public float distance, heroAbove;
        }

        /// <summary>
        /// What it starts: a hero within the bough's reach before it is swept (when the sweep is ready); further off it
        /// calls up a hanged man (while fewer than three are up), else its wave (its roots, or its crown shaken for the
        /// boughs), else the noose; seen at all, its wave reaches him even behind it. Else nothing.
        /// </summary>
        public static Ent.State Choose(Situation s)
        {
            if (!s.sees) return Ent.State.Walk;
            if (s.facesHero && s.sweepReady && s.distance < Ent.SweepReach && s.heroAbove < 2f) return Ent.State.SweepWindup;
            if (s.facesHero && s.summonReady && s.distance >= 4f) return Ent.State.SummonWindup;
            if (s.rootsReady && s.distance >= 2f) return s.shakeNext ? Ent.State.ShakeWindup : Ent.State.RootsWindup;
            if (s.facesHero && s.nooseReady && s.distance >= 2f && s.distance < 10f) return Ent.State.NooseWindup;
            return Ent.State.Walk;
        }

        /// <summary>Its bark turns much of a blow from the front; behind it whole; a bleeding wound more. (v0.245.0) Its arms
        /// in the earth or its crown shaken (<paramref name="open"/>), the front takes a blow whole too.</summary>
        public static float Share(bool fromFront, bool bleeding, bool open = false)
            => bleeding ? Ent.BleedShare : (fromFront && !open ? Ent.BarkShare : Ent.BackShare);

        /// <summary>(v0.245.0) How long between its waves in each phase - (v0.247.0) counted once its last wave is out of
        /// the hall (<see cref="ArenaWaves.Rest"/>).</summary>
        public static float WaveEvery(int phase) => ArenaWaves.Rest(phase);

        /// <summary>(v0.245.0) What its <paramref name="turn"/>-th wave is: the running roots, the comb and the boughs by
        /// turns; under half its life the running roots come back from the walls (and the combs and the boughs are more);
        /// under a fifth always two, one after the other.</summary>
        public static Ent.Wave WaveFor(int phase, int turn)
        {
            if (phase >= 3) return (turn & 1) == 0 ? Ent.Wave.CombThenRun : Ent.Wave.BoughsThenRun;
            int k = ((turn % 3) + 3) % 3;
            if (phase >= 2) return k == 0 ? Ent.Wave.RunAndBack : k == 1 ? Ent.Wave.Comb : Ent.Wave.Boughs;
            return k == 0 ? Ent.Wave.Run : k == 1 ? Ent.Wave.Comb : Ent.Wave.Boughs;
        }

        /// <summary>(v0.245.0) Whether a wave is let loose by its shaken crown (the boughs) rather than its roots.</summary>
        public static bool Shaken(Ent.Wave w) => w == Ent.Wave.Boughs || w == Ent.Wave.BoughsThenRun;

        /// <summary>(v0.245.0) Where each of its <paramref name="rows"/> combs leaves its gap (<see cref="ArenaWaves.Gaps"/>):
        /// away from the hero, each next a step on toward it, never into its reach.</summary>
        public static float[] CombGaps(int rows, float heroX, float left, float right, float bossX)
            => ArenaWaves.Gaps(rows, heroX, left, right, bossX, Ent.GapHalf, Ent.GapReach, Ent.GapStep, Ent.GapNearHim);

        public static int PhaseAt(float life) => life <= Ent.UprootAt ? 3 : life <= Ent.ShakeAt ? 2 : 1;
    }

    /// <summary>Its body's poses (armL the bough arm on the camera's side).</summary>
    public static class EntPose
    {
        public const float Stride = 3.5f;

        static float Ease(float t) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
        static float Snap(float t) { t = Mathf.Clamp01(t); return 1f - (1f - t) * (1f - t) * (1f - t); }

        public static CreaturePose Body(Ent.State s, float t, float moving, float phase, float time, bool uprooted,
                                        out float thighL, out float thighR, out float kneeL, out float kneeR)
        {
            float step = Mathf.Sin(phase * Mathf.PI * 2f);
            float sway = Mathf.Sin(time * 0.6f);
            moving = Mathf.Clamp01(moving);
            var p = new CreaturePose
            {
                // a tree's slow sway, its arms hanging with their claws open
                spine = 2f + sway * 2f, chest = sway * 1.5f, head = sway * 3f,
                armL = 10f + Mathf.Sin(time * 0.8f) * 4f, elbowL = 15f, armR = 8f + Mathf.Sin(time * 0.7f + 1f) * 4f, elbowR = 12f,
            };
            float stride = uprooted ? 1f : 0.6f;
            thighL = 18f * stride * step * moving; thighR = -18f * stride * step * moving;
            kneeL = 20f * stride * Mathf.Max(0f, -step) * moving; kneeR = 20f * stride * Mathf.Max(0f, step) * moving;
            p.spine += 3f * Mathf.Abs(step) * moving; p.lift = 0.06f * Mathf.Abs(step) * moving;   // (its whole bulk heaved at each step)
            switch (s)
            {
                case Ent.State.RootsWindup:
                {
                    float w = Ease(t);
                    p.spine = Mathf.Lerp(p.spine, -10f, w); p.head = Mathf.Lerp(p.head, -10f, w);
                    p.armL = Mathf.Lerp(p.armL, 140f, w); p.elbowL = 30f; p.armR = Mathf.Lerp(p.armR, 130f, w); p.elbowR = 30f;
                    break;
                }
                case Ent.State.Roots:
                {
                    // both arms driven down into the earth
                    float b = Snap(t / 0.4f);
                    p.spine = Mathf.Lerp(-10f, 28f, b); p.chest = Mathf.Lerp(0f, 12f, b);
                    p.armL = Mathf.Lerp(140f, 40f, b); p.elbowL = 10f; p.armR = Mathf.Lerp(130f, 36f, b); p.elbowR = 10f;
                    p.lift = -0.15f * b;
                    break;
                }
                case Ent.State.SweepWindup:
                {
                    float w = Ease(t * 1.2f);
                    p.spine = Mathf.Lerp(p.spine, -8f, w); p.chest = Mathf.Lerp(p.chest, -10f, w);
                    p.armL = Mathf.Lerp(p.armL, -70f, w); p.elbowL = Mathf.Lerp(15f, 30f, w);
                    break;
                }
                case Ent.State.Sweep:
                {
                    float b = Snap(t / 0.8f);
                    p.spine = Mathf.Lerp(-8f, 20f, b); p.chest = Mathf.Lerp(-10f, 10f, b);
                    p.armL = Mathf.Lerp(-70f, 100f, b); p.elbowL = Mathf.Lerp(30f, 4f, b);
                    p.lunge = 0.25f * b;
                    break;
                }
                case Ent.State.SummonWindup:
                {
                    // reaching up into its crown for a hanged man
                    float w = Ease(t * 1.3f);
                    p.spine = Mathf.Lerp(p.spine, -12f, w); p.head = Mathf.Lerp(p.head, -15f, w);
                    p.armL = Mathf.Lerp(p.armL, 170f, w); p.elbowL = Mathf.Lerp(15f, 60f, w);
                    break;
                }
                case Ent.State.Summon:
                {
                    float b = Snap(t);
                    p.spine = Mathf.Lerp(-12f, 18f, b); p.armL = Mathf.Lerp(170f, 70f, b); p.elbowL = Mathf.Lerp(60f, 5f, b);
                    p.lunge = 0.2f * b;
                    break;
                }
                case Ent.State.NooseWindup:
                case Ent.State.Noose:
                {
                    // a bough held out over the hero, letting the noose down
                    float w = Ease(s == Ent.State.NooseWindup ? t * 1.5f : 1f);
                    p.armL = Mathf.Lerp(p.armL, 120f, w); p.elbowL = Mathf.Lerp(15f, -20f, w);
                    p.spine = Mathf.Lerp(p.spine, 6f, w);
                    break;
                }
                case Ent.State.Recover:
                {
                    float w = Ease(1f - t);
                    p.spine += 10f * w;
                    break;
                }
                case Ent.State.Groan:
                case Ent.State.ShakeWindup:
                case Ent.State.Shake:
                {
                    // its crown thrown back, shaking, the boughs flung wide (v0.245.0: and to shake the dead boughs down)
                    float w = Ease(s == Ent.State.Shake ? 1f : t * 2f), shake = Mathf.Sin(time * 30f) * (s == Ent.State.Shake ? 6f : 4f) * w;
                    p.spine = Mathf.Lerp(p.spine, -14f, w) + shake; p.chest = Mathf.Lerp(p.chest, -10f, w) + shake; p.head = Mathf.Lerp(p.head, -18f, w);
                    p.armL = Mathf.Lerp(p.armL, 110f, w); p.elbowL = 5f; p.armR = Mathf.Lerp(p.armR, 100f, w); p.elbowR = 5f;
                    break;
                }
            }
            return p;
        }
    }
}

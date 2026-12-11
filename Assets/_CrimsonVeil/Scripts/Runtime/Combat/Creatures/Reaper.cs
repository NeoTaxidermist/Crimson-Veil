using System.Collections.Generic;
using UnityEngine;

namespace CrimsonVeil.Combat
{
    /// <summary>
    /// The Reaper, the sixth boss (v0.148, the user: "co třeba reaper s kosou?" ... "Ano"): Death with his scythe, floating,
    /// a fight of death and time - the hourglass on his hip.
    /// <para><b>Attacks</b> (each with a wind-up and the crimson telegraph):</para>
    /// <list type="bullet">
    /// <item><b>Reap</b> (<see cref="State.ReapWindup"/>): the scythe swung low through at its full reach - jump it. The
    /// shield holds it, but the blade hooks round it and drags the hero a step in.</item>
    /// <item><b>Hook</b> (<see cref="State.HookWindup"/>, from afar): he reaches out and hooks the hero with the blade's
    /// point, pulling him in (<see cref="ReaperHook"/>). A blow on the hook knocks it off - and leaves him open.</item>
    /// <item><b>The hourglass</b> (<see cref="State.GlassWindup"/>): he turns it and for <see cref="SlowTime"/> s time
    /// runs slow for the hero (<see cref="ReaperTime"/>). An arrow while he turns it stops it and stuns him.</item>
    /// <item><b>Through the dark</b> (<see cref="State.Fade"/>): he fades - his eyes glow first where he will come - and
    /// floats out on the hero's other side, the scythe already swinging.</item>
    /// <item><b>Souls</b> (<see cref="State.SoulsWindup"/>): wraiths rise from the floor by the hero; each one he
    /// slays gives him back a breath of life (<see cref="SoulHeal"/>).</item>
    /// </list>
    /// <para><b>Defence</b>: he is not of flesh - blows pass through him while he floats (<see cref="Solid"/>); he is
    /// solid only in his own attacks and just after them. The skull in the cowl takes more (<see cref="HeadShare"/>).</para>
    /// <para><b>Phases</b>: under half the hourglass cracks - crimson sand trails him, he is quicker
    /// (<see cref="Tempo"/>) and throws the scythe to come back to him (<see cref="ThrownScythe"/>); under a fifth he
    /// turns the great hourglass: <see cref="Countdown"/> s, and if he still stands when it runs out, the last reap
    /// takes <see cref="FinalDamage"/> of the hero's life, wherever he is.</para>
    /// <para><b>His waves</b> (v0.248.0, the Backlog: "z podlahy vyrážejí kostlivé ruce a chytí stojícího hrdinu (vyprostit
    /// kotoulem); ze stropu padá v pruzích písek z prasklých hodin (zpomalí); padají náhrobky"), by turns
    /// (<see cref="ReaperLogic.WaveFor"/>), under the fair play every boss's waves keep (<see cref="ArenaWaves"/>): the
    /// butt of his scythe on the floor (<see cref="State.CallWindup"/>) and dead men's hands burst up in a wave running
    /// out from him to both walls (<see cref="GraspingHand"/>: jump them - whoever stands they hold, till a dash or a
    /// slide tears him free), or gravestones fall in a row with a gap (<see cref="Tombstone"/>: run to it); the cracked
    /// hourglass shaken (<see cref="State.SandWindup"/> - an arrow stops it as it stops its turning) and its sand pours
    /// down in strips that take turns (<see cref="SandFall"/>: whoever stands in it is slowed). Under half the hands
    /// come back from the walls, the stones fall in two rows and the sand in more beats; under a fifth two of them, one
    /// after the other. He is solid while he calls.</para>
    /// </summary>
    [RequireComponent(typeof(CapsuleCollider))]
    public sealed class Reaper : CreatureBase, IBoss
    {
        public string BossName => Phase >= 3 && !IsDead ? "Smrtka " + ReaperLogic.Clock(countdown) : "Smrtka";
        public float[] PhaseMarks => Marks;
        static readonly float[] Marks = { ShatterAt, LastAt };
        public enum State { Float, ReapWindup, Reap, HookWindup, Hook, GlassWindup, Fade, SoulsWindup, ThrowWindup, Throw, Stunned, Recover, Toll, FinalWindup, Final,
                            CallWindup, Call, SandWindup, Sand }
        /// <summary>(v0.248.0) His waves: the hands running out from him (and back from the walls), the stones in their
        /// rows, the sand in its strips; under a fifth of his life two, one after the other.</summary>
        public enum Wave { Hands, HandsAndBack, Stones, Sand, SandThenStones, HandsThenStones }

        // ---- the numbers of the fight, in one place
        public const float MaxHealth = 36f;
        public const float SightRange = 16f, FloatSpeed = 1.7f, TurnTime = 0.35f, Hover = 0.3f;
        public const float ReapWindupTime = 0.75f, ReapTime = 0.35f, ReapReach = 3.6f, ReapDamage = 1f, ReapPull = 6f;
        public const float HookWindupTime = 0.55f, HookTime = 1.1f, HookMin = 4.5f, HookRange = 9.5f, HookCooldown = 5f;
        public const float GlassWindupTime = 0.8f, GlassCooldown = 11f, SlowTime = 3f, SlowPace = 0.5f;
        public const float FadeTime = 0.75f, FadeCooldown = 7f, FadeAt = 7f, EmergeOff = 2.4f;
        public const float SoulsWindupTime = 0.9f, SoulsCooldown = 16f, SoulHeal = 0.25f;
        public const int SoulCount = 2;
        public const float ThrowWindupTime = 0.5f, ThrowCooldown = 6f;
        public const float RecoverTime = 0.8f, StunTime = 1.6f, TollTime = 1.4f;
        public const float HeadShare = 1.5f, ShatterAt = 0.5f, LastAt = 0.2f, ShatterTempo = 1.3f;
        public const float Countdown = 30f, FinalWindupTime = 1.4f, FinalTime = 0.4f, FinalDamage = 3f;
        /// <summary>(v0.248.0) His waves: the first soon after the fight is on; the butt of his scythe on the floor (the
        /// hands, the stones) and the cracked hourglass shaken (the sand), each with its wind-up.</summary>
        public const float WaveFirst = 2.5f, CallWindupTime = 0.7f, CallTime = 1.2f, SandWindupTime = 0.8f, SandTime = 1.2f;
        /// <summary>(v0.248.0) The hands: one every <see cref="HandSpacing"/> m at <see cref="HandSpeed"/> m/s (quicker
        /// than the hero runs), coming back <see cref="HandEcho"/> s after they reached the walls.</summary>
        public const float HandSpacing = 0.9f, HandSpeed = 10f, HandEcho = 1.4f;
        /// <summary>(v0.248.0) The stones: one every <see cref="StoneSpacing"/> m but for the gap, the next row's gap a
        /// step on toward him, never into his reach; a row shows once the one before has fallen, with time to run to
        /// its gap (<see cref="RowEvery"/>). None on himself (<see cref="StoneClear"/>).</summary>
        public const float StoneSpacing = 1.1f, GapHalf = 1.5f, GapReach = 3f, GapStep = 3.2f, GapNearHim = 4.5f, RowEvery = 2.0f, StoneClear = 1.3f;
        /// <summary>(v0.248.0) The sand: strips <see cref="SandSpacing"/> m wide, every other one and then the others, a
        /// beat apart - the next set trickles only once the last has poured, with time to step across; how many beats,
        /// more with the hourglass cracked, fewer as the first of two.</summary>
        public const float SandSpacing = 3.2f, SandBeat = SandFall.Pour + ArenaWaves.Breather;
        public const int SandBeats = 4, CrackedSandBeats = 5, LastSandBeats = 3;

        public int Facing { get; private set; } = -1;
        public State Current { get; private set; }
        /// <summary>1 whole; 2 under half (the hourglass cracked); 3 under a fifth (the great hourglass runs).</summary>
        public int Phase { get; private set; } = 1;
        public static Reaper Active { get; private set; }
        /// <summary>Blows land on him now (his own attacks and just after them); else they pass through.</summary>
        public bool Solid => ReaperLogic.SolidIn(Current);
        public float Tempo => Phase >= 2 ? ShatterTempo : 1f;
        /// <summary>Seconds left of the great hourglass (the last phase).</summary>
        public float CountdownLeft => countdown;
        public IReadOnlyList<Enemy> Souls => souls;
        public Material CrimsonMaterial { get; private set; }
        /// <summary>(v0.249.0) The hands and gravestones of his waves from TRELLIS, hidden in his model (ArtSource/ai_hazards.py:
        /// GraveHand1..3, Gravestone1..5); none without it - the shapes from code then (<see cref="ReaperShapes"/>).</summary>
        public ExecutionerShapes.Model[] HandModels { get; private set; } = new ExecutionerShapes.Model[0];
        public ExecutionerShapes.Model[] StoneModels { get; private set; } = new ExecutionerShapes.Model[0];

        /// <summary>The wraith he calls up as a soul (set by the level kit).</summary>
        public GameObject SoulPrefab;
        /// <summary>(v0.217.0) His reap as a captured move (Meshy text-to-motion, baked by the level kit); without it the
        /// reap is posed by hand as before.</summary>
        public BakedMotion ReapMotion;
        /// <summary>Whether the captured reap is played (tests and clips compare it off).</summary>
        public static bool UsesCapturedReap = true;

        // (v0.217.0) where in the captured reap each part of his falls, s: the clip winds back over his right shoulder
        // from about 0.3 s, swings through low before him 1.33-1.75 s (as long as his reap), and comes back to rest by 3 s
        public const float ClipWindFrom = 0.3f, ClipStrikeAt = 1.33f, ClipStrikeEnd = 1.75f, ClipEnd = 2.97f, ClipBlendIn = 0.15f, ClipBlendOut = 0.3f;
        /// <summary>(v0.217.1, the user: "doladit: nápřah víc přes rameno dozadu a menší otáčení trupu") How much of the
        /// captured trunk's turn and of the arms' reach into the scene's depth he takes: swung round him in full the
        /// scythe went behind his body two frames of the reap.</summary>
        public const float ReapTwist = 0.45f, ReapSpread = 0.35f;
        /// <summary>(v0.217.1) How far back (against his facing) the snath leans in the wind-up, over the shoulder.</summary>
        public const float WindupLeanBack = 1.2f;
        MotionPose reapPose;
        bool reaping;
        /// <summary>(v0.217.0) The scythe's snath as measured from its mesh (kept in the prefab): in the captured reap it is
        /// held in his fist by it, its blade led as one cuts (<see cref="HeldBlade"/>).</summary>
        [SerializeField] HeldProp.Handle scytheHandle;
        HeldBlade blade;
        /// <summary>The scythe's blade, as it now points (from the snath out).</summary>
        public Vector3 ScytheEdgeNow => blade != null ? blade.EdgeNow : Vector3.zero;
        /// <summary>Where the scythe's head travels, m/s.</summary>
        public Vector3 ScytheHeadVelocity => blade != null ? blade.HeadVelocity : Vector3.zero;
        /// <summary>How much of the captured reap is on his body now, 0-1.</summary>
        public float ReapMotionWeight { get; private set; }
        /// <summary>Where in the captured reap he is now, s.</summary>
        public float ReapMotionTime { get; private set; }

        public override bool EngagedWithHero => !IsDead && HasTarget
            && Mathf.Abs(target.Position.x - transform.position.x) < SightRange && Mathf.Abs(target.Position.y - transform.position.y) < 6f;
        public override int CrimsonWorth => 36;
        protected override float HitReel => 0.1f;
        /// <summary>(v0.248.0) The wave he let loose last.</summary>
        public Wave LastWave { get; private set; }
        /// <summary>(v0.248.0) Calling a wave: the butt of his scythe on the floor, or the hourglass shaken.</summary>
        public bool Calling => Current == State.CallWindup || Current == State.Call || Current == State.SandWindup || Current == State.Sand;

        float waveTimer = WaveFirst, stonesIn = -1f;
        int waveTurn, stoneRows;
        Wave pendingWave;
        bool fightOn;
        readonly ArenaWaves.Schedule waves = new ArenaWaves.Schedule();
        /// <summary>(v0.248.0) What his waves hold the hall with: nothing of his comes against them.</summary>
        public ArenaWaves.Schedule Waves => waves;

        float stateTime, fall, lastX, bob, countdown = Countdown;
        float hookTimer = 2f, glassTimer = 6f, fadeTimer = 4f, soulsTimer = 8f, throwTimer = 3f;
        bool struck, acted, pendingToll, quickReap;
        int lastThrow;
        readonly List<Enemy> souls = new List<Enemy>();
        ReaperHook hook;
        ThrownScythe thrown;

        Transform visual, scythe;
        Vector3 scytheAxis, bladeAxis = Vector3.back;
        BossRig rig = BossRig.Empty;
        CreaturePose posed;
        CreatureTurn turn = new CreatureTurn(-1);
        Renderer[] bodyRenderers;

        protected override void Awake()
        {
            maxHealth = MaxHealth;
            contactDamage = 0.5f;
            base.Awake();
            GetComponent<CapsuleCollider>().isTrigger = true;
            visual = CreatureParts.Find(transform, "Visual");
            scythe = visual != null ? CreatureParts.Find(visual, "Scythe") : null;
            if (scythe != null) { scythe.SetParent(visual, true); scytheAxis = HeldProp.LongAxis(scythe, signed: false); bladeAxis = HeldProp.BladeAxis(scythe, scytheAxis); }
            if (visual != null)
            {
                // (v0.249.0: not the hands and stones of his waves hidden in his model - gone into the dark, he would
                // put out their renderers too, and a wave called meanwhile would copy them unseen)
                var own = new List<Renderer>();
                foreach (var r in visual.GetComponentsInChildren<Renderer>(true))
                    if (!r.name.StartsWith("GraveHand") && !r.name.StartsWith("Gravestone")) own.Add(r);
                bodyRenderers = own.ToArray();
                foreach (var r in bodyRenderers)
                    foreach (var m in r.sharedMaterials)
                        if (m != null && CrimsonMaterial == null && m.name.Contains("Crimson")) CrimsonMaterial = m;
            }
            SetupRig();
            lastX = transform.position.x;
        }

        void SetupRig()
        {
            rig = BossRig.Build(visual, chestTo: "Neck");
            rig.GripInCurl = true;
            var model = visual != null ? CreatureParts.Find(visual, "Model") : null;
            HandModels = ExecutionerShapes.Models(model, "GraveHand", ReaperShapes.HandModelKinds);
            StoneModels = ExecutionerShapes.Models(model, "Gravestone", ReaperShapes.StoneModelKinds);
            if (ReapMotion != null && model != null) reapPose = new MotionPose(ReapMotion, model) { Twist = ReapTwist, Spread = ReapSpread };
            if (scythe != null && scytheHandle.found) blade = new HeldBlade(scythe, scytheHandle, false, 0.9f);
            if (Captured != null && Captured.Length > 0 && model != null)
                captured = new CapturedMoves(model, Captured, CapturedCues, ReapTwist, ReapSpread, nameof(State.Recover));
        }

        /// <summary>(v0.222.0, the user: "pokračuj u ostatních") His other captured moves (Meshy text-to-motion, baked by
        /// the level kit from Art/Mocap/meshy/reaper): the hook, the hourglass, the throw, the stun, the toll and the
        /// final reap - played as his reap is, mirrored with the scythe in his left hand.</summary>
        public BakedMotion[] Captured;
        CapturedMoves captured;
        /// <summary>The captured move on him now (its name), and how much of it, 0-1.</summary>
        public string CapturedNow => captured?.Now;
        public float CapturedWeight => captured != null ? captured.Weight : 0f;

        static readonly MoveCue[] CapturedCues =
        {
            new MoveCue(nameof(State.HookWindup), "hook", Beat.Start, Beat.StrikeFrom),
            new MoveCue(nameof(State.Hook), "hook", Beat.StrikeFrom, Beat.End),
            new MoveCue(nameof(State.GlassWindup), "glass", Beat.LeadIn, Beat.End),
            new MoveCue(nameof(State.ThrowWindup), "throw", Beat.Start, Beat.StrikeFrom),
            new MoveCue(nameof(State.Throw), "throw", Beat.StrikeFrom, Beat.End),
            new MoveCue(nameof(State.Stunned), "stunned", Beat.LeadIn, Beat.End),
            new MoveCue(nameof(State.Toll), "toll", Beat.LeadIn, Beat.End),
            new MoveCue(nameof(State.FinalWindup), "final", Beat.Start, Beat.StrikeFrom),
            new MoveCue(nameof(State.Final), "final", Beat.StrikeFrom, Beat.StrikeTo),
            // (v0.248.0) his waves: the toll for what comes of the floor and the graves, the hourglass for its sand
            new MoveCue(nameof(State.CallWindup), "toll", Beat.LeadIn, Beat.StrikeFrom),
            new MoveCue(nameof(State.Call), "toll", Beat.StrikeFrom, Beat.MoveTo),
            new MoveCue(nameof(State.SandWindup), "glass", Beat.LeadIn, Beat.StrikeTo),
            new MoveCue(nameof(State.Sand), "glass", Beat.StrikeTo, Beat.End),
        };

        /// <summary>(v0.217.0) Where in the captured reap he is and how much of it is on him: the wind-up, the reap and the
        /// recovery after it run through the clip; anything else lets it go.</summary>
        void ReapClip(float dt)
        {
            if (Current == State.ReapWindup || Current == State.Reap) reaping = true;
            else if (Current != State.Recover) reaping = false;
            float p = Progress(), want = 0f;
            if (reaping && UsesCapturedReap && reapPose != null && reapPose.Ready)
            {
                switch (Current)
                {
                    case State.ReapWindup: ReapMotionTime = Mathf.Lerp(ClipWindFrom, ClipStrikeAt, p); want = 1f; break;
                    case State.Reap: ReapMotionTime = Mathf.Lerp(ClipStrikeAt, ClipStrikeEnd, p); want = 1f; break;
                    case State.Recover:
                        ReapMotionTime = Mathf.Lerp(ClipStrikeEnd, ClipEnd, p);
                        want = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.4f, 1f, p)); break;
                }
            }
            // (in quickly, but not in a frame; out with the recovery)
            // (and out never in a frame either: left before the recovery ran out, the last of it dropped at once, 0.67 m)
            ReapMotionWeight = want > ReapMotionWeight ? Mathf.MoveTowards(ReapMotionWeight, want, dt / ClipBlendIn)
                : Mathf.Max(want, Mathf.MoveTowards(ReapMotionWeight, 0f, dt / ClipBlendOut));
        }

        protected override void OnEnable() { base.OnEnable(); Active = this; }
        protected override void OnDisable() { base.OnDisable(); if (Active == this) Active = null; }

        // ------------------------------------------------------------------ the fight

        protected override void Tick(float dt)
        {
            if (IsDead) return;
            stateTime += dt;
            // (v0.248.0) the hall rests between his waves: the count to the next runs once the last is over
            waves.Tick(dt);
            if (!waves.Live && !Calling) waveTimer -= dt;
            if (stonesIn >= 0f && (stonesIn -= dt) <= 0f)
            {
                if (ReaperTime.Slowed || ReaperGrasp.Holds)
                {
                    // slowed by his sand, or still in his hands, the hero could not run to their gap in its warning:
                    // they wait - the hall held for them - till he has his own pace and his feet again
                    stonesIn = 0f;
                    waves.Hold(0.25f);
                }
                else
                {
                    // the second of his call, the first out of the hall: its gap by where the hero stands now
                    stonesIn = -1f;
                    ArenaWaves.Hall(transform.position, out float left, out float right);
                    Stones(left, right, transform.position.y, 0f, stoneRows);
                }
            }
            hookTimer -= dt; glassTimer -= dt; fadeTimer -= dt; soulsTimer -= dt; throwTimer -= dt;
            CheckPhase();
            TendSouls();
            var pos = transform.position;
            float dx = HasTarget ? target.Position.x - pos.x : 0f;
            // (v0.248.0, as the other bosses) once the fight is on he knows the hero anywhere in his hall
            if (EngagedWithHero) fightOn = true;
            bool sees = EngagedWithHero || (fightOn && HasTarget && Mathf.Abs(dx) < ArenaWaves.HallSight && Mathf.Abs(target.Position.y - pos.y) < 12f);
            int want = sees ? (dx >= 0f ? 1 : -1) : Facing;
            if (want != Facing && (Current == State.Float || Current == State.Recover)) Facing = want;   // (he turns as a shade does: at once)

            // the cracked hourglass: sand trails him
            if (Phase >= 2 && Random.value < dt * 14f)
                CombatFx.Burst(pos + new Vector3(Random.Range(-0.4f, 0.4f), Random.Range(0.6f, 2.2f), -0.2f), Vector2.down, CombatFx.Crimson, 1, 0.8f);
            // the great hourglass runs out
            if (Phase >= 3 && Current != State.FinalWindup && Current != State.Final && Current != State.Toll)
            {
                float before = countdown;
                countdown -= dt;
                // its last ten seconds ticked off aloud
                if (countdown < 10f && Mathf.CeilToInt(countdown) != Mathf.CeilToInt(before)) GameSound.Play(Cue.ClockTick, 0.6f + 0.04f * (10f - countdown));
                if (countdown <= 0f) { countdown = 0f; Enter(State.FinalWindup); }
            }

            float vx = 0f;
            switch (Current)
            {
                case State.Float:
                {
                    if (pendingToll) { pendingToll = false; Enter(State.Toll); break; }
                    // (v0.248.0) what he sends at the hero of his own - the hook, the scythe thrown, the souls, time turned
                    // slow - waits while a wave is in the hall and a moment after it
                    bool alone = waves.Quiet >= ArenaWaves.AloneAfter;
                    var sit = new ReaperLogic.Situation
                    {
                        sees = sees, facesHero = sees && want == Facing, distance = Mathf.Abs(dx), heroAbove = HasTarget ? target.Position.y - pos.y : 0f,
                        hookReady = hookTimer <= 0f && alone, glassReady = glassTimer <= 0f && alone, fadeReady = fadeTimer <= 0f,
                        soulsReady = soulsTimer <= 0f && SoulPrefab != null && LiveSouls == 0 && alone,
                        throwReady = throwTimer <= 0f && Phase >= 2 && alone, phase = Phase,
                        // (no wave while time runs slow for the hero: its warnings are measured by his own pace)
                        waveReady = waveTimer <= 0f && !waves.Live && !ReaperTime.Slowed, sandNext = ReaperLogic.Poured(ReaperLogic.WaveFor(Phase, waveTurn)),
                    };
                    // while his wave is at the hero, or his hands hold him, he starts nothing else at him: one thing to
                    // answer at a time
                    bool pressed = HasTarget && (waves.Presses(target.Position.x) || ReaperGrasp.Holds);
                    var next = pressed ? State.Float : ReaperLogic.Choose(sit, ref lastThrow);
                    if (next != State.Float) Enter(next);
                    else if (sees && Mathf.Abs(dx) > ReapReach * 0.7f) vx = Facing * FloatSpeed * Tempo;
                    break;
                }
                case State.ReapWindup:
                    if (stateTime >= ReapWindupTime * (quickReap ? 0.6f : 1f) / Tempo) Enter(State.Reap);
                    break;
                case State.Reap:
                {
                    float t = stateTime / ReapTime;
                    vx = Facing * 3f * (1f - Mathf.Clamp01(t));
                    // the blade sweeps low through his whole reach, hooking back towards him: whoever it finds is dragged in
                    if (t > 0.2f && t < 0.9f && !struck)
                        struck = TouchDamage(pos + new Vector3(Facing * ReapReach * 0.7f, 0.7f, 0f), 1.15f, ReapDamage, new Vector2(-Facing * ReapPull, 3f), DamageKind.Slash)
                              || TouchDamage(pos + new Vector3(Facing * ReapReach * 0.35f, 0.8f, 0f), 1.0f, ReapDamage, new Vector2(-Facing * ReapPull, 3f), DamageKind.Slash);
                    if (stateTime >= ReapTime) { quickReap = false; Enter(State.Recover); }
                    break;
                }
                case State.HookWindup:
                    if (stateTime >= HookWindupTime / Tempo && !acted)
                    {
                        acted = true;
                        if (HasTarget) hook = ReaperHook.Cast(this, HandPoint(), target.Position + Vector3.up * 0.9f, CrimsonMaterial);
                        Enter(State.Hook);
                    }
                    break;
                case State.Hook:
                    if (stateTime >= HookTime || hook == null || hook.Done) { hook = null; Enter(State.Recover); }
                    break;
                case State.GlassWindup:
                    if (stateTime >= GlassWindupTime / Tempo)
                    {
                        // the hourglass turned: time slows for the hero
                        ReaperTime.Slow(SlowTime, SlowPace);
                        GameSound.Play(Cue.HourglassTurn);
                        CombatFx.Burst(pos + new Vector3(-Facing * 0.3f, 1.5f, -0.3f), Vector2.up, CombatFx.Crimson, 40, 4f);
                        Enter(State.Recover);
                    }
                    break;
                case State.Fade:
                    if (!acted && stateTime >= FadeTime * 0.45f)
                    {
                        // he is gone; his eyes kindle where he will come
                        acted = true;
                        emergeAt = EmergePoint(pos);
                        CombatFx.Telegraph(emergeAt + new Vector3(0f, 2.7f, 0f));
                    }
                    if (stateTime >= FadeTime)
                    {
                        pos = emergeAt;
                        Facing = HasTarget ? (target.Position.x >= pos.x ? 1 : -1) : Facing;
                        turn = new CreatureTurn(Facing);
                        ShowBody(true);
                        CombatFx.Burst(pos + Vector3.up * 1.5f, Vector2.up, CombatFx.Ink, 40, 4f);
                        GameSound.Play(Cue.ReaperWhisper, 0.9f);
                        quickReap = true;
                        Enter(State.ReapWindup);
                    }
                    break;
                case State.SoulsWindup:
                    if (stateTime >= SoulsWindupTime / Tempo) { CallSouls(); Enter(State.Recover); }
                    break;
                case State.CallWindup:
                    if (stateTime >= CallWindupTime) Enter(State.Call);
                    break;
                case State.Call:
                    if (!acted && stateTime >= 0.05f)
                    {
                        // (v0.248.0) the butt of his scythe on the floor, the bell under it: the dead answer
                        acted = true;
                        CombatFx.Shake(0.4f);
                        CombatFx.Burst(pos + new Vector3(Facing * 0.3f, 0.1f, 0f), Vector2.up, CombatFx.Ink, 24, 4f);
                        GameSound.Play(Cue.GraveToll, 0.4f);
                        CallWave(pendingWave);
                    }
                    if (stateTime >= CallTime) Enter(State.Recover);
                    break;
                case State.SandWindup:
                    if (stateTime >= SandWindupTime) Enter(State.Sand);
                    break;
                case State.Sand:
                    if (!acted && stateTime >= 0.05f)
                    {
                        // (v0.248.0) the cracked hourglass shaken: its sand pours down over the hall
                        acted = true;
                        GameSound.Play(Cue.HourglassTurn, 0.8f);
                        CombatFx.Burst(pos + new Vector3(-Facing * 0.3f, 1.5f, -0.3f), Vector2.up, CombatFx.Crimson, 40, 5f);
                        CallWave(pendingWave);
                    }
                    if (stateTime >= SandTime) Enter(State.Recover);
                    break;
                case State.ThrowWindup:
                    if (stateTime >= ThrowWindupTime / Tempo && HasTarget && scythe != null)
                    {
                        thrown = ThrownScythe.Fling(this, scythe, HandPoint(), target.Position.x, target.Position.y + 1f);
                        scythe.gameObject.SetActive(false);
                        Enter(State.Throw);
                    }
                    else if (stateTime >= ThrowWindupTime / Tempo) Enter(State.Recover);
                    break;
                case State.Throw:
                    if (thrown == null || thrown.Caught)
                    {
                        thrown = null;
                        if (scythe != null) scythe.gameObject.SetActive(true);
                        Enter(State.Recover);
                    }
                    break;
                case State.Stunned:
                    if (stateTime >= StunTime) Enter(State.Recover);
                    break;
                case State.Recover:
                    if (stateTime >= RecoverTime / Tempo) Enter(State.Float);
                    break;
                case State.Toll:
                    if (!acted && stateTime >= 0.35f)
                    {
                        acted = true;
                        CombatFx.Shake(0.6f);
                        CombatFx.Burst(pos + Vector3.up * 2f, Vector2.up, CombatFx.Crimson, 60, 6f);
                        GameSound.Play(Cue.GraveToll);
                        if (Phase >= 3) countdown = Countdown;
                    }
                    if (stateTime >= TollTime) Enter(State.Float);
                    break;
                case State.FinalWindup:
                    if (stateTime >= FinalWindupTime) Enter(State.Final);
                    break;
                case State.Final:
                    if (!acted)
                    {
                        // the last reap: the sand is out - it takes its due wherever the hero stands
                        acted = true;
                        CombatFx.Shake(1f);
                        GameSound.Play(Cue.ScytheSwing);
                        if (HasTarget)
                        {
                            CombatFx.Burst(target.Position + Vector3.up * 1f, Vector2.up, CombatFx.Crimson, 60, 7f);
                            target.Damageable.ReceiveHit(new DamageInfo { amount = FinalDamage, knockback = new Vector2(-Facing * 6f, 6f), point = target.Position + Vector3.up, kind = DamageKind.Doom, source = gameObject });
                        }
                    }
                    if (stateTime >= FinalTime) { countdown = Countdown; Enter(State.Recover); }
                    break;
            }

            // he floats over the floor, never off a ledge; walls stop him
            if (vx != 0f)
            {
                int dir = vx > 0f ? 1 : -1;
                bool floor = !float.IsNaN(GroundBelow(pos + new Vector3(dir * 0.8f, 0.5f, 0f), 2f));
                if (floor) pos.x += BodyStep(pos, vx * dt);
            }
            float g = GroundBelow(pos + Vector3.up * 0.8f, 3f);
            if (!float.IsNaN(g) && pos.y - g < 0.15f) { pos.y = Mathf.MoveTowards(pos.y, g, 8f * dt); fall = 0f; }
            else { fall -= 25f * dt; pos.y += fall * dt; }
            transform.position = pos;

            Animate(dt);
            if (Solid && Current != State.Stunned)
                TouchDamage(pos + Vector3.up * 1.4f, 0.6f, contactDamage, new Vector2(Mathf.Sign(dx == 0f ? Facing : dx) * 6f, 3f));
        }

        Vector3 emergeAt;

        /// <summary>Where he floats out of the dark: on the hero's other side from him, where there is floor and room.</summary>
        Vector3 EmergePoint(Vector3 from)
        {
            if (!HasTarget) return from;
            var h = target.Position;
            float side = h.x >= from.x ? 1f : -1f;
            foreach (float s in new[] { side, -side })
            {
                var p = new Vector3(h.x + s * EmergeOff, h.y, from.z);
                float g = GroundBelow(p + Vector3.up * 1.5f, 4f);
                if (float.IsNaN(g)) continue;
                p.y = g;
                if (Fits(p)) return p;
            }
            return from;
        }

        void ShowBody(bool on)
        {
            if (bodyRenderers == null) return;
            foreach (var r in bodyRenderers) if (r != null) r.enabled = on;
        }

        int LiveSouls { get { int n = 0; foreach (var s in souls) if (s != null && !s.IsDead) n++; return n; } }

        void CallSouls()
        {
            if (SoulPrefab == null || !HasTarget) return;
            var h = target.Position;
            for (int i = 0; i < SoulCount; i++)
            {
                float x = h.x + (i == 0 ? -3f : 3f);
                float g = GroundBelow(new Vector3(x, h.y + 1.5f, 0f), 4f);
                if (float.IsNaN(g)) { x = h.x + (i == 0 ? 3.5f : -3.5f); g = GroundBelow(new Vector3(x, h.y + 1.5f, 0f), 4f); }
                if (float.IsNaN(g)) continue;
                var go = Instantiate(SoulPrefab, new Vector3(x, g, 0f), Quaternion.identity);
                go.name = "Soul " + i;
                var e = go.GetComponent<Enemy>();
                if (e != null) { souls.Add(e); e.Died += GiveBreath; }   // (heard at once: slain, a soul is soon gone)
                CombatFx.Burst(new Vector3(x, g + 0.2f, 0f), Vector2.up, CombatFx.Ink, 30, 4f);
            }
            GameSound.Play(Cue.SoulWail);
        }

        /// <summary>Each soul the hero slays gives him a breath of life back.</summary>
        void TendSouls()
        {
            for (int i = souls.Count - 1; i >= 0; i--)
            {
                var s = souls[i];
                if (s == null) { souls.RemoveAt(i); continue; }
                if (s.IsDead) souls.RemoveAt(i);
            }
        }

        void GiveBreath()
        {
            if (IsDead || !target.IsValid || target.Health == null || !target.IsAlive) return;
            target.Health.Model.Heal(SoulHeal);
            CombatFx.Burst(target.Position + Vector3.up * 1f, Vector2.up, CombatFx.Crimson, 16, 2.5f);
        }

        void Enter(State s)
        {
            if (s == State.HookWindup) hookTimer = HookCooldown;
            if (s == State.GlassWindup) glassTimer = GlassCooldown;
            if (s == State.Fade) fadeTimer = FadeCooldown;
            if (s == State.SoulsWindup) soulsTimer = SoulsCooldown;
            if (s == State.ThrowWindup) throwTimer = ThrowCooldown;
            if (s == State.CallWindup || s == State.SandWindup)
            {
                // (v0.248.0) his wave, by turns
                waveTimer = ReaperLogic.WaveEvery(Phase);
                pendingWave = ReaperLogic.WaveFor(Phase, waveTurn++);
                GameSound.Play(Cue.ReaperWhisper, 0.7f);
            }
            if (s == State.Reap || s == State.HookWindup || s == State.ThrowWindup) GameSound.Play(Cue.ScytheSwing, s == State.Reap ? 1f : 0.6f);
            if (s == State.Fade)
            {
                ShowBody(false);
                CombatFx.Burst(transform.position + Vector3.up * 1.5f, Vector2.up, CombatFx.Ink, 40, 4f);
                GameSound.Play(Cue.ReaperWhisper);
            }
            if (s == State.FinalWindup) GameSound.Play(Cue.GraveToll);
            Current = s;
            stateTime = 0f;
            struck = false;
            acted = false;
            var p = transform.position;
            switch (s)
            {
                case State.ReapWindup: CombatFx.Telegraph(p + new Vector3(-Facing * 0.8f, 3.6f, 0f)); break;
                case State.HookWindup: CombatFx.Telegraph(p + new Vector3(Facing * 1.2f, 3f, 0f)); break;
                case State.GlassWindup: CombatFx.Telegraph(p + new Vector3(-Facing * 0.4f, 1.6f, 0f)); break;
                case State.SoulsWindup: CombatFx.Telegraph(p + new Vector3(0f, 3.8f, 0f)); break;
                case State.ThrowWindup: CombatFx.Telegraph(p + new Vector3(-Facing * 0.6f, 3.4f, 0f)); break;
                case State.FinalWindup: CombatFx.Telegraph(p + new Vector3(0f, 4.2f, 0f)); break;
                case State.CallWindup: CombatFx.Telegraph(p + new Vector3(0f, 3.9f, 0f)); break;
                case State.SandWindup: CombatFx.Telegraph(p + new Vector3(-Facing * 0.4f, 1.6f, 0f)); break;
            }
        }

        /// <summary>(v0.248.0) Whether his own stones spare the place at <paramref name="x"/> (<paramref name="half"/> m
        /// wide each way): none comes down on him - <paramref name="clear"/> m about him. Asked as each cell comes, so
        /// wherever he has floated meanwhile. (His hands and his sand do not spare him: a shade, he floats over them.)</summary>
        public bool Spares(float x, float clear, float half) => Mathf.Abs(x - transform.position.x) < clear + half;

        /// <summary>
        /// (v0.248.0, the Backlog: "Smrtka: z podlahy vyrážejí kostlivé ruce a chytí stojícího hrdinu; ze stropu padá v
        /// pruzích písek z prasklých hodin; padají náhrobky") His wave <paramref name="w"/> over the whole hall: the hands
        /// running out from under him to both walls (and back), the stones in rows with a gap, the sand in strips that
        /// take turns. Of two, the second sets off once the first is out of the hall - and stones, whose gap is by where
        /// the hero stands, are placed only then.
        /// </summary>
        void CallWave(Wave w)
        {
            var pos = transform.position;
            ArenaWaves.Hall(pos, out float left, out float right);
            float floor = pos.y;
            LastWave = w;
            int rows = Phase >= 2 ? 2 : 1;
            switch (w)
            {
                case Wave.Hands: Hands(pos.x, left, right, floor, 0f, false); break;
                case Wave.HandsAndBack: Hands(pos.x, left, right, floor, 0f, true); break;
                case Wave.Stones: Stones(left, right, floor, 0f, rows); break;
                case Wave.Sand: Sand(left, right, floor, 0f, Phase >= 2 ? CrackedSandBeats : SandBeats); break;
                case Wave.SandThenStones: StonesAfter(Sand(left, right, floor, 0f, LastSandBeats), rows); break;
                case Wave.HandsThenStones: StonesAfter(Hands(pos.x, left, right, floor, 0f, false), rows); break;
            }
        }

        /// <summary>His stones once what came before them is over (<paramref name="firstOver"/> s from now) and a breath
        /// has passed: the hall is held for them meanwhile.</summary>
        void StonesAfter(float firstOver, int rows)
        {
            stonesIn = firstOver + ArenaWaves.Breather;
            stoneRows = rows;
            waves.Hold(stonesIn + 0.25f);
        }

        /// <summary>Dead men's hands bursting in a wave from <paramref name="from"/> out to both walls (and, with
        /// <paramref name="back"/>, from the walls in again). Gives when the last of them has sunk, s from now (as the
        /// others here).</summary>
        float Hands(float from, float left, float right, float floor, float delay, bool back)
        {
            float Cells(List<ArenaWaves.Cell> cells, int row)
            {
                foreach (var c in cells)
                    GraspingHand.Burst(c.x, ArenaWaves.FloorAt(c.x, floor + 1f, floor), c.delay, row, gameObject, CrimsonMaterial);
                return waves.Add(cells, GraspingHand.HalfWidth, ArenaWaves.Warning, GraspingHand.Lasts);
            }
            float end = Cells(ArenaWaves.Run(left, right, from, HandSpacing, HandSpeed, delay), 0);
            if (back) end = Mathf.Max(end, Cells(ArenaWaves.Echo(left, right, from, HandSpacing, HandSpeed, HandEcho, delay), 1));
            return end;
        }

        /// <summary><paramref name="rows"/> rows of gravestones from above, each with its gap
        /// (<see cref="ReaperLogic.StoneGaps"/>).</summary>
        float Stones(float left, float right, float floor, float delay, int rows)
        {
            if (!HasTarget || IsDead) return delay;
            var gaps = ReaperLogic.StoneGaps(rows, target.Position.x, left, right, transform.position.x);
            float end = delay;
            for (int row = 0; row < gaps.Length; row++)
            {
                var cells = ArenaWaves.Comb(left, right, StoneSpacing, gaps[row], GapHalf, delay + row * RowEvery);
                cells.RemoveAll(c => Spares(c.x, StoneClear, Tombstone.HalfWidth));   // (not down on himself)
                foreach (var c in cells)
                {
                    float y = ArenaWaves.FloorAt(c.x, floor + 1f, floor);
                    float top = Mathf.Min(ArenaWaves.CeilingAt(c.x, y + 1f, y + 9f), y + 9f) - 0.1f;
                    int kinds = StoneModels.Length > 0 ? StoneModels.Length : ReaperShapes.StoneKinds;
                    Tombstone.Drop(c.x, top, y, c.delay, row, ExecutionerShapes.Pick(c.x, StoneSpacing, row, kinds), gameObject, CrimsonMaterial);
                }
                end = Mathf.Max(end, waves.Add(cells, Tombstone.HalfWidth, Tombstone.Warning, Tombstone.Lasts));
            }
            return end;
        }

        /// <summary>The hourglass's sand pouring down every other strip and then the others, <paramref name="beats"/>
        /// beats.</summary>
        float Sand(float left, float right, float floor, float delay, int beats)
        {
            var cells = ArenaWaves.Alternate(left, right, SandSpacing, SandBeat, beats, delay);
            foreach (var c in cells)
            {
                float y = ArenaWaves.FloorAt(c.x, floor + 1f, floor);
                float top = Mathf.Min(ArenaWaves.CeilingAt(c.x, y + 1f, y + SandFall.Highest), y + SandFall.Highest);
                SandFall.Begin(c.x, SandSpacing * 0.5f, top, y, c.delay, Mathf.RoundToInt((c.delay - delay) / SandBeat), gameObject, CrimsonMaterial);
            }
            return waves.Add(cells, SandSpacing * 0.5f, ArenaWaves.Warning, SandFall.Lasts);
        }

        bool OnHead(in DamageInfo info) => info.point.y > transform.position.y + ReaperLogic.HeadHeight;

        /// <summary>A blow knocked his hook off: he reels, open.</summary>
        public void HookKnockedOff()
        {
            if (IsDead) return;
            hook = null;
            Enter(State.Stunned);
        }

        /// <summary>Blows pass through him while he floats; an arrow into the hourglass as he turns it stops it.</summary>
        protected override bool AcceptHit(in DamageInfo info)
        {
            // (v0.248.0: and as he shakes it for its sand - then no sand falls)
            if ((Current == State.GlassWindup || Current == State.SandWindup) && (info.kind == DamageKind.Arrow || info.kind == DamageKind.Pierce))
            {
                CombatFx.Burst(transform.position + new Vector3(-Facing * 0.3f, 1.45f, -0.3f), Vector2.up, CombatFx.Crimson, 30, 4f);
                GameSound.Play(Cue.VialBreak);
                Enter(State.Stunned);
                return true;
            }
            if (Solid) return true;
            CombatFx.Burst(info.point, Vector2.up, CombatFx.Ink, 8, 1.5f);    // (through the shade: a wisp of ink)
            return false;
        }

        protected override float DamageMultiplier(in DamageInfo info) => ReaperLogic.Share(OnHead(info));

        protected override void OnHurt(in DamageInfo info) => CheckPhase();

        /// <summary>The shield turned his blade: he is open a moment.</summary>
        public override void Stagger()
        {
            if (IsDead || Current == State.Final || Current == State.FinalWindup) return;
            Enter(State.Recover);
        }

        bool CheckPhase()
        {
            int ph = ReaperLogic.PhaseAt(Health.Fraction);
            if (ph <= Phase || IsDead) return false;
            Phase = ph;
            if (Phase >= 3) countdown = Countdown;
            if (Current == State.Float || Current == State.Recover) Enter(State.Toll);
            else pendingToll = true;
            return true;
        }

        protected override void OnDeath()
        {
            ReaperTime.Clear();
            // (v0.248.0) felled, his dead lie still: nothing he let loose strikes or holds after him
            GraspingHand.Calm(gameObject);
            SandFall.Calm(gameObject);
            Tombstone.Calm(gameObject);
            ReaperGrasp.Release();
            waves.Clear();
            stonesIn = -1f;
            foreach (var s in souls) if (s != null && !s.IsDead) s.ReceiveHit(new DamageInfo { amount = 999f });
            base.OnDeath();
        }

        // ------------------------------------------------------------------ the body

        Transform ScytheHand(out Transform forearm)
        {
            float side = visual != null ? visual.TransformDirection(Vector3.right).x : Facing;
            forearm = side >= 0f ? rig.LowerArmR : rig.LowerArmL;
            return side >= 0f ? rig.HandR : rig.HandL;
        }

        Vector3 HandPoint()
        {
            var h = ScytheHand(out _);
            return h != null ? h.position : transform.position + new Vector3(Facing * 0.6f, 1.6f, 0f);
        }

        float Progress()
        {
            switch (Current)
            {
                case State.ReapWindup: return Mathf.Clamp01(stateTime / (ReapWindupTime * (quickReap ? 0.6f : 1f) / Tempo));
                case State.Reap: return Mathf.Clamp01(stateTime / ReapTime);
                case State.HookWindup: return Mathf.Clamp01(stateTime / (HookWindupTime / Tempo));
                case State.Hook: return Mathf.Clamp01(stateTime / HookTime);
                case State.GlassWindup: return Mathf.Clamp01(stateTime / (GlassWindupTime / Tempo));
                case State.Fade: return Mathf.Clamp01(stateTime / FadeTime);
                case State.SoulsWindup: return Mathf.Clamp01(stateTime / (SoulsWindupTime / Tempo));
                case State.ThrowWindup: return Mathf.Clamp01(stateTime / (ThrowWindupTime / Tempo));
                case State.Throw: return Mathf.Clamp01(stateTime / 0.6f);   // (v0.222.0) the throw's follow-through
                case State.Stunned: return Mathf.Clamp01(stateTime / StunTime);
                case State.Recover: return Mathf.Clamp01(stateTime / RecoverTime);
                case State.Toll: return Mathf.Clamp01(stateTime / TollTime);
                case State.FinalWindup: return Mathf.Clamp01(stateTime / FinalWindupTime);
                case State.Final: return Mathf.Clamp01(stateTime / FinalTime);
                case State.CallWindup: return Mathf.Clamp01(stateTime / CallWindupTime);
                case State.Call: return Mathf.Clamp01(stateTime / CallTime);
                case State.SandWindup: return Mathf.Clamp01(stateTime / SandWindupTime);
                case State.Sand: return Mathf.Clamp01(stateTime / SandTime);
                default: return 0f;
            }
        }

        void Animate(float dt)
        {
            float x = transform.position.x, moved = Mathf.Abs(x - lastX);
            lastX = x;
            bob += dt;
            var pose = ReaperPose.Body(Current, Progress(), Time.time, Mathf.Clamp01(moved / Mathf.Max(dt, 1e-4f) / FloatSpeed));
            bool snap = Current == State.Reap || Current == State.Final;
            float k = 1f - Mathf.Exp(-(snap ? 30f : 10f) * dt);
            posed.spine = Mathf.Lerp(posed.spine, pose.spine, k); posed.chest = Mathf.Lerp(posed.chest, pose.chest, k);
            posed.head = Mathf.Lerp(posed.head, pose.head, k);
            posed.armL = Mathf.Lerp(posed.armL, pose.armL, k); posed.elbowL = Mathf.Lerp(posed.elbowL, pose.elbowL, k);
            posed.armR = Mathf.Lerp(posed.armR, pose.armR, k); posed.elbowR = Mathf.Lerp(posed.elbowR, pose.elbowR, k);
            posed.lift = Mathf.Lerp(posed.lift, pose.lift, k); posed.lunge = Mathf.Lerp(posed.lunge, pose.lunge, k);
            if (visual != null)
            {
                visual.localRotation = turn.Step(Facing, dt, 0.3f);
                // (he floats: a slow bob over the floor)
                visual.localPosition = new Vector3(posed.lunge * Facing, Hover + 0.08f * Mathf.Sin(bob * 1.7f) + posed.lift, 0f);
            }
            float side = visual != null ? visual.TransformDirection(Vector3.right).x : Facing;
            var aArm = side >= 0f ? rig.ArmR : rig.ArmL; var aElbow = side >= 0f ? rig.ElbowR : rig.ElbowL;
            var oArm = side >= 0f ? rig.ArmL : rig.ArmR; var oElbow = side >= 0f ? rig.ElbowL : rig.ElbowR;
            reapPose?.Restore();
            captured?.Restore();   // (v0.222.0)
            rig.Spine?.Set(posed.spine); rig.Chest?.Set(posed.chest); rig.Head?.Set(posed.head);
            aArm?.Set(posed.armL); aElbow?.Set(posed.elbowL);
            oArm?.Set(posed.armR); oElbow?.Set(posed.elbowR);
            // (v0.222.0) his other captured moves under the reap: laid over it, one fading out as the reap came in threw his
            // hand 0.32 m in a frame
            captured?.Play(Current.ToString(), Progress(), ScytheHand(out _) == rig.HandL, dt);
            ReapClip(dt);
            if (ReapMotionWeight > 0f) reapPose.Apply(ReapMotionTime, ReapMotionWeight);
            // (v0.217.1: the claws now close - reaper_fingers.py - the scythe hand round the snath, the other only while it
            // takes the snath in the reap; else it hangs a claw)
            bool rightHolds = ScytheHand(out _) == rig.HandR;
            float other = ReapMotionWeight;
            rig.Hands?.Apply(rightHolds ? 1f : other, rightHolds ? other : 1f, dt);
            PlaceScythe(dt);
        }

        void PlaceScythe(float dt)
        {
            if (scythe == null || !scythe.gameObject.activeSelf) return;
            var hand = ScytheHand(out var fore);
            if (hand == null) return;
            Vector3 front = new Vector3(Facing, 0f, 0f);
            Vector3 along = fore != null ? (hand.position - fore.position).normalized : Vector3.down;
            Vector3 dir, edge;
            switch (Current)
            {
                case State.ReapWindup:
                    // swung back high over his shoulder, the blade hanging behind him
                    dir = (Vector3.up * 0.7f - front * 0.7f).normalized; edge = -front; break;
                case State.Reap: case State.Final: case State.FinalWindup:
                    // the snath runs on from the forearm out before him; the blade low over the floor, hooking back to him
                    // (edgeWorld is where the blade runs out from the snath)
                    dir = (front + Vector3.down * 0.35f).normalized; edge = (Vector3.down - front * 0.3f).normalized; break;   // (the snath out level, the blade hanging from its end over the floor: lower, it went into it)
                case State.HookWindup: case State.Hook:
                    dir = (front + Vector3.up * 0.6f).normalized; edge = Vector3.down; break;
                default:
                    // at rest: upright beside him, the blade over his head running forward (as he is drawn)
                    dir = (Vector3.up + front * 0.08f).normalized; edge = front; break;
            }
            if (blade == null || !blade.Ready || !rig.HasFist(hand))
            {
                scythe.SetPositionAndRotation(rig.Grip(hand), HeldProp.Lay(scytheAxis, dir, bladeAxis, edge));
                HeldProp.KeepAbove(scythe, rig.Grip(hand), transform.position.y);
                return;
            }
            // (v0.217.1, the user: "vždyť je ta kosa zase obráceně, seká se špičkou dopředu, a taky vůbec nedrží v ruce")
            // always in his fist by the snath - laid on by its middle the hand closed on air - turned the pose's way; in
            // the captured reap the snath runs out from his chest through his fist, as a two-handed swing levers it (the
            // captured wrists alone pointed it anywhere), back over his shoulder in the wind-up
            float w = ReapMotionWeight;
            Vector3 aim = dir;
            if (w > 0f)
            {
                Vector3 chest = rig.Chest != null ? rig.Chest.Transform.position : transform.position + Vector3.up * 2.1f;
                Vector3 lever = (rig.Grip(hand) - chest).normalized;
                if (Current == State.ReapWindup) lever = (lever - front * WindupLeanBack * Mathf.SmoothStep(0f, 1f, Progress() * 2f)).normalized;
                aim = Vector3.Slerp(dir, lever, w);
            }
            // (the snath kept near the screen's plane: as the captured arms reached into the depth it pointed at the
            // camera and the scythe shrank to a stroke - the reap itself unseen)
            aim.z *= SnathDepth;
            if (aim.sqrMagnitude > 1e-6f) aim.Normalize(); else aim = dir;
            bool cuts = Current == State.Reap || Current == State.Final;
            blade.AimHaft(rig, hand, fore, aim, 180f, dt, cuts ? 30f : 10f);
            HeldProp.HoldByHandle(scythe, scytheHandle, rig.Grip(hand), rig.Fist(hand), scytheAxis, bladeAxis);
            // the blade's point forward, at the hero - it hung back behind him; in the reap it leads the way the scythe's
            // head travels (tip first); the hook catches with the point down
            Vector3 point = Current == State.HookWindup || Current == State.Hook ? Vector3.down : front;
            Vector3 head = rig.Head != null ? rig.Head.Transform.position : transform.position + Vector3.up * 2.5f;
            blade.Lead(rig, hand, fore, dt, front, cuts, cuts ? Vector3.zero : point, head, Facing);
            FlattenSnath(hand);
            KeepWristStraight(hand, fore);
            HeldProp.KeepAbove(scythe, rig.Grip(hand), transform.position.y);
            OtherHandOnSnath(hand, w);
            // (v0.218.3) the fingers round the snath - his claws stood open beside it
            rig.CloseOn(hand, scythe, scytheHandle, FistRadius);
            Transform other = hand == rig.HandR ? rig.HandL : rig.HandR;
            if (w > 0.5f && other != null && rig.HasFist(other)) rig.CloseOn(other, scythe, scytheHandle, FistRadius);
        }

        /// <summary>(v0.218.3) How far off the snath's line his closed fingers lie.</summary>
        public const float FistRadius = 0.035f;

        /// <summary>(v0.217.1) The blow's snap swings the snath out from the shoulder - into the depth too, and the reap
        /// itself was seen end-on, a stroke: the fist and the scythe in it turned together back toward the screen's plane.</summary>
        void FlattenSnath(Transform hand)
        {
            Vector3 haft = scythe.TransformDirection(scytheHandle.haft).normalized;
            Vector3 want = new Vector3(haft.x, haft.y, haft.z * SnathDepth);
            if (want.sqrMagnitude < 1e-6f) return;
            Quaternion r = Quaternion.FromToRotation(haft, want.normalized);
            Vector3 before = rig.Grip(hand);
            hand.rotation = r * hand.rotation;
            Vector3 after = rig.Grip(hand);
            scythe.SetPositionAndRotation(after + r * (scythe.position - before), r * scythe.rotation);
            // and the blade rolled about the snath toward the screen's plane too (the edge leading into the depth, the
            // blade was seen edge-on)
            haft = scythe.TransformDirection(scytheHandle.haft).normalized;
            Vector3 edge = scythe.TransformDirection(scytheHandle.edge).normalized;
            Vector3 flat = Vector3.ProjectOnPlane(new Vector3(edge.x, edge.y, edge.z * SnathDepth), haft);
            // (in the reap, as fast as the head travels, the point leads its way as seen - tip first)
            Vector3 vel = blade != null ? blade.HeadVelocity : Vector3.zero; vel.z = 0f;
            if (Current == State.Reap || Current == State.Final)
            {
                Vector3 lead = Vector3.ProjectOnPlane(vel, haft);
                float k = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2f, 6f, vel.magnitude));
                if (lead.sqrMagnitude > 1e-4f && flat.sqrMagnitude > 1e-4f) flat = Vector3.Slerp(flat.normalized, lead.normalized, k);
            }
            if (flat.sqrMagnitude < 1e-4f) return;
            float roll = Vector3.SignedAngle(Vector3.ProjectOnPlane(edge, haft), flat, haft);
            Quaternion q = Quaternion.AngleAxis(roll, haft);
            scythe.SetPositionAndRotation(after + q * (scythe.position - after), q * scythe.rotation);
        }

        /// <summary>(v0.217.1) How far his wrist bends off the forearm's line at most, degrees (at rest 8).</summary>
        public const float WristMaxBend = 30f;

        /// <summary>(v0.217.1, the user: "a ruka je nějaká přerušená") The fist turned to the snath's way bent his wrist
        /// 100 deg off the forearm and its skin pinched to nothing - the hand hung apart from the arm. The forearm turns
        /// with it instead (the fist as it is, the scythe carried along with it).</summary>
        void KeepWristStraight(Transform hand, Transform fore)
        {
            if (fore == null) return;
            Transform knuckle = hand == rig.HandR ? rig.GripR0 : rig.GripL0;
            knuckle = knuckle != null ? knuckle.parent : null;
            if (knuckle == null) return;
            Vector3 handDir = (knuckle.position - hand.position).normalized, foreDir = (hand.position - fore.position).normalized;
            float a = Vector3.Angle(foreDir, handDir);
            if (a <= WristMaxBend) return;
            Vector3 axis = Vector3.Cross(foreDir, handDir);
            if (axis.sqrMagnitude < 1e-8f) return;
            Quaternion keep = hand.rotation;
            Vector3 before = rig.Grip(hand);
            fore.rotation = Quaternion.AngleAxis(a - WristMaxBend, axis.normalized) * fore.rotation;
            hand.rotation = keep;
            scythe.position += rig.Grip(hand) - before;
        }

        /// <summary>(v0.217.1, the user: "kosa není meč. Ať to drží v ruce a ještě tak třetina násady kouká za rukou")
        /// Where his fist holds the snath: this share of the scythe's length up from the butt - a third of the snath
        /// sticks out behind his hand; held at its very end it was swung like a sword.</summary>
        public const float SnathGrip = 0.33f;

        /// <summary>(v0.217.1) How much of the snath's way into the scene's depth is kept, 0-1.</summary>
        public const float SnathDepth = 0.25f;

        /// <summary>(v0.217.1) How far up the snath from the first fist his other fist takes it, in the scythe's measure.</summary>
        public const float SecondGrip = 0.55f;

        /// <summary>(v0.217.1) In the captured reap his other hand takes the snath too, further up (a long scythe is
        /// swung two-handed): the arm reaches the fist there, the fist turned along the snath - it hung open beside it.</summary>
        void OtherHandOnSnath(Transform hand, float weight)
        {
            Transform other = hand == rig.HandR ? rig.HandL : rig.HandR;
            Transform lower = other != null ? other.parent : null, upper = lower != null ? lower.parent : null;
            if (weight <= 0f || other == null || upper == null || !rig.HasFist(other)) return;
            Vector3 haft = scythe.TransformDirection(scytheHandle.haft).normalized;
            Vector3 at = scythe.TransformPoint(scytheHandle.grip + scytheHandle.haft.normalized * SecondGrip);
            for (int pass = 0; pass < 3; pass++)
            {
                FistOnSnath(other, lower, haft, weight);
                Vector3 wristOff = other.position - rig.Grip(other);
                Player.LimbReach.Solve(upper, lower, other, at + wristOff, lower.position + Vector3.down * 0.4f, weight);
            }
            FistOnSnath(other, lower, haft, weight);
        }

        /// <summary>(v0.217.1) The fist round the snath, rolled about it so the hand runs on from the forearm as far as it
        /// can: turned the shortest way the wrist bent 50-100 deg and the hand hung apart from the arm.</summary>
        void FistOnSnath(Transform hand, Transform fore, Vector3 haft, float weight)
        {
            Quaternion local = Quaternion.Inverse(hand.rotation) * rig.Fist(hand);
            Vector3 foreDir = hand.position - fore.position;
            Vector3 knuckles = Vector3.ProjectOnPlane(foreDir, haft);
            if (knuckles.sqrMagnitude < 1e-6f) knuckles = Vector3.ProjectOnPlane(rig.Fist(hand) * Vector3.forward, haft);
            if (knuckles.sqrMagnitude < 1e-6f) return;
            Quaternion want = Quaternion.LookRotation(knuckles.normalized, haft) * Quaternion.Inverse(local);
            hand.rotation = Quaternion.Slerp(hand.rotation, want, weight);
        }
    }

    /// <summary>The Reaper's rules, engine independent.</summary>
    public static class ReaperLogic
    {
        /// <summary>Above this height over his feet a blow strikes the skull in the cowl.</summary>
        public const float HeadHeight = 2.55f;

        public struct Situation
        {
            public bool sees, facesHero, hookReady, glassReady, fadeReady, soulsReady, throwReady;
            /// <summary>(v0.248.0) His wave's time has come; it is the sand (the hourglass shaken, not the scythe's butt
            /// on the floor).</summary>
            public bool waveReady, sandNext;
            public float distance, heroAbove;
            public int phase;
        }

        /// <summary>
        /// What he starts while floating: (v0.248.0) his wave when its time has come, wherever the hero is; else
        /// within the scythe's reach the reap; else the hourglass when it is ready; the
        /// souls; from afar the hook (or, the hourglass cracked, the scythe thrown, in turn); a hero far off he comes at
        /// through the dark; else he floats on.
        /// </summary>
        public static Reaper.State Choose(Situation s, ref int lastThrow)
        {
            if (!s.sees) return Reaper.State.Float;
            if (s.waveReady) return s.sandNext ? Reaper.State.SandWindup : Reaper.State.CallWindup;
            if (s.facesHero && s.distance < Reaper.ReapReach && s.heroAbove < 2.2f) return Reaper.State.ReapWindup;
            if (s.glassReady && s.distance < 10f) return Reaper.State.GlassWindup;
            if (s.soulsReady && s.distance >= 3f) return Reaper.State.SoulsWindup;
            bool far = s.facesHero && s.distance >= Reaper.HookMin && s.distance < Reaper.HookRange;
            if (far && s.throwReady && (lastThrow == 0 || !s.hookReady)) { lastThrow = 1; return Reaper.State.ThrowWindup; }
            if (far && s.hookReady) { lastThrow = 0; return Reaper.State.HookWindup; }
            if (s.fadeReady && s.distance >= Reaper.FadeAt) return Reaper.State.Fade;
            return Reaper.State.Float;
        }

        /// <summary>Solid (blows land on him) in his own attacks and just after them; while he floats or fades, a shade.</summary>
        public static bool SolidIn(Reaper.State s) => s != Reaper.State.Float && s != Reaper.State.Fade;

        public static float Share(bool onHead) => onHead ? Reaper.HeadShare : 1f;

        public static int PhaseAt(float life) => life <= Reaper.LastAt ? 3 : life <= Reaper.ShatterAt ? 2 : 1;

        /// <summary>(v0.248.0) How long the hall rests between his waves in each phase, counted once the last is out of
        /// it (<see cref="ArenaWaves.Rest"/>).</summary>
        public static float WaveEvery(int phase) => ArenaWaves.Rest(phase);

        /// <summary>(v0.248.0) What his <paramref name="turn"/>-th wave is: the hands, the stones and the sand by turns;
        /// under half his life the hands come back from the walls (and the stones and the sand are more); under a fifth
        /// always two, one after the other - the sand or the hands, then the stones.</summary>
        public static Reaper.Wave WaveFor(int phase, int turn)
        {
            if (phase >= 3) return (turn & 1) == 0 ? Reaper.Wave.SandThenStones : Reaper.Wave.HandsThenStones;
            int k = ((turn % 3) + 3) % 3;
            if (k == 0) return phase >= 2 ? Reaper.Wave.HandsAndBack : Reaper.Wave.Hands;
            return k == 1 ? Reaper.Wave.Stones : Reaper.Wave.Sand;
        }

        /// <summary>(v0.248.0) Whether a wave is let loose by the hourglass shaken (it begins with the sand) rather than
        /// the scythe's butt on the floor.</summary>
        public static bool Poured(Reaper.Wave w) => w == Reaper.Wave.Sand || w == Reaper.Wave.SandThenStones;

        /// <summary>(v0.248.0) Where each of his <paramref name="rows"/> rows of stones leaves its gap
        /// (<see cref="ArenaWaves.Gaps"/>): away from the hero, each next a step on toward him, never into his reach.</summary>
        public static float[] StoneGaps(int rows, float heroX, float left, float right, float bossX)
            => ArenaWaves.Gaps(rows, heroX, left, right, bossX, Reaper.GapHalf, Reaper.GapReach, Reaper.GapStep, Reaper.GapNearHim);

        /// <summary>The great hourglass's seconds as the bar shows them: 0:23.</summary>
        public static string Clock(float seconds)
        {
            int s = Mathf.Max(0, Mathf.CeilToInt(seconds));
            return (s / 60) + ":" + (s % 60).ToString("00");
        }
    }

    /// <summary>His body's poses (degrees; armL is the scythe arm, on the camera's side).</summary>
    public static class ReaperPose
    {
        static float Ease(float t) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
        static float Snap(float t) { t = Mathf.Clamp01(t); return 1f - (1f - t) * (1f - t) * (1f - t); }

        public static CreaturePose Body(Reaper.State s, float t, float time, float moving)
        {
            float drift = Mathf.Sin(time * 1.1f);
            var p = new CreaturePose
            {
                // at rest: hunched, the scythe upright in his hand, the other hand hanging, a slow drift
                spine = 10f + drift * 2f + 6f * moving, chest = 6f, head = 8f + drift * 3f,
                armL = 30f, elbowL = 80f, armR = 10f + drift * 4f, elbowR = 25f,
            };
            switch (s)
            {
                case Reaper.State.ReapWindup:
                {
                    float w = Ease(t * 1.3f);
                    p.spine = Mathf.Lerp(p.spine, -14f, w); p.chest = Mathf.Lerp(6f, -10f, w); p.head = Mathf.Lerp(8f, 14f, w);
                    p.armL = Mathf.Lerp(30f, 165f, w); p.elbowL = Mathf.Lerp(80f, 30f, w);
                    p.armR = Mathf.Lerp(p.armR, 120f, w); p.elbowR = Mathf.Lerp(25f, 50f, w);
                    p.lift = 0.15f * w; p.lunge = -0.3f * w;
                    break;
                }
                case Reaper.State.Reap:
                {
                    float b = Snap(t / 0.8f);
                    p.spine = Mathf.Lerp(-14f, 34f, b); p.chest = Mathf.Lerp(-10f, 14f, b); p.head = Mathf.Lerp(14f, -6f, b);
                    p.armL = Mathf.Lerp(165f, 10f, b); p.elbowL = Mathf.Lerp(30f, 4f, b);
                    p.armR = Mathf.Lerp(120f, 20f, b); p.elbowR = Mathf.Lerp(50f, 15f, b);
                    p.lift = Mathf.Lerp(0.15f, -0.15f, b); p.lunge = Mathf.Lerp(-0.3f, 0.7f, b);
                    break;
                }
                case Reaper.State.HookWindup:
                case Reaper.State.Hook:
                {
                    float w = Ease(s == Reaper.State.HookWindup ? t * 1.5f : 1f);
                    p.spine = Mathf.Lerp(p.spine, 18f, w); p.head = Mathf.Lerp(8f, -4f, w);
                    p.armL = Mathf.Lerp(30f, 100f, w); p.elbowL = Mathf.Lerp(80f, 6f, w);
                    p.lunge = 0.35f * w;
                    break;
                }
                case Reaper.State.GlassWindup:
                {
                    // his free hand at the hourglass on his hip, turning it; the skull bowed to it
                    float w = Ease(t * 1.4f);
                    p.armR = Mathf.Lerp(p.armR, 25f, w); p.elbowR = Mathf.Lerp(25f, 105f, w);
                    p.head = Mathf.Lerp(8f, 26f, w); p.spine = Mathf.Lerp(p.spine, 16f, w);
                    break;
                }
                case Reaper.State.SoulsWindup:
                {
                    float w = Ease(t * 1.3f), tremble = Mathf.Sin(time * 30f) * 3f * w;
                    p.spine = Mathf.Lerp(p.spine, -18f, w) + tremble; p.head = Mathf.Lerp(8f, -22f, w);
                    p.armL = Mathf.Lerp(30f, 130f, w); p.elbowL = 20f; p.armR = Mathf.Lerp(p.armR, 140f, w); p.elbowR = 15f;
                    p.lift = 0.3f * w;
                    break;
                }
                case Reaper.State.CallWindup:
                {
                    // (v0.248.0) risen, the scythe lifted with its butt over the floor, the skull bowed to the earth
                    float w = Ease(t * 1.3f), tremble = Mathf.Sin(time * 30f) * 2f * w;
                    p.spine = Mathf.Lerp(p.spine, -12f, w) + tremble; p.head = Mathf.Lerp(8f, 20f, w);
                    p.armL = Mathf.Lerp(30f, 95f, w); p.elbowL = Mathf.Lerp(80f, 40f, w); p.armR = Mathf.Lerp(p.armR, 70f, w); p.elbowR = 20f;
                    p.lift = 0.35f * w;
                    break;
                }
                case Reaper.State.Call:
                {
                    // (v0.248.0) driven down: its butt on the floor, his free hand spread over it, drawing them up
                    float b = Snap(t * 4f), tremble = Mathf.Sin(time * 34f) * 3f;
                    p.spine = Mathf.Lerp(-12f, 20f, b) + tremble * 0.4f; p.head = Mathf.Lerp(20f, 4f, b);
                    p.armL = Mathf.Lerp(95f, 35f, b); p.elbowL = Mathf.Lerp(40f, 60f, b);
                    p.armR = Mathf.Lerp(70f, 125f, b) + tremble; p.elbowR = 15f;
                    p.lift = Mathf.Lerp(0.35f, -0.1f, b);
                    break;
                }
                case Reaper.State.SandWindup:
                {
                    // (v0.248.0) his free hand at the cracked hourglass, as when he turns it
                    float w = Ease(t * 1.4f);
                    p.armR = Mathf.Lerp(p.armR, 25f, w); p.elbowR = Mathf.Lerp(25f, 105f, w);
                    p.head = Mathf.Lerp(8f, 26f, w); p.spine = Mathf.Lerp(p.spine, 16f, w);
                    break;
                }
                case Reaper.State.Sand:
                {
                    // (v0.248.0) the hand flung up from it, the skull thrown back to watch its sand fall
                    float w = Ease(t * 3f), tremble = Mathf.Sin(time * 30f) * 2f * w;
                    p.spine = Mathf.Lerp(16f, -16f, w) + tremble; p.head = Mathf.Lerp(26f, -26f, w);
                    p.armR = Mathf.Lerp(25f, 150f, w); p.elbowR = Mathf.Lerp(105f, 15f, w);
                    p.lift = 0.25f * w;
                    break;
                }
                case Reaper.State.ThrowWindup:
                {
                    float w = Ease(t * 1.4f);
                    p.spine = Mathf.Lerp(p.spine, -10f, w); p.armL = Mathf.Lerp(30f, 175f, w); p.elbowL = Mathf.Lerp(80f, 20f, w);
                    p.lunge = -0.2f * w;
                    break;
                }
                case Reaper.State.Throw:
                {
                    p.spine = 24f; p.armL = 60f; p.elbowL = 5f; p.armR = 40f; p.elbowR = 30f; p.lunge = 0.3f;
                    break;
                }
                case Reaper.State.Stunned:
                {
                    float reel = Mathf.Sin(t * Mathf.PI * 4f);
                    p.spine = -16f + reel * 6f; p.chest = -8f; p.head = -18f + reel * 8f;
                    p.armL = -10f; p.elbowL = 20f; p.armR = -20f + reel * 10f; p.elbowR = 15f;
                    p.lunge = -0.3f; p.lift = -0.1f;
                    break;
                }
                case Reaper.State.Recover:
                {
                    float w = Ease(1f - t);
                    p.spine += 12f * w; p.armL = Mathf.Lerp(p.armL, 15f, w); p.elbowL = Mathf.Lerp(p.elbowL, 15f, w);
                    break;
                }
                case Reaper.State.Toll:
                case Reaper.State.FinalWindup:
                {
                    // risen up, the arms flung wide, the skull thrown back
                    float w = Ease(t * 2.5f), tremble = Mathf.Sin(time * 34f) * 3f * w;
                    p.spine = Mathf.Lerp(p.spine, -22f, w) + tremble; p.chest = -12f; p.head = Mathf.Lerp(8f, -30f, w);
                    p.armL = Mathf.Lerp(30f, 150f, w); p.elbowL = 15f; p.armR = Mathf.Lerp(p.armR, 150f, w); p.elbowR = 15f;
                    p.lift = 0.5f * w;
                    break;
                }
                case Reaper.State.Final:
                {
                    float b = Snap(t);
                    p.spine = Mathf.Lerp(-22f, 40f, b); p.head = -6f; p.armL = Mathf.Lerp(150f, 0f, b); p.elbowL = 4f;
                    p.armR = Mathf.Lerp(150f, 30f, b); p.lunge = 0.8f * b;
                    break;
                }
            }
            return p;
        }
    }
}

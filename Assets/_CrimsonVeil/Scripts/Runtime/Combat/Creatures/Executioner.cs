using UnityEngine;

namespace CrimsonVeil.Combat
{
    /// <summary>
    /// The Executioner, the fourth boss (v0.138, the user: "pak hned začni vytvářet ty další"; from his list "popravčí se
    /// sekerou"; in the proposed descent through the circles the fifth - wrath). Slow and deliberate with a huge reach,
    /// and he punishes a hot-headed hero: every blow he takes feeds his wrath.
    /// <para><b>Attacks</b> (each with a wind-up and the crimson telegraph):</para>
    /// <list type="bullet">
    /// <item><b>Verdict</b> (<see cref="State.VerdictWindup"/>): the axe raised high in both rig.Hands and brought down before
    /// him - a <see cref="DamageKind.Crush"/> blow no shield holds. It bites the floor and sticks
    /// (<see cref="State.Stuck"/>): the opening.</item>
    /// <item><b>Sweep</b> (<see cref="State.SweepWindup"/>, quicker): the axe swung through low at its full reach - jump
    /// it; the shield holds it but the hero is thrown back.</item>
    /// <item><b>Sentence</b> (<see cref="State.SentenceWindup"/>, from afar): he points the axe; a crimson mark follows
    /// the hero for <see cref="SentenceFollow"/> s and locks; <see cref="SentenceLock"/> s later a phantom blade falls on
    /// the locked spot (<see cref="SentenceMark"/>). Move after the lock.</item>
    /// <item><b>Charge</b> (<see cref="State.ChargeWindup"/>, from afar): dragging the axe he rushes the hero; striking a
    /// wall he is stunned (<see cref="State.Stunned"/>).</item>
    /// </list>
    /// <para><b>Wrath</b>: every blow he takes fills his <see cref="Wrath"/>; full, he rages (<see cref="Raging"/>,
    /// <see cref="RageTime"/> s, each blow taken meanwhile adding <see cref="RageFeed"/> s): every wind-up quicker, the
    /// verdict struck twice. A hero who stops hitting him lets it burn out - and then he is spent, kneeling
    /// (<see cref="State.Spent"/>), taking double.</para>
    /// <para><b>Defence</b>: his head in the hood takes more (<see cref="HeadShare"/>), his back a quarter more; he
    /// turns slowly (<see cref="TurnTime"/>).</para>
    /// <para><b>Phases</b>: under half his life he roars and phantom blades begin to fall on the hero now and then;
    /// under a fifth his wrath never cools below half, and each sentence is passed twice.</para>
    /// </summary>
    [RequireComponent(typeof(CapsuleCollider))]
    public sealed class Executioner : CreatureBase, IBoss
    {
        public string BossName => "Popravčí";
        public float[] PhaseMarks => Marks;
        static readonly float[] Marks = { BladesAt, LastAt };
        public enum State { Walk, VerdictWindup, Verdict, Stuck, SweepWindup, Sweep, SentenceWindup, Sentence, ChargeWindup, Charge, Stunned, Recover, Spent, Roar,
                            // v0.243.0: his decree over the whole hall - the axe driven into the floor, guillotines and stakes
                            Decree }

        /// <summary>(v0.243.0) His waves: what each <see cref="State.Decree"/> lets loose.</summary>
        public enum Wave { Guillotines, Stakes, StakesThenGuillotines, GuillotinesThenStakes }

        // ---- the numbers of the fight, in one place
        public const float MaxHealth = 34f;
        public const float WalkSpeed = 1.1f, SightRange = 13f, TurnTime = 0.9f;
        public const float VerdictWindupTime = 1.05f, VerdictTime = 0.24f, StuckTime = 1.2f, VerdictReach = 3.6f, VerdictDamage = 1.5f;
        public const float SweepWindupTime = 0.65f, SweepTime = 0.34f, SweepReach = 3.3f, SweepDamage = 1f;
        public const float SentenceWindupTime = 0.6f, SentenceFollow = 1.5f, SentenceLock = 0.85f, SentenceDamage = 1.5f, SentenceCooldown = 7f;
        public const float ChargeWindupTime = 0.7f, ChargeSpeed = 7.5f, ChargeTime = 1.8f, ChargeDamage = 1f, StunTime = 1.8f, ChargeCooldown = 8f;
        public const float RecoverTime = 0.6f, RoarTime = 1.1f;
        public const float WrathMax = 6f, RageTime = 5f, RageFeed = 0.6f, RageLongest = 9f, RageTempo = 1.4f, SpentTime = 2.4f;
        public const float BladesAt = 0.5f, LastAt = 0.2f, BladeEvery = 4f, BladeFollow = 0.5f;
        public const float HeadShare = 1.5f, BackShare = 1.25f, OpenShare = 1.25f, SpentShare = 2f;
        // v0.243.0 (the user: "ty mechaniky musí vynucovat pohyb po aréně. Skrčování, uskakování, skrčený dash. Dash atd. Teď
        // víceméně můžu útočit na nepřátele lukem nebo bičem a nic moc se mi nestane"): his decree over the whole hall once
        // the fight is on - he raises the axe, a bell tolls, and he drives it into the floor (open while it sticks there):
        // rows of guillotine blades from the ceiling, each row's gap further on (run from gap to gap), or stakes bursting
        // from the floor in a wave from where the axe bit (jump them or dash through)
        // (v0.247.0, the user: "boss fight taky musí být hratelný ... někdy dokonce oboje pošle přímo proti sobě") fair play
        // (ArenaWaves): what follows comes once what went before is out of the hall, never blades over the stakes; a row
        // of blades shows only when the last has fallen (RowEvery), so there is one gap to run to at a time; the second
        // wave of stakes comes when the hero has landed from the first and can jump again (StakeSecond)
        public const float WaveFirst = 4f, DecreeLift = 0.45f, DecreeAt = 0.67f, DecreeTime = 1.6f, DecreeBite = 2.45f;
        public const float BladeSpacing = 1.0f, GapHalf = 1.5f, GapReach = 3.0f, GapStep = 3.2f, GapNearHim = 4.5f, RowEvery = 2.0f, BladeClear = 1.3f;
        public const int Rows = 3;
        public const float StakeSpacing = 0.9f, StakeSpeed = 11f, StakeClear = 1.2f, StakeSecond = 1.4f;
        float waveTimer = WaveFirst;
        /// <summary>(v0.248.0) How long till his blades that follow his stakes are let down (-1: none to come).</summary>
        float bladesIn = -1f;
        int waveTurn;
        bool fightOn, decreed;
        readonly ArenaWaves.Schedule waves = new ArenaWaves.Schedule();
        /// <summary>(v0.247.0) What his waves hold the hall with: nothing of his comes against them.</summary>
        public ArenaWaves.Schedule Waves => waves;
        Vector3 bitHaft;   // (the way his axe struck the floor in his decree or verdict, kept while it sticks)
        /// <summary>The wave his last decree let loose.</summary>
        public Wave LastWave { get; private set; }
        /// <summary>Where his last decree's axe bit the floor (the stakes run out from there).</summary>
        public float LastBite { get; private set; }

        public int Facing { get; private set; } = 1;
        public State Current { get; private set; }
        /// <summary>1 calm; 2 under half his life (blades fall); 3 under a fifth (his wrath never cools, two sentences).</summary>
        public int Phase { get; private set; } = 1;
        public static Executioner Active { get; private set; }
        /// <summary>How full his wrath is (0..<see cref="WrathMax"/>).</summary>
        public float Wrath { get; private set; }
        /// <summary>Raging: his wrath full, every wind-up quicker, the verdict struck twice.</summary>
        public bool Raging => rageLeft > 0f;
        public float RageLeft => rageLeft;
        public float Tempo => Raging ? RageTempo : 1f;
        public Material CrimsonMaterial { get; private set; }
        /// <summary>(v0.244.0) His guillotine blades and kinds of stakes from TRELLIS, hidden in his model; empty without
        /// it (the waves then show the shapes from code).</summary>
        public ExecutionerShapes.Model[] BladeModels { get; private set; } = new ExecutionerShapes.Model[0];
        public ExecutionerShapes.Model[] StakeModels { get; private set; } = new ExecutionerShapes.Model[0];

        public override bool EngagedWithHero => !IsDead && HasTarget
            && (Current != State.Walk || (Mathf.Abs(target.Position.x - transform.position.x) < SightRange
                                          && Mathf.Abs(target.Position.y - transform.position.y) < 4f));
        public override int CrimsonWorth => 34;

        float stateTime, turnTimer, fall, lastX, moving, phase, rageLeft;
        float sentenceTimer = 2f, chargeTimer = 4f, bladeTimer;
        int nextHeavy, lastStepSign;
        bool secondVerdict, pendingRoar, struckThisMove;

        Transform visual, axe;
        Vector3 axeAxis, axeEdge;   // (v0.168: the edge from the blade's own shape - a fixed "back" lay along the haft, and the blade turned anyhow)
        // (v0.216.7) the axe's handle, measured when the prefab is built (in the game the model's mesh cannot be read)
        [SerializeField] HeldProp.Handle axeHandle;
        HeldBlade blade;
        readonly HandOver handOver = new HandOver();
        BossRig rig = BossRig.Empty;
        CreaturePose posed;
        float legL, legR, kneeL, kneeR;
        // (v0.145: not readonly - a struct: Step ran on a copy, his body never turned and he struck facing away)
        CreatureTurn turn = new CreatureTurn(1);

        protected override void Awake()
        {
            maxHealth = MaxHealth;
            contactDamage = 0.5f;
            base.Awake();
            GetComponent<CapsuleCollider>().isTrigger = true;
            visual = CreatureParts.Find(transform, "Visual");
            axe = visual != null ? CreatureParts.Find(visual, "Axe") : null;
            if (axe != null) { axe.SetParent(visual, true); axeAxis = HeldProp.LongAxis(axe, signed: false); axeEdge = HeldProp.BladeAxis(axe, axeAxis); }
            if (axe != null && !axeHandle.found)
            {
                // (v0.224.0) measured, the spike behind the head reads as the edge (the haft leans in the mesh): the crescent is
                // the other side (the level kit bakes it so)
                axeHandle = HeldProp.HandleOf(axe);
                axeHandle.edge = -axeHandle.edge;
            }
            // (v0.227.3, the user: "proč je na tom prvním obrázku zase sekera ostřím nahoru?") between the blows never
            // the edge up, as the Butcher's cleaver (v0.218.3)
            blade = new HeldBlade(axe, axeHandle, false, AxeHeadAt(axe, axeHandle)) { FaceView = 0.6f, NoEdgeUp = true };
            if (visual != null)
                foreach (var r in visual.GetComponentsInChildren<Renderer>(true))
                    foreach (var m in r.sharedMaterials)
                        if (m != null && CrimsonMaterial == null && m.name.Contains("Crimson")) CrimsonMaterial = m;
            SetupRig();
            var model = visual != null ? CreatureParts.Find(visual, "Model") : null;
            BladeModels = ExecutionerShapes.Models(model, "Guillotine", ExecutionerShapes.BladeKinds);
            StakeModels = ExecutionerShapes.Models(model, "Stakes", ExecutionerShapes.StakeKinds);
            moves = new MotionTrack(model, Moves, MoveTwist, MoveSpread);
            lastX = transform.position.x;
        }

        // ------------------------------------------------------------------ (v0.220.0) captured moves

        /// <summary>(v0.220.0, the user: "tak to použij na pohyby bossů a nepřátel. U všech") His moves as captured (Meshy
        /// text-to-motion, baked by the level kit from Art/Mocap/meshy/executioner): verdict, sweep, sentence, charge,
        /// stunned, spent, roar. Without them he is posed by hand as before.</summary>
        public BakedMotion[] Moves;
        /// <summary>Whether the captured moves are played (tests and clips compare them off).</summary>
        public static bool UsesCapturedMoves = true;
        /// <summary>(v0.220.0) How much of the captured trunk's turn and of the arms' reach into the scene's depth he takes
        /// (as the Reaper, v0.217.1: seen from the side a blow swung round the body hides the weapon behind it).</summary>
        public const float MoveTwist = 0.6f, MoveSpread = 0.4f;
        /// <summary>(v0.220.0) How much of the haft's reach into the scene's depth is kept in a captured move.</summary>
        public const float AxeDepth = 0.35f;
        /// <summary>(v0.227.1) The axe laid near the picture's plane before its edge is turned (off: as the captured move holds it).</summary>
        public static bool KeepAxeInPlane = true;
        /// <summary>(v0.220.0) How far apart his fists are while both hold the haft in a captured move, metres: wholly
        /// within x, no longer beyond y.</summary>
        public static readonly Vector2 TwoHandsApart = new Vector2(0.6f, 0.95f);
        /// <summary>(v0.220.0) How far on through the move the recovery after a blow runs, s: the clip's follow-through
        /// whipped the axe's head round at 20 m/s as it let go of him.</summary>
        public const float RecoverRunOn = 0.25f;
        MotionTrack moves;
        string lastMove; float lastMoveT;
        /// <summary>The captured move on him now (its name), and how much of it, 0-1.</summary>
        public string MoveNow => moves != null && moves.Current != null && moves.Weight > 0f ? moves.Current.name : null;
        public float MoveWeight => moves != null ? moves.Weight : 0f;
        /// <summary>(v0.220.0) How much the captured move has his arms, 0-1.</summary>
        public float MoveArms => moves != null ? moves.Weight * moves.Arms : 0f;
        /// <summary>(v0.220.0) The moves played with his own arms (posed by hand, the axe kept in sight).</summary>
        static bool OwnArms(string move) => move == "sweep" || move == "sentence";

        /// <summary>(v0.220.0) Which captured move each state plays and where in it, by the move's measured beats: the
        /// wind-up up to the blow, the blow itself, the recovery after it running the move out.</summary>
        void CapturedMove(float dt)
        {
            if (moves == null || moves.Count == 0) return;
            BakedMotion m = null;
            float t = 0f, want = 1f, p = Progress();
            switch (Current)
            {
                // (the wind-ups from the clip's start: its first half second, taken for the figure settling, was the verdict's lift)
                case State.VerdictWindup: if ((m = moves["verdict"]) != null) t = Mathf.Lerp(0f, m.strikeFrom, p); break;
                case State.Verdict: if ((m = moves["verdict"]) != null) t = Mathf.Lerp(m.strikeFrom, m.strikeTo, p); break;
                // (v0.243.0: held at the strike, the axe in the floor - run on toward the move's end, the arms rose and the
                // stuck axe rose 0.6 m off the floor for 0.7 s before it sank again)
                case State.Stuck: if ((m = moves["verdict"]) != null) t = m.strikeTo; break;
                case State.SweepWindup: if ((m = moves["sweep"]) != null) t = Mathf.Lerp(0f, m.strikeFrom, p); break;
                // (to halfway down from the fastest: the slow end trailed the edge, 50 deg off the way the head went)
                case State.Sweep: if ((m = moves["sweep"]) != null) t = Mathf.Lerp(m.strikeFrom, Mathf.Lerp(m.strikeAt, m.strikeTo, 0.5f), p); break;
                case State.SentenceWindup: if ((m = moves["sentence"]) != null) t = Mathf.Lerp(m.moveFrom, m.strikeTo, p); break;
                case State.Sentence: if ((m = moves["sentence"]) != null) t = Mathf.Lerp(m.strikeTo, Mathf.Lerp(m.strikeTo, m.Length, 0.6f), p); break;
                case State.ChargeWindup: if ((m = moves["charge"]) != null) t = m.leadIn + 0.4f * p; break;
                case State.Charge: if ((m = moves["charge"]) != null) t = Mathf.Lerp(m.leadIn + 0.4f, Mathf.Min(m.Length, m.leadIn + 0.4f + ChargeTime), p); break;
                case State.Stunned: if ((m = moves["stunned"]) != null) t = Mathf.Lerp(m.leadIn, m.Length, p); break;
                case State.Spent: if ((m = moves["spent"]) != null) t = Mathf.Lerp(m.leadIn, m.Length, p); break;
                case State.Roar: if ((m = moves["roar"]) != null) t = Mathf.Lerp(m.leadIn, m.Length, p); break;
                // (v0.243.0) his decree: the verdict's lift, its blow and the axe left in the floor
                case State.Decree:
                    if ((m = moves["verdict"]) != null)
                    {
                        // (held where it struck, the axe in the floor, to the end: run on toward the verdict's end the arms
                        // rose with it and the axe rose 0.33 m off the floor for half a second before it sank again; swung on
                        // past the strike the fists dropped and the axe hung down by his leg mid-blow)
                        t = stateTime < DecreeLift ? Mathf.Lerp(0f, m.strikeFrom, stateTime / DecreeLift)
                          : Mathf.Lerp(m.strikeFrom, m.strikeTo, Mathf.InverseLerp(DecreeLift, DecreeAt, stateTime));
                    }
                    break;
                case State.Recover:
                    // the move he was in runs out, and lets go of him
                    if ((m = moves[lastMove]) != null)
                    {
                        t = Mathf.Lerp(lastMoveT, Mathf.Min(m.Length, lastMoveT + RecoverRunOn), p);
                        want = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.2f, 1f, p));
                    }
                    break;
            }
            if (Current != State.Recover) { lastMove = m != null ? m.name : null; lastMoveT = t; }
            if (m == null) want = 0f;
            // (v0.220.0, the user: "tak to oprav") the sweep and the sentence with his own arms: the captured ones swung the
            // axe into the scene's depth and hung it down behind him, out of sight and its edge trailing (40 deg off the way
            // its head went) - the trunk, the head and the stance stay the captured move's
            moves.DriveArms(m != null && OwnArms(m.name) ? 0f : 1f, dt);
            moves.Drive(UsesCapturedMoves ? m : null, t, want, AxeInRight < 0.5f, dt);
            moves.Apply();
        }

        void SetupRig()
        {
            rig = BossRig.Build(visual);
        }

        protected override void OnEnable() { base.OnEnable(); Active = this; }
        protected override void OnDisable() { base.OnDisable(); if (Active == this) Active = null; }

        // ------------------------------------------------------------------ the fight

        protected override void Tick(float dt)
        {
            if (IsDead) return;
            stateTime += dt;
            sentenceTimer -= dt; chargeTimer -= dt;
            CheckPhase();
            // his wrath: raging it burns out (fed by every blow), and burnt out he is spent
            if (rageLeft > 0f)
            {
                rageLeft -= dt;
                if (rageLeft <= 0f)
                {
                    rageLeft = 0f;
                    Wrath = Phase >= 3 ? WrathMax * 0.5f : 0f;
                    if (Current != State.Roar) Enter(State.Spent);
                }
            }
            var pos = transform.position;
            float dx = HasTarget ? target.Position.x - pos.x : 0f;
            // (v0.243.0, as the other bosses since v0.239.0) once the fight is on he knows the hero anywhere in his hall
            bool sees = HasTarget && (Mathf.Abs(dx) < SightRange || (fightOn && Mathf.Abs(dx) < ArenaWaves.HallSight))
                        && Mathf.Abs(target.Position.y - pos.y) < 4f;
            int want = sees ? (dx >= 0f ? 1 : -1) : Facing;
            if (want != Facing && Current == State.Walk)
            {
                turnTimer += dt;
                if (turnTimer >= TurnTime / Tempo) { Facing = want; turnTimer = 0f; }
            }
            else turnTimer = 0f;

            // under half his life the blades fall on the hero now and then - (v0.247.0) never while his decree is in the
            // hall, nor right after it
            waves.Tick(dt);
            if (bladesIn >= 0f && (bladesIn -= dt) <= 0f)
            {
                // (v0.248.0) his blades after his stakes: their gaps by where the hero stands now - placed at the decree,
                // they left their gap where he had stood some seconds before, however far he had run meanwhile
                bladesIn = -1f;
                if (HasTarget)
                {
                    var at = transform.position;
                    ArenaWaves.Hall(at, out float hallLeft, out float hallRight);
                    Guillotines(at.x, hallLeft, hallRight, at.y, 0f);
                }
            }
            if (Phase >= 2 && EngagedWithHero && Current != State.Roar && waves.Quiet >= ArenaWaves.AloneAfter)
            {
                bladeTimer -= dt;
                if (bladeTimer <= 0f) { bladeTimer = BladeEvery; SentenceMark.Pass(BladeFollow, SentenceLock, SentenceDamage, gameObject, CrimsonMaterial); }
            }

            float vx = 0f;
            switch (Current)
            {
                case State.Walk:
                {
                    if (pendingRoar) { pendingRoar = false; Enter(State.Roar); break; }
                    if (fightOn && waveTimer <= 0f && HasTarget) { Enter(State.Decree); break; }
                    var sit = new ExecutionerLogic.Situation
                    {
                        facesHero = sees && want == Facing, distance = Mathf.Abs(dx), heroAbove = HasTarget ? target.Position.y - pos.y : 0f,
                        sentenceReady = sentenceTimer <= 0f, chargeReady = chargeTimer <= 0f,
                    };
                    // (v0.247.0) while his decree is at the hero he starts no blow at him: one thing to answer at a time
                    var next = HasTarget && waves.Presses(target.Position.x) ? State.Walk : ExecutionerLogic.Choose(sit, ref nextHeavy);
                    if (next != State.Walk) Enter(next);
                    else if (turnTimer <= 0f && sees && Mathf.Abs(dx) > 2.4f) vx = Facing * WalkSpeed * (Raging ? 1.4f : 1f);
                    break;
                }
                case State.VerdictWindup:
                    if (stateTime >= VerdictWindupTime * (secondVerdict ? 0.55f : 1f) / Tempo) Enter(State.Verdict);
                    break;
                case State.Verdict:
                {
                    float t = stateTime / VerdictTime;
                    vx = Facing * 2.5f * (1f - Mathf.Clamp01(t));
                    if (t > 0.5f && !struckThisMove)
                    {
                        // the blade comes down before him; its shock runs on along the floor
                        if (TouchDamage(pos + new Vector3(Facing * VerdictReach * 0.72f, 1f, 0f), 1.15f, VerdictDamage, new Vector2(Facing * 8f, 7f), DamageKind.Crush)
                            || TouchDamage(pos + new Vector3(Facing * (VerdictReach + 0.5f), 0.3f, 0f), 0.8f, VerdictDamage * 0.4f, new Vector2(Facing * 6f, 7f), DamageKind.Crush))
                            struckThisMove = true;
                    }
                    if (stateTime >= VerdictTime)
                    {
                        CombatFx.Shake(0.6f);
                        CombatFx.Burst(pos + new Vector3(Facing * VerdictReach * 0.8f, 0.05f, 0f), Vector2.up, CombatFx.Ink, 44, 6f);
                        GameSound.Play(Cue.AxeBite);
                        // raging, he tears it free at once and strikes again
                        if (Raging && !secondVerdict) { secondVerdict = true; Enter(State.VerdictWindup); }
                        else { secondVerdict = false; Enter(State.Stuck); }
                    }
                    break;
                }
                case State.Stuck:
                    if (stateTime >= StuckTime) Enter(State.Recover);
                    break;
                case State.SweepWindup:
                    if (stateTime >= SweepWindupTime / Tempo) Enter(State.Sweep);
                    break;
                case State.Sweep:
                {
                    float t = stateTime / SweepTime;
                    vx = Facing * 1.8f * (1f - Mathf.Clamp01(t));
                    if (t > 0.25f && t < 0.85f && !struckThisMove)
                        struckThisMove = TouchDamage(pos + new Vector3(Facing * SweepReach * 0.78f, 0.75f, 0f), 1.0f, SweepDamage, new Vector2(Facing * 10f, 3f), DamageKind.Slash);
                    if (stateTime >= SweepTime) Enter(State.Recover);
                    break;
                }
                case State.SentenceWindup:
                    if (stateTime >= SentenceWindupTime / Tempo)
                    {
                        SentenceMark.Pass(SentenceFollow, SentenceLock, SentenceDamage, gameObject, CrimsonMaterial);
                        if (Phase >= 3) SentenceMark.Pass(SentenceFollow * 0.6f, SentenceLock, SentenceDamage, gameObject, CrimsonMaterial, Facing * -2.6f);
                        Enter(State.Sentence);
                    }
                    break;
                case State.Sentence:
                    // pointing the axe at the condemned while the mark follows him
                    if (stateTime >= SentenceFollow + SentenceLock) Enter(State.Recover);
                    break;
                case State.ChargeWindup:
                    if (stateTime >= ChargeWindupTime / Tempo) Enter(State.Charge);
                    break;
                case State.Charge:
                {
                    vx = Facing * ChargeSpeed * (Raging ? 1.15f : 1f);
                    if (!struckThisMove)
                        struckThisMove = TouchDamage(pos + new Vector3(Facing * 0.9f, 1.3f, 0f), 1.0f, ChargeDamage, new Vector2(Facing * 12f, 6f), DamageKind.Crush);
                    // into a wall: stunned; past the hero far enough or long enough: he stops
                    float want_ = vx * dt;
                    float got = BodyStep(pos, want_);
                    if (Mathf.Abs(got) < Mathf.Abs(want_) * 0.4f)
                    {
                        CombatFx.Shake(0.7f);
                        CombatFx.Burst(pos + new Vector3(Facing * 0.9f, 1.6f, 0f), new Vector2(-Facing, 0.5f), CombatFx.Spark, 30, 6f);
                        GameSound.Play(Cue.AxeBite, 0.8f);
                        Enter(State.Stunned);
                        vx = 0f;
                        break;
                    }
                    pos.x += got;
                    vx = 0f;   // (moved here already)
                    bool past = HasTarget && (target.Position.x - pos.x) * Facing < -3f;
                    if (stateTime >= ChargeTime || past) Enter(State.Recover);
                    break;
                }
                case State.Stunned:
                    if (stateTime >= StunTime) Enter(State.Recover);
                    break;
                case State.Recover:
                    if (stateTime >= RecoverTime / Tempo) Enter(State.Walk);
                    break;
                case State.Spent:
                    if (stateTime >= SpentTime) Enter(State.Recover);
                    break;
                case State.Roar:
                    if (stateTime >= 0.3f && stateTime - Time.deltaTime < 0.3f)
                    {
                        CombatFx.Shake(0.7f);
                        CombatFx.Burst(pos + Vector3.up * 2.6f, Vector2.up, CombatFx.Crimson, 50, 6f);
                        if (HasTarget && Mathf.Abs(dx) < 3.2f) Shove(new Vector2(Mathf.Sign(dx == 0f ? Facing : dx) * 11f, 5f));
                    }
                    if (stateTime >= RoarTime) Enter(State.Walk);
                    break;
                // ---- v0.243.0
                case State.Decree:
                {
                    float b = Mathf.InverseLerp(DecreeLift, DecreeAt, stateTime);
                    if (b > 0f && b < 1f) vx = Facing * 2f * (1f - b);
                    if (stateTime >= DecreeLift && stateTime - dt < DecreeLift) GameSound.Play(Cue.AxeSwing);
                    if (!decreed && stateTime >= DecreeAt)
                    {
                        // the axe bites the floor before him: his decree goes out from there
                        decreed = true;
                        float bite = pos.x + Facing * DecreeBite;
                        TouchDamage(new Vector3(bite, pos.y + 0.6f, pos.z), 0.9f, VerdictDamage * 0.6f, new Vector2(Facing * 6f, 7f), DamageKind.Crush);
                        CombatFx.Shake(0.55f);
                        CombatFx.Burst(new Vector3(bite, pos.y + 0.05f, pos.z), Vector2.up, CombatFx.Ink, 36, 6f);
                        CombatFx.Burst(new Vector3(bite, pos.y + 0.05f, pos.z), Vector2.up, CombatFx.Crimson, 18, 5f);
                        GameSound.Play(Cue.AxeBite);
                        CallWave(bite);
                    }
                    if (stateTime >= DecreeTime) Enter(State.Recover);
                    break;
                }
            }
            if (EngagedWithHero) fightOn = true;
            // (v0.247.0) the hall rests between his decrees: the count to the next runs once the last is over
            if (fightOn && Current != State.Decree && !waves.Live) waveTimer -= dt;

            // he walks on the ground, never off a ledge, and his whole body stops at a wall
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
            if (Current != State.Stuck && Current != State.Stunned && Current != State.Spent && Current != State.Charge)
                TouchDamage(pos + Vector3.up * 1.2f, 0.7f, contactDamage, new Vector2(Mathf.Sign(dx == 0f ? Facing : dx) * 6f, 3f));
        }

        void Shove(Vector2 velocity)
        {
            if (!target.IsValid) return;
            var pc = target.Health.GetComponent<CrimsonVeil.Player.PlayerController>();
            if (pc != null && pc.Motor != null) pc.Motor.ApplyKnockback(velocity, 0.3f);
        }

        void Enter(State s)
        {
            if (s == State.SentenceWindup) sentenceTimer = SentenceCooldown;
            if (s == State.ChargeWindup) chargeTimer = ChargeCooldown;
            if (s == State.Roar) GameSound.Play(Cue.ExecutionerRage);
            if (s == State.Verdict || s == State.Sweep) GameSound.Play(Cue.AxeSwing);
            if (s == State.SentenceWindup) GameSound.Play(Cue.AxeSwing, 0.5f);
            if (s == State.ChargeWindup) GameSound.Play(Cue.ExecutionerRage, 0.55f);
            if (s == State.Spent) GameSound.Play(Cue.SpentGasp);
            if (s == State.Spent) { CombatFx.Burst(transform.position + Vector3.up * 1.6f, Vector2.up, CombatFx.Ink, 24, 3f); }
            if (s == State.Stunned) Wrath = Mathf.Max(0f, Wrath - 1f);
            if (s == State.Decree || s == State.Stuck) bitHaft = Vector3.zero;
            if (s == State.Decree)
            {
                // (v0.243.0) the axe raised to the ceiling, a bell tolling: his decree
                waveTimer = ExecutionerLogic.WaveEvery(Phase);
                decreed = false;
                GameSound.Play(Cue.SentenceToll, 0.8f);
                CombatFx.Telegraph(transform.position + new Vector3(-Facing * 0.3f, 3.9f, 0f));
            }
            Current = s;
            stateTime = 0f;
            struckThisMove = false;
            var p = transform.position;
            switch (s)
            {
                case State.VerdictWindup: CombatFx.Telegraph(p + new Vector3(-Facing * 0.3f, 3.9f, 0f)); break;
                case State.SweepWindup: CombatFx.Telegraph(p + new Vector3(-Facing * 1.2f, 1.2f, 0f)); break;
                case State.SentenceWindup: CombatFx.Telegraph(p + new Vector3(Facing * 1.4f, 2.4f, 0f)); break;
                case State.ChargeWindup: CombatFx.Telegraph(p + new Vector3(0f, 3.4f, 0f)); break;
            }
        }

        bool FromFront(in DamageInfo info)
        {
            float attackerX = info.source != null ? info.source.transform.position.x : info.point.x;
            return ShieldMonkLogic.FromFront(Facing, transform.position.x, attackerX);
        }

        bool OnHead(in DamageInfo info) => info.point.y > transform.position.y + ExecutionerLogic.HeadHeight;

        /// <summary>(v0.243.0) His axe is in the floor: stuck after the verdict, or after his decree.</summary>
        bool AxeInFloor => Current == State.Stuck || (Current == State.Decree && stateTime >= DecreeAt);

        /// <summary>
        /// (v0.243.0) Whether his own decree spares the cell at <paramref name="x"/> (<paramref name="half"/> m wide each
        /// way): nothing of it comes down on him or bursts up under him - <paramref name="clear"/> m about him - nor through
        /// his axe, before him on the floor out to where it bit as he decrees and pulls it free, else held before him.
        /// Asked as each cell comes, so wherever he has walked meanwhile.
        /// </summary>
        public bool Spares(float x, float clear, float half)
        {
            float d = (x - transform.position.x) * Facing;
            float axe = AxeInFloor || Current == State.Decree || Current == State.Recover ? DecreeBite + 0.4f : 0.8f;
            return d > -clear && d < Mathf.Max(clear, axe + half);
        }

        protected override float DamageMultiplier(in DamageInfo info)
            => ExecutionerLogic.Share(FromFront(info), OnHead(info), AxeInFloor || Current == State.Stunned, Current == State.Spent);

        protected override void OnDeath()
        {
            // (v0.243.0) felled, his decree dies with him: nothing he let loose strikes after him
            GuillotineBlade.Calm(gameObject);
            Stake.Calm(gameObject);
            waves.Clear();
            bladesIn = -1f;
            base.OnDeath();
        }

        /// <summary>
        /// (v0.243.0, the user: "ty mechaniky musí vynucovat pohyb po aréně. Skrčování, uskakování, skrčený dash. Dash atd.")
        /// His decree, from where his axe bit the floor (<paramref name="bite"/>), by turns (<see cref="ExecutionerLogic.WaveFor"/>):
        /// <see cref="Rows"/> rows of guillotine blades from the ceiling one after another, each leaving its gap further on
        /// toward him (<see cref="ExecutionerLogic.GuillotineGaps"/>: run from gap to gap - crouching does not help); or
        /// stakes bursting from the floor in a wave running out from the bite to both walls (<see cref="Stake"/>: jump
        /// them or dash through as they burst) - under half his life two waves of them, one close behind the other.
        /// </summary>
        void CallWave(float bite)
        {
            if (!HasTarget) return;
            var pos = transform.position;
            ArenaWaves.Hall(pos, out float left, out float right);
            float floor = pos.y;
            LastBite = bite = Mathf.Clamp(bite, left, right);
            LastWave = ExecutionerLogic.WaveFor(Phase, waveTurn);
            waveTurn++;
            switch (LastWave)
            {
                case Wave.Guillotines: Guillotines(pos.x, left, right, floor, 0f); break;
                case Wave.Stakes: Stakes(pos.x, bite, left, right, floor, 0f); break;
                // (v0.247.0) the second sets off once the first is out of the hall - never blades over the stakes
                // (v0.248.0: and the blades are placed only then - the hall held for them meanwhile)
                case Wave.StakesThenGuillotines:
                    bladesIn = Stakes(pos.x, bite, left, right, floor, 0f) + ArenaWaves.Breather;
                    waves.Hold(bladesIn + 0.25f);
                    break;
                case Wave.GuillotinesThenStakes: Stakes(pos.x, bite, left, right, floor, Guillotines(pos.x, left, right, floor, 0f) + ArenaWaves.Breather); break;
            }
        }

        /// <summary>His rows of blades from the ceiling, each with its gap further on. Gives when the last of them is
        /// hauled out of the way, s from now (as his stakes).</summary>
        float Guillotines(float x, float left, float right, float floor, float delay)
        {
            var gaps = ExecutionerLogic.GuillotineGaps(target.Position.x, left, right, x);
            float end = delay;
            for (int row = 0; row < gaps.Length; row++)
            {
                var cells = ArenaWaves.Comb(left, right, BladeSpacing, gaps[row], GapHalf, delay + row * RowEvery);
                cells.RemoveAll(c => Spares(c.x, BladeClear, GuillotineBlade.HalfWidth));   // (not down on his own head, nor his axe)
                foreach (var c in cells)
                {
                    float y = ArenaWaves.FloorAt(c.x, floor + 1f, floor);
                    float ceiling = Mathf.Min(ArenaWaves.CeilingAt(c.x, y + 1f, y + 9f), y + 9f) - 0.1f;
                    GuillotineBlade.Release(c.x, ceiling, y, c.delay, row, gameObject, CrimsonMaterial);
                }
                end = Mathf.Max(end, waves.Add(cells, GuillotineBlade.HalfWidth, GuillotineBlade.Warning, GuillotineBlade.Lasts));
            }
            return end;
        }

        /// <summary>Stakes bursting from the floor in a wave out from <paramref name="bite"/> to both walls (two waves under
        /// half his life).</summary>
        float Stakes(float x, float bite, float left, float right, float floor, float delay)
        {
            int runs = Phase >= 2 ? 2 : 1;
            float end = delay;
            for (int w = 0; w < runs; w++)
            {
                var cells = ArenaWaves.Run(left, right, bite, StakeSpacing, StakeSpeed, delay + w * StakeSecond);
                cells.RemoveAll(c => Spares(c.x, StakeClear, Stake.HalfWidth));   // (not up through his own feet, nor his axe)
                foreach (var c in cells)
                    Stake.Burst(c.x, ArenaWaves.FloorAt(c.x, floor + 1f, floor), c.delay, gameObject, CrimsonMaterial);
                end = Mathf.Max(end, waves.Add(cells, Stake.HalfWidth, ArenaWaves.Warning, Stake.Lasts));
            }
            return end;
        }

        protected override void OnHurt(in DamageInfo info)
        {
            if (CheckPhase()) return;
            // every blow feeds his wrath; raging, it keeps the rage burning longer
            if (Raging) { rageLeft = Mathf.Min(RageLongest, rageLeft + RageFeed); return; }
            if (Current == State.Spent) return;
            Wrath = ExecutionerLogic.Fed(Wrath, info.amount);
            if (Wrath >= WrathMax) Rage();
        }

        void Rage()
        {
            Wrath = WrathMax;
            rageLeft = RageTime;
            CombatFx.Shake(0.5f);
            CombatFx.Burst(transform.position + Vector3.up * 2.4f, Vector2.up, CombatFx.Crimson, 40, 6f);
            GameSound.Play(Cue.ExecutionerRage, 0.85f);
        }

        bool CheckPhase()
        {
            int ph = ExecutionerLogic.PhaseAt(Health.Fraction);
            if (ph <= Phase || IsDead) return false;
            Phase = ph;
            bladeTimer = 1.5f;
            if (Phase >= 3) Wrath = Mathf.Max(Wrath, WrathMax * 0.5f);
            if (Current == State.Walk || Current == State.Recover) Enter(State.Roar);
            else pendingRoar = true;
            return true;
        }

        /// <summary>A shield turned his blow: a boss does not reel from it, but it angers him.</summary>
        public override void Stagger()
        {
            if (IsDead || Raging) return;
            Wrath = Mathf.Min(WrathMax, Wrath + 0.5f);
            if (Wrath >= WrathMax) Rage();
        }

        // ------------------------------------------------------------------ the body

        /// <summary>(v0.216.7) Off only to show the axe as it was held before (laid along the forearm), side by side.</summary>
        public static bool HoldsByHandle = true;

        float SideNow() => visual != null ? visual.TransformDirection(Vector3.right).x : Facing;

        /// <summary>How far the axe is in his right hand, 0-1 (v0.216.7: passed from hand to hand as he turns).</summary>
        public float AxeInRight => handOver.InRight(SideNow());
        /// <summary>Whether the axe is passing from hand to hand (v0.216.7).</summary>
        public bool HandingOver => HoldsByHandle && handOver.Passing;

        /// <summary>The axe is in the arm on the camera's side (before his body whichever way he faces).</summary>
        Transform AxeHand(out Transform forearm)
        {
            bool right = AxeInRight >= 0.5f;   // (v0.216.7: as the axe passes, not as he turns)
            forearm = right ? rig.LowerArmR : rig.LowerArmL;
            return right ? rig.HandR : rig.HandL;
        }

        /// <summary>Where the axe cuts: out along the haft from the grip, most of the way to its far end (in its measure).</summary>
        static float AxeHeadAt(Transform axe, in HeldProp.Handle h)
        {
            var mf = axe != null ? axe.GetComponent<MeshFilter>() : null;
            if (mf == null || mf.sharedMesh == null || !h.found) return 0.7f;
            var b = mf.sharedMesh.bounds;
            float far = 0f;
            for (int i = 0; i < 8; i++)
            {
                var c = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
                far = Mathf.Max(far, Vector3.Dot(c - h.grip, h.haft));
            }
            return far * 0.85f;
        }

        // ---- for tests (v0.216.7)
        public Vector3 AxeEdgeNow => blade != null ? blade.EdgeNow : Vector3.zero;
        public Vector3 AxeHaftNow => blade != null ? blade.HaftNow : Vector3.zero;
        public Vector3 AxeHeadVelocity => blade != null ? blade.HeadVelocity : Vector3.zero;
        public Vector3 AxeHeadNow => blade != null ? blade.HeadNow : Vector3.zero;
        public Vector3 AxeAwayNow => blade != null ? blade.AwayFrom(HeadPoint, Facing) : Vector3.zero;
        Vector3 HeadPoint { get { Transform head = rig?.Head?.Transform; return head != null ? head.position : transform.position + Vector3.up * 2.3f; } }
        /// <summary>Is this a blow, where the axe cuts the air?</summary>
        public static bool Cuts(State s) => s == State.Verdict || s == State.Sweep;

        float Progress()
        {
            switch (Current)
            {
                case State.VerdictWindup: return Mathf.Clamp01(stateTime / (VerdictWindupTime * (secondVerdict ? 0.55f : 1f) / Tempo));
                case State.Verdict: return Mathf.Clamp01(stateTime / VerdictTime);
                case State.Stuck: return Mathf.Clamp01(stateTime / StuckTime);
                case State.SweepWindup: return Mathf.Clamp01(stateTime / (SweepWindupTime / Tempo));
                case State.Sweep: return Mathf.Clamp01(stateTime / SweepTime);
                case State.SentenceWindup: return Mathf.Clamp01(stateTime / (SentenceWindupTime / Tempo));
                case State.Sentence: return Mathf.Clamp01(stateTime / (SentenceFollow + SentenceLock));
                case State.ChargeWindup: return Mathf.Clamp01(stateTime / (ChargeWindupTime / Tempo));
                case State.Charge: return Mathf.Clamp01(stateTime / ChargeTime);
                case State.Stunned: return Mathf.Clamp01(stateTime / StunTime);
                case State.Recover: return Mathf.Clamp01(stateTime / RecoverTime);
                case State.Spent: return Mathf.Clamp01(stateTime / SpentTime);
                case State.Roar: return Mathf.Clamp01(stateTime / RoarTime);
                case State.Decree: return Mathf.Clamp01(stateTime / DecreeTime);
                default: return 0f;
            }
        }

        void Animate(float dt)
        {
            float x = transform.position.x, moved = Mathf.Abs(x - lastX);
            lastX = x;
            moving = Mathf.Lerp(moving, dt > 0f ? Mathf.Clamp01(moved / dt / WalkSpeed) : 0f, 1f - Mathf.Exp(-6f * dt));
            phase = Mathf.Repeat(phase + moved / rig.GaitStride(ExecutionerPose.Stride), 1f);   // (v0.168: by his legs' length)
            int stepSign = Mathf.Sin(phase * Mathf.PI * 2f) >= 0f ? 1 : -1;
            if (stepSign != lastStepSign && moving > 0.4f) { GameSound.Play(Cue.BossStep, 0.85f); CombatFx.Shake(0.035f); }
            lastStepSign = stepSign;
            var pose = ExecutionerPose.Body(Current, Progress(), moving, phase, Time.time, Raging, out float thighL, out float thighR, out float knL, out float knR);
            // (v0.168) walking, the feet planted on the ground
            if (Current == State.Walk) rig.Gait(phase, moving, ref thighL, ref thighR, ref knL, ref knR, ref pose.lift);
            bool snap = Current == State.Verdict || Current == State.Sweep
                        || (Current == State.Decree && stateTime >= DecreeLift && stateTime < DecreeAt + 0.1f);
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
                visual.localRotation = turn.Step(Facing, dt, 0.4f);
                visual.localPosition = new Vector3(posed.lunge * Facing, posed.lift, 0f);
            }
            // armL/elbowL of the pose are the axe arm (on the camera's side), armR/elbowR the other
            // (v0.216.7) blended as the axe passes from hand to hand: the axe arm's pose passed to the other arm in one frame
            handOver.Step(SideNow(), dt, HoldsByHandle);
            float inR = AxeInRight;
            moves?.Restore();   // (v0.220.0)
            rig.Spine?.Set(posed.spine); rig.Chest?.Set(posed.chest); rig.Head?.Set(posed.head);
            rig.ArmR?.Set(Mathf.Lerp(posed.armR, posed.armL, inR)); rig.ElbowR?.Set(Mathf.Lerp(posed.elbowR, posed.elbowL, inR));
            rig.ArmL?.Set(Mathf.Lerp(posed.armL, posed.armR, inR)); rig.ElbowL?.Set(Mathf.Lerp(posed.elbowL, posed.elbowR, inR));
            rig.ThighL?.Set(legL); rig.ThighR?.Set(legR); rig.KneeL?.Set(-kneeL); rig.KneeR?.Set(-kneeR);
            // (v0.216.7) the wrists at their rest under the pose: the axe hand is turned below, each frame afresh
            rig.Wrist(rig.HandL, rig.LowerArmL, 0f, 0f);
            rig.Wrist(rig.HandR, rig.LowerArmR, 0f, 0f);
            CapturedMove(dt);   // (v0.220.0)
            rig.Hands?.Apply(1f, 1f, dt);
            PlaceAxe(dt);
        }

        /// <summary>(v0.216.7) How long after the axe has passed to the other hand it still eases into the new hold, s: the
        /// pass holds it as each bare fist does, the hand it reaches turns it the pose's way - it leapt 0.7 m between them.</summary>
        public const float PassEaseTime = 0.35f;
        float passEase; Vector3 lastAxePos; Quaternion lastAxeRot; bool hasLastAxe;
        /// <summary>Whether the axe is still easing into the hand it was passed to (v0.216.7).</summary>
        public bool AxeSettling => passEase > 0f;

        void EaseAxe(float dt)
        {
            if (hasLastAxe && passEase > 0f)
            {
                // (let go of gradually: cut off at once it leapt the last of the way, half a metre)
                float k = 1f - Mathf.Exp(-Mathf.Lerp(120f, 20f, passEase / PassEaseTime) * dt);
                axe.SetPositionAndRotation(Vector3.Lerp(lastAxePos, axe.position, k), Quaternion.Slerp(lastAxeRot, axe.rotation, k));
            }
            lastAxePos = axe.position; lastAxeRot = axe.rotation; hasLastAxe = true;
        }

        /// <summary>How far the wrist turns the axe the way the pose wants it, degrees (v0.216.7).</summary>
        public const float WristTurnMax = 90f;   // (v0.225.0) 180 bent the hanging hand 133 deg to stand the axe up: a crumpled stump
        /// <summary>(v0.218.3) How far off the haft's line his closed fingers lie.</summary>
        public const float FistRadius = 0.04f;
        /// <summary>(v0.216.8) How fast, in a blow, the wrist lets the wind-up's turn go, 1/s: let go at 30 the head
        /// swung round on its own at the blow's start, 30 m/s with the edge trailing.</summary>
        public const float CutAimRelease = 3f;

        void PlaceAxe(float dt)
        {
            if (axe == null) return;
            var hand = AxeHand(out var fore);
            if (hand == null) return;
            Vector3 front = new Vector3(Facing, 0f, 0f);
            Vector3 along = fore != null ? (hand.position - fore.position).normalized : Vector3.down;
            Vector3 dir, edge;
            switch (Current)
            {
                case State.VerdictWindup: case State.Verdict: case State.Stuck: case State.Decree:
                    // the haft runs on from the forearm; the edge towards the blow (forward, then down into the floor)
                    dir = along; edge = AxeInFloor ? Vector3.down : (front - Vector3.up * 0.4f).normalized; break;
                case State.SweepWindup: case State.Sweep:
                    dir = along; edge = front; break;
                case State.SentenceWindup: case State.Sentence:
                    dir = along; edge = Vector3.down; break;   // (pointed at the condemned)
                case State.Charge: case State.ChargeWindup:
                    dir = (-front * 0.9f + Vector3.down * 0.5f).normalized; edge = Vector3.down; break;   // (dragged behind him)
                default:
                    // at rest, upright before him, its blade up by his shoulder
                    dir = (Vector3.up + front * 0.15f).normalized; edge = front;
                    // (v0.227.2) where the arm hangs, up is beyond the wrist's turn: turned as far as it goes the axe hung
                    // straight down behind his leg (the roar's end) - forward and down instead, before him in the picture
                    if (Vector3.Angle(along, dir) > WristTurnMax + 10f)
                    {
                        Vector3 reach = front * 0.8f + along * 0.6f; reach.z = 0f;
                        if (reach.sqrMagnitude > 1e-4f) dir = reach.normalized;
                    }
                    break;
            }
            float above = AxeInFloor ? 0.25f : 0.02f;
            if (HoldsByHandle && axeHandle.found && rig.HasFist(hand))
            {
                bool passing = HandingOver;
                passEase = passing ? PassEaseTime : Mathf.Max(0f, passEase - dt);
                if (passing && HandOver.PassAcross(rig, axe, axeHandle, AxeInRight, false, out Vector3 between))
                {
                    blade.Reset();
                    // (v0.227.3) passed from fist to fist as he raises it for the verdict: its edge faced up (the Butcher's
                    // cleaver turns down here too)
                    if (!AxeInFloor) blade.EdgeNotUp(between);
                    HeldProp.KeepAbove(axe, between, transform.position.y, above);
                    EaseAxe(dt);
                    return;
                }
                // (v0.216.7, the user: "teď vylepši další bosse") in his fist by its handle, across it - not laid on along the
                // forearm like a stick glued on; the wrist turns it the way the pose wants, as far as a wrist goes; in a blow
                // its edge leads, between the blows it faces away from him, stuck or pointed it faces down
                // (v0.243.0: his decree's swing cuts as the verdict's; let down into the floor after it, it is carried)
                bool cuts = Cuts(Current) || (Current == State.Decree && stateTime >= DecreeLift && stateTime < DecreeAt);
                Vector3 aim = cuts ? Vector3.zero : dir;
                float rate = cuts ? CutAimRelease : 10f;
                // (v0.220.0) in a captured move the haft runs out from his chest through his fist, as a two-handed swing
                // levers it (as the Reaper's snath, v0.217.1): laid the pose's fixed way, the captured arms thrust the axe
                // along its haft and its edge could not lead (112 deg off the way its head went); dragged in the charge
                float mw = MoveArms;
                if (mw > 0f && Current != State.Charge && Current != State.ChargeWindup)
                {
                    Vector3 chest = rig.Chest != null ? rig.Chest.Transform.position : transform.position + Vector3.up * 2f;
                    Vector3 lever = rig.Grip(hand) - chest;
                    // both fists on the haft (the captured moves are two-handed): it runs from the one to the other -
                    // levered from the chest alone it pointed into the scene's depth over his head (0.87 of it)
                    var other = hand == rig.HandR ? rig.HandL : rig.HandR;
                    if (other != null && rig.HasFist(other))
                    {
                        Vector3 span = rig.Grip(other) - rig.Grip(hand);
                        float apart = span.magnitude;
                        float both = Mathf.InverseLerp(TwoHandsApart.y, TwoHandsApart.x, apart) * Mathf.InverseLerp(0.05f, 0.15f, apart);
                        if (both > 0f) lever = Vector3.Slerp(lever.normalized, span / Mathf.Max(apart, 1e-4f), both);
                    }
                    // (v0.227.2) with the arm hanging between the blows the lever ran straight down and the axe hung behind his
                    // leg (the roar's end): forward and down, before him in the picture
                    if (!cuts && lever.sqrMagnitude > 1e-4f && lever.normalized.y < -0.6f) lever += front * (0.9f * lever.magnitude);
                    lever.z = -Mathf.Abs(lever.z) * AxeDepth;   // (v0.227.1) and before him, on the camera's side: with his refitted arms it ran behind his body, out of sight
                    if (lever.sqrMagnitude > 1e-4f)
                    {
                        lever.Normalize();
                        aim = aim.sqrMagnitude > 0f ? Vector3.Slerp(aim, lever, mw) : lever;
                        rate = cuts ? 30f : 12f;
                    }
                }
                // (v0.243.0) his decree's axe left in the floor where it bit: the haft kept the way it struck, brought into
                // the picture's plane (so steeper, the floor stops it, KeepAbove). Aimed at a point 2.6 m before him it was
                // levered up out of the floor, 0.33 m, as his decree went out.
                if (AxeInFloor)   // (and his verdict's, stuck)
                {
                    if (bitHaft == Vector3.zero) { Vector3 h = blade.HaftNow; bitHaft = new Vector3(h.x, Mathf.Min(h.y, -0.2f), 0f).normalized; }
                    aim = bitHaft; rate = 30f;   // (driven in by the blow, not eased)
                }
                blade.AimHaft(rig, hand, fore, aim, WristTurnMax, dt, rate);
                blade.TowardFoe = true;
                HeldProp.HoldByHandle(axe, axeHandle, rig.Grip(hand), rig.Fist(hand), axeAxis, axeEdge);
                // (pointing it at the condemned the axe is held up by his head: its edge away from him, not down at it)
                bool down = AxeInFloor || Current == State.ChargeWindup || Current == State.Charge;
                // (v0.227.1) first near the picture's plane, as the jester's and the doctor's props: with his refitted arms the
                // sweep and the roar held the axe out into the depth, behind his body
                // (before the edge is turned: after it, it turned the edge back into the depth)
                // (never so far that the haft lies along his forearm: a fist holds it across)
                {
                    Vector3 h0 = blade.HaftNow, flat = new Vector3(h0.x, h0.y, h0.z * AxeDepth);
                    Vector3 foreLine = fore != null ? (hand.position - fore.position).normalized : Vector3.zero;
                    float offLine = foreLine.sqrMagnitude > 0.5f && flat.sqrMagnitude > 1e-6f ? Vector3.Angle(flat.normalized, foreLine) : 90f;
                    // (not walking nor in the verdict: there the captured move holds it in sight, and laid flat the haft ran along his forearm)
                    bool planeHere = Current != State.Walk && Current != State.VerdictWindup && Current != State.Verdict
                                     && !(Current == State.Decree && stateTime < DecreeAt);   // (v0.243.0: his decree's lift and blow as the verdict's)
                    if (KeepAxeInPlane && planeHere && Mathf.Min(offLine, 180f - offLine) > 35f) blade.KeepInPlane(rig, hand, AxeDepth);
                }
                blade.Lead(rig, hand, fore, dt, front, cuts, down ? Vector3.down : Vector3.zero, HeadPoint, Facing);
                HeldProp.KeepAbove(axe, rig.Grip(hand), transform.position.y, above);
                rig.CloseOn(hand, axe, axeHandle, FistRadius);   // (v0.218.3) the fingers round the haft
                EaseAxe(dt);
                return;
            }
            axe.SetPositionAndRotation(rig.Grip(hand), HeldProp.Lay(axeAxis, dir, axeEdge, edge));
            HeldProp.KeepAbove(axe, rig.Grip(hand), transform.position.y, above);
        }
    }

    /// <summary>The Executioner's rules, engine independent.</summary>
    public static class ExecutionerLogic
    {
        /// <summary>Above this height over his feet a blow strikes his hooded head.</summary>
        public const float HeadHeight = 2.35f;

        public struct Situation
        {
            public bool facesHero, sentenceReady, chargeReady;
            public float distance, heroAbove;
        }

        /// <summary>
        /// What he starts while walking, facing the hero: within the axe's reach the verdict and the sweep in turn (the
        /// sweep alone for a hero up close); from afar the sentence when it is ready, else the charge on the level; else he
        /// walks on.
        /// </summary>
        public static Executioner.State Choose(Situation s, ref int nextHeavy)
        {
            if (!s.facesHero) return Executioner.State.Walk;
            if (s.distance < Executioner.VerdictReach && s.heroAbove < 2.2f)
            {
                if (s.distance < 1.3f) return Executioner.State.SweepWindup;
                nextHeavy = 1 - nextHeavy;
                return nextHeavy == 1 ? Executioner.State.VerdictWindup : Executioner.State.SweepWindup;
            }
            if (s.sentenceReady && s.distance >= 4f && s.distance < Executioner.SightRange) return Executioner.State.SentenceWindup;
            if (s.chargeReady && s.distance >= 5f && s.distance < Executioner.SightRange && Mathf.Abs(s.heroAbove) < 1f) return Executioner.State.ChargeWindup;
            return Executioner.State.Walk;
        }

        /// <summary>How much of a blow he takes: his head the most, his back a quarter more; stuck or stunned he is open,
        /// spent he takes double.</summary>
        public static float Share(bool fromFront, bool onHead, bool open, bool spent)
        {
            float s = onHead ? Executioner.HeadShare : (fromFront ? 1f : Executioner.BackShare);
            if (open) s *= Executioner.OpenShare;
            if (spent) s *= Executioner.SpentShare;
            return s;
        }

        /// <summary>His wrath after a blow of <paramref name="amount"/>: each blow one, a heavy one more.</summary>
        public static float Fed(float wrath, float amount) => Mathf.Min(Executioner.WrathMax, wrath + 1f + Mathf.Max(0f, amount - 1f) * 0.5f);

        public static int PhaseAt(float life) => life <= Executioner.LastAt ? 3 : life <= Executioner.BladesAt ? 2 : 1;

        /// <summary>(v0.243.0) How long between his decrees in each phase - (v0.247.0) counted once his last decree is out
        /// of the hall (<see cref="ArenaWaves.Rest"/>).</summary>
        public static float WaveEvery(int phase) => ArenaWaves.Rest(phase);

        /// <summary>(v0.243.0) What his <paramref name="turn"/>-th decree lets loose: guillotines and stakes by turns; under
        /// half his life also both, one after the other; under a fifth always both.</summary>
        public static Executioner.Wave WaveFor(int phase, int turn)
        {
            if (phase >= 3) return (turn & 1) == 0 ? Executioner.Wave.StakesThenGuillotines : Executioner.Wave.GuillotinesThenStakes;
            if (phase >= 2)
            {
                int k = ((turn % 3) + 3) % 3;
                return k == 0 ? Executioner.Wave.StakesThenGuillotines : k == 1 ? Executioner.Wave.Guillotines : Executioner.Wave.Stakes;
            }
            return (turn & 1) == 0 ? Executioner.Wave.Guillotines : Executioner.Wave.Stakes;
        }

        /// <summary>
        /// (v0.243.0) Where each of his rows of blades leaves its gap: the first some way from the hero, on his side away
        /// from the Executioner (<see cref="ArenaWaves.GapFor"/>); each next one <see cref="Executioner.GapStep"/> m on
        /// toward him - no standing off - but never within <see cref="Executioner.GapNearHim"/> m of him (then back the
        /// other way), and always within the hall.
        /// </summary>
        public static float[] GuillotineGaps(float heroX, float left, float right, float bossX)
            => ArenaWaves.Gaps(Executioner.Rows, heroX, left, right, bossX, Executioner.GapHalf, Executioner.GapReach, Executioner.GapStep, Executioner.GapNearHim);
    }

    /// <summary>His body's poses (angles in degrees; armL is the axe arm).</summary>
    public static class ExecutionerPose
    {
        public const float Stride = 1.8f;

        static float Ease(float t) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
        static float Snap(float t) { t = Mathf.Clamp01(t); return 1f - (1f - t) * (1f - t) * (1f - t); }

        public static CreaturePose Body(Executioner.State s, float t, float moving, float phase, float time, bool raging,
                                        out float thighL, out float thighR, out float kneeL, out float kneeR)
        {
            if (s == Executioner.State.Decree)
            {
                // (v0.243.0) his decree is the verdict, quicker: the axe raised high, brought down, left in the floor
                float u = t * Executioner.DecreeTime;
                if (u < Executioner.DecreeLift) return Body(Executioner.State.VerdictWindup, u / Executioner.DecreeLift / 1.25f, moving, phase, time, raging, out thighL, out thighR, out kneeL, out kneeR);
                if (u < Executioner.DecreeAt) return Body(Executioner.State.Verdict, Mathf.InverseLerp(Executioner.DecreeLift, Executioner.DecreeAt, u), moving, phase, time, raging, out thighL, out thighR, out kneeL, out kneeR);
                return Body(Executioner.State.Stuck, Mathf.InverseLerp(Executioner.DecreeAt, Executioner.DecreeTime, u), moving, phase, time, raging, out thighL, out thighR, out kneeL, out kneeR);
            }
            float step = Mathf.Sin(phase * Mathf.PI * 2f);
            float plant = Mathf.Abs(step);
            float breathe = Mathf.Sin(time * (raging ? 3.2f : 1.0f));
            moving = Mathf.Clamp01(moving);
            var p = new CreaturePose
            {
                // at rest: the axe held upright before him, the other hand hanging; raging, he heaves for breath
                spine = 6f + breathe * (raging ? 4f : 1.5f), chest = 3f, head = -4f + plant * 2f * moving,
                armL = 38f - step * 8f * moving, elbowL = 88f,
                armR = 8f + step * 16f * moving, elbowR = 22f,
                lift = (plant - 0.6f) * 0.08f * moving,
            };
            thighL = 22f * step * moving; thighR = -22f * step * moving;
            kneeL = 24f * Mathf.Max(0f, -step) * moving + 6f; kneeR = 24f * Mathf.Max(0f, step) * moving + 6f;
            switch (s)
            {
                case Executioner.State.VerdictWindup:
                {
                    // both rig.Hands up, the axe raised high behind his head, rocking back on his heels
                    float w = Ease(t * 1.25f);
                    float tremble = Mathf.Sin(time * 38f) * 2.5f * Ease((t - 0.6f) / 0.3f);
                    p.spine = Mathf.Lerp(p.spine, -16f, w); p.chest = Mathf.Lerp(3f, -10f, w); p.head = Mathf.Lerp(-4f, 12f, w);
                    p.armL = Mathf.Lerp(p.armL, 172f, w) + tremble; p.elbowL = Mathf.Lerp(88f, 40f, w);
                    p.armR = Mathf.Lerp(p.armR, 160f, w) + tremble; p.elbowR = Mathf.Lerp(22f, 55f, w);
                    p.lift = 0.07f * w; p.lunge = -0.25f * w;
                    thighL = Mathf.Lerp(thighL, 20f, w); thighR = Mathf.Lerp(thighR, -18f, w);
                    break;
                }
                case Executioner.State.Verdict:
                {
                    float b = Snap(t / 0.8f);
                    p.spine = Mathf.Lerp(-16f, 36f, b); p.chest = Mathf.Lerp(-10f, 14f, b); p.head = Mathf.Lerp(12f, -12f, b);
                    p.armL = Mathf.Lerp(172f, 28f, b); p.elbowL = Mathf.Lerp(40f, 4f, b);
                    p.armR = Mathf.Lerp(160f, 40f, b); p.elbowR = Mathf.Lerp(55f, 20f, b);
                    p.lift = Mathf.Lerp(0.07f, -0.22f, b); p.lunge = Mathf.Lerp(-0.25f, 0.55f, b);
                    thighL = Mathf.Lerp(20f, 38f, b); thighR = Mathf.Lerp(-18f, -24f, b); kneeL = Mathf.Lerp(6f, 40f, b); kneeR = 20f;
                    break;
                }
                case Executioner.State.Stuck:
                {
                    float heave = Mathf.Max(0f, Mathf.Sin(t * Mathf.PI * 5f));
                    p.spine = 36f - 8f * heave; p.chest = 14f; p.head = -6f;
                    p.armL = 28f - 6f * heave; p.elbowL = 4f + 12f * heave;
                    p.armR = 40f - 6f * heave; p.elbowR = 20f + 10f * heave;
                    p.lift = -0.22f + 0.04f * heave; p.lunge = 0.55f;
                    thighL = 38f; thighR = -24f; kneeL = 40f; kneeR = 20f;
                    break;
                }
                case Executioner.State.SweepWindup:
                {
                    float w = Ease(t * 1.4f);
                    p.spine = Mathf.Lerp(p.spine, -8f, w); p.chest = Mathf.Lerp(3f, -8f, w);
                    p.armL = Mathf.Lerp(p.armL, -80f, w); p.elbowL = Mathf.Lerp(88f, 15f, w);
                    p.armR = Mathf.Lerp(p.armR, -60f, w); p.elbowR = Mathf.Lerp(22f, 30f, w);
                    p.lift = -0.12f * w; p.lunge = -0.2f * w;
                    kneeL = Mathf.Lerp(kneeL, 30f, w); kneeR = Mathf.Lerp(kneeR, 30f, w);
                    break;
                }
                case Executioner.State.Sweep:
                {
                    float b = Snap(t / 0.85f);
                    p.spine = Mathf.Lerp(-8f, 24f, b); p.chest = Mathf.Lerp(-8f, 8f, b);
                    p.armL = Mathf.Lerp(-80f, 70f, b); p.elbowL = Mathf.Lerp(15f, 4f, b);
                    p.armR = Mathf.Lerp(-60f, 50f, b); p.elbowR = Mathf.Lerp(30f, 10f, b);
                    p.lift = -0.12f; p.lunge = Mathf.Lerp(-0.2f, 0.45f, b);
                    thighL = Mathf.Lerp(thighL, 28f, b); kneeL = 30f; kneeR = 30f;
                    break;
                }
                case Executioner.State.SentenceWindup:
                case Executioner.State.Sentence:
                {
                    // the axe pointed at the condemned, straight-armed, the head cocked
                    float w = Ease(s == Executioner.State.SentenceWindup ? t * 1.5f : 1f);
                    p.spine = Mathf.Lerp(p.spine, -4f, w); p.chest = Mathf.Lerp(3f, -4f, w); p.head = Mathf.Lerp(-4f, 6f, w);
                    p.armL = Mathf.Lerp(p.armL, 92f, w); p.elbowL = Mathf.Lerp(88f, 4f, w);
                    p.armR = Mathf.Lerp(p.armR, -10f, w);
                    break;
                }
                case Executioner.State.ChargeWindup:
                {
                    float w = Ease(t * 1.3f);
                    p.spine = Mathf.Lerp(p.spine, 30f, w); p.chest = Mathf.Lerp(3f, 12f, w); p.head = Mathf.Lerp(-4f, -20f, w);
                    p.armL = Mathf.Lerp(p.armL, -40f, w); p.elbowL = Mathf.Lerp(88f, 20f, w);
                    p.armR = Mathf.Lerp(p.armR, 30f, w); p.elbowR = 60f;
                    p.lift = -0.15f * w; p.lunge = -0.15f * w;
                    kneeL = Mathf.Lerp(kneeL, 35f, w); kneeR = Mathf.Lerp(kneeR, 35f, w);
                    break;
                }
                case Executioner.State.Charge:
                {
                    float run = Mathf.Sin(time * 14f);
                    p.spine = 34f; p.chest = 12f; p.head = -22f;
                    p.armL = -40f; p.elbowL = 20f; p.armR = 30f + run * 25f; p.elbowR = 60f;
                    p.lunge = 0.15f; p.lift = Mathf.Abs(run) * 0.06f;
                    thighL = 40f * run; thighR = -40f * run; kneeL = 40f * Mathf.Max(0f, -run) + 10f; kneeR = 40f * Mathf.Max(0f, run) + 10f;
                    break;
                }
                case Executioner.State.Stunned:
                {
                    // thrown back from the wall, reeling, the axe hanging
                    float reel = Mathf.Sin(t * Mathf.PI * 4f);
                    p.spine = -10f + reel * 6f; p.chest = -6f; p.head = 14f + reel * 8f;
                    p.armL = -10f; p.elbowL = 10f; p.armR = -20f + reel * 10f; p.elbowR = 15f;
                    p.lunge = -0.2f; p.lift = -0.05f;
                    break;
                }
                case Executioner.State.Recover:
                {
                    float w = Ease(1f - t);
                    p.spine += 10f * w; p.armL = Mathf.Lerp(p.armL, 20f, w); p.elbowL = Mathf.Lerp(p.elbowL, 20f, w);
                    break;
                }
                case Executioner.State.Spent:
                {
                    // his wrath burnt out: down on one knee, leaning on the axe, heaving
                    float heave = Mathf.Sin(time * 3.5f);
                    p.spine = 30f + heave * 4f; p.chest = 14f; p.head = -10f + heave * 3f;
                    p.armL = 30f; p.elbowL = 40f; p.armR = 20f; p.elbowR = 70f;
                    p.lift = -0.55f; p.lunge = 0.1f;
                    thighL = 80f; thighR = -10f; kneeL = 95f; kneeR = 100f;
                    break;
                }
                case Executioner.State.Roar:
                {
                    float w = Ease(t * 3f), tremble = Mathf.Sin(time * 38f) * 3f * w;
                    p.spine = Mathf.Lerp(p.spine, -24f, w) + tremble; p.chest = Mathf.Lerp(3f, -18f, w); p.head = Mathf.Lerp(-4f, -28f, w);
                    p.armL = Mathf.Lerp(p.armL, 150f, w); p.elbowL = 20f; p.armR = Mathf.Lerp(p.armR, -40f, w); p.elbowR = 10f;
                    p.lift = 0.05f * w;
                    break;
                }
            }
            return p;
        }
    }
}

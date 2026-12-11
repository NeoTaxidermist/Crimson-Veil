using System.Collections.Generic;
using UnityEngine;

namespace CrimsonVeil.Combat
{
    /// <summary>
    /// The Jester, the third boss (v0.122, the user: "šaška chci taky, tak prostě udělej obojí" - the first version of
    /// the fight proposed with his model in v0.121). Where the Butcher is weight and the Plague Doctor space, he is
    /// quickness and deceit: never still, never where he seems, and he mocks a missed blow.
    /// <para><b>Attacks</b> (each with the crimson telegraph; his bells jingle before every one):</para>
    /// <list type="bullet">
    /// <item><b>Knives</b> (<see cref="State.KnivesWindup"/>): he springs up and throws three knives in a fan at the hero.
    /// A held shield throws them back - at him (<see cref="JesterKnife"/>).</item>
    /// <item><b>Flip and stab</b> (<see cref="State.FlipWindup"/>): pressed close, he somersaults over the hero and stabs
    /// him from behind.</item>
    /// <item><b>Laugh</b> (<see cref="State.LaughWindup"/>): the head on his marotte cackles and a ring of sound runs out
    /// along the floor both ways (<see cref="LaughRing"/>): jumped over, or it stuns.</item>
    /// <item><b>Split</b> (<see cref="State.Split"/>): two shadows of him step out of him. They fight as he does, but
    /// their blows and knives are nothing and one blow scatters them; only he jingles.</item>
    /// </list>
    /// <para><b>His stage</b> (v0.242.0, <see cref="State.Conduct"/>): conducting with his marotte he sets his waves going
    /// over the whole hall - jacks out of trapdoors, sandbags, puppets at head height (<see cref="CallWave"/>).</para>
    /// <para><b>Defence</b>: the first blow after a breath of peace he cartwheels away from (<see cref="State.Dodge"/>);
    /// the second lands. His mask (<see cref="HeadShare"/>) and his back take more.</para>
    /// </summary>
    [RequireComponent(typeof(CapsuleCollider))]
    public sealed class Jester : CreatureBase, IBoss
    {
        public enum State { Walk, KnivesWindup, Knives, FlipWindup, Flip, StabWindup, Stab, LaughWindup, Laugh, Split, Dodge, Recover,
                            BoxWindup, Box, Mock,
                            // v0.242.0: he conducts his stage over the whole hall (trapdoors, sandbags, puppets)
                            Conduct }

        /// <summary>(v0.242.0) His waves: what each <see cref="State.Conduct"/> lets loose.</summary>
        public enum Wave { Trapdoors, Sandbags, Puppets, SandbagsThenPuppets, PuppetsThenTrapdoors, SandbagsThenTrapdoors }

        // ---- the numbers of the fight, in one place
        public const float MaxHealth = 16f;
        public const float WalkSpeed = 2.2f, SightRange = 13f, TurnTime = 0.2f, PreferNear = 3.5f, PreferFar = 6.5f;
        public const float KnivesWindupTime = 0.5f, KnivesTime = 0.55f, KnifeSpeed = 13f, KnifeFan = 12f, KnivesCooldown = 3.5f, JumpHeight = 1.6f;
        public const float FlipWindupTime = 0.4f, FlipTime = 0.6f, FlipHeight = 2.6f, Behind = 1.8f, FlipCooldown = 5f, FlipNear = 1.7f;
        public const float StabWindupTime = 0.35f, QuickStab = 0.2f, StabTime = 0.18f, StabReach = 1.7f, StabDamage = 1f, StabCooldown = 1f;
        public const float LaughWindupTime = 0.6f, LaughTime = 0.5f, LaughCooldown = 6f;
        public const float SplitTime = 0.6f, SplitCooldown = 14f, DecoyLife = 9f;
        public const int Decoys = 2;
        public const float DodgeTime = 0.4f, DodgeSpeed = 8f, DodgeCooldown = 2.5f, DodgeIdle = 1.2f, RecoverTime = 0.4f;
        public const float HeadHeight = 1.9f, HeadShare = 1.5f, BackShare = 1.25f, SpinCentre = 1.15f;
        // (v0.134) the jack-in-the-box; the mockery of a missed blow; the phases
        public const float BoxWindupTime = 0.45f, BoxTime = 0.4f, BoxCooldown = 9f;
        public const int MaxBoxes = 2;
        public const float MockTime = 0.6f, TauntTime = 3f, TauntSpeed = 1.4f, TauntCooldowns = 1.5f, MockCooldown = 4f, MockReach = 4f;
        public const float RageAt = 0.5f, FrenzyAt = 0.2f, RageSplitCooldown = 8f;
        // v0.242.0 (the user: "ty mechaniky musí vynucovat pohyb po aréně. Skrčování, uskakování, skrčený dash. Dash atd. Teď
        // víceméně můžu útočit na nepřátele lukem nebo bičem a nic moc se mi nestane"): his stage's waves over the whole
        // hall, once the fight is on - trapdoors springing jacks in two sets by turns, sandbags falling in a row but for a
        // gap, puppets let down to head height running out from him to both walls
        // (v0.247.0, the user: "boss fight taky musí být hratelný ... někdy dokonce oboje pošle přímo proti sobě") fair play
        // (ArenaWaves): what follows comes once what went before has left the stage, never against it; the trapdoors'
        // beat leaves time to step across
        public const float WaveFirst = 4f, ConductTime = 1.0f, ConductAt = 0.35f;
        public const float TrapSpacing = 1.7f, TrapBeat = ArenaWaves.Warning + ArenaWaves.BeatAfter, TrapClear = 0.9f;
        public const int TrapBeats = 4;
        public const float BagSpacing = 1.0f, BagGapHalf = 1.6f, BagGapReach = 3.4f, BagClear = 1.2f;
        public const float PuppetSpacing = 1.3f, PuppetSpeed = 7f, PuppetClear = 1.0f;
        float waveTimer = WaveFirst;
        int waveTurn;
        bool fightOn;
        readonly ArenaWaves.Schedule waves = new ArenaWaves.Schedule();
        /// <summary>(v0.247.0) What his waves hold the stage with: nothing of his comes against them (his decoys keep
        /// to his, the one who conducts: <see cref="Stage"/>).</summary>
        public ArenaWaves.Schedule Waves => waves;
        static Jester conductor;
        ArenaWaves.Schedule Stage => IsDecoy && conductor != null ? conductor.waves : waves;
        /// <summary>The wave his last conducting let loose.</summary>
        public Wave LastWave { get; private set; }

        public string BossName => IsDecoy ? null : "Šašek";
        public float[] PhaseMarks => Marks;
        /// <summary>1, then 2 under half his life (his shadows attack with him), 3 under a fifth (the light goes out).</summary>
        public int Phase { get; private set; } = 1;
        static readonly float[] Marks = { RageAt, FrenzyAt };
        /// <summary>Laughing at a missed blow, quicker for a while (<see cref="TauntTime"/>).</summary>
        public bool Taunted => tauntTimer > 0f;

        static readonly List<Jester> all = new List<Jester>();
        /// <summary>Every Jester in the scene - he and his shadows.</summary>
        public static IReadOnlyList<Jester> All => all;
        /// <summary>A shadow of him (split off): its blows are nothing, one blow scatters it.</summary>
        public bool IsDecoy { get; private set; }
        static bool makingDecoy;

        public int Facing { get; private set; } = 1;
        public State Current { get; private set; }
        public float Airborne => air;

        public override bool EngagedWithHero => !IsDead && HasTarget
            && (Current != State.Walk || (Mathf.Abs(target.Position.x - transform.position.x) < SightRange
                                          && Mathf.Abs(target.Position.y - transform.position.y) < 4f));
        public override int CrimsonWorth => IsDecoy ? 0 : 25;

        float stateTime, turnTimer, fall, lastX, moving, phase, air, baseY, sinceHit = 99f, age;
        float knivesTimer, flipTimer, stabTimer, laughTimer, splitTimer, dodgeTimer, boxTimer = 2f, mockTimer, tauntTimer;
        int hitsTaken, swingStartHits;
        bool heroWasAttacking, swingNear, pendingMock;
        CrimsonVeil.Veil.VeilController heroVeil;
        Material ink;
        float flipFrom, flipTo, flickerTimer, ceiling = 99f;
        bool quickStab, thrown;
        int lastStepSign;

        Transform visual, marotte, knife;
        Vector3 marotteAxis, knifeAxis, marotteEdge, knifeEdge;
        // (v0.218.0) the props' handles, measured from their meshes when the prefab is built
        [SerializeField] HeldProp.Handle marotteHandle, knifeHandle;
        HeldBlade marotteHeld, knifeBlade;
        /// <summary>(v0.218.0) The marotte and the knife held in his fists by their handles (false: laid along the
        /// pose's way, as before - for comparing).</summary>
        public static bool HoldsByHandle = true;
        /// <summary>(v0.218.0) The knife's point, as it now points (zero without it), for the tests.</summary>
        public Vector3 KnifePointNow => knifeBlade != null && knifeBlade.Ready ? knifeBlade.HaftNow : Vector3.zero;
        /// <summary>(v0.218.0) The way the marotte's head stands from his fist (zero without it), for the tests.</summary>
        int marotteHeldDeg = int.MinValue;
        /// <summary>(v0.218.2) The marotte's little head, where it is now (his feet's height without it), for the tests.</summary>
        public Vector3 MarotteHeadNow => marotteHeld != null && marotteHeld.Ready ? marotteHeld.HeadNow : transform.position;
        public Vector3 MarotteWantNow { get; private set; }
        public Vector3 MarotteForearmNow { get; private set; }
        public Vector3 MarotteUpNow => marotteHeld != null && marotteHeld.Ready ? marotteHeld.HaftNow : Vector3.zero;
        Material crimson;
        BossRig rig = BossRig.Empty;
        CreaturePose posed;
        float legL, legR, kneeL, kneeR;
        CreatureTurn turn = new CreatureTurn(1);

        protected override void Awake()
        {
            IsDecoy = makingDecoy;
            maxHealth = IsDecoy ? 0.5f : MaxHealth;
            contactDamage = IsDecoy ? 0f : 0.25f;
            base.Awake();
            GetComponent<CapsuleCollider>().isTrigger = true;
            visual = CreatureParts.Find(transform, "Visual");
            marotte = visual != null ? CreatureParts.Find(visual, "Marotte") : null;
            knife = visual != null ? CreatureParts.Find(visual, "Knife") : null;
            if (marotte != null) { marotte.SetParent(visual, true); marotteAxis = HeldProp.LongAxis(marotte); marotteEdge = HeldProp.BladeAxis(marotte, marotteAxis); }
            if (knife != null) { knife.SetParent(visual, true); knifeAxis = HeldProp.LongAxis(knife); knifeEdge = HeldProp.BladeAxis(knife, knifeAxis); }
            if (marotte != null && !marotteHandle.found) marotteHandle = HeldProp.HandleOf(marotte);
            if (knife != null && !knifeHandle.found) knifeHandle = HeldProp.HandleOf(knife);
            marotteHeld = new HeldBlade(marotte, marotteHandle);
            knifeBlade = new HeldBlade(knife, knifeHandle, false, 0.6f);
            if (visual != null)
                foreach (var r in visual.GetComponentsInChildren<Renderer>(true))
                    foreach (var m in r.sharedMaterials)
                    {
                        if (m == null || crimson != null) continue;
                        Color c = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : m.HasProperty("_Color") ? m.GetColor("_Color") : Color.black;
                        if (m.name.Contains("Crimson") || (c.r > 0.45f && c.g < 0.25f && c.b < 0.25f)) crimson = m;
                    }
            if (visual != null)
                foreach (var r in visual.GetComponentsInChildren<Renderer>(true))
                    if (ink == null && r.sharedMaterials.Length > 0) ink = r.sharedMaterials[0];
            SetupRig();
            lastX = transform.position.x;
            baseY = transform.position.y;
            // (a shadow gets its bearings a moment before it fights: not all at once the instant it steps out)
            if (IsDecoy) { splitTimer = 999f; laughTimer = 999f; boxTimer = 999f; knivesTimer = 1.2f + Random.value; flipTimer = 1f + Random.value; stabTimer = 0.6f; }
        }

        protected override void OnEnable() { base.OnEnable(); all.Add(this); }
        protected override void OnDisable() { base.OnDisable(); all.Remove(this); }

        void SetupRig()
        {
            rig = BossRig.Build(visual);
            // (v0.218.2) his long fingers (0.35 m) close round what he holds, just past the knuckles: taken by the middle of
            // their modelled (nearly straight) curl, the marotte stood out at his fingertips
            rig.GripAtKnuckles = FistRadius;
            // (v0.218.3, the user: "dodělej to" - the fingers 8-12 cm off the haft) shorter as they close round it
            rig.GripFingerScale = GripFingerScale;
            if (Captured != null && Captured.Length > 0 && rig.Model != null)
                captured = new CapturedMoves(rig.Model, Captured, CapturedCues, 0.6f, 0.4f, nameof(State.Recover));
        }

        /// <summary>(v0.222.0, the user: "pokračuj u ostatních") His captured moves (Meshy text-to-motion, baked by the
        /// level kit from Art/Mocap/meshy/jester): the knives, the flip, the stab, the laugh, the dodge, the box and the
        /// mocking - over his own pose (the somersaults still turn him whole), mirrored with the knife in his left hand.</summary>
        public BakedMotion[] Captured;
        CapturedMoves captured;
        /// <summary>The captured move on him now (its name), and how much of it, 0-1.</summary>
        public string CapturedNow => captured?.Now;
        public float CapturedWeight => captured != null ? captured.Weight : 0f;

        static readonly MoveCue[] CapturedCues =
        {
            new MoveCue(nameof(State.KnivesWindup), "knives", Beat.Start, Beat.StrikeFrom),
            new MoveCue(nameof(State.Knives), "knives", Beat.StrikeFrom, Beat.End),
            new MoveCue(nameof(State.FlipWindup), "flip", Beat.Start, Beat.StrikeFrom),
            new MoveCue(nameof(State.Flip), "flip", Beat.StrikeFrom, Beat.End),
            new MoveCue(nameof(State.StabWindup), "stab", Beat.Start, Beat.StrikeFrom),
            new MoveCue(nameof(State.Stab), "stab", Beat.StrikeFrom, Beat.StrikeTo),
            // (not the laugh: its hands held its belly and pushed the marotte down along his forearm, and even with his own
            // arms its bow tipped the marotte over, 0.18 up - he laughs his own way, the marotte brandished overhead)
            new MoveCue(nameof(State.Dodge), "dodge", Beat.LeadIn, Beat.End),
            new MoveCue(nameof(State.BoxWindup), "box", Beat.Start, Beat.StrikeFrom),
            new MoveCue(nameof(State.Box), "box", Beat.StrikeFrom, Beat.End),
            new MoveCue(nameof(State.Mock), "mock", Beat.LeadIn, Beat.End),
        };

        // ------------------------------------------------------------------ the fight

        protected override void Tick(float dt)
        {
            if (IsDead) return;
            stateTime += dt; sinceHit += dt; age += dt;
            tauntTimer -= dt; mockTimer -= dt;
            float cd = dt * (Taunted ? TauntCooldowns : 1f);   // (laughing at you he comes on quicker)
            knivesTimer -= cd; flipTimer -= cd; stabTimer -= cd; laughTimer -= cd; splitTimer -= cd; dodgeTimer -= dt; boxTimer -= cd;
            if (IsDecoy && age > DecoyLife) { Scatter(); return; }
            if (!IsDecoy) { CheckPhase(); WatchHeroSwing(); }
            var pos = transform.position;
            float dx = HasTarget ? target.Position.x - pos.x : 0f;
            // (v0.242.0, as the other bosses since v0.239.0) once the fight is on he knows the hero anywhere in his hall
            bool sees = HasTarget && (Mathf.Abs(dx) < SightRange || (fightOn && Mathf.Abs(dx) < ArenaWaves.HallSight))
                        && Mathf.Abs(target.Position.y - pos.y) < 4f;
            int want = sees ? (dx >= 0f ? 1 : -1) : Facing;
            if (want != Facing && (Current == State.Walk || Current == State.Recover))
            {
                turnTimer += dt;
                if (turnTimer >= TurnTime) { Facing = want; turnTimer = 0f; }
            }
            else turnTimer = 0f;

            float vx = 0f;
            bool flying = false;
            switch (Current)
            {
                case State.Walk:
                {
                    var s = new JesterLogic.Situation
                    {
                        sees = sees, facesHero = sees && want == Facing, distance = Mathf.Abs(dx),
                        heroAbove = HasTarget ? target.Position.y - pos.y : 0f,
                        knivesReady = knivesTimer <= 0f, flipReady = flipTimer <= 0f, stabReady = stabTimer <= 0f,
                        laughReady = laughTimer <= 0f, splitReady = splitTimer <= 0f && !IsDecoy && DecoysAlive() == 0,
                        boxReady = boxTimer <= 0f && !IsDecoy && JackInBox.All.Count < MaxBoxes,
                    };
                    if (pendingMock) { pendingMock = false; Enter(State.Mock); break; }
                    if (!IsDecoy && fightOn && waveTimer <= 0f && HasTarget) { Enter(State.Conduct); break; }
                    var next = JesterLogic.Choose(s, out int step);
                    // (v0.247.0) while his wave is at the hero neither he nor his decoys start anything else at him
                    if (HasTarget && Stage.Presses(target.Position.x)) next = State.Walk;
                    if (next != State.Walk) { quickStab = false; Enter(next); break; }
                    if (turnTimer <= 0f && step != 0) vx = step * Facing * WalkSpeed * (Taunted ? TauntSpeed : 1f);
                    break;
                }
                case State.KnivesWindup:
                    if (stateTime >= KnivesWindupTime) { baseY = pos.y; Enter(State.Knives); }
                    break;
                case State.Knives:
                {
                    // up he springs, and at the top of it the knives fly
                    float t = Mathf.Clamp01(stateTime / KnivesTime);
                    air = Mathf.Sin(t * Mathf.PI) * JumpHeight;
                    flying = true;
                    if (!thrown && t >= 0.45f) { thrown = true; ThrowKnives(); }
                    if (stateTime >= KnivesTime) { air = 0f; knivesTimer = KnivesCooldown; Enter(State.Recover); }
                    break;
                }
                case State.FlipWindup:
                    if (stateTime >= FlipWindupTime)
                    {
                        baseY = pos.y;
                        flipFrom = pos.x;
                        flipTo = FlipLanding();
                        Enter(State.Flip);
                    }
                    break;
                case State.Flip:
                {
                    // a somersault over the hero, to land behind him
                    float t = Mathf.Clamp01(stateTime / FlipTime);
                    air = Mathf.Min(Mathf.Sin(t * Mathf.PI) * FlipHeight, ceiling);
                    float flipStep = Mathf.Lerp(flipFrom, flipTo, Mathf.SmoothStep(0f, 1f, t)) - pos.x;
                    pos.x += BodyStep(new Vector3(pos.x, baseY + air, pos.z), flipStep);
                    flying = true;
                    if (stateTime >= FlipTime)
                    {
                        air = 0f; flipTimer = FlipCooldown;
                        if (HasTarget) Facing = target.Position.x >= pos.x ? 1 : -1;
                        turn.progress = Facing > 0 ? 0f : 1f;
                        quickStab = true;
                        Enter(State.StabWindup);
                    }
                    break;
                }
                case State.StabWindup:
                    if (stateTime >= (quickStab ? QuickStab : StabWindupTime)) Enter(State.Stab);
                    break;
                case State.Stab:
                {
                    float t = stateTime / StabTime;
                    vx = Facing * 5f * (1f - Mathf.Clamp01(t));
                    if (!thrown && t > 0.3f && TouchDamage(pos + new Vector3(Facing * StabReach * 0.7f, 1.2f, 0f), 0.7f, IsDecoy ? 0f : StabDamage,
                                                           new Vector2(Facing * 6f, 2f), DamageKind.Pierce))
                        thrown = true;
                    if (stateTime >= StabTime) { stabTimer = StabCooldown; Enter(State.Recover); }
                    break;
                }
                case State.LaughWindup:
                    if (stateTime >= LaughWindupTime) { Laugh(); Enter(State.Laugh); }
                    break;
                case State.Laugh:
                    if (stateTime >= LaughTime) { laughTimer = LaughCooldown; Enter(State.Recover); }
                    break;
                case State.Split:
                    if (!thrown && stateTime >= SplitTime * 0.5f) { thrown = true; SplitOff(); }
                    if (stateTime >= SplitTime) { splitTimer = Phase >= 2 ? RageSplitCooldown : SplitCooldown; Enter(State.Recover); }
                    break;
                case State.Dodge:
                {
                    // a cartwheel away from the blow
                    float t = Mathf.Clamp01(stateTime / DodgeTime);
                    vx = -Facing * DodgeSpeed * (1f - t * 0.5f);
                    air = Mathf.Sin(t * Mathf.PI) * 0.5f;
                    flying = true;
                    if (stateTime >= DodgeTime) { air = 0f; Enter(State.Recover); }
                    break;
                }
                case State.Recover:
                    if (pendingMock && !IsDecoy) { pendingMock = false; Enter(State.Mock); break; }
                    if (stateTime >= RecoverTime) Enter(State.Walk);
                    break;
                case State.BoxWindup:
                    if (stateTime >= BoxWindupTime) { TossBox(); Enter(State.Box); }
                    break;
                case State.Box:
                    if (stateTime >= BoxTime) { boxTimer = BoxCooldown; Enter(State.Recover); }
                    break;
                case State.Mock:
                    if (stateTime >= MockTime) { tauntTimer = TauntTime; Enter(State.Recover); }
                    break;
                // ---- v0.242.0
                case State.Conduct:
                    if (!thrown && stateTime >= ConductAt) { thrown = true; CallWave(); }
                    if (stateTime >= ConductTime) Enter(State.Recover);
                    break;
            }
            if (!IsDecoy && EngagedWithHero) fightOn = true;
            // (v0.247.0) the stage rests between his waves: the count to the next runs once the last is over
            if (!IsDecoy) { conductor = this; waves.Tick(dt); }
            if (!IsDecoy && fightOn && Current != State.Conduct && !waves.Live) waveTimer -= dt;

            // in the air or on his feet his whole body stops at stone: no flipping through a ledge or a ceiling
            if (flying) air = Mathf.Min(air, ceiling);
            if (vx != 0f)
            {
                int dir = vx > 0f ? 1 : -1;
                bool floor = flying || !float.IsNaN(GroundBelow(pos + new Vector3(dir * 0.5f, 0.5f, 0f), 1.4f));
                if (floor) pos.x += BodyStep(flying ? new Vector3(pos.x, baseY + air, pos.z) : pos, vx * dt);
            }
            if (flying) pos.y = baseY + air;
            else
            {
                float g = GroundBelow(pos + Vector3.up * 0.8f, 3f);
                if (!float.IsNaN(g) && pos.y - g < 0.15f) { pos.y = Mathf.MoveTowards(pos.y, g, 8f * dt); fall = 0f; }
                else { fall -= 25f * dt; pos.y += fall * dt; }
            }
            transform.position = pos;

            // a shadow flickers now and then (and never jingles): the way to tell him from them
            if (IsDecoy && visual != null)
            {
                flickerTimer -= dt;
                visual.gameObject.SetActive(flickerTimer > 0.06f || flickerTimer < 0f);
                if (flickerTimer < -0.5f) flickerTimer = 0.7f + Random.value * 0.4f;
            }

            Animate(dt);
            if (!IsDecoy && Current != State.Flip && Current != State.Dodge)
                TouchDamage(pos + Vector3.up * 1.1f, 0.4f, contactDamage, new Vector2(Mathf.Sign(dx == 0f ? Facing : dx) * 5f, 2f));
        }

        void Enter(State s)
        {
            Current = s;
            stateTime = 0f;
            thrown = false;
            var p = transform.position;
            // (how high he may spring or flip from here before his head meets a ledge or the ceiling)
            if (s == State.Knives || s == State.Flip || s == State.Dodge) ceiling = Headroom(p, FlipHeight + 0.5f);
            bool warn = s == State.KnivesWindup || s == State.FlipWindup || s == State.StabWindup || s == State.LaughWindup || s == State.Split || s == State.BoxWindup
                        || s == State.Conduct;
            if (s == State.Conduct)
            {
                // (v0.242.0) his marotte raised like a conductor's baton, cackling: the show begins
                waveTimer = JesterLogic.WaveEvery(Phase);
                GameSound.Play(Cue.JesterLaugh, 0.7f);
            }
            if (warn)
            {
                CombatFx.Telegraph(p + new Vector3(0f, 2.3f, 0f));
                if (!IsDecoy) GameSound.Play(Cue.Bells, 0.8f);   // (only he jingles)
            }
            if (s == State.Mock)
            {
                mockTimer = MockCooldown;
                GameSound.Play(Cue.JesterLaugh, 0.75f);
                CombatFx.Burst(MarottePoint(), Vector2.up, CombatFx.Crimson, 10, 3f);
            }
            // under half his life his shadows do as he does: the same attack from each of them at once
            if (!IsDecoy && Phase >= 2 && (s == State.KnivesWindup || s == State.LaughWindup || s == State.FlipWindup))
                foreach (var j in all)
                    if (j != null && j != this && j.IsDecoy && !j.IsDead && (j.Current == State.Walk || j.Current == State.Recover))
                        j.Enter(s);
        }

        /// <summary>His life crosses a mark: a laugh, then (2) his shadows at once and with him, (3) the dark.</summary>
        void CheckPhase()
        {
            int ph = JesterLogic.PhaseAt(Health.Fraction);
            if (ph <= Phase || IsDead) return;
            Phase = ph;
            GameSound.Play(Cue.JesterLaugh);
            CombatFx.Shake(0.3f);
            CombatFx.Burst(MarottePoint(), Vector2.up, CombatFx.Crimson, 30, 5f);
            if (ph == 2) splitTimer = 0f;
            if (ph >= 3) JesterDark.Begin();
        }

        /// <summary>Watches the hero's blows: one swung near him that strikes nothing (or that he cartwheels away
        /// from) he laughs at, and comes on quicker for a while.</summary>
        void WatchHeroSwing()
        {
            if (!HasTarget) return;
            if (heroVeil == null) heroVeil = target.Health.GetComponent<CrimsonVeil.Veil.VeilController>();
            if (heroVeil == null) return;
            bool attacking = heroVeil.IsAttacking;
            if (attacking && !heroWasAttacking) { swingStartHits = hitsTaken; swingNear = false; }
            if (attacking && Mathf.Abs(target.Position.x - transform.position.x) < MockReach) swingNear = true;
            if (!attacking && heroWasAttacking && swingNear && hitsTaken == swingStartHits && mockTimer <= 0f) pendingMock = true;
            heroWasAttacking = attacking;
        }

        void TossBox()
        {
            var hand = KnifeHand();
            Vector3 from = (hand != null ? hand.position : transform.position + new Vector3(Facing * 0.4f, 1.4f, 0f));
            from.z = transform.position.z;
            float toX = HasTarget ? target.Position.x : transform.position.x + Facing * 4f;
            JackInBox.Toss(from, toX, this, crimson, ink);
            GameSound.Play(Cue.SwingWhip, 0.6f);
        }

        protected override void OnDeath()
        {
            if (!IsDecoy)
            {
                JesterDark.Lift();
                // (v0.242.0) felled, his show stops: nothing he let loose strikes after him
                TrapdoorJack.Calm(gameObject);
                Sandbag.Calm(gameObject);
                Marionette.Calm(gameObject);
                waves.Clear();
            }
            base.OnDeath();
        }

        /// <summary>
        /// (v0.242.0, the user: "ty mechaniky musí vynucovat pohyb po aréně. Skrčování, uskakování, skrčený dash. Dash atd.")
        /// His conducting sets his stage going over the whole hall, by turns (<see cref="JesterLogic.WaveFor"/>): jacks
        /// springing out of trapdoors, every other one and then the rest, in a beat (<see cref="TrapdoorJack"/>: step to the
        /// one that just sprang, or jump it); sandbags dropped from the flies in a row but for a gap some way from the hero
        /// (<see cref="Sandbag"/>: run to the gap - they come down to the floor); or puppets let down to head height in a
        /// dance running out from him to both walls (<see cref="Marionette"/>: crouch or slide under them). Under half his
        /// life two come one after the other.
        /// </summary>
        void CallWave()
        {
            if (!HasTarget) return;
            var pos = transform.position;
            ArenaWaves.Hall(pos, out float left, out float right);
            float floor = GroundBelow(pos + Vector3.up * 0.5f, 6f);
            if (float.IsNaN(floor)) floor = pos.y;
            LastWave = JesterLogic.WaveFor(Phase, waveTurn);
            waveTurn++;
            switch (LastWave)
            {
                case Wave.Trapdoors: Trapdoors(pos.x, left, right, floor, 0f); break;
                case Wave.Sandbags: Sandbags(pos.x, left, right, floor, 0f); break;
                case Wave.Puppets: Puppets(pos.x, left, right, floor, 0f); break;
                // (v0.247.0) the second sets off once the first has left the stage - never jacks under the sandbags
                case Wave.SandbagsThenPuppets: Puppets(pos.x, left, right, floor, Sandbags(pos.x, left, right, floor, 0f) + ArenaWaves.Breather); break;
                case Wave.PuppetsThenTrapdoors: Trapdoors(pos.x, left, right, floor, Puppets(pos.x, left, right, floor, 0f) + ArenaWaves.Breather); break;
                case Wave.SandbagsThenTrapdoors: Trapdoors(pos.x, left, right, floor, Sandbags(pos.x, left, right, floor, 0f) + ArenaWaves.Breather); break;
            }
        }

        /// <summary>Trapdoors the length of his stage, every other one springing, then the rest, in a beat. Gives when
        /// the last of them is shut again, s from now (as the others here).</summary>
        float Trapdoors(float x, float left, float right, float floor, float delay)
        {
            var cells = ArenaWaves.Alternate(left, right, TrapSpacing, TrapBeat, TrapBeats, delay);
            cells.RemoveAll(c => Mathf.Abs(c.x - x) < TrapClear);   // (not up through his own feet)
            foreach (var c in cells)
                TrapdoorJack.Open(c.x, ArenaWaves.FloorAt(c.x, floor + 1f, floor), c.delay, gameObject, ink, crimson, knife);
            return waves.Add(cells, TrapdoorJack.HalfWidth, ArenaWaves.Warning, TrapdoorJack.Lasts);
        }

        /// <summary>A row of sandbags from the flies, a gap some way from the hero, away from him.</summary>
        float Sandbags(float x, float left, float right, float floor, float delay)
        {
            float gap = ArenaWaves.GapFor(target.Position.x, left, right, BagGapHalf, BagGapReach, x);
            var cells = ArenaWaves.Comb(left, right, BagSpacing, gap, BagGapHalf, delay);
            cells.RemoveAll(c => Mathf.Abs(c.x - x) < BagClear);   // (not down on his own head)
            foreach (var c in cells)
            {
                float y = ArenaWaves.FloorAt(c.x, floor + 1f, floor);
                float ceiling = Mathf.Min(ArenaWaves.CeilingAt(c.x, y + 1f, y + 9f), y + 9f) - 0.1f;
                Sandbag.Drop(c.x, ceiling, y, c.delay, gameObject, ink, crimson);
            }
            return waves.Add(cells, Sandbag.HalfWidth, Sandbag.Warning, Sandbag.Lasts);
        }

        /// <summary>His puppets let down one after another, out from him to both walls.</summary>
        float Puppets(float x, float left, float right, float floor, float delay)
        {
            var cells = ArenaWaves.Run(left, right, x, PuppetSpacing, PuppetSpeed, delay);
            cells.RemoveAll(c => Mathf.Abs(c.x - x) < PuppetClear);   // (not into his own face)
            foreach (var c in cells)
            {
                float y = ArenaWaves.FloorAt(c.x, floor + 1f, floor);
                float ceiling = Mathf.Min(ArenaWaves.CeilingAt(c.x, y + 1f, y + 9f), y + 9f) - 0.1f;
                Marionette.Lower(c.x, ceiling, y, c.delay, gameObject, ink, crimson);
            }
            return waves.Add(cells, Marionette.HalfWidth, ArenaWaves.Warning, Marionette.Lasts);
        }

        int DecoysAlive()
        {
            int n = 0;
            foreach (var j in all) if (j != null && j != this && j.IsDecoy && !j.IsDead) n++;
            return n;
        }

        /// <summary>Where he lands from the flip: behind the hero (or before him if a wall is in the way).</summary>
        float FlipLanding()
        {
            if (!HasTarget) return transform.position.x;
            Vector3 h = target.Position;
            int over = h.x >= transform.position.x ? 1 : -1;
            foreach (int side in new[] { over, -over })
            {
                float x = h.x + side * Behind;
                bool wall = Physics.Raycast(new Vector3(h.x, h.y + 1f, h.z), new Vector3(side, 0f, 0f), Behind + 0.4f, ~0, QueryTriggerInteraction.Ignore);
                float g = GroundBelow(new Vector3(x, h.y + 1f, h.z), 3f);
                if (!wall && !float.IsNaN(g) && Fits(new Vector3(x, g, h.z))) return x;
            }
            return transform.position.x;
        }

        void ThrowKnives()
        {
            var hand = KnifeHand();
            Vector3 from = hand != null ? hand.position : transform.position + new Vector3(Facing * 0.4f, 1.6f, 0f);
            from.z = transform.position.z;
            Vector3 aim = HasTarget ? target.Position + Vector3.up * 0.9f : from + new Vector3(Facing * 6f, -1f, 0f);
            Vector3 d = aim - from; d.z = 0f;
            if (d.sqrMagnitude < 0.01f) d = new Vector3(Facing, 0f, 0f);
            for (int i = -1; i <= 1; i++)
            {
                Vector3 v = Quaternion.AngleAxis(i * KnifeFan, Vector3.forward) * d.normalized * KnifeSpeed;
                JesterKnife.Throw(knife, from, v, this, IsDecoy);
            }
            GameSound.Play(Cue.SwingWhip, 0.8f);
        }

        void Laugh()
        {
            float g = GroundBelow(transform.position + Vector3.up * 0.5f, 3f);
            LaughRing.Spawn(transform.position, float.IsNaN(g) ? transform.position.y : g, gameObject, crimson, IsDecoy);
            CombatFx.Burst(MarottePoint(), Vector2.up, CombatFx.Crimson, 20, 4f);
            if (!IsDecoy) GameSound.Play(Cue.JesterLaugh);
        }

        /// <summary>Two shadows of him step out, one to each side.</summary>
        void SplitOff()
        {
            for (int i = 0; i < Decoys; i++)
            {
                float side = i == 0 ? -1f : 1f;
                Vector3 at = transform.position + new Vector3(side * 2.8f, 0f, 0f);
                if (Physics.Raycast(transform.position + Vector3.up, new Vector3(side, 0f, 0f), 3.2f, ~0, QueryTriggerInteraction.Ignore) || !Fits(at))
                    at = transform.position + new Vector3(-side * 1.4f * (i + 1), 0f, 0f);
                if (!Fits(at)) at = transform.position;   // (nowhere else: it steps out where he stands)
                makingDecoy = true;
                var go = Instantiate(gameObject, at, transform.rotation);
                makingDecoy = false;
                go.name = "Jester (shadow)";
                CombatFx.Burst(at + Vector3.up * 1.2f, Vector2.up, CombatFx.Ink, 24, 4f);
            }
            GameSound.Play(Cue.Bells);
        }

        /// <summary>A shadow struck (or its time up): it scatters like smoke.</summary>
        void Scatter()
        {
            if (!IsDecoy) return;
            CombatFx.Burst(transform.position + Vector3.up * 1.2f, Vector2.up, CombatFx.Ink, 26, 4f);
            Destroy(gameObject);
        }

        Vector3 MarottePoint() => marotte != null ? marotte.position + marotte.TransformDirection(marotteAxis) * 0.6f : transform.position + Vector3.up * 2.2f;

        // ------------------------------------------------------------------ defence

        protected override float HitReel => IsDecoy ? 0f : 0.15f;

        /// <summary>The first blow after a breath of peace he cartwheels away from; a shadow struck scatters.</summary>
        protected override bool AcceptHit(in DamageInfo info)
        {
            if (IsDecoy) { Scatter(); return false; }
            if (Current == State.Flip || Current == State.Dodge) return false;   // (in the air, turning: missed)
            bool fresh = sinceHit >= DodgeIdle;
            sinceHit = 0f;
            bool ownKnife = info.source != null && info.source.GetComponent<JesterKnife>() != null;   // (his own knife thrown back: no dodging that)
            // (v0.242.0: conducting his show he is open - whoever dodges it may strike him)
            if (fresh && !ownKnife && dodgeTimer <= 0f && Current != State.Stab && Current != State.Knives && Current != State.Conduct)
            {
                dodgeTimer = DodgeCooldown;
                float attackerX = info.source != null ? info.source.transform.position.x : info.point.x;
                Facing = attackerX >= transform.position.x ? 1 : -1;
                baseY = transform.position.y;
                Enter(State.Dodge);
                return false;
            }
            hitsTaken++;
            return true;
        }

        protected override float DamageMultiplier(in DamageInfo info)
        {
            float attackerX = info.source != null ? info.source.transform.position.x : info.point.x;
            bool front = ShieldMonkLogic.FromFront(Facing, transform.position.x, attackerX);
            bool head = info.point.y > transform.position.y + HeadHeight;
            return JesterLogic.Share(front, head);
        }

        /// <summary>The hero's shield turned his stab: he is thrown back a step (a boss does not reel long).</summary>
        public override void Stagger()
        {
            if (IsDead) return;
            if (Current == State.Stab || Current == State.StabWindup) Enter(State.Recover);
        }

        // ------------------------------------------------------------------ the body

        /// <summary>The marotte in the arm on the camera's side, a knife in the other.</summary>
        Transform MarotteHand()
        {
            float side = visual != null ? visual.TransformDirection(Vector3.right).x : Facing;
            return side >= 0f ? rig.HandR : rig.HandL;
        }

        Transform KnifeHand()
        {
            float side = visual != null ? visual.TransformDirection(Vector3.right).x : Facing;
            return side >= 0f ? rig.HandL : rig.HandR;
        }

        float Progress()
        {
            switch (Current)
            {
                case State.KnivesWindup: return Mathf.Clamp01(stateTime / KnivesWindupTime);
                case State.Knives: return Mathf.Clamp01(stateTime / KnivesTime);
                case State.FlipWindup: return Mathf.Clamp01(stateTime / FlipWindupTime);
                case State.Flip: return Mathf.Clamp01(stateTime / FlipTime);
                case State.StabWindup: return Mathf.Clamp01(stateTime / (quickStab ? QuickStab : StabWindupTime));
                case State.Stab: return Mathf.Clamp01(stateTime / StabTime);
                case State.LaughWindup: return Mathf.Clamp01(stateTime / LaughWindupTime);
                case State.Laugh: return Mathf.Clamp01(stateTime / LaughTime);
                case State.Split: return Mathf.Clamp01(stateTime / SplitTime);
                case State.Dodge: return Mathf.Clamp01(stateTime / DodgeTime);
                case State.Recover: return Mathf.Clamp01(stateTime / RecoverTime);
                case State.BoxWindup: return Mathf.Clamp01(stateTime / BoxWindupTime);
                case State.Box: return Mathf.Clamp01(stateTime / BoxTime);
                case State.Mock: return Mathf.Clamp01(stateTime / MockTime);
                case State.Conduct: return Mathf.Clamp01(stateTime / ConductTime);
                default: return 0f;
            }
        }

        void Animate(float dt)
        {
            float x = transform.position.x, moved = Mathf.Abs(x - lastX);
            lastX = x;
            moving = Mathf.Lerp(moving, dt > 0f ? Mathf.Clamp01(moved / dt / WalkSpeed) : 0f, 1f - Mathf.Exp(-6f * dt));
            phase = Mathf.Repeat(phase + moved / rig.GaitStride(JesterPose.Stride), 1f);   // (v0.168: by his legs' length)
            int stepSign = Mathf.Sin(phase * Mathf.PI * 2f) >= 0f ? 1 : -1;
            if (!IsDecoy && stepSign != lastStepSign && moving > 0.4f) GameSound.Play(Cue.Bells, 0.25f);   // (his bells at every skip)
            lastStepSign = stepSign;
            var pose = JesterPose.Body(Current, Progress(), moving, phase, Time.time, out float thighL, out float thighR, out float knL, out float knR);
            // (v0.168) walking, the feet planted on the ground
            if (Current == State.Walk) rig.Gait(phase, moving, ref thighL, ref thighR, ref knL, ref knR, ref pose.lift);
            bool snap = Current == State.Stab || Current == State.Flip || Current == State.Dodge || Current == State.Knives;
            float k = 1f - Mathf.Exp(-(snap ? 30f : 14f) * dt);
            posed.spine = Mathf.Lerp(posed.spine, pose.spine, k); posed.chest = Mathf.Lerp(posed.chest, pose.chest, k);
            posed.head = Mathf.Lerp(posed.head, pose.head, k);
            posed.armL = Mathf.Lerp(posed.armL, pose.armL, k); posed.elbowL = Mathf.Lerp(posed.elbowL, pose.elbowL, k);
            posed.armR = Mathf.Lerp(posed.armR, pose.armR, k); posed.elbowR = Mathf.Lerp(posed.elbowR, pose.elbowR, k);
            posed.lift = Mathf.Lerp(posed.lift, pose.lift, k); posed.lunge = Mathf.Lerp(posed.lunge, pose.lunge, k);
            legL = Mathf.Lerp(legL, thighL, k); legR = Mathf.Lerp(legR, thighR, k);
            kneeL = Mathf.Lerp(kneeL, knL, k); kneeR = Mathf.Lerp(kneeR, knR, k);
            if (visual != null)
            {
                var rot = turn.Step(Facing, dt, 0.3f);
                // the somersault and the cartwheel turn the whole body over in the picture's plane
                float roll = Current == State.Flip ? -360f * Mathf.SmoothStep(0f, 1f, Progress()) * Mathf.Sign(flipTo - flipFrom)
                           : Current == State.Dodge ? 360f * Progress() * Facing : 0f;
                // (turned about his middle, not his feet: about the feet the body swings down through the floor)
                var spin = Quaternion.AngleAxis(roll, Vector3.forward);
                Vector3 middle = Vector3.up * SpinCentre;
                visual.localRotation = spin * rot;
                visual.localPosition = new Vector3(posed.lunge * Facing, posed.lift, 0f) + middle - spin * middle;
            }
            float side = visual != null ? visual.TransformDirection(Vector3.right).x : Facing;
            var mArm = side >= 0f ? rig.ArmR : rig.ArmL; var mElbow = side >= 0f ? rig.ElbowR : rig.ElbowL;
            var kArm = side >= 0f ? rig.ArmL : rig.ArmR; var kElbow = side >= 0f ? rig.ElbowL : rig.ElbowR;
            captured?.Restore();   // (v0.222.0)
            rig.Spine?.Set(posed.spine); rig.Chest?.Set(posed.chest); rig.Head?.Set(posed.head);
            mArm?.Set(posed.armL); mElbow?.Set(posed.elbowL);
            kArm?.Set(posed.armR); kElbow?.Set(posed.elbowR);
            rig.ThighL?.Set(legL); rig.ThighR?.Set(legR); rig.KneeL?.Set(-kneeL); rig.KneeR?.Set(-kneeR);
            if (!IsDecoy) captured?.Play(Current.ToString(), Progress(), side >= 0f, dt);   // (v0.222.0) his captured moves
            rig.Hands?.Apply(1f, 1f, dt);
            PlaceProps(dt);
        }

        /// <summary>Where a fist holds a stick (<see cref="BossRig.Grip"/>); false without the hand.</summary>
        bool Grip(Transform hand, out Vector3 at)
        {
            if (hand == null) { at = transform.position; return false; }
            at = rig.Grip(hand);
            return true;
        }

        void PlaceProps(float dt)
        {
            Vector3 front = new Vector3(Facing, 0f, 0f);
            if (HoldsByHandle && HoldByHandles(front, dt)) return;
            if (marotte != null && Grip(MarotteHand(), out var mAt))
            {
                // held up by the shoulder (straight up as it laughs), the grip a little above its butt
                Vector3 dir = Current == State.LaughWindup || Current == State.Laugh ? Vector3.up : (Vector3.up * 0.85f + front * 0.3f).normalized;
                marotte.SetPositionAndRotation(mAt - dir * 0.04f, Quaternion.FromToRotation(marotteAxis, dir));
                HeldProp.KeepAbove(marotte, mAt, transform.position.y);
            }
            if (knife != null && Grip(KnifeHand(), out var kAt))
            {
                // point down and forward at rest, at the hero as it stabs, up as it is thrown
                bool stabbing = Current == State.Stab || Current == State.StabWindup;
                Vector3 dir = stabbing ? front : (Current == State.KnivesWindup || Current == State.Knives ? Vector3.up : (front * 0.3f + Vector3.down).normalized);
                knife.SetPositionAndRotation(kAt, Quaternion.FromToRotation(knifeAxis, dir));
                HeldProp.KeepAbove(knife, kAt, transform.position.y);
            }
        }

        /// <summary>(v0.218.0) How far off his forearm's line the marotte is held, degrees.</summary>
        public const float MarotteOffForearm = 45f;

        // the ways tried, degrees from upright (+ forward), nearest 15 forward first, forward before backward at the same
        // distance: never further forward than 60 (flat at the hero it read as a club, not a sceptre)
        static readonly int[] MarotteTries = BuildTries();
        static int[] BuildTries()
        {
            var l = new System.Collections.Generic.List<int>();
            for (int d = -60; d <= 60; d += 5) l.Add(d);
            l.Sort((a, b) => { int c = Mathf.Abs(a - 15).CompareTo(Mathf.Abs(b - 15)); return c != 0 ? c : b.CompareTo(a); });
            return l.ToArray();
        }

        /// <summary>(v0.218.0) The way the marotte stands from his fist: up and a little forward, or the most upright way
        /// at least <see cref="MarotteOffForearm"/> off the forearm's line (<paramref name="forearm"/>).</summary>
        public static Vector3 MarotteWay(Vector3 forearm, Vector3 front)
        {
            int held = int.MinValue;
            return MarotteWay(forearm, front, ref held);
        }

        /// <summary>(v0.218.1) As <see cref="MarotteWay(Vector3, Vector3)"/>, keeping the way it held
        /// (<paramref name="held"/>, degrees from upright, + forward) while that is still 5 degrees short of the limit off
        /// the forearm or better: as the forearm swept past upright the marotte flipped from back to forward.</summary>
        public static Vector3 MarotteWay(Vector3 forearm, Vector3 front, ref int held)
        {
            Vector3 best = (Vector3.up * 0.85f + front * 0.3f).normalized;
            if (forearm.sqrMagnitude < 1e-6f) return best;
            forearm.Normalize();
            float Off(int deg)
            {
                float r = deg * Mathf.Deg2Rad;
                float a = Vector3.Angle(Vector3.up * Mathf.Cos(r) + front * Mathf.Sin(r), forearm);
                return Mathf.Min(a, 180f - a);
            }
            int pick = int.MinValue;
            // (v0.218.1) nearest a little forward, forward before backward: tried by turns from upright, it leant back as
            // he raised it to laugh)
            foreach (int deg in MarotteTries) if (Off(deg) >= MarotteOffForearm) { pick = deg; break; }
            if (held != int.MinValue && Off(held) >= MarotteOffForearm - 5f
                && (pick == int.MinValue || Mathf.Abs(pick - 15) >= Mathf.Abs(held - 15) - 10)) pick = held;
            if (pick == int.MinValue) return best;
            held = pick;
            float rr = pick * Mathf.Deg2Rad;
            return Vector3.up * Mathf.Cos(rr) + front * Mathf.Sin(rr);
        }

        /// <summary>(v0.218.0) How far his wrist turns a prop the pose's way, degrees.</summary>
        public const float WristTurnMax = 120f;
        /// <summary>(v0.218.2) How far off a haft's line his closed fingers lie (the haft's half and a finger's).</summary>
        public const float FistRadius = 0.04f;
        /// <summary>(v0.218.3) His fingers' length as they hold something, a share of the modelled.</summary>
        public const float GripFingerScale = 0.55f;

        /// <summary>(v0.218.0) How much of a prop's way into the scene's depth is kept, 0-1.</summary>
        public const float PropDepth = 0.25f;

        /// <summary>
        /// (v0.218.0, the user: "vylepši dalšího bosse") The marotte and the knife in his fists by their handles, across
        /// the fist - they were laid along a fixed way at the grip, like sticks glued on. The wrist turns each the way the
        /// pose wants it: the marotte up by his shoulder (up as he laughs), the knife's point down before him at rest, at
        /// the hero as he stabs (the edge leading the thrust), up as he throws. False without the fists or the handles.
        /// </summary>
        bool HoldByHandles(Vector3 front, float dt)
        {
            Transform mHand = MarotteHand(), kHand = KnifeHand();
            if (mHand == null || kHand == null || !rig.HasFist(mHand) || !rig.HasFist(kHand)) return false;
            if (marotteHeld == null || !marotteHeld.Ready || knifeBlade == null || !knifeBlade.Ready) return false;
            Transform mFore = mHand.parent, kFore = kHand.parent;
            // (the modelled curl first: the grip is read from it, and the fingers are closed round the hafts at the end)
            rig.OpenFingers(mHand); rig.OpenFingers(kHand);
            float floor = transform.position.y;
            Vector3 head = transform.position + Vector3.up * HeadHeight;
            // the marotte: its little head up by his shoulder, facing out
            // (a stick across the fist can't stand along the forearm: raised overhead as he laughs, the forearm upright,
            // the marotte was pushed off it backwards, or flat forward as he leant into the laugh - the most upright of a
            // few ways well off the forearm's line is taken, forward before backward)
            Vector3 up = MarotteWay(mHand.position - mFore.position, front, ref marotteHeldDeg);
            MarotteWantNow = up; MarotteForearmNow = (mHand.position - mFore.position).normalized;
            marotteHeld.AimHaft(rig, mHand, mFore, up, WristTurnMax, dt);
            HeldProp.HoldByHandle(marotte, marotteHandle, rig.Grip(mHand), rig.Fist(mHand), marotteAxis, marotteEdge);
            marotteHeld.Lead(rig, mHand, mFore, dt, front, false, front, head, Facing);
            marotteHeld.KeepInPlane(rig, mHand, PropDepth);
            HeldProp.KeepAbove(marotte, rig.Grip(mHand), floor);
            // the knife: point down before him at rest, at the hero in the stab, up for the throw
            bool stabbing = Current == State.Stab || Current == State.StabWindup;
            bool throwing = Current == State.KnivesWindup || Current == State.Knives;
            Vector3 point = stabbing ? front : throwing ? Vector3.up : (front * 0.3f + Vector3.down).normalized;
            // (a thrust, not a slash: the point leads straight at the hero - as a cut the wrist snapped it square to the
            // blow, into the depth)
            knifeBlade.AimHaft(rig, kHand, kFore, point, WristTurnMax, dt, stabbing ? 30f : 12f);
            HeldProp.HoldByHandle(knife, knifeHandle, rig.Grip(kHand), rig.Fist(kHand), knifeAxis, knifeEdge);
            // (the edge down, as a knife is held to stab and to throw)
            knifeBlade.Lead(rig, kHand, kFore, dt, front, false, Vector3.down, head, Facing);
            knifeBlade.KeepInPlane(rig, kHand, PropDepth);
            HeldProp.KeepAbove(knife, rig.Grip(kHand), floor);
            rig.CloseFingers(mHand, marotte.TransformPoint(marotteHandle.grip), marotteHeld.HaftNow, FistRadius);
            rig.CloseFingers(kHand, knife.TransformPoint(knifeHandle.grip), knifeBlade.HaftNow, FistRadius);
            return true;
        }
    }

    /// <summary>The Jester's rules, engine independent.</summary>
    public static class JesterLogic
    {
        public struct Situation
        {
            public bool sees, facesHero, knivesReady, flipReady, stabReady, laughReady, splitReady, boxReady;
            public float distance, heroAbove;
        }

        /// <summary>
        /// What he starts, and (<paramref name="step"/>) how he skips about if nothing: pressed close he flips over the
        /// hero (or stabs if the flip is not ready); his shadows when he has none; the laugh; the knives; else he keeps
        /// the hero between <see cref="Jester.PreferNear"/> and <see cref="Jester.PreferFar"/>.
        /// </summary>
        public static Jester.State Choose(in Situation s, out int step)
        {
            step = 0;
            if (!s.sees) return Jester.State.Walk;
            float d = s.distance;
            if (d < Jester.FlipNear && s.flipReady) return Jester.State.FlipWindup;
            if (!s.facesHero) return Jester.State.Walk;
            if (d < Jester.StabReach + 0.4f && s.stabReady) return Jester.State.StabWindup;
            if (s.splitReady && d < 10f) return Jester.State.Split;
            if (s.laughReady && d >= 2.5f && d < 9f && s.heroAbove < 1f) return Jester.State.LaughWindup;
            if (s.boxReady && d >= 3f && d < 9f && s.heroAbove < 1f) return Jester.State.BoxWindup;
            if (s.knivesReady && d >= 3f && d < 11f) return Jester.State.KnivesWindup;
            if (d < Jester.PreferNear) step = -1;
            else if (d > Jester.PreferFar) step = 1;
            return Jester.State.Walk;
        }

        /// <summary>His phase at <paramref name="life"/> (share of his health).</summary>
        public static int PhaseAt(float life) => life <= Jester.FrenzyAt ? 3 : life <= Jester.RageAt ? 2 : 1;

        /// <summary>(v0.242.0) How long between his conductings in each phase - (v0.247.0) counted once his last wave has
        /// left the stage (<see cref="ArenaWaves.Rest"/>).</summary>
        public static float WaveEvery(int phase) => ArenaWaves.Rest(phase);

        /// <summary>
        /// (v0.242.0) What his <paramref name="turn"/>-th conducting lets loose: trapdoors, sandbags and puppets by turns;
        /// under half his life two at a time, one after the other.
        /// </summary>
        public static Jester.Wave WaveFor(int phase, int turn)
        {
            int k = ((turn % 3) + 3) % 3;
            if (phase >= 3) return k == 0 ? Jester.Wave.SandbagsThenTrapdoors : k == 1 ? Jester.Wave.PuppetsThenTrapdoors : Jester.Wave.SandbagsThenPuppets;
            if (phase >= 2) return k == 0 ? Jester.Wave.SandbagsThenPuppets : k == 1 ? Jester.Wave.PuppetsThenTrapdoors : Jester.Wave.Trapdoors;
            return k == 0 ? Jester.Wave.Trapdoors : k == 1 ? Jester.Wave.Sandbags : Jester.Wave.Puppets;
        }

        public static float Share(bool fromFront, bool head)
        {
            float s = fromFront ? 1f : Jester.BackShare;
            if (head) s *= Jester.HeadShare;
            return s;
        }
    }

    /// <summary>The Jester's poses (degrees, + = forward/up). armL/elbowL the marotte arm, armR/elbowR the knife arm.</summary>
    public static class JesterPose
    {
        public const float Stride = 1.3f;
        static float Ease(float t) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
        static float Snap(float t) { t = Mathf.Clamp01(t); return 1f - (1f - t) * (1f - t) * (1f - t); }

        public static CreaturePose Body(Jester.State s, float t, float moving, float phase, float time,
                                        out float thighL, out float thighR, out float kneeL, out float kneeR)
        {
            float step = Mathf.Sin(phase * Mathf.PI * 2f);
            float plant = Mathf.Abs(step);
            moving = Mathf.Clamp01(moving);
            // a springy, skipping crouch, the marotte twirled
            var p = new CreaturePose
            {
                spine = 12f + Mathf.Sin(time * 2.2f) * 3f, chest = 4f, head = Mathf.Sin(time * 1.7f) * 10f,
                // (v0.218.1) the marotte arm forward, the fist out before his chest: held by his side the stick stood up
                // over his body and its little head over his face, lost in his outline)
                armL = 48f + Mathf.Sin(time * 1.6f) * 6f, elbowL = 62f + Mathf.Sin(time * 1.6f + 0.6f) * 8f,
                armR = -8f - step * 22f * moving, elbowR = 18f + 10f * moving,
                lift = (plant - 0.4f) * 0.18f * moving + 0.03f * Mathf.Sin(time * 4f),
            };
            thighL = 30f * step * moving + 12f; thighR = -30f * step * moving + 12f;
            kneeL = 35f * Mathf.Max(0f, -step) * moving + 22f; kneeR = 35f * Mathf.Max(0f, step) * moving + 22f;
            switch (s)
            {
                case Jester.State.KnivesWindup:
                {
                    float w = Ease(t * 1.3f);
                    p.spine = Mathf.Lerp(p.spine, 30f, w); p.lift = -0.25f * w; p.armR = Mathf.Lerp(p.armR, -60f, w); p.elbowR = 50f;
                    thighL = thighR = 60f * w; kneeL = kneeR = 90f * w;
                    break;
                }
                case Jester.State.Knives:
                {
                    float b = Snap(t / 0.5f);
                    p.spine = Mathf.Lerp(-10f, 18f, b); p.armR = Mathf.Lerp(-60f, 110f, b); p.elbowR = Mathf.Lerp(50f, 5f, b);
                    p.armL = 30f; thighL = 50f; thighR = 20f; kneeL = 80f; kneeR = 40f;
                    break;
                }
                case Jester.State.FlipWindup:
                {
                    float w = Ease(t);
                    p.spine = Mathf.Lerp(p.spine, 35f, w); p.lift = -0.3f * w; p.armL = Mathf.Lerp(p.armL, -40f, w); p.armR = Mathf.Lerp(p.armR, -40f, w);
                    thighL = thighR = 70f * w; kneeL = kneeR = 100f * w;
                    break;
                }
                case Jester.State.Flip:
                    p.spine = 40f; p.chest = 20f; p.head = 20f; p.armL = 60f; p.armR = 60f; p.elbowL = p.elbowR = 90f;
                    thighL = thighR = 100f; kneeL = kneeR = 120f;   // (tucked into the somersault)
                    break;
                case Jester.State.StabWindup:
                {
                    float w = Ease(t * 1.4f);
                    p.spine = Mathf.Lerp(p.spine, -6f, w); p.armR = Mathf.Lerp(p.armR, -30f, w); p.elbowR = Mathf.Lerp(30f, 100f, w); p.lunge = -0.15f * w;
                    break;
                }
                case Jester.State.Stab:
                {
                    float b = Snap(t / 0.6f);
                    p.spine = Mathf.Lerp(-6f, 28f, b); p.armR = Mathf.Lerp(-30f, 90f, b); p.elbowR = Mathf.Lerp(100f, 0f, b); p.lunge = Mathf.Lerp(-0.15f, 0.6f, b);
                    thighL = 45f; kneeL = 40f; thighR = -25f;
                    break;
                }
                case Jester.State.LaughWindup:
                {
                    float w = Ease(t * 1.5f), shake = Mathf.Sin(time * 30f) * 6f * w;
                    // (v0.218.2) the marotte arm raised over his head, the arm straight (the marotte held up high as he
                    // laughs - before, the fist stayed at his chest)
                    p.spine = Mathf.Lerp(p.spine, -18f, w) + shake; p.head = Mathf.Lerp(0f, -30f, w); p.armL = Mathf.Lerp(p.armL, 112f, w); p.elbowL = Mathf.Lerp(p.elbowL, 0f, w);
                    break;
                }
                case Jester.State.Laugh:
                    p.spine = 20f + Mathf.Sin(time * 25f) * 8f; p.head = 15f; p.armL = 105f; p.elbowL = 0f; p.armR = -30f;
                    break;
                case Jester.State.Split:
                    p.spine = -8f; p.armL = -70f; p.armR = -70f; p.elbowL = p.elbowR = 5f; p.lift = 0.1f * Mathf.Sin(t * Mathf.PI);
                    break;
                case Jester.State.Dodge:
                    p.spine = 10f; p.armL = 160f; p.armR = 160f; p.elbowL = p.elbowR = 5f;
                    thighL = 60f; thighR = -40f; kneeL = 20f; kneeR = 20f;
                    break;
                case Jester.State.Recover:
                {
                    float w = Ease(t);
                    p.spine = Mathf.Lerp(25f, p.spine, w); p.lift = Mathf.Lerp(-0.15f, p.lift, w);
                    break;
                }
                case Jester.State.BoxWindup:
                {
                    float w = Ease(t * 1.3f);   // (the box drawn back low, in the knife hand)
                    p.spine = Mathf.Lerp(p.spine, 28f, w); p.armR = Mathf.Lerp(p.armR, -55f, w); p.elbowR = 30f; p.lift = -0.15f * w;
                    break;
                }
                case Jester.State.Box:
                {
                    float b = Snap(t / 0.5f);   // (underarm, tossed to roll to the hero's feet)
                    p.spine = Mathf.Lerp(28f, 10f, b); p.armR = Mathf.Lerp(-55f, 70f, b); p.elbowR = 15f;
                    break;
                }
                case Jester.State.Mock:
                    // doubled up laughing, pointing his marotte at the hero
                    p.spine = 26f + Mathf.Sin(time * 26f) * 7f; p.chest = 10f; p.head = -10f + Mathf.Sin(time * 26f + 1f) * 8f;
                    p.armL = 80f; p.elbowL = 15f; p.armR = 20f + Mathf.Sin(time * 26f) * 10f; p.elbowR = 70f;
                    break;
                case Jester.State.Conduct:
                {
                    // (v0.242.0) a conductor: leaning back, the marotte raised high and beating time, the other hand
                    // flung up and out to the stage
                    float w = Ease(t * 3f), beat = Mathf.Sin(time * 14f);
                    p.spine = Mathf.Lerp(p.spine, -14f, w); p.chest = -6f * w; p.head = Mathf.Lerp(p.head, -25f, w);
                    p.armL = Mathf.Lerp(p.armL, 118f + beat * 14f, w); p.elbowL = Mathf.Lerp(p.elbowL, 12f, w);
                    p.armR = Mathf.Lerp(p.armR, 95f - beat * 12f, w); p.elbowR = Mathf.Lerp(p.elbowR, 20f, w);
                    p.lift = 0.06f * Mathf.Abs(beat) * w;
                    break;
                }
            }
            return p;
        }
    }
}

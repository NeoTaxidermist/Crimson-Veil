using UnityEngine;

namespace CrimsonVeil.Combat
{
    /// <summary>
    /// The Executioner, the fourth boss (v0.138, the user: "pak hned začni vytvářet ty další"; from his list "popravčí se
    /// sekerou"; in the proposed descent through the circles the fifth - wrath). Slow and deliberate with a huge reach,
    /// and he punishes a hot-headed hero: every blow he takes feeds his wrath.
    /// <para><b>Attacks</b> (each with a wind-up and the crimson telegraph):</para>
    /// <list type="bullet">
    /// <item><b>Verdict</b> (<see cref="State.VerdictWindup"/>): the axe raised high in both hands and brought down before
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
        public enum State { Walk, VerdictWindup, Verdict, Stuck, SweepWindup, Sweep, SentenceWindup, Sentence, ChargeWindup, Charge, Stunned, Recover, Spent, Roar }

        // ---- the numbers of the fight, in one place
        public const float MaxHealth = 34f;
        public const float WalkSpeed = 1.1f, SightRange = 13f, TurnTime = 0.9f;
        public const float VerdictWindupTime = 1.05f, VerdictTime = 0.24f, StuckTime = 1.2f, VerdictReach = 3.6f, VerdictDamage = 1.5f;
        public const float SweepWindupTime = 0.65f, SweepTime = 0.34f, SweepReach = 3.3f, SweepDamage = 1f;
        public const float SentenceWindupTime = 0.6f, SentenceFollow = 1.5f, SentenceLock = 0.6f, SentenceDamage = 1.5f, SentenceCooldown = 7f;
        public const float ChargeWindupTime = 0.7f, ChargeSpeed = 7.5f, ChargeTime = 1.8f, ChargeDamage = 1f, StunTime = 1.8f, ChargeCooldown = 8f;
        public const float RecoverTime = 0.6f, RoarTime = 1.1f;
        public const float WrathMax = 6f, RageTime = 5f, RageFeed = 0.6f, RageLongest = 9f, RageTempo = 1.4f, SpentTime = 2.4f;
        public const float BladesAt = 0.5f, LastAt = 0.2f, BladeEvery = 4f, BladeFollow = 0.5f;
        public const float HeadShare = 1.5f, BackShare = 1.25f, OpenShare = 1.25f, SpentShare = 2f;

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

        public override bool EngagedWithHero => !IsDead && HasTarget
            && (Current != State.Walk || (Mathf.Abs(target.Position.x - transform.position.x) < SightRange
                                          && Mathf.Abs(target.Position.y - transform.position.y) < 4f));
        public override int CrimsonWorth => 34;

        float stateTime, turnTimer, fall, lastX, moving, phase, rageLeft;
        float sentenceTimer = 2f, chargeTimer = 4f, bladeTimer;
        int nextHeavy, lastStepSign;
        bool secondVerdict, pendingRoar, struckThisMove;

        Transform visual, axe;
        Vector3 axeAxis;
        CrimsonVeil.Core.RigJoint spineJ, chestJ, headJ, armLJ, elbowLJ, armRJ, elbowRJ, thighLJ, kneeLJ, thighRJ, kneeRJ;
        Transform handL, handR, lowerArmL, lowerArmR, gripL0, gripL3, gripR0, gripR3;
        CrimsonVeil.Player.HeroHands hands;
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
            if (axe != null) { axe.SetParent(visual, true); axeAxis = LongAxis(axe); }
            if (visual != null)
                foreach (var r in visual.GetComponentsInChildren<Renderer>(true))
                    foreach (var m in r.sharedMaterials)
                        if (m != null && CrimsonMaterial == null && m.name.Contains("Crimson")) CrimsonMaterial = m;
            SetupRig();
            lastX = transform.position.x;
        }

        static Vector3 LongAxis(Transform t)
        {
            var mf = t.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) return Vector3.up;
            var b = mf.sharedMesh.bounds;
            var e = b.extents;
            int k = e.x >= e.y && e.x >= e.z ? 0 : (e.y >= e.z ? 1 : 2);
            var axis = Vector3.zero; axis[k] = 1f;   // (the haft runs on up from the grip: +)
            return axis;
        }

        static Quaternion Lay(Vector3 axis, Vector3 dir, Vector3 edgeLocal, Vector3 edgeWorld)
        {
            var q = Quaternion.FromToRotation(axis, dir);
            Vector3 e = q * edgeLocal, want = Vector3.ProjectOnPlane(edgeWorld, dir);
            if (want.sqrMagnitude > 1e-6f && e.sqrMagnitude > 1e-6f) q = Quaternion.FromToRotation(Vector3.ProjectOnPlane(e, dir), want) * q;
            return q;
        }

        void SetupRig()
        {
            var model = visual != null ? CreatureParts.Find(visual, "Model") : null;
            if (model == null) return;
            Transform F(string n) => CrimsonVeil.Core.RigJoint.FindDeep(model, n);
            Vector3 up = model.up, forward = model.forward;
            Vector3 lateral = Vector3.Cross(up, forward).normalized;
            CrimsonVeil.Core.RigJoint J(string bone, string child)
            {
                var b = F(bone); var c = F(child);
                return b == null || c == null ? null : CrimsonVeil.Core.RigJoint.Create(b, lateral, () => c.position, forward);
            }
            spineJ = J("Spine", "Chest"); chestJ = J("Chest", "Head");
            var h = F("Head");
            headJ = h == null ? null : CrimsonVeil.Core.RigJoint.Create(h, lateral, () => h.position + h.up * 0.2f, forward);
            armLJ = J("UpperArm.L", "LowerArm.L"); armRJ = J("UpperArm.R", "LowerArm.R");
            elbowLJ = J("LowerArm.L", "Hand.L"); elbowRJ = J("LowerArm.R", "Hand.R");
            thighLJ = J("UpperLeg.L", "LowerLeg.L"); thighRJ = J("UpperLeg.R", "LowerLeg.R");
            kneeLJ = J("LowerLeg.L", "Foot.L"); kneeRJ = J("LowerLeg.R", "Foot.R");
            handL = F("Hand.L"); handR = F("Hand.R"); lowerArmL = F("LowerArm.L"); lowerArmR = F("LowerArm.R");
            gripL0 = F("Finger.L.0.1"); gripL3 = F("Finger.L.3.1"); gripR0 = F("Finger.R.0.1"); gripR3 = F("Finger.R.3.1");
            var hips = F("Hips");
            if (hips != null)
            {
                var hh = new CrimsonVeil.Player.HeroHands(model, hips);
                if (hh.IsReady) hands = hh;
            }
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
            bool sees = HasTarget && Mathf.Abs(dx) < SightRange && Mathf.Abs(target.Position.y - pos.y) < 4f;
            int want = sees ? (dx >= 0f ? 1 : -1) : Facing;
            if (want != Facing && Current == State.Walk)
            {
                turnTimer += dt;
                if (turnTimer >= TurnTime / Tempo) { Facing = want; turnTimer = 0f; }
            }
            else turnTimer = 0f;

            // under half his life the blades fall on the hero now and then
            if (Phase >= 2 && EngagedWithHero && Current != State.Roar)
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
                    var sit = new ExecutionerLogic.Situation
                    {
                        facesHero = sees && want == Facing, distance = Mathf.Abs(dx), heroAbove = HasTarget ? target.Position.y - pos.y : 0f,
                        sentenceReady = sentenceTimer <= 0f, chargeReady = chargeTimer <= 0f,
                    };
                    var next = ExecutionerLogic.Choose(sit, ref nextHeavy);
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
            }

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

        protected override float DamageMultiplier(in DamageInfo info)
            => ExecutionerLogic.Share(FromFront(info), OnHead(info), Current == State.Stuck || Current == State.Stunned, Current == State.Spent);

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

        /// <summary>The axe is in the arm on the camera's side (before his body whichever way he faces).</summary>
        Transform AxeHand(out Transform forearm)
        {
            float side = visual != null ? visual.TransformDirection(Vector3.right).x : Facing;
            forearm = side >= 0f ? lowerArmR : lowerArmL;
            return side >= 0f ? handR : handL;
        }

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
                default: return 0f;
            }
        }

        void Animate(float dt)
        {
            float x = transform.position.x, moved = Mathf.Abs(x - lastX);
            lastX = x;
            moving = Mathf.Lerp(moving, dt > 0f ? Mathf.Clamp01(moved / dt / WalkSpeed) : 0f, 1f - Mathf.Exp(-6f * dt));
            phase = Mathf.Repeat(phase + moved / ExecutionerPose.Stride, 1f);
            int stepSign = Mathf.Sin(phase * Mathf.PI * 2f) >= 0f ? 1 : -1;
            if (stepSign != lastStepSign && moving > 0.4f) { GameSound.Play(Cue.BossStep, 0.85f); CombatFx.Shake(0.035f); }
            lastStepSign = stepSign;
            var pose = ExecutionerPose.Body(Current, Progress(), moving, phase, Time.time, Raging, out float thighL, out float thighR, out float knL, out float knR);
            bool snap = Current == State.Verdict || Current == State.Sweep;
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
            float side = visual != null ? visual.TransformDirection(Vector3.right).x : Facing;
            var aArm = side >= 0f ? armRJ : armLJ; var aElbow = side >= 0f ? elbowRJ : elbowLJ;
            var oArm = side >= 0f ? armLJ : armRJ; var oElbow = side >= 0f ? elbowLJ : elbowRJ;
            spineJ?.Set(posed.spine); chestJ?.Set(posed.chest); headJ?.Set(posed.head);
            aArm?.Set(posed.armL); aElbow?.Set(posed.elbowL);
            oArm?.Set(posed.armR); oElbow?.Set(posed.elbowR);
            thighLJ?.Set(legL); thighRJ?.Set(legR); kneeLJ?.Set(-kneeL); kneeRJ?.Set(-kneeR);
            hands?.Apply(1f, 1f, dt);
            PlaceAxe();
        }

        Vector3 Grip(Transform hand)
        {
            Transform f0 = hand == handL ? gripL0 : gripR0, f3 = hand == handL ? gripL3 : gripR3;
            return f0 != null && f3 != null ? Vector3.Lerp(f0.position, f3.position, 0.5f) : hand.position;
        }

        void PlaceAxe()
        {
            if (axe == null) return;
            var hand = AxeHand(out var fore);
            if (hand == null) return;
            Vector3 front = new Vector3(Facing, 0f, 0f);
            Vector3 along = fore != null ? (hand.position - fore.position).normalized : Vector3.down;
            Vector3 dir, edge;
            switch (Current)
            {
                case State.VerdictWindup: case State.Verdict: case State.Stuck:
                    // the haft runs on from the forearm; the edge towards the blow (forward, then down into the floor)
                    dir = along; edge = Current == State.Stuck ? Vector3.down : (front - Vector3.up * 0.4f).normalized; break;
                case State.SweepWindup: case State.Sweep:
                    dir = along; edge = front; break;
                case State.SentenceWindup: case State.Sentence:
                    dir = along; edge = Vector3.down; break;   // (pointed at the condemned)
                case State.Charge: case State.ChargeWindup:
                    dir = (-front * 0.9f + Vector3.down * 0.5f).normalized; edge = Vector3.down; break;   // (dragged behind him)
                default:
                    // at rest, upright before him, its blade up by his shoulder
                    dir = (Vector3.up + front * 0.15f).normalized; edge = front; break;
            }
            axe.SetPositionAndRotation(Grip(hand), Lay(axeAxis, dir, Vector3.back, edge));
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
                    // both hands up, the axe raised high behind his head, rocking back on his heels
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

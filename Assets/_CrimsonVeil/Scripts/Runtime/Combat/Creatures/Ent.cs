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
    /// <item><b>Roots</b> (<see cref="State.RootsWindup"/>): the floor cracks under the hero and a root spike bursts out
    /// a moment later (<see cref="RootSpike"/>) - move off.</item>
    /// <item><b>Sweep</b> (<see cref="State.SweepWindup"/>): a great bough swept low at its full reach - jump it.</item>
    /// <item><b>Throw</b> (<see cref="State.ThrowWindup"/>): it tears a hanged man off a bough and flings him at the
    /// hero (<see cref="ThrownBody"/>).</item>
    /// <item><b>Noose</b> (<see cref="State.NooseWindup"/>): a noose let down from a bough over the hero; still under it
    /// when it falls, he is yanked up into the air (<see cref="DroppedNoose"/>).</item>
    /// </list>
    /// <para><b>The hanged</b>: while they hang from its boughs (the game's <see cref="HangedMan"/>, swinging at the
    /// hero) it heals; cut their ropes (an arrow, any blade) and they drop - and it weakens.</para>
    /// <para><b>Defence</b>: its bark turns much of a blow from the front (<see cref="BarkShare"/>); but cut, it bleeds
    /// for a while (<see cref="BleedTime"/>), and a bleeding wound takes more (<see cref="BleedShare"/>).</para>
    /// <para><b>Phases</b>: under half its life it shakes all the hanged off its boughs (no more healing) and its roots
    /// burst out quicker; under a fifth it tears itself out of the earth and strides after the hero.</para>
    /// <para>(v0.145, the user: "čekal bych, že i ent bude schopný chůze. A když jsem daleko, můžu útočit z dálky a on
    /// mě nezraní") It lumbers after the hero from the start (<see cref="WalkSpeed"/>; striding when uprooted,
    /// <see cref="StrideSpeed"/>). Struck from beyond its sight it knows where the blow came from and stays after him
    /// (<see cref="AlertTime"/>, as far as <see cref="AlertRange"/>); a hero far off gets its roots quicker
    /// (<see cref="FarRootsCooldown"/>) - there is no standing off to shoot it.</para>
    /// </summary>
    [RequireComponent(typeof(CapsuleCollider))]
    public sealed class Ent : CreatureBase, IBoss, CrimsonVeil.CameraSystem.ICameraSubject
    {
        public string BossName => "Ent";
        public float[] PhaseMarks => Marks;
        static readonly float[] Marks = { ShakeAt, UprootAt };
        public enum State { Walk, RootsWindup, Roots, SweepWindup, Sweep, ThrowWindup, Throw, NooseWindup, Noose, Recover, Groan }

        // ---- the numbers of the fight, in one place
        public const float MaxHealth = 40f;
        public const float SightRange = 18f, TurnTime = 1.4f, WalkSpeed = 1.0f, StrideSpeed = 1.8f, KeepDistance = 4.5f;
        public const float AlertTime = 10f, AlertRange = 45f, FarAt = 10f, FarRootsCooldown = 2.4f;
        public const float RootsWindupTime = 0.6f, RootsTime = 0.5f, RootsCooldown = 5f, RagingRootsCooldown = 2.8f, RootDamage = 1f;
        public const float SweepWindupTime = 0.85f, SweepTime = 0.5f, SweepReach = 6.6f, SweepDamage = 1f, SweepCooldown = 2.4f;
        public const float ThrowWindupTime = 0.6f, ThrowTime = 0.3f, ThrowCooldown = 6f;
        public const float NooseWindupTime = 0.5f, NooseTime = 0.8f, NooseCooldown = 9f;
        public const float RecoverTime = 0.7f, GroanTime = 1.4f;
        public const float RegenPerHanged = 0.12f;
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
        /// <summary>The hanged men on its boughs (alive on their ropes or fallen).</summary>
        public IReadOnlyList<HangedMan> Hanged => hanged;
        public int StillHanging { get { int n = 0; foreach (var h in hanged) if (h != null && !h.Fallen) n++; return n; } }
        public Transform RootTemplate { get; private set; }
        public Material CrimsonMaterial { get; private set; }
        public Material InkMaterial { get; private set; }

        /// <summary>The HangedMan prefab hung from its boughs (set by the level kit).</summary>
        public GameObject HangedPrefab;

        public override bool EngagedWithHero => !IsDead && HasTarget
            && Mathf.Abs(target.Position.x - transform.position.x) < (alertLeft > 0f ? AlertRange : SightRange)
            && Mathf.Abs(target.Position.y - transform.position.y) < (alertLeft > 0f ? 12f : 6f);
        /// <summary>Struck from where it did not see the hero: it knows where he is for a while.</summary>
        public bool Alerted => alertLeft > 0f;
        public override int CrimsonWorth => 40;

        float stateTime, turnTimer, fall, lastX, moving, phase, bleedLeft, alertLeft;
        float rootsTimer = 1.5f, sweepTimer, throwTimer = 3f, nooseTimer = 5f;
        bool pendingGroan, struckThisMove, acted;
        int lastStepSign;
        readonly List<HangedMan> hanged = new List<HangedMan>();
        readonly List<Transform> anchors = new List<Transform>();

        Transform visual;
        CrimsonVeil.Core.RigJoint spineJ, chestJ, headJ, armLJ, elbowLJ, armRJ, elbowRJ, thighLJ, kneeLJ, thighRJ, kneeRJ;
        Transform handL, handR;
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

        protected override void Start()
        {
            base.Start();
            // the hanged hung from its boughs
            if (HangedPrefab == null) return;
            for (int i = 0; i < anchors.Count; i++)
            {
                var a = anchors[i];
                // (v0.143: the rope as long as it takes to hang him at the hero's height under his bough, however high it is)
                float len = Mathf.Clamp(a.position.y - transform.position.y - HangedHeight, 0.3f, 8f);
                var go = Instantiate(HangedPrefab, a.position + Vector3.down * (len + 1.7f), Quaternion.identity);
                go.name = "Hanged " + i;
                var h = go.GetComponent<HangedMan>();
                if (h == null) { Destroy(go); continue; }
                h.Hang(a, len, transform.position.y);
                hanged.Add(h);
            }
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
            spineJ = J("Spine", "Chest"); chestJ = J("Chest", "Neck"); headJ = J("Neck", "Head");
            armLJ = J("UpperArm.L", "LowerArm.L"); armRJ = J("UpperArm.R", "LowerArm.R");
            elbowLJ = J("LowerArm.L", "Hand.L"); elbowRJ = J("LowerArm.R", "Hand.R");
            thighLJ = J("UpperLeg.L", "LowerLeg.L"); thighRJ = J("UpperLeg.R", "LowerLeg.R");
            kneeLJ = J("LowerLeg.L", "Foot.L"); kneeRJ = J("LowerLeg.R", "Foot.R");
            handL = F("Hand.L"); handR = F("Hand.R");
            for (int i = 0; i < 8; i++) { var a = F("Hang." + i); if (a != null) anchors.Add(a); }
        }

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
            rootsTimer -= dt; sweepTimer -= dt; throwTimer -= dt; nooseTimer -= dt; alertLeft -= dt;
            if (bleedLeft > 0f)
            {
                bleedLeft -= dt;
                if (Random.value < dt * 10f) CombatFx.Burst(transform.position + new Vector3(Facing * 0.3f, 1.4f + Random.value * 1.4f, -0.3f), Vector2.down, CombatFx.Crimson, 2, 1.5f);
            }
            CheckPhase();
            // while the hanged hang from its boughs it heals
            int hanging = StillHanging;
            if (hanging > 0 && EngagedWithHero && Health.Current < Health.Max) Health.Heal(RegenPerHanged * hanging * dt);

            var pos = transform.position;
            float dx = HasTarget ? target.Position.x - pos.x : 0f;
            bool sees = EngagedWithHero;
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
                        rootsReady = rootsTimer <= 0f, sweepReady = sweepTimer <= 0f, throwReady = throwTimer <= 0f && hanging > 0, nooseReady = nooseTimer <= 0f,
                    };
                    var next = EntLogic.Choose(sit);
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
                        // its arms driven into the earth: the root bursts out under the hero
                        CombatFx.Shake(0.35f);
                        if (HasTarget) RootSpike.Raise(target.Position.x, target.Position.y, RootTemplate, gameObject, RootDamage);
                        if (Phase >= 2 && HasTarget) RootSpike.Raise(target.Position.x + Facing * 2.2f, target.Position.y, RootTemplate, gameObject, RootDamage, 0.35f);
                    }
                    if (stateTime >= RootsTime) Enter(State.Recover);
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
                case State.ThrowWindup:
                    if (stateTime >= ThrowWindupTime) Enter(State.Throw);
                    break;
                case State.Throw:
                    if (!acted && stateTime >= 0.1f) { acted = true; ThrowOne(); }
                    if (stateTime >= ThrowTime) Enter(State.Recover);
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
            if (s == State.RootsWindup)
            {
                bool far = HasTarget && Mathf.Abs(target.Position.x - transform.position.x) > FarAt;
                rootsTimer = far ? Mathf.Min(FarRootsCooldown, Phase >= 2 ? RagingRootsCooldown : RootsCooldown) : (Phase >= 2 ? RagingRootsCooldown : RootsCooldown);
            }
            if (s == State.SweepWindup) sweepTimer = SweepCooldown;
            if (s == State.ThrowWindup) throwTimer = ThrowCooldown;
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
                case State.ThrowWindup: CombatFx.Telegraph(p + new Vector3(Facing * 1f, 6.4f, 0f)); break;
                case State.NooseWindup: CombatFx.Telegraph(p + new Vector3(Facing * 1.9f, 6f, 0f)); break;
            }
        }

        /// <summary>Tears the hanged man nearest the hero off its bough and flings him at the hero.</summary>
        void ThrowOne()
        {
            HangedMan pick = null;
            float best = float.MaxValue;
            foreach (var h in hanged)
            {
                if (h == null || h.Fallen) continue;
                float d = HasTarget ? Mathf.Abs(h.transform.position.x - target.Position.x) : 0f;
                if (d < best) { best = d; pick = h; }
            }
            if (pick == null || !HasTarget) return;
            var from = pick.transform.position + Vector3.down * 0.8f;
            ThrownBody.Fling(pick.transform, from, target.Position + Vector3.up * 0.9f, gameObject);
            hanged.Remove(pick);
            Destroy(pick.gameObject);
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

        protected override float DamageMultiplier(in DamageInfo info) => EntLogic.Share(FromFront(info), Bleeding);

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
                case State.ThrowWindup: return Mathf.Clamp01(stateTime / ThrowWindupTime);
                case State.Throw: return Mathf.Clamp01(stateTime / ThrowTime);
                case State.NooseWindup: return Mathf.Clamp01(stateTime / NooseWindupTime);
                case State.Noose: return Mathf.Clamp01(stateTime / NooseTime);
                case State.Recover: return Mathf.Clamp01(stateTime / RecoverTime);
                case State.Groan: return Mathf.Clamp01(stateTime / GroanTime);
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
            var fArm = side >= 0f ? armRJ : armLJ; var fElbow = side >= 0f ? elbowRJ : elbowLJ;
            var bArm = side >= 0f ? armLJ : armRJ; var bElbow = side >= 0f ? elbowLJ : elbowRJ;
            spineJ?.Set(posed.spine); chestJ?.Set(posed.chest); headJ?.Set(posed.head);
            fArm?.Set(posed.armL); fElbow?.Set(posed.elbowL);
            bArm?.Set(posed.armR); bElbow?.Set(posed.elbowR);
            thighLJ?.Set(legL); thighRJ?.Set(legR); kneeLJ?.Set(-kneeL); kneeRJ?.Set(-kneeR);
        }
    }

    /// <summary>The Ent's rules, engine independent.</summary>
    public static class EntLogic
    {
        public struct Situation
        {
            public bool sees, facesHero, rootsReady, sweepReady, throwReady, nooseReady;
            public float distance, heroAbove;
        }

        /// <summary>
        /// What it starts: a hero within the bough's reach before it is swept (when the sweep is ready); further off it
        /// flings a hanged man (while one hangs), else its roots burst under him, else the noose; seen at all, the roots
        /// reach him even behind it. Else nothing.
        /// </summary>
        public static Ent.State Choose(Situation s)
        {
            if (!s.sees) return Ent.State.Walk;
            if (s.facesHero && s.sweepReady && s.distance < Ent.SweepReach && s.heroAbove < 2f) return Ent.State.SweepWindup;
            if (s.facesHero && s.throwReady && s.distance >= 4f) return Ent.State.ThrowWindup;
            if (s.rootsReady && s.distance >= 2f) return Ent.State.RootsWindup;
            if (s.facesHero && s.nooseReady && s.distance >= 2f && s.distance < 10f) return Ent.State.NooseWindup;
            return Ent.State.Walk;
        }

        /// <summary>Its bark turns much of a blow from the front; behind it whole; a bleeding wound more.</summary>
        public static float Share(bool fromFront, bool bleeding) => bleeding ? Ent.BleedShare : (fromFront ? Ent.BarkShare : Ent.BackShare);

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
                case Ent.State.ThrowWindup:
                {
                    // reaching up into its crown for a hanged man
                    float w = Ease(t * 1.3f);
                    p.spine = Mathf.Lerp(p.spine, -12f, w); p.head = Mathf.Lerp(p.head, -15f, w);
                    p.armL = Mathf.Lerp(p.armL, 170f, w); p.elbowL = Mathf.Lerp(15f, 60f, w);
                    break;
                }
                case Ent.State.Throw:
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
                {
                    // its crown thrown back, shaking, the boughs flung wide
                    float w = Ease(t * 2f), shake = Mathf.Sin(time * 30f) * 4f * w;
                    p.spine = Mathf.Lerp(p.spine, -14f, w) + shake; p.chest = Mathf.Lerp(p.chest, -10f, w) + shake; p.head = Mathf.Lerp(p.head, -18f, w);
                    p.armL = Mathf.Lerp(p.armL, 110f, w); p.elbowL = 5f; p.armR = Mathf.Lerp(p.armR, 100f, w); p.elbowR = 5f;
                    break;
                }
            }
            return p;
        }
    }
}

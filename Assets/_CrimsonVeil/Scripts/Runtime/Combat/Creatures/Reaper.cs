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
    /// </summary>
    [RequireComponent(typeof(CapsuleCollider))]
    public sealed class Reaper : CreatureBase, IBoss
    {
        public string BossName => Phase >= 3 && !IsDead ? "Smrtka " + ReaperLogic.Clock(countdown) : "Smrtka";
        public float[] PhaseMarks => Marks;
        static readonly float[] Marks = { ShatterAt, LastAt };
        public enum State { Float, ReapWindup, Reap, HookWindup, Hook, GlassWindup, Fade, SoulsWindup, ThrowWindup, Throw, Stunned, Recover, Toll, FinalWindup, Final }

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

        /// <summary>The wraith he calls up as a soul (set by the level kit).</summary>
        public GameObject SoulPrefab;

        public override bool EngagedWithHero => !IsDead && HasTarget
            && Mathf.Abs(target.Position.x - transform.position.x) < SightRange && Mathf.Abs(target.Position.y - transform.position.y) < 6f;
        public override int CrimsonWorth => 36;
        protected override float HitReel => 0.1f;

        float stateTime, fall, lastX, bob, countdown = Countdown;
        float hookTimer = 2f, glassTimer = 6f, fadeTimer = 4f, soulsTimer = 8f, throwTimer = 3f;
        bool struck, acted, pendingToll, quickReap;
        int lastThrow;
        readonly List<Enemy> souls = new List<Enemy>();
        ReaperHook hook;
        ThrownScythe thrown;

        Transform visual, scythe;
        Vector3 scytheAxis, bladeAxis = Vector3.back;
        CrimsonVeil.Core.RigJoint spineJ, chestJ, headJ, armLJ, elbowLJ, armRJ, elbowRJ;
        Transform handL, handR, lowerArmL, lowerArmR, gripL0, gripL3, gripR0, gripR3;
        CrimsonVeil.Player.HeroHands hands;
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
            if (scythe != null) { scythe.SetParent(visual, true); scytheAxis = LongAxis(scythe); bladeAxis = BladeAxis(scythe, scytheAxis); }
            if (visual != null)
            {
                bodyRenderers = visual.GetComponentsInChildren<Renderer>(true);
                foreach (var r in bodyRenderers)
                    foreach (var m in r.sharedMaterials)
                        if (m != null && CrimsonMaterial == null && m.name.Contains("Crimson")) CrimsonMaterial = m;
            }
            SetupRig();
            lastX = transform.position.x;
        }

        static Vector3 LongAxis(Transform t)
        {
            var mf = t.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) return Vector3.up;
            var e = mf.sharedMesh.bounds.extents;
            int k = e.x >= e.y && e.x >= e.z ? 0 : (e.y >= e.z ? 1 : 2);
            var axis = Vector3.zero; axis[k] = 1f;
            return axis;
        }

        /// <summary>Where the blade runs out from the snath in the scythe's own axes: its second longest extent, to the side
        /// its bounds lie. (Not Vector3.back: the import keeps Blender's axes in the mesh - the snath along z - and "back"
        /// lay along the snath itself, so the blade's turn was never set and it hung edge-on.)</summary>
        static Vector3 BladeAxis(Transform t, Vector3 snath)
        {
            var mf = t.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) return Vector3.back;
            var b = mf.sharedMesh.bounds;
            int best = -1;
            for (int i = 0; i < 3; i++)
                if (Mathf.Abs(snath[i]) < 0.5f && (best < 0 || b.extents[i] > b.extents[best])) best = i;
            var axis = Vector3.zero; axis[best] = b.center[best] < 0f ? -1f : 1f;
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
            spineJ = J("Spine", "Chest"); chestJ = J("Chest", "Neck");
            var h = F("Head");
            headJ = h == null ? null : CrimsonVeil.Core.RigJoint.Create(h, lateral, () => h.position + h.up * 0.2f, forward);
            armLJ = J("UpperArm.L", "LowerArm.L"); armRJ = J("UpperArm.R", "LowerArm.R");
            elbowLJ = J("LowerArm.L", "Hand.L"); elbowRJ = J("LowerArm.R", "Hand.R");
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
            hookTimer -= dt; glassTimer -= dt; fadeTimer -= dt; soulsTimer -= dt; throwTimer -= dt;
            CheckPhase();
            TendSouls();
            var pos = transform.position;
            float dx = HasTarget ? target.Position.x - pos.x : 0f;
            bool sees = EngagedWithHero;
            int want = sees ? (dx >= 0f ? 1 : -1) : Facing;
            if (want != Facing && (Current == State.Float || Current == State.Recover)) Facing = want;   // (he turns as a shade does: at once)

            // the cracked hourglass: sand trails him
            if (Phase >= 2 && Random.value < dt * 14f)
                CombatFx.Burst(pos + new Vector3(Random.Range(-0.4f, 0.4f), Random.Range(0.6f, 2.2f), -0.2f), Vector2.down, CombatFx.Crimson, 1, 0.8f);
            // the great hourglass runs out
            if (Phase >= 3 && Current != State.FinalWindup && Current != State.Final && Current != State.Toll)
            {
                countdown -= dt;
                if (countdown <= 0f) { countdown = 0f; Enter(State.FinalWindup); }
            }

            float vx = 0f;
            switch (Current)
            {
                case State.Float:
                {
                    if (pendingToll) { pendingToll = false; Enter(State.Toll); break; }
                    var sit = new ReaperLogic.Situation
                    {
                        sees = sees, facesHero = sees && want == Facing, distance = Mathf.Abs(dx), heroAbove = HasTarget ? target.Position.y - pos.y : 0f,
                        hookReady = hookTimer <= 0f, glassReady = glassTimer <= 0f, fadeReady = fadeTimer <= 0f, soulsReady = soulsTimer <= 0f && SoulPrefab != null && LiveSouls == 0,
                        throwReady = throwTimer <= 0f && Phase >= 2, phase = Phase,
                    };
                    var next = ReaperLogic.Choose(sit, ref lastThrow);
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
                        GameSound.Play(Cue.SentenceToll, 0.8f);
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
                        GameSound.Play(Cue.DoctorVanish, 0.9f);
                        quickReap = true;
                        Enter(State.ReapWindup);
                    }
                    break;
                case State.SoulsWindup:
                    if (stateTime >= SoulsWindupTime / Tempo) { CallSouls(); Enter(State.Recover); }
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
                        GameSound.Play(Cue.SentenceToll);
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
                        GameSound.Play(Cue.AxeSwing);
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
            GameSound.Play(Cue.Dissolve, 0.8f);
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
            if (s == State.Reap || s == State.HookWindup || s == State.ThrowWindup) GameSound.Play(Cue.AxeSwing, s == State.Reap ? 1f : 0.6f);
            if (s == State.Fade)
            {
                ShowBody(false);
                CombatFx.Burst(transform.position + Vector3.up * 1.5f, Vector2.up, CombatFx.Ink, 40, 4f);
                GameSound.Play(Cue.DoctorVanish);
            }
            if (s == State.FinalWindup) GameSound.Play(Cue.SentenceToll);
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
            }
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
            if (Current == State.GlassWindup && (info.kind == DamageKind.Arrow || info.kind == DamageKind.Pierce))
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
            foreach (var s in souls) if (s != null && !s.IsDead) s.ReceiveHit(new DamageInfo { amount = 999f });
            base.OnDeath();
        }

        // ------------------------------------------------------------------ the body

        Transform ScytheHand(out Transform forearm)
        {
            float side = visual != null ? visual.TransformDirection(Vector3.right).x : Facing;
            forearm = side >= 0f ? lowerArmR : lowerArmL;
            return side >= 0f ? handR : handL;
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
                case State.Stunned: return Mathf.Clamp01(stateTime / StunTime);
                case State.Recover: return Mathf.Clamp01(stateTime / RecoverTime);
                case State.Toll: return Mathf.Clamp01(stateTime / TollTime);
                case State.FinalWindup: return Mathf.Clamp01(stateTime / FinalWindupTime);
                case State.Final: return Mathf.Clamp01(stateTime / FinalTime);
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
            var aArm = side >= 0f ? armRJ : armLJ; var aElbow = side >= 0f ? elbowRJ : elbowLJ;
            var oArm = side >= 0f ? armLJ : armRJ; var oElbow = side >= 0f ? elbowLJ : elbowRJ;
            spineJ?.Set(posed.spine); chestJ?.Set(posed.chest); headJ?.Set(posed.head);
            aArm?.Set(posed.armL); aElbow?.Set(posed.elbowL);
            oArm?.Set(posed.armR); oElbow?.Set(posed.elbowR);
            hands?.Apply(1f, 1f, dt);
            PlaceScythe();
        }

        Vector3 Grip(Transform hand)
        {
            Transform f0 = hand == handL ? gripL0 : gripR0, f3 = hand == handL ? gripL3 : gripR3;
            return f0 != null && f3 != null ? Vector3.Lerp(f0.position, f3.position, 0.5f) : hand.position;
        }

        void PlaceScythe()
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
            scythe.SetPositionAndRotation(Grip(hand), Lay(scytheAxis, dir, bladeAxis, edge));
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
            public float distance, heroAbove;
            public int phase;
        }

        /// <summary>
        /// What he starts while floating: within the scythe's reach the reap; else the hourglass when it is ready; the
        /// souls; from afar the hook (or, the hourglass cracked, the scythe thrown, in turn); a hero far off he comes at
        /// through the dark; else he floats on.
        /// </summary>
        public static Reaper.State Choose(Situation s, ref int lastThrow)
        {
            if (!s.sees) return Reaper.State.Float;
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

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace RelaxingGame
{
    public enum BuffKind { Speed, Vitality, Strength, Endurance }
    public class ActiveBuff { public BuffKind Kind; public float Remaining, Total; }

    /// <summary>
    /// One animal in the valley (the player's or an NPC's). It has its own health, stamina, speed and attack,
    /// walks with a CharacterController, and is told what to do by a "brain" (PlayerBrain or AiBrain).
    /// </summary>
    public class Animal : MonoBehaviour
    {
        public static readonly List<Animal> All = new List<Animal>();

        public AnimalDef Def { get; private set; }
        public string DisplayName { get; private set; }
        public bool IsPlayer { get; private set; }
        public float Health { get; private set; }
        public float Stamina { get; set; }
        public bool Alive { get; private set; } = true;
        public bool Exhausted { get; private set; }
        public bool Running { get; private set; }
        public bool Grounded { get; private set; }
        public bool Frozen;

        public Vector3 MoveDir;
        public bool Sprint, WantJump;

        public Animal LastAttacker;
        public float LastHurtTime = -99f, LastCombatTime = -99f;
        public float Radius => cc != null ? cc.radius : 1f;

        public readonly List<ActiveBuff> Buffs = new List<ActiveBuff>();
        public bool Has(BuffKind kind) { foreach (var b in Buffs) if (b.Kind == kind) return true; return false; }
        public float SpeedMult => Has(BuffKind.Speed) ? Tuning.SpeedBuff : 1f;
        public float DamageMult => Has(BuffKind.Strength) ? Tuning.StrengthBuff : 1f;
        public float MaxHealth => Def.MaxHealth * (Has(BuffKind.Vitality) ? Tuning.VitalityBuff : 1f);

        public static string BuffName(BuffKind kind) => kind switch
        {
            BuffKind.Speed => "Speed +45%", BuffKind.Vitality => "Vitality +40% health", BuffKind.Strength => "Strength +50%", _ => "Endurance"
        };

        /// <summary>Starts (or renews) a timed potion effect.</summary>
        public void AddBuff(BuffKind kind, float seconds)
        {
            float before = MaxHealth;
            var existing = Buffs.Find(b => b.Kind == kind);
            if (existing != null) { existing.Remaining = existing.Total = seconds; }
            else Buffs.Add(new ActiveBuff { Kind = kind, Remaining = seconds, Total = seconds });
            Health = Mathf.Min(MaxHealth, Health + (MaxHealth - before));
        }

        void TickBuffs(float dt)
        {
            if (Buffs.Count == 0) return;
            for (int i = Buffs.Count - 1; i >= 0; i--) { Buffs[i].Remaining -= dt; if (Buffs[i].Remaining <= 0f) Buffs.RemoveAt(i); }
            Health = Mathf.Min(Health, MaxHealth);
        }
        public Vector3 Center => transform.position + Vector3.up * (Def.ModelHeight * 0.5f);
        public float HorizontalSpeed { get; private set; }

        public event Action<Animal, Animal> Died;
        public event Action<Animal, float, Animal> Damaged;

        CharacterController cc;
        Transform visual, model;
        Material[] mats = Array.Empty<Material>();
        float nextBorderHint, velY, flash, attackAnim, phase, deathT, nextAttack, hitAt, knockTimer;
        bool hitPending;
        Vector3 knock, lastPos;
        Canvas barCanvas; Image barFill, barBack; Text barName; Transform barRoot;

        const float Gravity = 38f;
        const float AttackAnimLength = 0.45f;
        AnimalRig rig;
        public AnimalRig Rig => rig;

        public static Animal Spawn(AnimalKind kind, Vector3 position, string displayName, bool isPlayer, Transform parent = null)
        {
            var go = new GameObject(displayName);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.position = position;
            var a = go.AddComponent<Animal>();
            a.Setup(kind, displayName, isPlayer);
            return a;
        }

        void Setup(AnimalKind kind, string displayName, bool isPlayer)
        {
            Def = AnimalDef.Get(kind); DisplayName = displayName; IsPlayer = isPlayer;
            Health = MaxHealth; Stamina = Def.MaxStamina;

            cc = gameObject.AddComponent<CharacterController>();
            cc.radius = Def.ModelHeight * 0.20f; cc.height = Def.ModelHeight; cc.center = new Vector3(0, Def.ModelHeight * 0.5f, 0);
            cc.stepOffset = Def.ModelHeight * 0.18f; cc.slopeLimit = 55f; cc.skinWidth = 0.06f; cc.minMoveDistance = 0f;

            visual = new GameObject("Visual").transform; visual.SetParent(transform, false);
            var prefab = Resources.Load<GameObject>(Def.Resource);
            var rigTemplate = AnimalRig.GetTemplate(Def.Kind);
            if (rigTemplate != null)
            {
                var inst = Instantiate(rigTemplate, visual); inst.SetActive(true);
                model = inst.transform; model.localPosition = Vector3.zero; model.localRotation = Quaternion.identity; model.localScale = Vector3.one * Def.ModelHeight;
                rig = inst.GetComponent<AnimalRig>();
                var rigList = new List<Material>();
                foreach (var r in model.GetComponentsInChildren<Renderer>()) { foreach (var m in r.materials) { rigList.Add(m); m.EnableKeyword("_EMISSION"); } r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; }
                mats = rigList.ToArray();
            }
            else if (prefab != null)
            {
                model = Instantiate(prefab, visual).transform; model.localPosition = Vector3.zero; model.localRotation = Quaternion.identity; model.localScale = Vector3.one;
                var rs = model.GetComponentsInChildren<Renderer>();
                Bounds b = default; bool first = true;
                foreach (var r in rs) { if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds); }
                float scale = first ? 1f : Def.ModelHeight / Mathf.Max(0.01f, b.size.y);
                model.localScale = Vector3.one * scale;
                if (!first)
                {
                    var off = b.center - transform.position; float bottom = b.min.y - transform.position.y;
                    model.localPosition = new Vector3(-off.x, -bottom, -off.z) * scale;
                }
                var list = new List<Material>();
                foreach (var r in rs) { foreach (var m in r.materials) { list.Add(m); m.EnableKeyword("_EMISSION"); } r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; }
                mats = list.ToArray();
            }
            lastPos = transform.position;
            if (!isPlayer) BuildBar();
            All.Add(this);
        }

        void OnDestroy() { All.Remove(this); }

        void BuildBar()
        {
            var go = new GameObject("HealthBar", typeof(RectTransform)); go.transform.SetParent(transform, false); barRoot = go.transform;
            barCanvas = go.AddComponent<Canvas>(); barCanvas.renderMode = RenderMode.WorldSpace; barCanvas.sortingOrder = 20;
            var rt = (RectTransform)go.transform; rt.sizeDelta = new Vector2(260, 70); rt.localScale = Vector3.one * 0.028f; rt.localPosition = new Vector3(0, Def.ModelHeight + 1.8f, 0);
            barName = Ui.Label(go.transform, DisplayName, 34, Ui.Cream, TextAnchor.LowerCenter, FontStyle.Bold);
            Ui.Place(barName.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, 0), new Vector2(260, 40), new Vector2(0.5f, 0f));
            var sh = barName.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0, 0, 0, 0.8f); sh.effectDistance = new Vector2(2, -2);
            barFill = Ui.Bar(go.transform, Ui.Bad, new Color(0, 0, 0, 0.55f), out var back);
            Ui.Place(back.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, 8), new Vector2(240, 24), new Vector2(0.5f, 0f));
            barBack = back;
        }

        /// <summary>The brain asks for an attack. Returns true if the attack really started.</summary>
        public bool TryAttack()
        {
            if (!Alive || Frozen || !Def.CanAttack) return false;
            if (Time.time < nextAttack || Stamina < Def.AttackStamina) return false;
            nextAttack = Time.time + Def.AttackCooldown;
            Stamina -= Def.AttackStamina;
            attackAnim = AttackAnimLength; hitPending = true; hitAt = Time.time + 0.2f; LastCombatTime = Time.time;
            return true;
        }

        public bool AttackReady => Alive && Def.CanAttack && Time.time >= nextAttack && Stamina >= Def.AttackStamina;

        /// <summary>Distance between the edges of two animals on the ground.</summary>
        public float GapTo(Animal other)
        {
            var d = other.transform.position - transform.position; d.y = 0;
            return d.magnitude - Radius - other.Radius;
        }

        public void Heal(float health, float stamina)
        {
            Health = Mathf.Min(MaxHealth, Health + health);
            Stamina = Mathf.Min(Def.MaxStamina, Stamina + stamina);
            if (health > 0.5f) FloatingText.Spawn(transform.position + Vector3.up * (Def.ModelHeight + 1f), "+" + Mathf.RoundToInt(health), new Color(0.55f, 0.95f, 0.5f));
        }

        public void TakeDamage(float amount, Animal attacker)
        {
            if (!Alive || amount <= 0f) return;
            Health -= amount; flash = 1f; LastHurtTime = Time.time; LastCombatTime = Time.time; LastAttacker = attacker;
            if (attacker != null)
            {
                var away = transform.position - attacker.transform.position; away.y = 0;
                knock = away.normalized * 9f; knockTimer = 0.25f;
            }
            FloatingText.Spawn(transform.position + Vector3.up * (Def.ModelHeight + 0.8f), "-" + Mathf.RoundToInt(amount), new Color(1f, 0.45f, 0.35f));
            Damaged?.Invoke(this, amount, attacker);
            if (Health <= 0f) Die(attacker);
        }

        void Die(Animal killer)
        {
            Buffs.Clear(); Health = 0; Alive = false; deathT = 0; MoveDir = Vector3.zero; hitPending = false;
            if (cc != null) cc.enabled = false;
            if (barRoot != null) barRoot.gameObject.SetActive(false);
            Died?.Invoke(this, killer);
        }

        public void Respawn(Vector3 position)
        {
            Buffs.Clear(); Alive = true; Health = MaxHealth; Stamina = Def.MaxStamina; Exhausted = false; velY = 0; knock = Vector3.zero;
            LastAttacker = null; LastHurtTime = -99f; LastCombatTime = -99f; deathT = 0; flash = 0;
            if (cc != null) { cc.enabled = false; transform.position = position; cc.enabled = true; }
            lastPos = position;
            if (barRoot != null) barRoot.gameObject.SetActive(true);
            if (visual != null) { visual.localPosition = Vector3.zero; visual.localRotation = Quaternion.identity; visual.localScale = Vector3.one; }
        }

        public void Teleport(Vector3 position)
        {
            if (cc != null) { cc.enabled = false; transform.position = position; cc.enabled = Alive; }
            lastPos = position;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            if (!Alive) { deathT += dt; Animate(dt); return; }
            if (Frozen) { Animate(dt); return; }

            bool moving = MoveDir.sqrMagnitude > 0.01f;
            Running = Sprint && moving && !Exhausted && Stamina > 0f;
            bool endurance = Has(BuffKind.Endurance);
            if (Running) Stamina -= Def.SprintDrain * (endurance ? Tuning.EnduranceDrain : 1f) * dt;
            else Stamina += Def.StaminaRegen * (endurance ? Tuning.EnduranceRegen : 1f) * (moving ? 0.55f : 1f) * dt;
            if (Stamina <= 0f) { Stamina = 0f; Exhausted = true; Running = false; }
            if (Exhausted && Stamina >= Def.MaxStamina * 0.25f) Exhausted = false;
            Stamina = Mathf.Clamp(Stamina, 0f, Def.MaxStamina);

            if (Time.time - LastCombatTime > Tuning.OutOfCombatRegenDelay && Health < MaxHealth)
                Health = Mathf.Min(MaxHealth, Health + Def.HealthRegen * dt);

            TickBuffs(dt);
            Move(dt);

            if (hitPending && Time.time >= hitAt) { hitPending = false; ApplyHit(); }
            Animate(dt);
        }

        void Move(float dt)
        {
            float speed = (Running ? Def.RunSpeed : Def.WalkSpeed) * SpeedMult;
            if (Exhausted) speed *= 0.7f;
            if (attackAnim > 0f) speed *= 0.4f;

            var dir = MoveDir; dir.y = 0; if (dir.sqrMagnitude > 1f) dir.Normalize();
            var step = dir * speed * dt;
            if (knockTimer > 0f) { step += knock * dt; knockTimer -= dt; }

            var world = GameWorld.I;
            if (world != null && world.Ready)
            {
                var pos = transform.position;
                var wanted = pos + step;
                if (!world.IsWalkable(wanted))
                {
                    var sx = new Vector3(step.x, 0, 0); var sz = new Vector3(0, 0, step.z);
                    if (world.IsWalkable(pos + sx)) step = sx;
                    else if (world.IsWalkable(pos + sz)) step = sz;
                    else step = Vector3.zero;
                    if (IsPlayer && dir.sqrMagnitude > 0.1f && Time.time > nextBorderHint && world.IsEdge(wanted)) { nextBorderHint = Time.time + 4f; GameManager.I?.NotifyBorder(); }
                }
            }

            Grounded = cc.isGrounded;
            if (Grounded && velY < 0f) velY = -3f;
            if (WantJump && Grounded) { velY = Mathf.Sqrt(2f * Gravity * Def.JumpHeight); Grounded = false; }
            WantJump = false;
            velY -= Gravity * dt;

            cc.Move(step + Vector3.up * velY * dt);

            if (dir.sqrMagnitude > 0.01f)
            {
                var want = Quaternion.LookRotation(dir, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, want, 720f * dt);
            }

            if (world != null && world.Ready && !world.IsWalkable(transform.position)) Teleport(world.ClosestWalkable(transform.position));

            var moved = transform.position - lastPos; moved.y = 0;
            HorizontalSpeed = Mathf.Lerp(HorizontalSpeed, moved.magnitude / dt, 10f * dt);
            lastPos = transform.position;
        }

        /// <summary>Turn smoothly to look at a point (used while attacking).</summary>
        public void Face(Vector3 worldPoint, float dt)
        {
            var d = worldPoint - transform.position; d.y = 0;
            if (d.sqrMagnitude < 0.01f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d, Vector3.up), 900f * dt);
        }

        void ApplyHit()
        {
            if (!Alive) return;
            foreach (var other in All.ToArray())
            {
                if (other == this || !other.Alive || other.Frozen) continue;
                if (GapTo(other) > Def.AttackRange) continue;
                var to = other.transform.position - transform.position; to.y = 0;
                if (to.sqrMagnitude > 0.01f && Vector3.Angle(transform.forward, to) > 80f) continue;
                other.TakeDamage(Def.Damage * DamageMult * UnityEngine.Random.Range(0.9f, 1.1f), this);
            }
        }

        void Animate(float dt)
        {
            if (visual == null) return;
            float h = Def.ModelHeight;

            if (!Alive)
            {
                float t = Mathf.Clamp01(deathT / 0.6f);
                visual.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(0, 90f, t * t));
                visual.localPosition = new Vector3(0, -h * 0.12f * t, 0);
                SetFlash(0);
                return;
            }

            bool hop = Def.Kind == AnimalKind.Rabbit;
            float norm = Mathf.Clamp01(HorizontalSpeed / Def.RunSpeed);
            bool walking = HorizontalSpeed > 0.4f && !Frozen;
            if (walking) phase += dt * Mathf.Lerp(6f, 15f, norm) * (hop ? 0.8f : 1f);

            float bob = 0, pitch = 0, roll = 0, lunge = 0, sx = 1, sy = 1, punch = -1f;
            if (walking && Grounded && rig == null)
            {
                if (hop) { float s = Mathf.Abs(Mathf.Sin(phase)); bob = s * h * 0.10f; pitch = Mathf.Cos(phase) * 14f; }
                else { bob = Mathf.Abs(Mathf.Sin(phase)) * h * 0.07f; roll = Mathf.Sin(phase) * 7f; pitch = norm * 8f; }
            }
            if (!Grounded && !Frozen) { sy = 1.07f; sx = 0.96f; pitch = -6f; }
            sy += Mathf.Sin(Time.time * 2.2f + transform.position.x) * 0.012f;

            if (attackAnim > 0f)
            {
                attackAnim -= dt;
                float t = 1f - Mathf.Clamp01(attackAnim / AttackAnimLength);
                float s = Mathf.Sin(t * Mathf.PI);
                punch = t;
                if (rig != null) lunge = s * h * 0.12f; else { lunge = s * h * 0.35f; pitch += s * 28f; sy *= 1f + s * 0.05f; }
            }
            if (rig != null) rig.Tick(dt, walking ? HorizontalSpeed : 0f, Running, Running ? Def.RunSpeed : Def.WalkSpeed, punch);

            float shake = flash > 0.4f ? Mathf.Sin(Time.time * 70f) * h * 0.03f : 0f;
            visual.localPosition = new Vector3(shake, bob, lunge);
            visual.localRotation = Quaternion.Euler(pitch, 0, roll);
            visual.localScale = new Vector3(sx, sy, sx);
            flash = Mathf.MoveTowards(flash, 0f, dt * 3.2f);
            SetFlash(flash);
        }

        void SetFlash(float f)
        {
            var c = new Color(1f, 0.15f, 0.1f) * (f * 1.6f);
            foreach (var m in mats) if (m != null) m.SetColor("_EmissionColor", c);
        }

        void LateUpdate()
        {
            if (barRoot == null || !Alive) return;
            var cam = Camera.main; if (cam == null) return;
            barRoot.rotation = cam.transform.rotation;
            barRoot.gameObject.SetActive(!Frozen && (cam.transform.position - transform.position).sqrMagnitude < 90f * 90f);
            Ui.SetFraction(barFill, Health / MaxHealth);
        }
    }
}

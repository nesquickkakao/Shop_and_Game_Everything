using UnityEngine;

namespace RelaxingGame
{
    /// <summary>
    /// The "mind" of an NPC animal. Rabbits graze and run away from anything that can bite.
    /// Wolves and bears wander, rest and look for food; now and then they are in a "hunting" mood
    /// and go after the other animals (and fight each other). They never leave the valley.
    /// </summary>
    public class AiBrain : MonoBehaviour
    {
        enum State { Idle, Wander, Flee, Chase, Forage }

        Animal a;
        System.Random rng;
        State state = State.Idle;
        float stateUntil, moodUntil, nextScan, nextHop, stuckCheckAt;
        Vector3 goal, stuckPos;
        Animal threat, prey;
        bool hunting;
        float avoidSide = 1f;

        /// <summary>Raised when an NPC starts to notice the player (true = it is hostile, false = it is scared).</summary>
        public static event System.Action<Animal, bool> NoticedPlayer;
        /// <summary>Raised when a hunter that was chasing the player has lost the player (the player got away).</summary>
        public static event System.Action<Animal> LostPlayer;
        bool noticing, noticingHostile; float nextNoticeAllowed, noticeStart; Animal huntedPlayer;

        public string StateName => state.ToString();
        public void SetHunting(bool on) { hunting = on; moodUntil = Time.time + 600f; }
        public bool Hunting => hunting;

        public void Init(Animal animal, int seed)
        {
            a = animal; rng = new System.Random(seed);
            hunting = rng.NextDouble() < 0.5; moodUntil = Time.time + Range(15f, 40f);
            stuckPos = a.transform.position; stuckCheckAt = Time.time + 2f;
            SetIdle();
        }

        float Range(float lo, float hi) => lo + (float)rng.NextDouble() * (hi - lo);

        void Update()
        {
            if (a == null || !a.Alive || a.Frozen) { if (a != null) { a.MoveDir = Vector3.zero; a.Sprint = false; } return; }
            float dt = Time.deltaTime; if (dt <= 0f) return;

            if (a.Def.CanAttack && Time.time > moodUntil)
            {
                hunting = !hunting;
                moodUntil = Time.time + (hunting ? Range(50f, 90f) : Range(60f, 110f));
            }
            if (Time.time >= nextScan) { Scan(); nextScan = Time.time + 0.25f; }

            a.Sprint = false; a.MoveDir = Vector3.zero;

            bool isRabbit = a.Def.Kind == AnimalKind.Rabbit;
            if (threat != null) state = State.Flee;
            else if (prey != null) state = State.Chase;
            else if (state == State.Flee || state == State.Chase) SetIdle();

            if (state == State.Idle || state == State.Wander)
            {
                var food = NeedsFood() ? NearestItem(55f) : null;
                if (food != null) { state = State.Forage; goal = food.transform.position; stateUntil = Time.time + 12f; }
            }

            switch (state)
            {
                case State.Flee: DoFlee(dt, isRabbit); break;
                case State.Chase: DoChase(dt); break;
                case State.Forage: DoForage(); break;
                case State.Wander: DoWander(isRabbit); break;
                default: DoIdle(); break;
            }
            CheckStuck();
        }

        void Scan()
        {
            threat = null; prey = null;
            float tBest = 1e9f, pBest = 1e9f;
            bool hurt = a.LastAttacker != null && a.LastAttacker.Alive && Time.time - a.LastHurtTime < 10f;
            bool weak = a.Health < a.MaxHealth * 0.3f;
            foreach (var o in Animal.All)
            {
                if (o == a || !o.Alive || o.Frozen) continue;
                float gap = a.GapTo(o);
                if (o.Def.Kind == a.Def.Kind && a.Def.Kind != AnimalKind.Rabbit) continue;
                if (a.Def.Kind == AnimalKind.Rabbit)
                {
                    if (o.Def.CanAttack && gap < 28f && gap < tBest) { threat = o; tBest = gap; }
                    continue;
                }
                if (weak) { if (o.Def.CanAttack && gap < 26f && gap < tBest) { threat = o; tBest = gap; } continue; }
                bool wantsFight = hunting || (hurt && o == a.LastAttacker);
                if (wantsFight && gap < (hunting ? 60f : 40f) && gap < pBest) { prey = o; pBest = gap; }
            }
            bool hostile = prey != null && prey.IsPlayer;
            bool nowNoticing = hostile || (threat != null && threat.IsPlayer);
            if (nowNoticing && !noticing && Time.time >= nextNoticeAllowed)
            {
                nextNoticeAllowed = Time.time + 8f;
                NoticedPlayer?.Invoke(a, hostile);
            }
            if (nowNoticing && !noticing) { noticeStart = Time.time; noticingHostile = hostile; huntedPlayer = prey; }
            if (!nowNoticing && noticing && noticingHostile && huntedPlayer != null && huntedPlayer.Alive && a.Alive
                && Time.time - noticeStart > 3f && a.GapTo(huntedPlayer) > 8f)
                LostPlayer?.Invoke(a);
            noticing = nowNoticing;
        }

        bool NeedsFood() => a.Health < a.MaxHealth * 0.7f || a.Stamina < a.Def.MaxStamina * 0.35f;

        PickupItem NearestItem(float maxDist)
        {
            PickupItem best = null; float bd = maxDist * maxDist; var p = a.transform.position;
            foreach (var it in PickupItem.All)
            {
                if (ItemDef.Get(it.Kind).IsPotion || !ItemDef.CanEat(a.Def.Kind, it.Kind)) continue;
                float d = (it.transform.position - p).sqrMagnitude;
                if (d < bd) { bd = d; best = it; }
            }
            return best;
        }

        void SetIdle() { state = State.Idle; stateUntil = Time.time + Range(2f, 6f); }

        void DoIdle()
        {
            if (Time.time < stateUntil) return;
            var world = GameWorld.I;
            goal = world != null ? world.RandomPoint(a.transform.position, 25f, 80f, rng) : a.transform.position + Random.insideUnitSphere * 40f;
            state = State.Wander; stateUntil = Time.time + 25f;
        }

        void DoWander(bool hopper)
        {
            if (Time.time > stateUntil || !MoveTo(goal, false, 4f)) { SetIdle(); return; }
            if (hopper && a.Grounded && rng.NextDouble() < 0.01) a.WantJump = true;
        }

        void DoForage()
        {
            if (Time.time > stateUntil || !NeedsFood()) { SetIdle(); return; }
            var food = NearestItem(60f);
            if (food == null) { SetIdle(); return; }
            goal = food.transform.position;
            if (!MoveTo(goal, a.Stamina > a.Def.MaxStamina * 0.5f && (goal - a.transform.position).magnitude > 25f, 1.5f)) SetIdle();
        }

        void DoFlee(float dt, bool isRabbit)
        {
            if (threat == null) { SetIdle(); return; }
            var away = a.transform.position - threat.transform.position; away.y = 0;
            if (away.sqrMagnitude < 0.01f) away = Random.insideUnitSphere;
            away.y = 0;
            away = Quaternion.Euler(0, Mathf.Sin(Time.time * 1.6f) * 28f, 0) * away.normalized;
            a.MoveDir = Steer(away);
            a.Sprint = a.Stamina > 12f;
            if (isRabbit && a.Grounded && Time.time >= nextHop) { a.WantJump = true; nextHop = Time.time + Range(0.9f, 1.8f); }
        }

        void DoChase(float dt)
        {
            if (prey == null || !prey.Alive) { SetIdle(); return; }
            float gap = a.GapTo(prey);
            if (gap <= a.Def.AttackRange * 0.85f)
            {
                a.Face(prey.transform.position, dt);
                if (a.AttackReady) a.TryAttack();
                return;
            }
            MoveTo(prey.transform.position, gap > 9f && a.Stamina > 40f, 0f);
        }

        /// <summary>Walks toward a point. Returns false when it has arrived.</summary>
        bool MoveTo(Vector3 point, bool sprint, float stopDistance)
        {
            var d = point - a.transform.position; d.y = 0;
            if (d.magnitude <= stopDistance) return false;
            a.MoveDir = Steer(d); a.Sprint = sprint;
            return true;
        }

        Vector3 Steer(Vector3 dir)
        {
            dir.y = 0;
            if (dir.sqrMagnitude < 0.0001f) return Vector3.zero;
            dir.Normalize();
            if (!Blocked(dir)) return dir;
            for (int i = 1; i <= 4; i++)
                for (int s = 0; s < 2; s++)
                {
                    float side = (s == 0 ? avoidSide : -avoidSide) * i * 35f;
                    var d = Quaternion.Euler(0, side, 0) * dir;
                    if (!Blocked(d)) { avoidSide = Mathf.Sign(side); return d; }
                }
            avoidSide = -avoidSide;
            return Quaternion.Euler(0, 150f * avoidSide, 0) * dir;
        }

        bool Blocked(Vector3 dir)
        {
            var p = a.transform.position;
            float look = 5f + a.Def.WalkSpeed * 0.3f;
            var world = GameWorld.I;
            if (world != null && world.Ready && !world.IsWalkable(p + dir * look)) return true;
            if (Physics.SphereCast(p + Vector3.up * (a.Def.ModelHeight * 0.55f), a.Radius * 0.8f, dir, out var hit, look, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.GetComponentInParent<Animal>() != null) return false;
                var ground = hit.collider.GetComponent<GroundSurface>();
                if (ground != null) return hit.normal.y < 0.6f;
                return true;
            }
            return false;
        }

        void CheckStuck()
        {
            if (Time.time < stuckCheckAt) return;
            stuckCheckAt = Time.time + 1.5f;
            var p = a.transform.position;
            bool tryingToMove = a.MoveDir.sqrMagnitude > 0.25f;
            if (tryingToMove && (p - stuckPos).magnitude < 1.0f && state != State.Chase)
            {
                avoidSide = -avoidSide; a.WantJump = true;
                var world = GameWorld.I;
                goal = world != null ? world.RandomPoint(p, 20f, 70f, rng) : p + Random.insideUnitSphere * 30f;
                state = State.Wander; stateUntil = Time.time + 20f;
            }
            stuckPos = p;
        }
    }
}

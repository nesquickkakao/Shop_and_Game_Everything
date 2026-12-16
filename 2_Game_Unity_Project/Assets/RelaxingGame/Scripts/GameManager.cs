using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace RelaxingGame
{
    public enum GameState { Loading, Auth, Select, Playing, Paused, Dead }

    /// <summary>
    /// Runs the whole game in one scene: loads the valley, shows the sign-in and animal choice on top of that same valley,
    /// then drops the player in with the other two animals as NPCs.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager I { get; private set; }
        /// <summary>Tests switch the mouse lock off.</summary>
        public static bool SkipCursorLock;

        public GameState State { get; private set; } = GameState.Loading;
        public GameWorld World { get; private set; }
        public CameraRig Rig { get; private set; }
        public GameUI UI { get; private set; }
        public Animal Player { get; private set; }
        public PlayerBrain PlayerInput { get; private set; }
        public readonly List<Animal> Npcs = new List<Animal>();
        public Inventory Inventory { get; } = new Inventory();
        public bool InventoryOpen { get; private set; }
        public bool ShopOpen { get; private set; }
        public Merchant CurrentMerchant => merchant;
        Merchant merchant; Coroutine merchantRoutine;
        public IReadOnlyList<Animal> StageAnimals => stage;

        Transform actors, itemsParent;
        readonly List<Animal> stage = new List<Animal>();
        readonly Dictionary<Animal, float> stageScale = new Dictionary<Animal, float>();
        readonly System.Random rng = new System.Random(99);
        Light sun;
        public DayNightCycle Cycle { get; private set; }

        public int Points => AccountStore.Current?.points ?? 0;
        public int NightDefeats { get; private set; }
        public int NightEscapes { get; private set; }
        bool diedThisNight;
        /// <summary>What the last finished night paid (0 = the player did not survive it).</summary>
        public int LastNightReward { get; private set; }
        Vector3 stageDir = Vector3.back;
        float pickupTimer, nextSave, deathUntil, fullBagHintAt;
        bool saveSoon;
        int brainSeed = 100;
        AnimalKind? bagOwner;

        void Awake()
        {
            I = this; Time.timeScale = 1f; Application.runInBackground = true;
            AiBrain.NoticedPlayer += OnNoticedPlayer; AiBrain.LostPlayer += OnLostPlayer;
        }

        void OnDestroy() { AiBrain.NoticedPlayer -= OnNoticedPlayer; AiBrain.LostPlayer -= OnLostPlayer; if (I == this) I = null; }

        /// <summary>An NPC has just noticed the player: show a small icon pointing at it.</summary>

        void OnNightStarted()
        {
            if (State != GameState.Playing && State != GameState.Dead) return;
            NightDefeats = NightEscapes = 0; diedThisNight = false;
            UI.Toast("Night falls. Stay alive until the sun rises!");
            if (merchantRoutine != null) StopCoroutine(merchantRoutine);
            merchantRoutine = StartCoroutine(MerchantArrives());
        }

        void OnLostPlayer(Animal npc)
        {
            if (Cycle != null && Cycle.IsNight && Player != null && Player.Alive && State == GameState.Playing) NightEscapes++;
        }

        void OnNightEnded()
        {
            DismissMerchant();
            if (State != GameState.Playing && State != GameState.Dead) return;
            var account = AccountStore.Current;
            if (diedThisNight || account == null || Player == null)
            {
                LastNightReward = 0;
                UI.Hint("The sun rises. You did not survive the night, so there are no points this time.", 6f);
                return;
            }
            int reward = Tuning.NightReward(NightDefeats, NightEscapes);
            LastNightReward = reward; account.points += reward; account.nightsSurvived++; AccountStore.Save();
            UI.SetPoints(account.points);
            StartCoroutine(SyncPointsRoutine(reward, null));
            string detail = NightDefeats + NightEscapes == 0 ? "nobody found you" : $"{NightDefeats} defeated, {NightEscapes} escaped";
            UI.Hint($"You survived the night!  +{reward} points  ({detail})", 8f);
            UI.Toast($"+{reward} points");
        }

        public bool NearMerchant => merchant != null && Player != null && Vector3.Distance(Player.transform.position, merchant.transform.position) <= Merchant.TalkRange;

        IEnumerator MerchantArrives()
        {
            yield return new WaitForSeconds(Tuning.MerchantMinDelay + (float)rng.NextDouble() * (Tuning.MerchantMaxDelay - Tuning.MerchantMinDelay));
            merchantRoutine = null;
            if (merchant != null || Cycle == null || !Cycle.IsNight || Player == null || !World.Ready) yield break;
            SpawnMerchant(World.RandomPoint(Player.transform.position, 45f, 130f, rng));
        }

        public Merchant SpawnMerchant(Vector3 position)
        {
            if (merchant != null) return merchant;
            position.y = World.GroundY(position.x, position.z, position.y);
            merchant = Merchant.Spawn(position, transform);
            UI.AddMarker(merchant.transform, "$", Ui.Gold, Merchant.Height + 2.4f);
            UI.Toast("A travelling merchant has set up in the valley. Find the fox!");
            return merchant;
        }

        void DismissMerchant()
        {
            if (merchantRoutine != null) { StopCoroutine(merchantRoutine); merchantRoutine = null; }
            if (ShopOpen) CloseShop();
            if (merchant != null)
            {
                UI.RemoveMarker(merchant.transform); merchant.Leave(); merchant = null;
                if (State == GameState.Playing || State == GameState.Dead) UI.Toast("The fox merchant packed up and left with the dawn.");
            }
        }

        public void OpenShop()
        {
            if (State != GameState.Playing || ShopOpen || InventoryOpen || Player == null || !Player.Alive || !NearMerchant || merchant.Leaving) return;
            ShopOpen = true; Time.timeScale = 0f;
            if (PlayerInput != null) PlayerInput.InputEnabled = false;
            UI.ShowShop(true, Player, Points, Inventory); ApplyCursor();
            StartCoroutine(SyncPointsRoutine(0, null));
        }

        public void CloseShop()
        {
            if (!ShopOpen) return;
            ShopOpen = false;
            UI.ShowShop(false, Player, Points, Inventory);
            if (State == GameState.Playing) { Time.timeScale = 1f; if (PlayerInput != null) PlayerInput.InputEnabled = true; }
            ApplyCursor();
        }

        float nextOfflineToast, nextPointsPoll;
        bool pointsSyncing;

        /// <summary>Tells the shop server about earned / spent points and shows the real total. (Runs also while the game is paused.)</summary>
        IEnumerator SyncPointsRoutine(int delta, ItemKind? takeBackIfRefused)
        {
            PointsResult result = null; pointsSyncing = true;
            int before = AccountStore.Current != null ? AccountStore.Current.points : 0;
            var routine = AccountStore.Flatten(AccountStore.SyncPoints(delta, r => result = r));
            while (routine.MoveNext()) yield return routine.Current;
            pointsSyncing = false;
            var account = AccountStore.Current;
            if (result == null || account == null) yield break;

            if (result.Rejected && takeBackIfRefused.HasValue)
            {
                int slot = System.Array.FindIndex(Inventory.Kind, k => k == takeBackIfRefused.Value);
                if (slot >= 0) Inventory.RemoveOne(slot);
                UI.Toast("The shop server refused the payment: " + (result.Error ?? "not enough points") + ".");
            }
            else if (result.Offline && Time.unscaledTime > nextOfflineToast)
            {
                nextOfflineToast = Time.unscaledTime + 60f;
                UI.Toast("The shop server cannot be reached. Your points are kept and sent later.");
            }
            UI.SetPoints(account.points);
            if (delta == 0 && result.Ok && account.points > before) UI.Toast($"+{account.points - before} game points arrived from the shop");
            if (ShopOpen && Player != null) UI.RefreshShop(Player, account.points, Inventory, null);
        }

        /// <summary>Buys one piece for points. Returns null when it worked, otherwise the reason why not.</summary>
        public string Buy(ItemKind kind)
        {
            var account = AccountStore.Current;
            if (!ShopOpen || account == null || Player == null || !Player.Alive) return "The shop is closed.";
            var def = ItemDef.Get(kind);
            string problem = null;
            if (!ItemDef.CanEat(Player.Def.Kind, kind)) problem = def.IsPotion ? "A rabbit cannot fight, this potion would be wasted on you." : "Rabbits only eat vegetables and fruit.";
            else if (account.points < def.Price) problem = $"You need {def.Price} points for the {def.Name} and you have {account.points}.";
            else if (!Inventory.CanAdd(kind)) problem = "Your backpack is full.";
            if (problem != null) { UI.RefreshShop(Player, account.points, Inventory, problem); return problem; }

            account.points -= def.Price; Inventory.Add(kind, 1); AccountStore.Save();
            UI.SetPoints(account.points);
            StartCoroutine(SyncPointsRoutine(-def.Price, kind));
            UI.RefreshShop(Player, account.points, Inventory, $"A fine choice! {def.Name} is in your backpack.");
            return null;
        }

        /// <summary>An NPC has just noticed the player: show a small icon pointing at it.</summary>
        void OnNoticedPlayer(Animal npc, bool hostile)
        {
            if (State == GameState.Playing && Player != null && Player.Alive && UI != null) UI.AddNotice(npc, hostile);
        }

        IEnumerator Start()
        {
            SetupScene();
            UI.ShowLoading("Preparing the valley...", 0.01f);
            yield return World.Build((text, f) => UI.ShowLoading(text, f));
            Inventory.Changed += OnInventoryChanged;
            BuildStage();
            SpawnWorldItems();
            ShowAuth();
        }

        void OnApplicationQuit() { AccountStore.Save(); }

        void SetupScene()
        {
            foreach (var c in FindObjectsByType<Camera>(FindObjectsSortMode.None)) c.gameObject.SetActive(false);
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.type == LightType.Directional) l.gameObject.SetActive(false);

            var sunGo = new GameObject("Sun"); sunGo.transform.SetParent(transform, false);
            sunGo.transform.rotation = Quaternion.Euler(48f, -32f, 0f);
            sun = sunGo.AddComponent<Light>(); sun.type = LightType.Directional; sun.color = new Color(1f, 0.95f, 0.84f); sun.intensity = 1.25f; sun.shadows = LightShadows.Soft; sun.shadowStrength = 0.75f;
            RenderSettings.sun = sun;

            var sky = Resources.Load<Material>("Materials/Sky");
            if (sky != null) { sky = new Material(sky);  RenderSettings.skybox = sky; RenderSettings.ambientMode = AmbientMode.Skybox; RenderSettings.ambientIntensity = 1.1f; }
            else { RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.62f, 0.68f, 0.72f); }
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogDensity = 0.00055f; RenderSettings.fogColor = new Color(0.80f, 0.89f, 0.96f);
            DynamicGI.UpdateEnvironment();
            Cycle = new GameObject("DayNightCycle").AddComponent<DayNightCycle>(); Cycle.transform.SetParent(transform, false); Cycle.Init(sun, sky);
            Cycle.NightStarted += OnNightStarted; Cycle.NightEnded += OnNightEnded;

            Rig = new GameObject("CameraRig").AddComponent<CameraRig>(); Rig.transform.SetParent(transform, false); Rig.Init();
            World = new GameObject("World").AddComponent<GameWorld>(); World.transform.SetParent(transform, false);
            actors = new GameObject("Animals").transform; actors.SetParent(transform, false);
            itemsParent = new GameObject("Items").transform; itemsParent.SetParent(transform, false);
            UI = new GameObject("UI").AddComponent<GameUI>(); UI.transform.SetParent(transform, false); UI.Build(this);
        }

        Vector3 CameraRight => Vector3.Cross(Vector3.up, -stageDir);

        Vector3 FindClearDirection(Vector3 center)
        {
            for (int angle = 0; angle < 360; angle += 30)
            {
                var d = Quaternion.Euler(0, 180 + angle, 0) * Vector3.forward;
                if (!Physics.SphereCast(center + Vector3.up * 6f, 4f, d, out _, 36f, ~0, QueryTriggerInteraction.Ignore)) return d;
            }
            return Vector3.back;
        }

        void BuildStage()
        {
            ClearStage();
            var center = World.StagePoint;
            stageDir = FindClearDirection(center);
            int i = 0;
            foreach (var kind in AnimalDef.Kinds)
            {
                var pos = center + CameraRight * ((i - 1) * 9f);
                pos.y = World.GroundY(pos.x, pos.z, center.y);
                var a = Animal.Spawn(kind, pos, AnimalDef.Get(kind).Name, false, actors);
                a.Frozen = true; a.transform.rotation = Quaternion.LookRotation(stageDir, Vector3.up);
                stage.Add(a); stageScale[a] = 1f; i++;
            }
            Rig.ShowStage(center, stageDir);
        }

        void ClearStage()
        {
            foreach (var a in stage) if (a != null) Destroy(a.gameObject);
            stage.Clear(); stageScale.Clear();
        }

        public void SelectStage(AnimalKind kind)
        {
            UI.SetSelected(kind);
        }

        void UpdateStage()
        {
            foreach (var a in stage)
            {
                if (a == null) continue;
                bool chosen = State == GameState.Select && a.Def.Kind == UI.Selected;
                float target = State == GameState.Select ? (chosen ? 1.18f : 0.9f) : 1f;
                stageScale[a] = Mathf.Lerp(stageScale[a], target, 1f - Mathf.Exp(-8f * Time.deltaTime));
                a.transform.localScale = Vector3.one * stageScale[a];
                float sway = chosen ? Mathf.Sin(Time.time * 1.6f) * 18f : 0f;
                a.transform.rotation = Quaternion.LookRotation(stageDir, Vector3.up) * Quaternion.Euler(0, sway, 0);
            }
        }

        void ShowAuth()
        {
            State = GameState.Auth; Rig.StageShift = 9f; Rig.StageLift = 0f; Time.timeScale = 1f;
            UI.ShowAuth(); ApplyCursor();
        }

        public void OnLoggedIn()
        {
            var account = AccountStore.Current;
            if (account.pendingDelta != 0) StartCoroutine(SyncPointsRoutine(0, null));
            Inventory.Load(null); bagOwner = null;
            State = GameState.Select; Rig.StageShift = 0f; Rig.StageLift = 6.5f;
            var pre = account.lastAnimal >= 0 && account.lastAnimal < 3 ? (AnimalKind)account.lastAnimal : AnimalKind.Wolf;
            UI.ShowSelect(pre); ApplyCursor();
        }

        public void StartPlaying(AnimalKind kind)
        {
            var account = AccountStore.Current; if (account == null) return;
            SaveNow();
            account.lastAnimal = (int)kind; account.timesPlayed++;
            Inventory.Load(account.Bag(kind)); bagOwner = kind; AccountStore.Save();

            ClearStage(); ClearActors();
            var start = World.RandomPoint(World.StagePoint, 5f, 16f);
            Player = Animal.Spawn(kind, start, account.username, true, actors);
            Player.transform.rotation = Quaternion.LookRotation(-stageDir, Vector3.up);
            PlayerInput = Player.gameObject.AddComponent<PlayerBrain>(); PlayerInput.Init(Player, Rig);
            Player.Died += OnAnimalDied; Player.Damaged += OnAnimalDamaged;

            foreach (var other in AnimalDef.Kinds)
            {
                int count = Tuning.AnimalsPerSpecies - (other == kind ? 1 : 0);
                for (int i = 0; i < count; i++)
                {
                    var pos = World.RandomPoint(start, 55f, 150f);
                    var npc = Animal.Spawn(other, pos, AnimalDef.Get(other).Name, false, actors);
                    npc.gameObject.AddComponent<AiBrain>().Init(npc, brainSeed++);
                    npc.Died += OnAnimalDied; npc.Damaged += OnAnimalDamaged;
                    Npcs.Add(npc);
                }
            }

            NightDefeats = NightEscapes = 0; diedThisNight = false; LastNightReward = 0; UI.SetPoints(account.points);
            Cycle.SetTime(10f); Cycle.FollowWithLantern(Player.transform);
            Rig.StageShift = 0f; Rig.StageLift = 0f; Rig.Follow(Player);
            State = GameState.Playing; InventoryOpen = false; ShopOpen = false; Time.timeScale = 1f;
            UI.ShowHud(); UI.ShowInventory(false, Player, Inventory); ApplyCursor();
            var def = Player.Def;
            UI.Toast($"You are the {def.Name}.");
            UI.Hint(def.CanAttack ? "Press F or click to attack. Shift to run." : "You cannot fight - run, hop and hide!", 5f);
        }

        void ClearActors()
        {
            DismissMerchant();
            if (Cycle != null) { Cycle.ReleaseLantern(); Cycle.SetTime(12f); }
            foreach (var n in Npcs) if (n != null) Destroy(n.gameObject);
            Npcs.Clear();
            if (Player != null) Destroy(Player.gameObject);
            Player = null; PlayerInput = null;
        }

        public void ChangeAnimal()
        {
            SaveNow();
            UI.ShowPause(false); UI.ShowInventory(false, null, Inventory);
            Inventory.Load(null); bagOwner = null;
            ClearActors(); BuildStage();
            State = GameState.Select; InventoryOpen = false; ShopOpen = false; Time.timeScale = 1f; Rig.StageShift = 0f; Rig.StageLift = 6.5f;
            UI.ShowSelect(UI.Selected); ApplyCursor();
        }

        public void Logout()
        {
            SaveNow();
            UI.ShowPause(false); UI.ShowInventory(false, null, Inventory); UI.ShowDeath(false);
            AccountStore.Logout(); Inventory.Load(null);
            ClearActors(); BuildStage();
            InventoryOpen = false; ShopOpen = false; Time.timeScale = 1f;
            ShowAuth();
        }

        public void Quit()
        {
            SaveNow();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void Update()
        {
            var kb = Keyboard.current;
            UpdateStage();
            switch (State)
            {
                case GameState.Auth:
                    if (kb != null && kb.enterKey.wasPressedThisFrame) UI.SubmitAuth();
                    if (kb != null && kb.tabKey.wasPressedThisFrame) UI.FocusNextField();
                    break;
                case GameState.Select:
                    if (kb != null)
                    {
                        if (kb.enterKey.wasPressedThisFrame && !kb.leftAltKey.isPressed) StartPlaying(UI.Selected);
                        int d = (kb.rightArrowKey.wasPressedThisFrame ? 1 : 0) - (kb.leftArrowKey.wasPressedThisFrame ? 1 : 0);
                        if (d != 0) UI.SetSelected((AnimalKind)(((int)UI.Selected + d + 3) % 3));
                    }
                    break;
                case GameState.Playing:
                    if (Player == null) break;
                    if (kb != null)
                    {
                        if (kb.eKey.wasPressedThisFrame) { if (ShopOpen) CloseShop(); else OpenShop(); }
                        else if (kb.iKey.wasPressedThisFrame || kb.tabKey.wasPressedThisFrame) ToggleInventory();
                        else if (kb.escapeKey.wasPressedThisFrame) { if (ShopOpen) CloseShop(); else if (InventoryOpen) ToggleInventory(); else TogglePause(); }
                    }
                    if (merchant != null && !merchant.Leaving && !ShopOpen && !InventoryOpen && Player.Alive && NearMerchant)
                    {
                        UI.Hint("Press E to trade with the Fox", 0.3f);
                    }
                    PlayLoop();
                    break;
                case GameState.Paused:
                    if (kb != null && kb.escapeKey.wasPressedThisFrame) TogglePause();
                    break;
                case GameState.Dead:
                    UI.SetDeathText($"Waking up in {Mathf.Max(0, Mathf.CeilToInt(deathUntil - Time.time))}...");
                    if (Time.time >= deathUntil) RevivePlayer();
                    PlayLoop();
                    break;
            }
            if (State == GameState.Playing && !pointsSyncing && AccountStore.Current != null && Time.unscaledTime >= nextPointsPoll)
            {
                nextPointsPoll = Time.unscaledTime + Tuning.PointsPollSeconds;
                StartCoroutine(SyncPointsRoutine(0, null));
            }
            if ((State == GameState.Playing || State == GameState.Dead) && Cycle != null)
            {
                Cycle.Advance(Time.deltaTime);
                UI.SetClock(Cycle.ClockText(), Cycle.IsNight);
            }
            UI.Tick(State == GameState.Playing || State == GameState.Dead ? Player : null, Inventory);
        }

        void PlayLoop()
        {
            pickupTimer += Time.deltaTime;
            if (pickupTimer >= 0.1f) { pickupTimer = 0; HandlePickups(); }
            if (saveSoon && Time.time >= nextSave) { SaveNow(); }
            if (Player != null && Player.transform.position.y < World.Area.min.y - 90f) Player.Teleport(World.RandomPoint(World.StagePoint, 0, 60));
        }

        void HandlePickups()
        {
            var list = PickupItem.All;
            for (int i = list.Count - 1; i >= 0; i--)
            {
                var item = list[i]; if (item == null || Time.time < item.IgnoreUntil) continue;
                foreach (var a in Animal.All)
                {
                    if (!a.Alive || a.Frozen) continue;
                    var d = a.transform.position - item.transform.position; d.y = 0;
                    if (d.sqrMagnitude > PickupItem.PickupRadius * PickupItem.PickupRadius) continue;
                    if (!ItemDef.CanEat(a.Def.Kind, item.Kind) || (a != Player && ItemDef.Get(item.Kind).IsPotion)) continue;
                    if (a == Player)
                    {
                        if (!Inventory.CanAdd(item.Kind)) { if (Time.time > fullBagHintAt) { UI.Hint("Your backpack is full."); fullBagHintAt = Time.time + 3f; } continue; }
                        Inventory.Add(item.Kind);
                        UI.Toast("Picked up " + ItemDef.Get(item.Kind).Name);
                        RemoveItem(item); break;
                    }
                    var def = ItemDef.Get(item.Kind);
                    if (a.Health < a.MaxHealth * 0.85f || a.Stamina < a.Def.MaxStamina * 0.6f)
                    { a.Heal(def.Health, def.Stamina); RemoveItem(item); break; }
                }
            }
        }

        void RemoveItem(PickupItem item)
        {
            Destroy(item.gameObject); PickupItem.All.Remove(item);
            StartCoroutine(RespawnItem());
        }

        IEnumerator RespawnItem()
        {
            yield return new WaitForSeconds(45f + (float)rng.NextDouble() * 45f);
            SpawnOneItem();
        }

        void SpawnWorldItems() { for (int i = 0; i < Tuning.ItemsInWorld; i++) SpawnOneItem(); }

        void SpawnOneItem()
        {
            if (World == null || !World.Ready) return;
            double r = rng.NextDouble();
            var kind = r < 0.30 ? ItemKind.Berries : r < 0.50 ? ItemKind.Carrot : r < 0.65 ? ItemKind.Meat : r < 0.80 ? ItemKind.Honey : ItemKind.Mushroom;
            PickupItem.Spawn(kind, World.RandomPoint(null, 0, 0, rng), itemsParent);
        }

        void OnAnimalDamaged(Animal victim, float amount, Animal attacker)
        {
            if (victim == Player && attacker != null) UI.Hint($"The {attacker.Def.Name} attacks you!", 2f);
        }

        void OnAnimalDied(Animal victim, Animal killer)
        {
            DropLoot(victim);
            if (victim == Player) { if (Cycle != null && Cycle.IsNight) diedThisNight = true; }
            else if (killer == Player && Cycle != null && Cycle.IsNight) NightDefeats++;
            if (victim == Player)
            {
                State = GameState.Dead; deathUntil = Time.time + Tuning.PlayerRespawnDelay;
                InventoryOpen = false; ShopOpen = false; UI.ShowInventory(false, Player, Inventory); UI.ShowDeath(true); Time.timeScale = 1f; ApplyCursor();
                return;
            }
            UI.Toast(killer == Player ? $"You defeated the {victim.Def.Name}!" : $"The {victim.Def.Name} was defeated" + (killer != null ? $" by the {killer.Def.Name}." : "."));
            StartCoroutine(RespawnNpc(victim));
        }

        void DropLoot(Animal victim)
        {
            var kind = victim.Def.Kind == AnimalKind.Rabbit ? ItemKind.Carrot : ItemKind.Meat;
            var p = victim.transform.position + victim.transform.forward * 2.5f;
            var item = PickupItem.Spawn(kind, new Vector3(p.x, World.GroundY(p.x, p.z, p.y), p.z), itemsParent);
            item.IgnoreUntil = Time.time + 1.5f;
        }

        IEnumerator RespawnNpc(Animal npc)
        {
            yield return new WaitForSeconds(Tuning.NpcRespawnDelay);
            if (npc == null) yield break;
            npc.Respawn(World.RandomPoint(Player != null ? Player.transform.position : (Vector3?)null, 60f, 140f));
        }

        void RevivePlayer()
        {
            if (Player == null) return;
            Player.Respawn(World.RandomPoint(World.StagePoint, 0f, 70f));
            State = GameState.Playing; UI.ShowDeath(false); Rig.Follow(Player); ApplyCursor();
            UI.Toast("You woke up, rested and ready.");
        }

        public void NotifyBorder() { UI.Hint("You have reached the edge of the valley.", 2.5f); }

        public void PlayerAttack()
        {
            if (State != GameState.Playing || InventoryOpen || ShopOpen || Player == null || !Player.Alive) return;
            if (!Player.Def.CanAttack) { UI.Hint("Rabbits cannot fight - run and hide!"); return; }
            if (!Player.TryAttack() && Player.Stamina < Player.Def.AttackStamina) UI.Hint("Too tired to attack...");
        }

        public bool UseSlot(int slot)
        {
            if (State != GameState.Playing || Player == null || slot < 0 || slot >= Inventory.Kind.Length) return false;
            var kind = Inventory.Kind[slot]; if (kind == null) return false;
            if (Inventory.Use(slot, Player)) { var used = ItemDef.Get(kind.Value); UI.Toast((used.IsPotion ? "Drank " : "Ate ") + used.Name); return true; }
            UI.Hint(ItemDef.CanEat(Player.Def.Kind, kind.Value) ? "You do not need that right now."
                    : ItemDef.Get(kind.Value).IsPotion ? "A rabbit cannot fight, so this potion is useless for you." : "Rabbits only eat vegetables and fruit.");
            return false;
        }

        public bool DropSlot(int slot)
        {
            if (State != GameState.Playing || Player == null) return false;
            var kind = Inventory.RemoveOne(slot); if (kind == null) return false;
            var p = Player.transform.position + Player.transform.forward * 5f;
            var item = PickupItem.Spawn(kind.Value, new Vector3(p.x, World.GroundY(p.x, p.z, Player.transform.position.y), p.z), itemsParent);
            item.IgnoreUntil = Time.time + 3f;
            return true;
        }

        void OnInventoryChanged()
        {
            UI.InventoryChanged(Player, Inventory);
            saveSoon = true; nextSave = Time.time + 1.5f;
        }

        public void ToggleInventory()
        {
            if (State != GameState.Playing || ShopOpen) return;
            InventoryOpen = !InventoryOpen;
            Time.timeScale = InventoryOpen ? 0f : 1f;
            if (PlayerInput != null) PlayerInput.InputEnabled = !InventoryOpen;
            UI.ShowInventory(InventoryOpen, Player, Inventory); ApplyCursor();
        }

        public void TogglePause()
        {
            if (State == GameState.Playing)
            {
                State = GameState.Paused; Time.timeScale = 0f; UI.ShowPause(true); if (PlayerInput != null) PlayerInput.InputEnabled = false;
            }
            else if (State == GameState.Paused)
            {
                State = GameState.Playing; Time.timeScale = 1f; UI.ShowPause(false); if (PlayerInput != null) PlayerInput.InputEnabled = true;
            }
            ApplyCursor();
        }

        void SaveNow()
        {
            saveSoon = false;
            if (AccountStore.Current != null && bagOwner.HasValue) { AccountStore.Current.SetBag(bagOwner.Value, Inventory.ToSave()); AccountStore.Save(); }
        }

        void ApplyCursor()
        {
            if (SkipCursorLock) return;
            bool locked = State == GameState.Playing && !InventoryOpen && !ShopOpen;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None; Cursor.visible = !locked;
        }
    }
}

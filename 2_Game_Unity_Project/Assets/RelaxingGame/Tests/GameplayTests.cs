using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace RelaxingGame.Tests
{
    /// <summary>
    /// Plays the real game: boots the valley, registers, picks every animal, walks into the borders, fights,
    /// uses the backpack and watches the NPCs. Screenshots are saved to the TestOutput folder of the project.
    /// The tests share one running game (they run in order).
    /// </summary>
    public class GameplayTests
    {
        static GameManager gm;
        static string outDir;
        const string User = "tester_one", Pass = "secret123", Email = "tester_one@example.com";
        static FakeShopServer shop;

        /// <summary>Gives the player exactly this many points, in the game and on the (fake) shop server.</summary>
        static void SetPoints(int n) { AccountStore.Current.points = n; shop.SetPoints(AccountStore.Current.username, n); AccountStore.Current.pendingDelta = 0; gm.UI.SetPoints(n); }

        static IEnumerator Boot()
        {
            if (gm != null) yield break;
            GameManager.SkipCursorLock = true; Tuning.AnimalsPerSpecies = 1;
            outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "../TestOutput")); Directory.CreateDirectory(outDir);
            shop = new FakeShopServer(); AccountStore.Backend = shop;
            AccountStore.PathOverride = Path.Combine(Application.temporaryCachePath, "accounts_test_" + System.Guid.NewGuid().ToString("N") + ".json");
            AccountStore.ResetCache();
            gm = new GameObject("RelaxingGame").AddComponent<GameManager>();
            float t = 0;
            while (gm.State == GameState.Loading && t < 240f) { t += Time.unscaledDeltaTime; yield return null; }
            Assert.AreEqual(GameState.Auth, gm.State, "the game did not finish loading");
            yield return null;
        }

        static IEnumerator Wait(float seconds) { float t = 0; while (t < seconds) { t += Time.deltaTime; yield return null; } }
        static IEnumerator WaitReal(float seconds) { float t = 0; while (t < seconds) { t += Time.unscaledDeltaTime; yield return null; } }

        static IEnumerator Shot(string name, Vector3? camPos = null, Vector3? lookAt = null)
        {
            yield return null;
            var cam = gm.Rig.Cam; var canvas = gm.UI.GetComponentInChildren<Canvas>(true);
            Camera extra = null;
            if (camPos.HasValue)
            {
                extra = new GameObject("shotCam").AddComponent<Camera>(); extra.fieldOfView = 60; extra.farClipPlane = 3000; extra.clearFlags = CameraClearFlags.Skybox;
                extra.transform.position = camPos.Value; extra.transform.LookAt(lookAt ?? Vector3.zero); cam = extra; canvas.enabled = false;
            }
            var oldMode = canvas.renderMode; var oldCam = canvas.worldCamera;
            if (!camPos.HasValue) { canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = cam; canvas.planeDistance = 1f; }
            var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32);
            var oldTarget = cam.targetTexture; cam.targetTexture = rt; cam.Render();
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); tex.Apply();
            RenderTexture.active = prev; cam.targetTexture = oldTarget;
            File.WriteAllBytes(Path.Combine(outDir, name + ".png"), tex.EncodeToPNG());
            Object.Destroy(tex); rt.Release(); Object.Destroy(rt);
            if (extra != null) { Object.Destroy(extra.gameObject); canvas.enabled = true; }
            else { canvas.renderMode = oldMode; canvas.worldCamera = oldCam; }
        }

        static void Stop(Animal n) { foreach (var b in n.GetComponents<AiBrain>()) b.enabled = false; n.MoveDir = Vector3.zero; n.Sprint = false; }

        static Animal Npc(AnimalKind kind) => gm.Npcs.First(n => n.Def.Kind == kind);

        static void StartAs(AnimalKind kind)
        {
            if (gm.State == GameState.Playing || gm.State == GameState.Paused || gm.State == GameState.Dead) gm.ChangeAnimal();
            gm.StartPlaying(kind);
        }

        /// <summary>Stand an NPC in front of the player, close enough to fight, and stop it thinking.</summary>
        static void Face(Animal a, Animal b, float distance)
        {
            var dir = Vector3.forward;
            var pos = a.transform.position + dir * distance;
            pos.y = gm.World.GroundY(pos.x, pos.z, a.transform.position.y);
            b.Teleport(pos);
            a.transform.rotation = Quaternion.LookRotation(dir); b.transform.rotation = Quaternion.LookRotation(-dir);
            Stop(b);
        }

        [UnityTest, Order(1)]
        public IEnumerator T01_TheValleyIsBuiltAndClosed()
        {
            yield return Boot();
            var w = gm.World;
            Debug.Log($"VALLEY: area {w.Area.size.x:0}x{w.Area.size.z:0} units, safe cells {w.SafeCellCount}, trees {w.TreeCount}, rocks {w.RockCount}, small {w.SmallCount}, stage {w.StagePoint}");
            Assert.IsTrue(w.Ready);
            Assert.Greater(w.Area.size.x, 300f, "the valley should be big"); Assert.Greater(w.Area.size.z, 300f);
            Assert.Greater(w.SafeCellCount, 8000, "a large walkable area");
            Assert.Greater(w.TreeCount, 150); Assert.Greater(w.RockCount, 100); Assert.Greater(w.SmallCount, 500);
            Assert.IsTrue(w.IsWalkable(w.StagePoint), "the stage is inside the border");
            foreach (var p in new[] { w.Area.min - new Vector3(50, 0, 50), w.Area.max + new Vector3(50, 0, 50), new Vector3(w.Area.min.x - 5, 0, 0), new Vector3(0, 0, w.Area.max.z + 5) })
                Assert.IsFalse(w.IsWalkable(p), "outside the valley must not be walkable: " + p);
            Assert.AreEqual(3, gm.StageAnimals.Count, "the three animals stand on the stage behind the menu");
            yield return WaitReal(1f);
            yield return Shot("01_sign_in_screen");
            yield return Shot("01b_valley_overview", w.Area.center + new Vector3(0, 420, -380), w.Area.center);
        }

        [UnityTest, Order(2)]
        public IEnumerator T02_RegistrationAndLogin()
        {
            yield return Boot();
            Assert.IsNotNull(AccountStore.ValidateUsername("ab")); Assert.IsNotNull(AccountStore.ValidateUsername("bad name!")); Assert.IsNull(AccountStore.ValidateUsername("Good_name1"));
            Assert.IsNotNull(AccountStore.ValidateUsername(new string('x', 21))); Assert.IsNull(AccountStore.ValidateUsername(new string('x', 20)));
            Assert.IsNotNull(AccountStore.ValidateEmail("nobody")); Assert.IsNull(AccountStore.ValidateEmail("a@b.co"));
            Assert.IsNotNull(AccountStore.ValidatePassword("1234567")); Assert.IsNull(AccountStore.ValidatePassword("12345678"));

            gm.UI.SetAuthMode(true);
            gm.UI.SetFields("not-an-email", User, Pass); gm.UI.SubmitAuth();
            StringAssert.Contains("e-mail", gm.UI.AuthMessage); Assert.AreEqual(GameState.Auth, gm.State);
            gm.UI.SetFields(Email, "ab", Pass); gm.UI.SubmitAuth();
            StringAssert.Contains("3 to 20", gm.UI.AuthMessage);
            gm.UI.SetFields(Email, User, "short"); gm.UI.SubmitAuth();
            StringAssert.Contains("at least 8", gm.UI.AuthMessage);
            yield return null; Canvas.ForceUpdateCanvases();
            Assert.IsFalse(gm.UI.AuthMessageOverlapsButtons(), "the warning is not hidden behind a button (register screen)");
            yield return Shot("02a_register_error");
            gm.UI.SetAuthMode(false); gm.UI.SetFields(User, "wrong-password-123", ""); gm.UI.SubmitAuth();
            Assert.AreEqual(GameState.Auth, gm.State); Assert.IsNotEmpty(gm.UI.AuthMessage);
            yield return null; Canvas.ForceUpdateCanvases();
            Assert.IsFalse(gm.UI.AuthMessageOverlapsButtons(), "the warning is not hidden behind a button (login screen)");
            yield return Shot("02c_wrong_password");
            Assert.AreEqual(0, shop.Users.Count, "nothing was created by the failed attempts");

            gm.UI.SetAuthMode(true); gm.UI.SetFields(Email, User, Pass); gm.UI.SubmitAuth();
            while (gm.UI.AuthBusy) yield return null;
            Assert.AreEqual(GameState.Select, gm.State, "registering signs in and shows the animal choice");
            Assert.AreEqual(User, AccountStore.Current.username); Assert.AreEqual(Email, AccountStore.Current.email);
            Assert.AreEqual(1, shop.Users.Count, "the account was created on the shop server, the game keeps no password");
            var json = File.ReadAllText(AccountStore.PathOverride);
            StringAssert.DoesNotContain(Pass, json, "the password must never be stored by the game");
            StringAssert.DoesNotContain("token", json, "the login token is only kept in memory");
            yield return WaitReal(0.5f);
            yield return Shot("02b_choose_animal_screen");

            gm.Logout(); Assert.AreEqual(GameState.Auth, gm.State);
            gm.UI.SetAuthMode(false);
            gm.UI.SetFields("TESTER_ONE", "wrongpass", ""); gm.UI.SubmitAuth();
            StringAssert.Contains("Invalid email, user name or password", gm.UI.AuthMessage); Assert.AreEqual(GameState.Auth, gm.State);
            gm.UI.SetFields("nobody", Pass, ""); gm.UI.SubmitAuth();
            StringAssert.Contains("Invalid email, user name or password", gm.UI.AuthMessage, "same message for an unknown name");
            gm.UI.SetFields("TESTER_ONE", Pass, ""); gm.UI.SubmitAuth();
            Assert.AreEqual(GameState.Select, gm.State, "log in with the user name");
            gm.Logout(); gm.UI.SetAuthMode(false); gm.UI.SetFields(Email.ToUpper(), Pass, ""); gm.UI.SubmitAuth();
            Assert.AreEqual(GameState.Select, gm.State, "log in with the e-mail address");

            gm.Logout(); gm.UI.SetAuthMode(true); gm.UI.SetFields("other@example.com", "tester_ONE", "another12"); gm.UI.SubmitAuth();
            StringAssert.Contains("already taken", gm.UI.AuthMessage);
            gm.UI.SetFields(Email, "someone_else", "another12"); gm.UI.SubmitAuth();
            StringAssert.Contains("already exists", gm.UI.AuthMessage);
            Assert.AreEqual(1, shop.Users.Count);

            shop.AddShopAccount("shop_buyer@example.com", "shop_buyer", "shopsecret1");
            gm.UI.SetAuthMode(false); gm.UI.SetFields("shop_buyer", "shopsecret1", ""); gm.UI.SubmitAuth();
            Assert.AreEqual(GameState.Select, gm.State, "an account made in the shop works in the game"); Assert.AreEqual("shop_buyer", AccountStore.Current.username);
            gm.Logout(); gm.UI.SetAuthMode(false); gm.UI.SetFields(User, Pass, ""); gm.UI.SubmitAuth();
            Assert.AreEqual(GameState.Select, gm.State); Assert.AreEqual(User, AccountStore.Current.username);
        }

        [UnityTest, Order(3)]
        public IEnumerator T03_EveryAnimalCanBeChosen_AndTheOthersBecomeNpcs()
        {
            yield return Boot(); Tuning.AnimalsPerSpecies = 3;
            foreach (var kind in AnimalDef.Kinds)
            {
                StartAs(kind);
                yield return Wait(1.5f);
                Assert.AreEqual(GameState.Playing, gm.State);
                Assert.AreEqual(kind, gm.Player.Def.Kind, "the player is the chosen animal");
                Assert.IsTrue(gm.Player.IsPlayer);
                Assert.AreEqual(3 * Tuning.AnimalsPerSpecies - 1, gm.Npcs.Count, "three of every animal in the valley, you are one of them");
                foreach (var k in AnimalDef.Kinds) Assert.AreEqual(Tuning.AnimalsPerSpecies - (k == kind ? 1 : 0), gm.Npcs.Count(n => n.Def.Kind == k), "NPCs of " + k);
                Assert.IsTrue(gm.Npcs.All(n => n.GetComponent<AiBrain>() != null && n.GetComponent<PlayerBrain>() == null));
                Assert.AreEqual(1 + gm.Npcs.Count, Animal.All.Count, "no stage animals are left over");
                Assert.AreEqual(kind.ToString(), gm.Player.Def.Name);
                yield return Shot("03_playing_as_" + kind);
            }
            Assert.AreEqual((int)AnimalKind.Bear, AccountStore.Current.lastAnimal);
        }

        [UnityTest, Order(4)]
        public IEnumerator T04_EachAnimalHasItsOwnStats()
        {
            yield return Boot();
            var wolf = AnimalDef.Get(AnimalKind.Wolf); var rabbit = AnimalDef.Get(AnimalKind.Rabbit); var bear = AnimalDef.Get(AnimalKind.Bear);
            Assert.IsFalse(rabbit.CanAttack); Assert.IsTrue(wolf.CanAttack); Assert.IsTrue(bear.CanAttack);
            Assert.Greater(bear.MaxHealth, wolf.MaxHealth); Assert.Greater(wolf.MaxHealth, rabbit.MaxHealth);
            Assert.Greater(rabbit.MaxStamina, wolf.MaxStamina); Assert.Greater(wolf.MaxStamina, bear.MaxStamina);
            Assert.Greater(rabbit.RunSpeed, wolf.RunSpeed); Assert.Greater(wolf.RunSpeed, bear.RunSpeed);
            Assert.Greater(bear.Damage, wolf.Damage); Assert.AreEqual(0f, rabbit.Damage);
            foreach (var kind in AnimalDef.Kinds)
            {
                StartAs(kind); yield return Wait(0.5f);
                var a = gm.Player; var d = a.Def;
                Assert.AreEqual(d.MaxHealth, a.Health); Assert.AreEqual(d.MaxStamina, a.Stamina);
                foreach (var npc in gm.Npcs) Assert.AreEqual(npc.Def.MaxHealth, npc.Health, 0.01f, "NPCs have their own health too");
            }
        }

        [UnityTest, Order(5)]
        public IEnumerator T05_MovementStaminaAndTheBorder()
        {
            yield return Boot();
            StartAs(AnimalKind.Wolf); yield return Wait(0.5f);
            foreach (var n in gm.Npcs) Stop(n);
            var p = gm.Player; var w = gm.World;
            gm.PlayerInput.enabled = false;

            p.Teleport(w.StagePoint); yield return Wait(0.3f);
            var start = p.transform.position; p.MoveDir = Vector3.forward; p.Sprint = false;
            yield return Wait(1.5f);
            float walk = (p.transform.position - start).magnitude / 1.5f;
            Assert.AreEqual(p.Def.WalkSpeed, walk, p.Def.WalkSpeed * 0.2f, "walking speed");
            p.Teleport(w.StagePoint); yield return Wait(0.3f); start = p.transform.position;
            float stamina0 = p.Stamina;
            for (float t = 0; t < 1.5f; t += Time.deltaTime) { p.MoveDir = Vector3.back; p.Sprint = true; yield return null; }
            float run = (p.transform.position - start).magnitude / 1.5f;
            Assert.AreEqual(p.Def.RunSpeed, run, p.Def.RunSpeed * 0.2f, "running speed"); Assert.Greater(run, walk * 1.4f);
            Assert.Less(p.Stamina, stamina0 - 10f, "running uses stamina");

            for (float t = 0; t < 12f && !p.Exhausted; t += Time.deltaTime) { p.MoveDir = Vector3.right; p.Sprint = true; if (!w.IsWalkable(p.transform.position + Vector3.right * 12)) p.MoveDir = Vector3.left; yield return null; }
            Assert.IsTrue(p.Exhausted, "stamina ran out"); Assert.AreEqual(0f, p.Stamina, 0.5f);
            p.MoveDir = Vector3.zero; p.Sprint = false; float low = p.Stamina; yield return Wait(3f);
            Assert.Greater(p.Stamina, low + 20f, "stamina comes back when resting");

            p.Teleport(w.StagePoint); yield return Wait(0.6f); float y0 = p.transform.position.y; float maxY = y0;
            p.WantJump = true; for (float t = 0; t < 1f; t += Time.deltaTime) { maxY = Mathf.Max(maxY, p.transform.position.y); yield return null; }
            Assert.Greater(maxY - y0, p.Def.JumpHeight * 0.5f, "the animal jumps");

            var dirs = new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right, new Vector3(1, 0, 1), new Vector3(-1, 0, 1), new Vector3(1, 0, -1), new Vector3(-1, 0, -1) };
            int tries = 0, outside = 0; float lowest = 0;
            foreach (var d in dirs)
            {
                var from = w.RandomPoint(null, 0, 0, new System.Random(tries * 7 + 3)); p.Teleport(from); yield return Wait(0.3f);
                for (float t = 0; t < 14f; t += Time.deltaTime)
                {
                    p.MoveDir = d.normalized; p.Sprint = true; p.Stamina = p.Def.MaxStamina; p.WantJump = Random.value < 0.01f;
                    if (!w.IsWalkable(p.transform.position)) outside++;
                    lowest = Mathf.Min(lowest, p.transform.position.y);
                    Assert.IsTrue(w.Area.Grown(4f).Contains(new Vector3(p.transform.position.x, w.Area.center.y, p.transform.position.z)), "left the valley area");
                    yield return null;
                }
                tries++;
            }
            Debug.Log($"BORDER: {tries} runs into the edge, frames outside the border: {outside}, lowest y {lowest:0.0}");
            Assert.AreEqual(0, outside, "an animal got out of the valley");
            Assert.Greater(lowest, w.Area.min.y - 40f, "an animal fell through the ground");
            p.MoveDir = Vector3.zero; gm.PlayerInput.enabled = true;
        }

        [UnityTest, Order(6)]
        public IEnumerator T06_WolfAndBearFight_RabbitCannot()
        {
            yield return Boot();
            StartAs(AnimalKind.Wolf); yield return Wait(0.5f);
            var wolf = gm.Player; var bear = Npc(AnimalKind.Bear); Npc(AnimalKind.Rabbit);
            foreach (var n in gm.Npcs) Stop(n);
            gm.PlayerInput.enabled = false;
            wolf.Teleport(gm.World.StagePoint); yield return Wait(0.3f);
            Face(wolf, bear, 5f); yield return Wait(0.3f);
            Assert.LessOrEqual(wolf.GapTo(bear), wolf.Def.AttackRange, "bear is in reach");
            float hp = bear.Health, st = wolf.Stamina;
            Assert.IsTrue(wolf.TryAttack()); yield return Wait(0.45f);
            Assert.AreEqual(hp - wolf.Def.Damage, bear.Health, wolf.Def.Damage * 0.15f, "the bite did the wolf's damage");
            Assert.Less(wolf.Stamina, st, "attacking uses stamina");
            Assert.IsFalse(wolf.TryAttack(), "cannot attack again during the cool-down");
            yield return Shot("06a_wolf_bites_bear");
            float wolfHp = wolf.Health; bear.transform.rotation = Quaternion.LookRotation(wolf.transform.position - bear.transform.position);
            Assert.IsTrue(bear.TryAttack()); yield return Wait(0.45f);
            Assert.AreEqual(wolfHp - bear.Def.Damage, wolf.Health, bear.Def.Damage * 0.15f); Assert.Greater(bear.Def.Damage, wolf.Def.Damage);
            int items = PickupItem.All.Count; bool died = false; bear.Died += (v, k) => died = true;
            for (float t = 0; t < 90f && bear.Alive; t += Time.deltaTime) { wolf.Stamina = wolf.Def.MaxStamina; var toBear = bear.transform.position - wolf.transform.position; toBear.y = 0; wolf.MoveDir = wolf.GapTo(bear) > wolf.Def.AttackRange * 0.6f ? toBear.normalized : Vector3.zero; wolf.Face(bear.transform.position, Time.deltaTime); if (wolf.AttackReady) wolf.TryAttack(); yield return null; }
            wolf.MoveDir = Vector3.zero;
            Assert.IsTrue(died && !bear.Alive, "the bear was defeated");
            Assert.AreEqual(items + 1, PickupItem.All.Count, "a defeated animal drops food");
            yield return Wait(Tuning.NpcRespawnDelay + 1f);
            Assert.IsTrue(bear.Alive, "the NPC comes back after a while"); Assert.AreEqual(bear.Def.MaxHealth, bear.Health, 0.1f);

            StartAs(AnimalKind.Rabbit); yield return Wait(0.5f);
            var rabbit = gm.Player; var wolfNpc = Npc(AnimalKind.Wolf);
            foreach (var n in gm.Npcs) Stop(n);
            gm.PlayerInput.enabled = false; rabbit.Teleport(gm.World.StagePoint); yield return Wait(0.3f); Face(rabbit, wolfNpc, 4f); yield return Wait(0.3f);
            float wHp = wolfNpc.Health; gm.PlayerAttack(); Assert.IsFalse(rabbit.TryAttack(), "a rabbit has no attack"); Assert.IsFalse(rabbit.Def.CanAttack);
            yield return Wait(0.6f);
            Assert.AreEqual(wHp, wolfNpc.Health, "the rabbit did no damage");
            float rHp = rabbit.Health; wolfNpc.transform.rotation = Quaternion.LookRotation(rabbit.transform.position - wolfNpc.transform.position);
            Assert.IsTrue(wolfNpc.TryAttack()); yield return Wait(0.45f);
            Assert.Less(rabbit.Health, rHp, "the wolf can hurt the rabbit");
            yield return Shot("06b_rabbit_is_attacked");

            rabbit.TakeDamage(1000f, wolfNpc);
            Assert.AreEqual(GameState.Dead, gm.State); yield return Shot("06c_player_fainted");
            yield return WaitReal(Tuning.PlayerRespawnDelay + 1f);
            Assert.AreEqual(GameState.Playing, gm.State); Assert.IsTrue(rabbit.Alive); Assert.AreEqual(rabbit.Def.MaxHealth, rabbit.Health, 0.1f);
        }

        [UnityTest, Order(7)]
        public IEnumerator T07_Backpack()
        {
            yield return Boot();
            StartAs(AnimalKind.Wolf); yield return Wait(0.5f);
            var inv = gm.Inventory; var p = gm.Player;
            foreach (var n in gm.Npcs) Stop(n);
            inv.Load(null);
            Assert.AreEqual(0, inv.Add(ItemKind.Berries, 25), "25 berries fit (a stack holds 20)");
            Assert.AreEqual(20, inv.Count[0]); Assert.AreEqual(5, inv.Count[1]);
            Assert.AreEqual(0, inv.Add(ItemKind.Meat, 3)); Assert.AreEqual(0, inv.Add(ItemKind.Carrot, 2)); Assert.AreEqual(0, inv.Add(ItemKind.Honey, 1));
            var full = new Inventory(); Assert.AreEqual(1, full.Add(ItemKind.Meat, Tuning.InventorySlots * Tuning.MaxStack + 1), "a full backpack refuses the rest"); Assert.IsFalse(full.CanAdd(ItemKind.Meat));

            Assert.IsFalse(inv.Use(0, p), "nothing to restore, so the food is kept"); Assert.AreEqual(20, inv.Count[0]);
            p.TakeDamage(40f, null); p.Stamina = 10f; float hp = p.Health, sta = p.Stamina;
            int meatSlot = System.Array.FindIndex(inv.Kind, k => k == ItemKind.Meat);
            Assert.IsTrue(gm.UseSlot(meatSlot)); Assert.AreEqual(hp + 40f, p.Health, 0.01f); Assert.AreEqual(2, inv.Count[meatSlot]);
            int carrotSlot = System.Array.FindIndex(inv.Kind, k => k == ItemKind.Carrot);
            Assert.IsTrue(gm.UseSlot(carrotSlot)); Assert.AreEqual(sta + 35f, p.Stamina, 0.5f);

            int before = inv.Total; int items = PickupItem.All.Count;
            Assert.IsTrue(gm.DropSlot(0)); Assert.AreEqual(before - 1, inv.Total); Assert.AreEqual(items + 1, PickupItem.All.Count);
            var dropped = PickupItem.All.Last(); yield return Wait(3.3f); p.Teleport(dropped.transform.position); yield return Wait(0.6f);
            Assert.AreEqual(before, inv.Total, "the dropped berry is picked up again when you stand next to it");
            var spot = p.transform.position + p.transform.forward * 12f; spot.y = gm.World.GroundY(spot.x, spot.z, p.transform.position.y);
            var carrot = PickupItem.Spawn(ItemKind.Carrot, spot); int carrots = inv.Total;
            p.Teleport(spot); yield return Wait(0.5f);
            Assert.AreEqual(carrots + 1, inv.Total, "walking over a carrot picks it up");

            gm.ToggleInventory(); Assert.IsTrue(gm.InventoryOpen); Assert.IsTrue(gm.UI.InventoryVisible); Assert.AreEqual(0f, Time.timeScale);
            yield return WaitReal(0.3f); yield return Shot("07_backpack_open");
            gm.ToggleInventory(); Assert.IsFalse(gm.InventoryOpen); Assert.AreEqual(1f, Time.timeScale);

            var saved = inv.ToSave().Select(s => (s.kind, s.count)).OrderBy(x => x).ToArray();
            gm.Logout(); Assert.AreEqual(0, inv.Total, "logging out clears the screen's backpack");
            gm.UI.SetAuthMode(false); gm.UI.SetFields(User, Pass, ""); gm.UI.SubmitAuth();
            StartAs(AnimalKind.Wolf); yield return Wait(0.3f);
            var restored = inv.ToSave().Select(s => (s.kind, s.count)).OrderBy(x => x).ToArray();
            CollectionAssert.AreEqual(saved, restored, "the wolf's backpack comes back after logging in again");

            gm.ChangeAnimal(); StartAs(AnimalKind.Rabbit); yield return Wait(0.3f);
            int wolfTotal = saved.Sum(x => x.count); int rabbitBase = inv.Total;
            Assert.Less(rabbitBase, wolfTotal, "the rabbit does not share the wolf's backpack");
            inv.Add(ItemKind.Berries, 3); inv.Add(ItemKind.Carrot, 2);
            gm.ChangeAnimal(); StartAs(AnimalKind.Bear); yield return Wait(0.3f);
            int bearBase = inv.Total; Assert.Less(bearBase, wolfTotal, "the bear has its own backpack too");
            inv.Add(ItemKind.Honey, 4);
            gm.ChangeAnimal(); StartAs(AnimalKind.Wolf); yield return Wait(0.3f);
            CollectionAssert.AreEqual(saved, inv.ToSave().Select(s => (s.kind, s.count)).OrderBy(x => x).ToArray(), "back to the wolf: its own things");
            gm.ChangeAnimal(); StartAs(AnimalKind.Rabbit); yield return Wait(0.3f);
            Assert.AreEqual(rabbitBase + 5, inv.Total, "the rabbit's backpack kept its berries and carrots");
            gm.Logout(); gm.UI.SetAuthMode(false); gm.UI.SetFields(User, Pass, ""); gm.UI.SubmitAuth();
            StartAs(AnimalKind.Bear); yield return Wait(0.3f);
            Assert.AreEqual(bearBase + 4, inv.Total, "the bear's honey is saved with the account");
        }

        [UnityTest, Order(8)]
        public IEnumerator T08_NpcsWanderFleeAndFight()
        {
            yield return Boot();
            StartAs(AnimalKind.Rabbit); yield return Wait(0.5f);
            foreach (var n in gm.Npcs) n.GetComponent<AiBrain>().SetHunting(false);
            var p = gm.Player; gm.PlayerInput.enabled = false; Time.timeScale = 4f;
            var last = gm.Npcs.Select(n => n.transform.position).ToArray(); var travelled = new float[2]; int outside = 0;
            for (float t = 0; t < 90f; t += Time.deltaTime)
            {
                for (int i = 0; i < 2; i++) { var pos = gm.Npcs[i].transform.position; var d = pos - last[i]; d.y = 0; travelled[i] += d.magnitude; last[i] = pos; if (!gm.World.IsWalkable(pos)) outside++; }
                yield return null;
            }
            Time.timeScale = 1f;
            Debug.Log($"NPC: travelled {travelled[0]:0} and {travelled[1]:0} units in 90 s; frames outside {outside}");
            Assert.Greater(travelled[0], 60f); Assert.Greater(travelled[1], 60f); Assert.AreEqual(0, outside);

            StartAs(AnimalKind.Wolf); yield return Wait(0.5f);
            var rabbit = Npc(AnimalKind.Rabbit); var bearNpc = Npc(AnimalKind.Bear); Stop(bearNpc);
            gm.PlayerInput.enabled = false; gm.Player.Teleport(gm.World.StagePoint); yield return Wait(0.3f);
            var rp = gm.Player.transform.position + Vector3.forward * 14f; rp.y = gm.World.GroundY(rp.x, rp.z, 0); rabbit.Teleport(rp); yield return Wait(0.3f);
            float d0 = Vector3.Distance(rabbit.transform.position, gm.Player.transform.position);
            yield return Wait(0.4f);
            string rabbitState = rabbit.GetComponent<AiBrain>().StateName;
            yield return Wait(2.6f);
            float d1 = Vector3.Distance(rabbit.transform.position, gm.Player.transform.position);
            Debug.Log($"NPC: rabbit distance from the wolf {d0:0.0} -> {d1:0.0}");
            Assert.Greater(d1, d0 + 8f, "the rabbit runs away from the wolf");
            Assert.AreEqual("Flee", rabbitState);

            StartAs(AnimalKind.Bear); yield return Wait(0.5f);
            var wolfNpc = Npc(AnimalKind.Wolf); Stop(Npc(AnimalKind.Rabbit));
            gm.PlayerInput.enabled = false; gm.Player.Teleport(gm.World.StagePoint); yield return Wait(0.3f);
            var wp = gm.Player.transform.position + Vector3.right * 16f; wp.y = gm.World.GroundY(wp.x, wp.z, 0); wolfNpc.Teleport(wp);
            wolfNpc.GetComponent<AiBrain>().SetHunting(true);
            float hp0 = gm.Player.Health; bool hurt = false; Time.timeScale = 3f;
            for (float t = 0; t < 30f && !hurt; t += Time.deltaTime) { hurt = gm.Player.Health < hp0 - 1f; yield return null; }
            Time.timeScale = 1f;
            Assert.IsTrue(hurt, "the hunting wolf attacked the player"); yield return Shot("08a_wolf_attacks_bear_player");

            StartAs(AnimalKind.Rabbit); yield return Wait(0.5f);
            wolfNpc = Npc(AnimalKind.Wolf); bearNpc = Npc(AnimalKind.Bear);
            gm.PlayerInput.enabled = false; gm.Player.Teleport(gm.World.StagePoint + new Vector3(0, 0, -150));
            var c = gm.World.StagePoint; wolfNpc.Teleport(c + Vector3.left * 8f); bearNpc.Teleport(c + Vector3.right * 8f);
            wolfNpc.GetComponent<AiBrain>().SetHunting(true); bearNpc.GetComponent<AiBrain>().SetHunting(true);
            float wh = wolfNpc.Health, bh = bearNpc.Health; Time.timeScale = 3f; bool fought = false;
            for (float t = 0; t < 40f && !fought; t += Time.deltaTime) { fought = wolfNpc.Health < wh - 1f || bearNpc.Health < bh - 1f || !wolfNpc.Alive || !bearNpc.Alive; yield return null; }
            Time.timeScale = 1f;
            Assert.IsTrue(fought, "the wolf and the bear fight each other");
        }

        [UnityTest, Order(10)]
        public IEnumerator T12_DayAndNight()
        {
            yield return Boot();
            StartAs(AnimalKind.Wolf); yield return Wait(0.5f);
            foreach (var n in gm.Npcs) Stop(n);
            var c = gm.Cycle; var sun = RenderSettings.sun;
            Assert.AreEqual(90f, DayNightCycle.DaySeconds); Assert.AreEqual(90f, DayNightCycle.NightSeconds);
            Assert.IsFalse(c.IsNight, "a game starts in the morning");

            c.SetTime(0.1f); float t = 0; while (!c.IsNight && t < 200f) { c.Advance(0.5f); t += 0.5f; }
            Assert.AreEqual(90f, 0.1f + t, 0.6f, "the day lasts 1.5 minutes");
            float n0 = 0; while (c.IsNight && n0 < 200f) { c.Advance(0.5f); n0 += 0.5f; }
            Assert.AreEqual(90f, n0, 0.6f, "the night lasts 1.5 minutes");
            Assert.IsFalse(c.IsNight, "and the next day begins");

            c.SetTime(45f); yield return Wait(0.3f);
            float dayLight = sun.intensity; var dayFog = RenderSettings.fogColor; Assert.Greater(c.Daylight, 0.95f);
            yield return Shot("12a_noon");
            c.SetTime(135f); yield return Wait(0.3f);
            Assert.Less(c.Daylight, 0.05f); Assert.IsTrue(c.IsNight);
            Assert.Less(sun.intensity, dayLight * 0.4f, "the moon is much dimmer than the sun");
            Assert.Less(RenderSettings.fogColor.grayscale, dayFog.grayscale * 0.3f, "dark fog at night");
            yield return Shot("12b_midnight");
            c.SetTime(95f); yield return Wait(0.3f); yield return Shot("12c_dusk");
            c.SetTime(176f); yield return Wait(0.3f); yield return Shot("12d_dawn");

            c.SetTime(20f); gm.TogglePause(); float frozen = c.Time01; yield return WaitReal(0.5f);
            Assert.AreEqual(frozen, c.Time01, 0.001f, "no time passes while paused");
            gm.TogglePause();
            gm.ChangeAnimal(); Assert.IsFalse(c.IsNight, "menus are always in daylight");
        }

        [UnityTest, Order(11)]
        public IEnumerator T11_ManyNpcs_AndTheNoticedIcon()
        {
            yield return Boot(); Tuning.AnimalsPerSpecies = 3;
            StartAs(AnimalKind.Rabbit); yield return Wait(0.5f);
            Assert.AreEqual(8, gm.Npcs.Count, "2 other rabbits, 3 wolves and 3 bears");
            Assert.AreEqual(2, gm.Npcs.Count(n => n.Def.Kind == AnimalKind.Rabbit)); Assert.AreEqual(3, gm.Npcs.Count(n => n.Def.Kind == AnimalKind.Wolf)); Assert.AreEqual(3, gm.Npcs.Count(n => n.Def.Kind == AnimalKind.Bear));
            var p = gm.Player; gm.PlayerInput.enabled = false;
            foreach (var n in gm.Npcs) { Stop(n); n.GetComponent<AiBrain>().SetHunting(false); }
            Assert.AreEqual(0, gm.UI.NoticeCount);

            var wolf = gm.Npcs.First(n => n.Def.Kind == AnimalKind.Wolf);
            var spot = p.transform.position - p.transform.forward * 25f; spot.y = gm.World.GroundY(spot.x, spot.z, p.transform.position.y);
            wolf.Teleport(spot); gm.Rig.Yaw = p.transform.eulerAngles.y;
            wolf.GetComponent<AiBrain>().enabled = true; wolf.GetComponent<AiBrain>().SetHunting(true);
            yield return Wait(0.8f);
            Assert.GreaterOrEqual(gm.UI.NoticeCount, 1, "the icon appears when the wolf notices the player");
            yield return Shot("11_noticed_icon_behind");

            Stop(wolf); p.TakeDamage(0f, null); yield return Wait(5f);
            Assert.AreEqual(0, gm.UI.NoticeCount, "the icon disappears after a few seconds");
        }

        [UnityTest, Order(12)]
        public IEnumerator T14_FoxMerchantShopAndPotions()
        {
            yield return Boot();
            StartAs(AnimalKind.Wolf); yield return Wait(0.5f);
            var c = gm.Cycle; var p = gm.Player; var acc = AccountStore.Current; var inv = gm.Inventory;
            foreach (var n in gm.Npcs) Stop(n);
            gm.PlayerInput.enabled = false; SetPoints(150);

            Assert.IsNull(gm.CurrentMerchant, "no merchant in the daytime");
            gm.OpenShop(); Assert.IsFalse(gm.ShopOpen);

            c.SetTime(85f); c.Advance(6f); Assert.IsTrue(c.IsNight);
            Time.timeScale = 6f; float waited = 0f;
            while (gm.CurrentMerchant == null && waited < 30f) { waited += Time.deltaTime; yield return null; }
            Time.timeScale = 1f;
            Assert.IsNotNull(gm.CurrentMerchant, "the merchant arrives during the night");
            var m = gm.CurrentMerchant; var mp = m.transform.position;
            Assert.AreEqual(mp.y, gm.World.GroundY(mp.x, mp.z, mp.y), 0.3f, "he stands on the ground");
            Assert.IsTrue(gm.World.IsWalkable(mp) || gm.World.ClosestWalkable(mp) != Vector3.zero);
            Assert.Greater(Vector3.Distance(mp, p.transform.position), 30f, "he is not right next to the player");
            gm.OpenShop(); Assert.IsFalse(gm.ShopOpen, "the shop only opens when you are close");

            var stand = mp + (p.transform.position - mp).normalized * 8f; stand.y = gm.World.GroundY(stand.x, stand.z, mp.y);
            p.Teleport(stand); p.transform.rotation = Quaternion.LookRotation(new Vector3(mp.x - stand.x, 0, mp.z - stand.z)); gm.Rig.Follow(p);
            yield return Wait(0.8f);
            yield return Shot("14a_fox_merchant");
            yield return Shot("14e_fox_closeup", mp + m.transform.forward * 6.5f + Vector3.up * 2.6f, mp + Vector3.up * 1.7f);
            yield return Shot("14f_fox_back", mp - m.transform.forward * 6.5f + Vector3.up * 2.6f, mp + Vector3.up * 1.7f);
            p.Teleport(mp + (stand - mp).normalized * 4f); yield return Wait(0.3f);
            Assert.IsTrue(gm.NearMerchant);
            gm.OpenShop(); Assert.IsTrue(gm.ShopOpen); Assert.AreEqual(0f, Time.timeScale); Assert.IsTrue(gm.UI.ShopVisible);
            yield return WaitReal(0.3f); yield return Shot("14b_shop");

            Assert.IsNull(gm.Buy(ItemKind.SpeedPotion)); Assert.AreEqual(130, acc.points);
            Assert.IsNull(gm.Buy(ItemKind.StrengthPotion)); Assert.IsNull(gm.Buy(ItemKind.VitalityPotion)); Assert.IsNull(gm.Buy(ItemKind.Meat)); Assert.IsNull(gm.Buy(ItemKind.EndurancePotion));
            Assert.AreEqual(150 - 20 - 32 - 28 - 8 - 18, acc.points, "the prices are taken from the points");
            SetPoints(5); Assert.IsNotNull(gm.Buy(ItemKind.Honey), "not enough points for honey (10)"); Assert.AreEqual(5, acc.points, "nothing is taken when you cannot pay");
            Assert.IsTrue(System.Array.Exists(inv.Kind, k => k == ItemKind.SpeedPotion), "the potion is in the backpack");
            gm.CloseShop(); Assert.AreEqual(1f, Time.timeScale);

            int speedSlot = System.Array.FindIndex(inv.Kind, k => k == ItemKind.SpeedPotion); Assert.GreaterOrEqual(speedSlot, 0);
            float hpBefore = p.Health, maxBefore = p.MaxHealth;
            Assert.IsTrue(gm.UseSlot(System.Array.FindIndex(inv.Kind, k => k == ItemKind.VitalityPotion)));
            Assert.AreEqual(maxBefore * 1.4f, p.MaxHealth, 0.01f); Assert.AreEqual(hpBefore + maxBefore * 0.4f, p.Health, 0.5f, "the extra health is filled up");
            Assert.IsTrue(gm.UseSlot(System.Array.FindIndex(inv.Kind, k => k == ItemKind.StrengthPotion))); Assert.AreEqual(1.5f, p.DamageMult);
            Assert.IsTrue(gm.UseSlot(speedSlot)); Assert.AreEqual(1.45f, p.SpeedMult);
            Assert.AreEqual(3, p.Buffs.Count);
            yield return Wait(0.3f); yield return Shot("14c_potions_active");
            var w = gm.World; p.Teleport(w.StagePoint); yield return Wait(0.3f);
            var s0 = p.transform.position; p.MoveDir = Vector3.forward; p.Sprint = false; yield return Wait(1.5f); p.MoveDir = Vector3.zero;
            float walk = (p.transform.position - s0).magnitude / 1.5f;
            Assert.Greater(walk, p.Def.WalkSpeed * 1.3f, "the speed potion makes the wolf faster"); Assert.AreEqual(p.Def.WalkSpeed * 1.45f, walk, p.Def.WalkSpeed * 0.25f);
            var bear = Npc(AnimalKind.Bear); Stop(bear); Face(p, bear, 3f); float bh = bear.Health; p.Face(bear.transform.position, 1f);
            Assert.IsTrue(p.TryAttack()); yield return Wait(0.5f);
            Assert.AreEqual(p.Def.Damage * 1.5f, bh - bear.Health, p.Def.Damage * 0.2f, "a strength potion adds 50% damage");

            p.AddBuff(BuffKind.Speed, 0.5f); yield return Wait(0.8f); Assert.IsFalse(p.Has(BuffKind.Speed), "a potion wears off");
            p.Buffs.Clear(); p.Heal(0, 0); Assert.AreEqual(1f, p.SpeedMult);
            p.AddBuff(BuffKind.Vitality, 0.4f); Assert.Greater(p.Health, p.Def.MaxHealth - 0.01f); yield return Wait(0.7f);
            Assert.LessOrEqual(p.Health, p.Def.MaxHealth + 0.01f, "health goes back down to the normal maximum"); Assert.AreEqual(p.Def.MaxHealth, p.MaxHealth, 0.01f);

            c.Advance(100f); Assert.IsFalse(c.IsNight); Assert.IsNull(gm.CurrentMerchant);
            yield return WaitReal(1.2f); Assert.IsNull(GameObject.Find("FoxMerchant"), "the merchant is gone in the morning");

            StartAs(AnimalKind.Rabbit); yield return Wait(0.5f);
            c = gm.Cycle; p = gm.Player; SetPoints(100); foreach (var n in gm.Npcs) Stop(n);
            c.SetTime(85f); c.Advance(6f);
            var pos = p.transform.position + p.transform.forward * 6f; pos.y = gm.World.GroundY(pos.x, pos.z, p.transform.position.y);
            gm.SpawnMerchant(pos); p.Teleport(pos + Vector3.back * 4f); yield return Wait(0.3f);
            gm.OpenShop(); Assert.IsTrue(gm.ShopOpen);
            yield return WaitReal(0.3f); yield return Shot("14d_shop_as_rabbit");
            Assert.IsNotNull(gm.Buy(ItemKind.Meat), "a rabbit cannot buy meat"); Assert.IsNotNull(gm.Buy(ItemKind.Honey));
            Assert.IsNotNull(gm.Buy(ItemKind.StrengthPotion), "a rabbit cannot fight, so no strength potion"); Assert.AreEqual(100, acc.points);
            Assert.IsNull(gm.Buy(ItemKind.Berries)); Assert.IsNull(gm.Buy(ItemKind.SpeedPotion)); Assert.AreEqual(100 - 3 - 20, acc.points);
            gm.CloseShop();
        }

        [UnityTest, Order(13)]
        public IEnumerator T13_PointsForSurvivingTheNight()
        {
            yield return Boot();
            Assert.AreEqual(25, Tuning.NightReward(0, 0)); Assert.AreEqual(50, Tuning.NightReward(5, 5)); Assert.AreEqual(50, Tuning.NightReward(3, 3));
            Assert.Greater(Tuning.NightReward(1, 0), Tuning.NightReward(0, 1), "defeating pays more than escaping");
            Assert.AreEqual(29, Tuning.NightReward(0, 1)); Assert.AreEqual(35, Tuning.NightReward(1, 0));
            for (int d = 0; d < 8; d++) for (int e = 0; e < 12; e++) { int r = Tuning.NightReward(d, e); Assert.GreaterOrEqual(r, 25); Assert.LessOrEqual(r, 50); }

            StartAs(AnimalKind.Wolf); yield return Wait(0.5f);
            var c = gm.Cycle; var p = gm.Player; gm.PlayerInput.enabled = false;
            var rabbit = Npc(AnimalKind.Rabbit); var bear = Npc(AnimalKind.Bear); Stop(rabbit); Stop(bear);
            int start = gm.Points, nights0 = AccountStore.Current.nightsSurvived;

            c.SetTime(85f); c.Advance(6f); Assert.IsTrue(c.IsNight);
            rabbit.TakeDamage(9999f, p); Assert.AreEqual(1, gm.NightDefeats, "defeating an animal at night is counted");
            var spot = p.transform.position + p.transform.forward * 18f; spot.y = gm.World.GroundY(spot.x, spot.z, p.transform.position.y);
            bear.Teleport(spot); bear.GetComponent<AiBrain>().enabled = true; bear.GetComponent<AiBrain>().SetHunting(true);
            yield return Wait(3.6f);
            p.Heal(100f, 100f);
            var far = p.transform.position - p.transform.forward * 100f; far.y = gm.World.GroundY(far.x, far.z, p.transform.position.y);
            bear.Teleport(far);
            yield return Wait(1.0f);
            Stop(bear);
            Assert.AreEqual(1, gm.NightEscapes, "an animal that hunted the player and lost them is an escape");
            Assert.IsTrue(p.Alive);
            c.Advance(100f);
            Assert.IsFalse(c.IsNight);
            Assert.AreEqual(39, gm.LastNightReward, "25 + 10 for the defeat + 4 for the escape");
            Assert.AreEqual(start + 39, gm.Points); Assert.AreEqual(start + 39, AccountStore.Current.points, "points are saved with the account");
            Assert.AreEqual(nights0 + 1, AccountStore.Current.nightsSurvived);
            yield return WaitReal(0.3f); yield return Shot("13a_points_after_night");

            c.SetTime(85f); c.Advance(6f); c.Advance(100f);
            Assert.AreEqual(25, gm.LastNightReward); Assert.AreEqual(start + 64, gm.Points);

            c.SetTime(85f); c.Advance(6f);
            p.TakeDamage(9999f, null); yield return Wait(0.3f); Assert.AreEqual(GameState.Dead, gm.State);
            c.Advance(100f);
            Assert.AreEqual(0, gm.LastNightReward, "no points when you did not survive the night"); Assert.AreEqual(start + 64, gm.Points);

            yield return Wait(5f); gm.Logout(); gm.UI.SetAuthMode(false); gm.UI.SetFields(User, Pass, ""); gm.UI.SubmitAuth();
            Assert.AreEqual(start + 64, AccountStore.Current.points);
        }

        [UnityTest, Order(14)]
        public IEnumerator T09_PauseMenuAndFinalShots()
        {
            yield return Boot();
            StartAs(AnimalKind.Bear); yield return Wait(1f);
            gm.TogglePause(); Assert.AreEqual(GameState.Paused, gm.State); Assert.AreEqual(0f, Time.timeScale);
            yield return WaitReal(0.3f); yield return Shot("09a_pause_menu");
            gm.TogglePause(); Assert.AreEqual(GameState.Playing, gm.State);
            gm.PlayerInput.enabled = false;
            var p = gm.Player; p.TakeDamage(30f, null); p.Stamina = 40f;
            yield return Wait(0.5f); yield return Shot("09b_hud_damaged");
            gm.ChangeAnimal(); yield return null; Assert.AreEqual(GameState.Select, gm.State); Assert.AreEqual(3, Animal.All.Count);
            Object.Destroy(gm.gameObject); gm = null;
            yield return null;
        }

        [UnityTest, Order(9)]
        public IEnumerator T10_RabbitDiet_GroundPlacement_EdgeMessage()
        {
            yield return Boot();
            StartAs(AnimalKind.Rabbit); yield return Wait(0.5f);
            Assert.IsNotNull(gm.Player, "player"); Assert.IsNotNull(gm.Inventory, "inventory");
            var inv = gm.Inventory; var p = gm.Player; inv.Load(null);
            foreach (var n in gm.Npcs) Stop(n);
            inv.Add(ItemKind.Meat, 2); inv.Add(ItemKind.Honey, 1); inv.Add(ItemKind.Carrot, 1); inv.Add(ItemKind.Berries, 1);
            p.TakeDamage(30f, null); p.Stamina = 10f;
            Assert.IsFalse(gm.UseSlot(System.Array.FindIndex(inv.Kind, k => k == ItemKind.Meat)), "a rabbit does not eat meat");
            Assert.IsFalse(gm.UseSlot(System.Array.FindIndex(inv.Kind, k => k == ItemKind.Honey)), "a rabbit does not eat honey");
            Assert.IsTrue(gm.UseSlot(System.Array.FindIndex(inv.Kind, k => k == ItemKind.Carrot)), "a rabbit eats carrots");
            Assert.IsTrue(gm.UseSlot(System.Array.FindIndex(inv.Kind, k => k == ItemKind.Berries)), "a rabbit eats berries");
            int before = inv.Total; var spot = p.transform.position + p.transform.forward * 6f; spot.y = gm.World.GroundY(spot.x, spot.z, p.transform.position.y);
            PickupItem.Spawn(ItemKind.Meat, spot); p.Teleport(spot); yield return Wait(0.5f);
            Assert.AreEqual(before, inv.Total, "the rabbit does not pick up meat");
            Assert.IsTrue(ItemDef.CanEat(AnimalKind.Wolf, ItemKind.Meat) && ItemDef.CanEat(AnimalKind.Bear, ItemKind.Honey));

            int floating = 0; float worst = 0f;
            foreach (var it in PickupItem.All) { float g = gm.World.GroundY(it.transform.position.x, it.transform.position.z, it.transform.position.y); float d = Mathf.Abs(it.transform.position.y - g); worst = Mathf.Max(worst, d); if (d > 0.3f) floating++; }
            Assert.AreEqual(0, floating, "food lies on the ground");
            var decor = gm.World.transform.Find("Decor"); int air = 0, total = 0; float worstGap = 0f;
            foreach (Transform t in decor)
            {
                var r = t.GetComponentInChildren<Renderer>(); if (r == null) continue; total++;
                float g = gm.World.GroundY(t.position.x, t.position.z, r.bounds.min.y); float gap = r.bounds.min.y - g; worstGap = Mathf.Max(worstGap, gap); if (gap > 0.6f) air++;
            }
            Debug.Log("GROUND: food worst offset " + worst.ToString("F2") + ", decor in the air " + air + " of " + total + ", worst gap " + worstGap.ToString("F2"));
            Assert.LessOrEqual(air, total / 50, "trees, rocks and flowers stand on the ground");

            int propsNearEdge = 0;
            foreach (var pc in Object.FindObjectsByType<PropCollider>(FindObjectsSortMode.None)) if (gm.World.IsEdge(pc.transform.position) && gm.World.IsWalkable(pc.transform.position)) propsNearEdge++;
            Assert.AreEqual(0, propsNearEdge);
            Assert.IsTrue(gm.World.IsEdge(new Vector3(gm.World.Area.min.x - 5f, 0, 0)), "outside the map counts as the edge");
            Assert.IsFalse(gm.World.IsEdge(gm.World.StagePoint), "the middle of the valley is not the edge");
            yield return Shot("10_rabbit_on_ground");
        }

        static IEnumerator ShopPost(string path, string json, System.Action<long, string> done, string token = null, string method = "POST")
        {
            using var req = new UnityEngine.Networking.UnityWebRequest(ApiBackend.BaseUrl + path, method);
            if (json != null) { req.uploadHandler = new UnityEngine.Networking.UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(json)); req.SetRequestHeader("Content-Type", "application/json"); }
            req.downloadHandler = new UnityEngine.Networking.DownloadHandlerBuffer(); req.timeout = 12;
            if (token != null) req.SetRequestHeader("Authorization", "Bearer " + token);
            yield return req.SendWebRequest();
            done(req.responseCode, req.downloadHandler.text);
        }

        [UnityTest, Order(15), Timeout(180000)]
        public IEnumerator T15_SameAccountInTheShopAndInTheGame()
        {
            long probe = 0;
            using (var req = UnityEngine.Networking.UnityWebRequest.Get(ApiBackend.BaseUrl + "/api/Game"))
            {
                req.timeout = 4; yield return req.SendWebRequest(); probe = req.responseCode;
            }
            if (probe != 200) Assert.Ignore("The shop back end is not running at " + ApiBackend.BaseUrl + ", so the real-server test was skipped.");

            yield return Boot();
            AccountStore.Backend = new ApiBackend();
            string u = System.Guid.NewGuid().ToString("N").Substring(0, 8);
            string email = "game" + u + "@example.com", name = "game_" + u, pass = "RealPass123";

            gm.UI.SetAuthMode(true); gm.UI.SetFields(email, name, pass); gm.UI.SubmitAuth();
            float t = 0; while (gm.UI.AuthBusy && t < 20f) { t += Time.unscaledDeltaTime; yield return null; }
            Assert.AreEqual(GameState.Select, gm.State, "signing up in the game worked: " + gm.UI.AuthMessage);
            Assert.Greater(AccountStore.Current.userId, 0); Assert.AreEqual(name, AccountStore.Current.username);
            long code = 0; string body = "";
            yield return ShopPost("/api/Auth/login", "{\"email\":\"" + name + "\",\"password\":\"" + pass + "\"}", (c, b) => { code = c; body = b; });
            Assert.AreEqual(200, code, "the shop accepts the game account (user name)"); StringAssert.Contains(email, body);
            yield return ShopPost("/api/Auth/login", "{\"email\":\"" + email + "\",\"password\":\"" + pass + "\"}", (c, b) => { code = c; body = b; });
            Assert.AreEqual(200, code, "the shop accepts the game account (e-mail)");
            yield return ShopPost("/api/Auth/login", "{\"email\":\"" + name + "\",\"password\":\"wrong-password\"}", (c, b) => { code = c; });
            Assert.AreEqual(401, code, "a wrong password is refused by the shop");

            string email2 = "shop" + u + "@example.com", name2 = "shop_" + u;
            yield return ShopPost("/api/Auth/register", "{\"email\":\"" + email2 + "\",\"username\":\"" + name2 + "\",\"password\":\"" + pass + "\"}", (c, b) => { code = c; body = b; });
            Assert.AreEqual(201, code, "the shop created the account: " + body);
            gm.Logout(); gm.UI.SetAuthMode(false); gm.UI.SetFields(name2, pass, ""); gm.UI.SubmitAuth();
            t = 0; while (gm.UI.AuthBusy && t < 20f) { t += Time.unscaledDeltaTime; yield return null; }
            Assert.AreEqual(GameState.Select, gm.State, "logging in to the game with a shop account (user name): " + gm.UI.AuthMessage);
            Assert.AreEqual(email2, AccountStore.Current.email);
            gm.Logout(); gm.UI.SetAuthMode(false); gm.UI.SetFields(email2, pass, ""); gm.UI.SubmitAuth();
            t = 0; while (gm.UI.AuthBusy && t < 20f) { t += Time.unscaledDeltaTime; yield return null; }
            Assert.AreEqual(GameState.Select, gm.State, "logging in to the game with a shop account (e-mail)");

            gm.Logout(); gm.UI.SetAuthMode(false); gm.UI.SetFields(name, pass, ""); gm.UI.SubmitAuth();
            t = 0; while (gm.UI.AuthBusy && t < 20f) { t += Time.unscaledDeltaTime; yield return null; }
            Assert.AreEqual(GameState.Select, gm.State); Assert.AreEqual(0, AccountStore.Current.points, "a new account starts with no game points");
            string shopToken = AccountStore.Current.token;
            yield return ShopPost("/api/Card", "{\"cardNumber\":\"4242424242424242\",\"holderName\":\"Game Tester\",\"expMonth\":12,\"expYear\":2035,\"cvv\":\"123\"}", (c, b) => { code = c; body = b; }, shopToken, "PUT");
            yield return ShopPost("/api/Users/topup", "{\"amount\":50}", (c, b) => { code = c; body = b; }, shopToken);
            Assert.AreEqual(200, code, "topping up the balance: " + body);
            yield return ShopPost("/api/Orders", "{\"items\":[{\"productId\":45,\"quantity\":1}],\"paymentMethod\":\"Card\"}", (c, b) => { code = c; body = b; }, shopToken);
            Assert.IsTrue(code == 200 || code == 201, "buying the 150 points pack in the shop: " + code + " " + body); StringAssert.Contains("\"gamePointsGranted\":150", body);
            PointsResult pr = null;
            var sync = AccountStore.Flatten(AccountStore.SyncPoints(0, r => pr = r)); while (sync.MoveNext()) yield return sync.Current;
            Assert.IsTrue(pr.Ok, "asking the server for the points"); Assert.AreEqual(150, AccountStore.Current.points, "the points bought in the shop arrive in the game");
            sync = AccountStore.Flatten(AccountStore.SyncPoints(-20, r => pr = r)); while (sync.MoveNext()) yield return sync.Current;
            Assert.IsTrue(pr.Ok); Assert.AreEqual(130, AccountStore.Current.points, "spending at the merchant");
            yield return ShopPost("/api/Game/points", null, (c, b) => { code = c; body = b; }, shopToken, "GET");
            Assert.AreEqual(200, code); StringAssert.Contains("130", body, "the shop's database has the new total");
            sync = AccountStore.Flatten(AccountStore.SyncPoints(30, r => pr = r)); while (sync.MoveNext()) yield return sync.Current;
            Assert.AreEqual(160, AccountStore.Current.points, "earning at night");
            sync = AccountStore.Flatten(AccountStore.SyncPoints(-5000, r => pr = r)); while (sync.MoveNext()) yield return sync.Current;
            Assert.IsTrue(pr.Rejected, "the server refuses to spend points that are not there"); Assert.AreEqual(160, AccountStore.Current.points, "the game goes back to the server's total");

            gm.Logout(); gm.UI.SetAuthMode(true); gm.UI.SetFields("another" + u + "@example.com", name.ToUpper(), pass); gm.UI.SubmitAuth();
            t = 0; while (gm.UI.AuthBusy && t < 20f) { t += Time.unscaledDeltaTime; yield return null; }
            StringAssert.Contains("already taken", gm.UI.AuthMessage, "the server says the name is taken");
            gm.UI.SetFields(email, "fresh_" + u, pass); gm.UI.SubmitAuth();
            t = 0; while (gm.UI.AuthBusy && t < 20f) { t += Time.unscaledDeltaTime; yield return null; }
            StringAssert.Contains("already exists", gm.UI.AuthMessage, "the server says the e-mail is used");
            gm.UI.SetAuthMode(false); gm.UI.SetFields(name, "nope-nope", ""); gm.UI.SubmitAuth();
            t = 0; while (gm.UI.AuthBusy && t < 20f) { t += Time.unscaledDeltaTime; yield return null; }
            StringAssert.Contains("Invalid", gm.UI.AuthMessage);
            Object.Destroy(gm.gameObject); gm = null; AccountStore.Backend = shop;
        }

        static float TurnOf(Transform bone, Transform model) => Quaternion.Angle(Quaternion.identity, Quaternion.Inverse(model.rotation) * bone.rotation);

        [UnityTest, Order(16)]
        public IEnumerator T16_WalkRunPunchAnimations()
        {
            yield return Boot();
            gm.UI.SetAuthMode(true); gm.UI.SetFields("rig@example.com", "rig_user", Pass); gm.UI.SubmitAuth();
            Assert.AreEqual(GameState.Select, gm.State);
            foreach (var kind in AnimalDef.Kinds)
            {
                StartAs(kind); yield return Wait(0.6f);
                foreach (var n in gm.Npcs) Stop(n);
                var p = gm.Player; Assert.IsNotNull(p.Rig, kind + " has a skeleton");
                var smrs = p.GetComponentsInChildren<SkinnedMeshRenderer>();
                Assert.Greater(smrs.Length, 3, kind + " is made of skinned parts"); Assert.Greater(smrs.Sum(s => s.sharedMesh.vertexCount), 5000);
                foreach (var s in smrs) { var b = s.bounds; Assert.IsFalse(float.IsNaN(b.size.x) || float.IsInfinity(b.size.y), "valid mesh bounds"); }
                gm.PlayerInput.enabled = false; p.Teleport(gm.World.StagePoint); yield return Wait(0.4f);
                var model = p.Rig.transform;

                Assert.Less(TurnOf(p.Rig.Bone(RigBone.LeftThigh), model), 6f, "standing still: legs at rest");

                p.MoveDir = Vector3.forward; p.Sprint = false; float maxLeg = 0f, maxArm = 0f, startPhase = p.Rig.Phase;
                for (float x = 0; x < 1.2f; x += Time.deltaTime) { maxLeg = Mathf.Max(maxLeg, TurnOf(p.Rig.Bone(RigBone.LeftThigh), model), TurnOf(p.Rig.Bone(RigBone.RightThigh), model)); maxArm = Mathf.Max(maxArm, TurnOf(p.Rig.Bone(RigBone.RightArm), model)); yield return null; }
                Assert.Greater(maxLeg, 12f, kind + ": the legs swing while walking"); Assert.Greater(maxArm, 5f, kind + ": the arms swing while walking");
                if (kind == AnimalKind.Wolf) yield return Shot("16a_wolf_walking");

                float walkCycle = p.Rig.Phase; var s0 = p.transform.position;
                p.Sprint = true; p.Stamina = p.Def.MaxStamina; float ph0 = p.Rig.Phase, run = 0f; float prev = ph0;
                for (float x = 0; x < 1.0f; x += Time.deltaTime) { float cur = p.Rig.Phase; run += Mathf.Repeat(cur - prev, 1f); prev = cur; yield return null; }
                float walkPer = 0f; p.Sprint = false; prev = p.Rig.Phase; yield return Wait(0.5f);
                for (float x = 0; x < 1.0f; x += Time.deltaTime) { float cur = p.Rig.Phase; walkPer += Mathf.Repeat(cur - prev, 1f); prev = cur; yield return null; }
                Assert.Greater(run, walkPer * 1.05f, kind + ": the running cycle is quicker than the walking one (" + run.ToString("0.0") + " vs " + walkPer.ToString("0.0") + ")");
                p.Sprint = true; yield return Wait(0.5f); if (kind == AnimalKind.Bear) yield return Shot("16b_bear_running");

                p.MoveDir = Vector3.zero; p.Sprint = false; yield return Wait(1.0f);
                Assert.Less(TurnOf(p.Rig.Bone(RigBone.LeftThigh), model), 8f, kind + ": legs come back to rest");

                if (p.Def.CanAttack)
                {
                    var dummy = Npc(kind == AnimalKind.Wolf ? AnimalKind.Bear : AnimalKind.Wolf); Stop(dummy); Face(p, dummy, 3f); yield return Wait(0.3f);
                    float armBefore = TurnOf(p.Rig.Bone(RigBone.RightArm), model) + TurnOf(p.Rig.Bone(RigBone.LeftArm), model);
                    Assert.IsTrue(p.TryAttack()); float armMax = 0f;
                    for (float x = 0; x < 0.4f; x += Time.deltaTime) { armMax = Mathf.Max(armMax, TurnOf(p.Rig.Bone(RigBone.RightArm), model) + TurnOf(p.Rig.Bone(RigBone.LeftArm), model)); if (x > 0.15f && kind == AnimalKind.Bear && x < 0.2f) { yield return Shot("16c_bear_punching"); } yield return null; }
                    Assert.Greater(armMax, armBefore + 40f, kind + ": the arms punch");
                    yield return Wait(1.0f);
                    Assert.Less(TurnOf(p.Rig.Bone(RigBone.RightArm), model) + TurnOf(p.Rig.Bone(RigBone.LeftArm), model), 40f, kind + ": arms come back after the punch");
                }
                gm.ChangeAnimal(); yield return null;
            }
        }

        [UnityTest, Order(17)]
        public IEnumerator T17_PointsBoughtInTheShopArriveWhilePlaying()
        {
            yield return Boot();
            gm.UI.SetAuthMode(true); gm.UI.SetFields("poll@example.com", "poll_user", Pass); gm.UI.SubmitAuth();
            float old = Tuning.PointsPollSeconds; Tuning.PointsPollSeconds = 0.4f;
            StartAs(AnimalKind.Wolf); yield return Wait(0.5f);
            foreach (var n in gm.Npcs) Stop(n);
            Assert.AreEqual(0, gm.Points);
            shop.ShopSellsPoints("poll_user", 150);
            float t = 0; while (gm.Points != 150 && t < 20f) { t += Time.deltaTime; yield return null; }
            Tuning.PointsPollSeconds = old;
            Assert.AreEqual(150, gm.Points, "... and the points reach the running game by themselves");
            Assert.AreEqual(150, AccountStore.Current.points);
        }
    }

    static class BoundsExt { public static Bounds Grown(this Bounds b, float amount) { b.Expand(amount); return b; } }

    /// <summary>Stands in for the shop's back end in the tests, with the same rules as the real one.</summary>
    class FakeShopServer : IAuthBackend
    {
        public class U { public int Id; public string Email, Username, Password; public int Points; }
        public readonly System.Collections.Generic.List<U> Users = new System.Collections.Generic.List<U>();
        int nextId = 100;
        static bool Same(string a, string b) => string.Equals(a, b, System.StringComparison.OrdinalIgnoreCase);
        public void AddShopAccount(string email, string username, string password) => Users.Add(new U { Id = nextId++, Email = email, Username = username, Password = password });
        static AuthResult Ok(U u) => new AuthResult { Ok = true, UserId = u.Id, Username = u.Username, Email = u.Email, Token = "fake-token-" + u.Id, GamePoints = u.Points };
        U ByToken(string token) => Users.Find(u => "fake-token-" + u.Id == token);
        public void SetPoints(string username, int points) { Users.Find(u => Same(u.Username, username)).Points = points; }
        /// <summary>What the shop does when a customer buys a points pack.</summary>
        public void ShopSellsPoints(string username, int points) { Users.Find(u => Same(u.Username, username)).Points += points; }
        public int PointsOf(string username) => Users.Find(u => Same(u.Username, username)).Points;

        public IEnumerator GetPoints(string token, System.Action<PointsResult> done)
        {
            var u = ByToken(token); done(u == null ? new PointsResult { Rejected = true, Error = "unknown token" } : new PointsResult { Ok = true, Points = u.Points }); yield break;
        }

        public IEnumerator AdjustPoints(string token, int delta, System.Action<PointsResult> done)
        {
            var u = ByToken(token);
            if (u == null || delta > 50 || u.Points + delta < 0) { done(new PointsResult { Rejected = true, Error = "You do not have enough game points" }); yield break; }
            u.Points += delta; done(new PointsResult { Ok = true, Points = u.Points });
        }

        public IEnumerator Register(string email, string username, string password, System.Action<AuthResult> done)
        {
            if (Users.Exists(u => Same(u.Email, email))) { done(new AuthResult { Error = "A user with this email already exists." }); yield break; }
            if (Users.Exists(u => Same(u.Username, username))) { done(new AuthResult { Error = "That user name is already taken." }); yield break; }
            var user = new U { Id = nextId++, Email = email, Username = username, Password = password }; Users.Add(user);
            done(Ok(user));
        }

        public IEnumerator Login(string identifier, string password, System.Action<AuthResult> done)
        {
            var user = Users.Find(u => Same(u.Email, identifier) || Same(u.Username, identifier));
            if (user == null || user.Password != password) { done(new AuthResult { Error = "Invalid email, user name or password." }); yield break; }
            done(Ok(user));
        }
    }
}

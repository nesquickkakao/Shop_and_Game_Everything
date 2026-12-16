# Relaxing Valley

A small, calm game: explore a low-poly forest valley as a **wolf, a rabbit or a bear**. The two animals you did not choose
walk around the valley as **NPCs**. Everything happens in one scene, on the one map you downloaded.

## How to play it (in Unity)
1. Open this project in Unity 6 (6000.0.34f1).
2. Open the scene **Assets/Scenes/RelaxingGame.unity** (menu: *Relaxing Game > Open the game scene*).
3. Press **Play**. The first start takes a few seconds ("Preparing the valley").

Or play the finished game without Unity: *Relaxing Game > Build a Windows game (.exe)* builds it into `Builds/RelaxingValley`.

## What is in the game
| Feature | How it works |
|---|---|
| **The map** | Your low-poly forest map. The ground and the mountains are made 2x bigger on every side (about 666 x 557 units, roughly 4 times the area), and more trees, rocks and flowers from the same pack fill the extra space. Menus, animal choice and the game all use this same map. |
| **Borders** | The valley is ringed by mountains, and a walkable-area check keeps every animal (player and NPC) inside: you cannot climb the mountains or leave the valley. A hint appears when you push against the edge. |
| **Accounts (shared with the shop)** | The game uses the **same accounts as the online shop**. Sign up with **e-mail, user name and password** (user name: 3-20 letters, numbers or _; password: at least 8 characters), in the shop or in the game: the account works in both. Log in with the e-mail **or** the user name. The game talks to the shop's back end (`http://localhost:5007` by default; to use another address write it in a file called `server.txt` next to the game, or in the Unity project folder). **The shop back end must be running** to sign up or log in. Passwords are kept only by the shop's database (hashed), never by the game. Points and backpacks are still saved on this computer, per account. |
| **Animations** | The wolf, rabbit and bear walk, run and punch with real animations (your Mixamo walking, running and punching files). The animal models came without a skeleton, so the game builds one for each animal (`AnimalRig.cs`: hips, spine, head, arms and legs) and plays the baked animation data on it (`Resources/Motion/Motion.asset`, made by *Relaxing Game > Bake the animations* from the files in `Editor/MotionSource`). Idle, jumping, getting hurt and the fox keep their own movement. |
| **Game points from the shop** | Game points (the currency of the fox merchant) live in the shop's database. You can **buy points packs in the online shop** (50, 150 and 400 points) and they appear in the game the next time you open the merchant's shop or log in; points earned at night and spent at the merchant are sent to the shop server. While you play, the game asks the server every 15 seconds, so a points pack bought in the online shop arrives in the running game by itself (an order that only contains game points is delivered at once, nothing is shipped). If the server cannot be reached, the change is kept and sent later. |
| **Registration (old)** | Create an account (user name 3-16 letters/numbers, password 6+ characters) or log in. Passwords are never saved: only a salted PBKDF2 hash. Accounts and backpacks are stored in `accounts.json` in the game's data folder (`Application.persistentDataPath`, on Windows under `AppData\LocalLow`). |
| **Choose your animal** | After signing in you pick Wolf, Rabbit or Bear on a screen that shows the animals standing in the valley, with their stats. Your last choice is remembered. |
| **NPCs** | The valley holds 3 animals of each kind, you included (set by `Tuning.AnimalsPerSpecies`): play a wolf and you meet 2 other wolves, 3 rabbits and 3 bears. They are NPCs: they wander, rest, look for food and, when they are in a "hunting" mood, chase and fight (the rabbit just runs away). They respawn some time after being defeated. |
| **Noticed icon** | When an NPC starts to notice you, a small icon appears for a few seconds: red `!` = it is hunting you, yellow `!` = it has seen you and is nervous (e.g. a rabbit). It floats above the animal, or sits on the screen edge with an arrow pointing to it when the animal is off-screen or behind you. |
| **Day and night** | A full cycle is 3 minutes: 1.5 minutes of day, then 1.5 minutes of night (`DayNightCycle.cs`). The sun crosses the sky, turns orange at sunset, and at night the world turns dark blue under a dim moon while your animal carries a small warm lantern light. The clock in the top right shows what phase it is and how long is left. Every game starts in the morning; the clock stops on the menus and while paused. |
| **Points** | Survive a night and you earn **25 to 50 points** when the sun rises: 25 for surviving, **+10 for every animal you defeat** during the night and **+4 for every hunter that chased you and lost you** (so defeating pays more than escaping), up to 50. If you faint during the night there are no points. Points are saved with your account and shown under the clock (rules and numbers are in `Tuning` in `Config.cs`). |
| **Fox merchant** | Every night a travelling fox merchant turns up at a random place in the valley (3 to 20 seconds after dusk) and leaves when the sun rises. A gold `$` marker and arrow show where he is. Walk up and press **E** to trade. He sells potions and food **for points**: Speed Potion 20 (+45% speed, 60 s), Vitality Potion 28 (+40% max health, 90 s), Strength Potion 32 (+50% damage, 60 s), Endurance Potion 18 (stamina lasts 2.5x longer, 75 s), and Berries 3, Carrot 4, Mushroom 5, Meat 8, Honey 10. Bought items go into the backpack; drink them with the number keys. Active effects and their timers show under the points. The rabbit cannot buy meat, honey or the strength potion. Prices and strengths are in `Config.cs`. |
| **Inventory** | Pick up food by walking over it (berries, carrots, meat, honey, mushrooms). The backpack has 16 slots (stacks of 20). Press **I** to open it, click an item, then **Eat** or **Drop**; keys **1-9** eat the first nine slots. Every character has its own backpack (wolf, rabbit and bear each keep separate items), all saved with your account. |
| **Fighting** | Wolf and bear can attack (and each other, and you). **The rabbit cannot attack.** Hits cost stamina and have a cool-down; knock-back pushes the target away; a defeated animal drops food and comes back later. When you faint you wake up again a few seconds later. |
| **Own stats** | Every animal has its own health, stamina, walk speed, run speed, jump, damage, attack range, attack cool-down and regeneration. |

## The three animals
| | Health | Stamina | Walk / Run | Jump | Attack |
|---|---|---|---|---|---|
| Wolf | 100 | 100 | 9 / 17 | medium | 12 damage |
| Rabbit | 60 | 130 | 8.5 / 19 | very high | none (peaceful) |
| Bear | 170 | 85 | 7 / 12 | low | 22 damage |

Running uses stamina; at zero the animal is out of breath and slower until it recovers. Health slowly comes back when you stay out of fights.

## Controls
`WASD` / arrows move, `Shift` run, `Space` jump, `F` or left click attack, mouse looks around (scroll zooms),
`I` or `Tab` backpack, `1-9` eat, `Esc` pause menu (resume, change animal, log out, quit).

## Where things are
```
Assets/RelaxingGame/
  Scripts/    all game code
    Config.cs        stats of each animal and each food, map size (change numbers here!)
    GameWorld.cs     builds the big valley from the map file, the border, walkable area
    Animal.cs        health, stamina, movement, fighting, animation
    AiBrain.cs       NPC behaviour        PlayerBrain.cs  keyboard and mouse
    Inventory.cs, PickupItem.cs           backpack and food in the world
    AccountStore.cs  registration and login
    GameManager.cs   the flow: sign in -> choose -> play, respawns, saving
    GameUI.cs, Ui.cs menus and HUD (built from code)
  Resources/Models/  Wolf, Rabbit, Bear, ForestMap (the downloaded models) + the map's colour palette
  Editor/            menu "Relaxing Game" (create scene, build)
  Tests/             automatic play-mode tests (Window > General > Test Runner > PlayMode)
Assets/Scenes/RelaxingGame.unity   the game scene (it only holds the GameManager; everything else is built when you press Play)
```
Your older prototype (`SampleScene` and the scripts in `Assets/Scripts`) was not changed.

## Things you may want to change
* Animal numbers, food effects, map scale (`Tuning.MapScale`), number of food items: `Config.cs`.
* The animals have no skeleton in their model files, so they are animated with simple code (waddle, hop, lunge).

## Tests
Seventeen automatic tests (one of them talks to the real shop server and is skipped when it is not running) play the real game (start, register/login, every animal, movement and stamina, running into the border
from 8 directions, fighting, the backpack and saving, NPC behaviour, the pause menu) and save screenshots to `TestOutput`.









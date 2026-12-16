# Shop and Game - everything in one place

Everything that belongs to the online shop and the game "Relaxing Valley", sorted into numbered folders.
**This folder is now the main copy of the shop** (`Desktop\ShopProject` was deleted on 2026-11-25).
The game's original project is still in `Documents\saba's folder\relaxing game`.
All README files are in the `Readmes` folder (this file, the shop, the game and the Angular site).

| Folder | What is inside |
|---|---|
| `1_Shop_Website_and_Backend` | The shop: `backend` (ASP.NET Core Web API), `frontend` (Angular customer site), `admin` (ASP.NET MVC admin site) (the shop README is in `Readmes`) |
| `2_Game_Unity_Project` | The Unity project of the game (Assets, Packages, ProjectSettings) (its README is in `Readmes`) |
| `3_Game_Built_Windows` | The finished Windows game. Double-click `RelaxingValley.exe` (the shop back end must be running to log in) |
| `4_Documentation` | the Georgian instructions text file, the specification `ecommerce_platform_v2.pdf`, the C4 example PDF, `ADMIN_LOGIN_DETAILS.txt`, and the diagram pictures (`diagrams`) |
| `5_Downloaded_Assets` | `Models` (wolf, rabbit, bear, forest map, fox), `Animations_Mixamo` (`Used_by_the_game` = the rig and the idle, walking, running and punching files the game was baked from; `Other_downloaded` = the rest), `Product_Photos` (shop product photos) |
| `6_Database` | `ShopProjectDb_everything_2026-11-25.bak` (backup of the shop database) and `seed_game_coins_and_updates.sql` (game points packs and first posts) |

## How to run it (from this folder)
1. **Database:** restore the backup in SQL Server Management Studio (right-click Databases > Restore Database > Device > the `.bak`), or use your existing `ShopProjectDb`. Newer migrations: in `1_Shop.../backend/shop project` run `dotnet ef database update`.
2. **Back end:** in `1_Shop.../backend/shop project` run `dotnet run --launch-profile http` (http://localhost:5007, Swagger at /swagger).
3. **Customer site:** in `1_Shop.../frontend` run `npm install` (first time), then `npm start` (http://localhost:4200).
4. **Admin site:** in `1_Shop.../admin/ShopAdmin` run `dotnet run --launch-profile http` (http://localhost:5100). Admin login details: `4_Documentation/ADMIN_LOGIN_DETAILS.txt`.
5. **Game:** start `3_Game_Built_Windows/RelaxingValley.exe`, or open `2_Game_Unity_Project` with Unity 6000.0.34f1 and open the scene `Assets/Scenes/RelaxingGame.unity`. Log in or register with the same e-mail / user name / password as in the shop. The game looks for the back end at http://localhost:5007 (change it in a file `server.txt` next to the game).

## What was left out on purpose (it is rebuilt automatically)
- `node_modules`, `bin`, `obj`, `.angular` in the shop - run `npm install` / `dotnet build`.
- The Unity `Library`, `Temp`, `Logs`, `UserSettings` folders and the generated `.csproj` / `.sln` files - Unity makes them again when you open the project (the first open takes a few minutes).
- The Parasite humanoid source file that the game animations were baked from is in `5_Downloaded_Assets/Animations_Mixamo/Used_by_the_game`; the game itself does not need it.

## Not part of this project (not copied)
Other things in your folders belong to other projects: `The Cursed Forest`, `RPG game project`, the older `shop` folder, the n8n workflow files and the `C4 მოდელი.txt` note about a learning platform (LMS).

## Good to know
- Your shop database also contains about ten fake `@example.com` accounts created during testing (visible in the admin site).
- Upload folder for product pictures: `1_Shop.../backend/shop project/uploads/products`.

# ShopProject - online shop + game store (ASP.NET Core API + Angular customer site + ASP.NET MVC admin site)

```
ShopProject/
├─ backend/    ASP.NET Core Web API (C#, .NET 10, SQL Server)   -> open backend/shopproject.slnx in Visual Studio
│   └─ sql/    seed_game_coins_and_updates.sql (first posts, run once after the migration)
├─ frontend/   Angular 20 customer site: home, shop, game, updates, contact   -> see frontend/README.md
├─ admin/      ASP.NET Core MVC admin site for staff (Admin/Manager) -> open admin/ShopAdmin/ShopAdmin.csproj
├─ docs/       Word guides: English (ShopProject_C2_Architecture_and_Functions.docx) and Georgian (ShopProject_C4_Documentation_GEO.docx), ecommerce_platform_v2.pdf, C4 model PDF
└─ original-backend-backup-before-changes/   the back end code exactly as it was before the rewrite
```

## Run everything
1. **Database:** SQL Server on localhost, database `ShopProjectDb`.
   In `backend/shop project` run `dotnet ef database update` (applies all migrations, the newest is
   `AddPaymentsCardsCoinsContactUpdates`). Then, once, load the coin packs and first posts:
   `sqlcmd -S localhost -E -C -d ShopProjectDb -i backend/sql/seed_game_coins_and_updates.sql`
2. **Back end:** open `backend/shopproject.slnx` in Visual Studio and run the *http* profile
   (http://localhost:5007, Swagger at /swagger), or in `backend/shop project` run
   `dotnet run --launch-profile http`.
3. **Front end (customers):** in `frontend` run `npm install` (first time) and `npm start`, then open http://localhost:4200
4. **Admin site (staff):** in `admin/ShopAdmin` run `dotnet run --launch-profile http`, then open http://localhost:5100
   and log in with an Admin or Manager account (the API must be running; its address is `Api:BaseUrl` in
   `admin/ShopAdmin/appsettings.json`). Admins can add employees and other admins under "Staff & users";
   staff write the Updates page posts and read the Contact messages there too.

## Accounts (shop and game share them)
- Sign up with **e-mail, user name and password** (user name 3-20 letters, numbers or _, unique; password 8+ characters). Log in with the e-mail **or** the user name.
- The same account works on the web site, in the admin site and in the Relaxing Valley game (the game logs in through this back end, so the back end must be running). Old accounts got a user name made from their e-mail (migration `AddUsername`).
- Staff accounts made in the admin site get a user name from the e-mail unless one is typed.

## Balance and card payments
- Customers top up their balance in Settings (needs a saved card). A **card payment is taken from the balance** (not enough money = the order is refused with BALANCE_TOO_LOW; top up first). **Game points can only be bought by card** (cash and the old balance method give CARD_ONLY). Cancelling an order paid by card or balance refunds the balance.

## Game points
- Customers can buy **game points** (products of type GamePoints, category Game points: 50, 150 and 400 points). The points are stored on the account (Users.GamePoints) and are spent at the fox merchant in the game. The game reads and changes them through GET/POST /api/Game/points. Cancelling an order takes its points back (never below zero). An order that contains only game points is paid and set to Delivered at once (nothing to ship) and the points are in the game account immediately; the running game picks them up within 15 seconds. In the admin site choose the product type *Game points* and the number of points per piece.

## Game, coins and payments (short)
- Coins cannot be bought on their own. Every order of our products earns 5 coins per full $10 paid (`Game:CoinsPerTenDollars` in `appsettings.json`); the game is bought on `/game` with coins only.
- Checkout: cash (customer types the amount, the change is calculated) or card (the card linked in Settings).
- Game name, text and price: `Game` section of `backend/shop project/appsettings.json`.

## Product pictures
Staff add pictures to products in the Admin site (Products > Add/Edit). Customers see them in the shop.
The files are stored in `backend/shop project/uploads/products` (not in SQL Server): **back this folder up together with
the database**. Allowed: JPEG, PNG, GIF, WebP, up to 5 MB, up to 8 per product.

## Secrets (not stored in these files)
- The JWT signing key is in .NET user-secrets on this computer (`dotnet user-secrets list`, run inside `backend/shop project`).
  On another computer set it with `dotnet user-secrets set "Jwt:Key" "<random text, 32+ characters>"`.
- The admin registration code is `Admin:RegistrationCode` in `backend/shop project/appsettings.Development.json`.
- The admin site stores no secrets: it logs in through the API and keeps the API's token in its own login cookie.
- Card numbers and security codes are never stored (only brand, last 4 digits, holder and expiry).

## Where to read more
`docs/ShopProject_C2_Architecture_and_Functions.docx` explains every part and every function in plain language
(section 12 = Angular shop, section 15 = admin site, section 16 = game, coins, payments, contact, updates).




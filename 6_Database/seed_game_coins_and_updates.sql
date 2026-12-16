-- One-time sample data for the game / coins / updates features. Safe to run more than once.
-- Run against ShopProjectDb after the migration AddPaymentsCardsCoinsContactUpdates:
--   sqlcmd -S localhost -E -C -d ShopProjectDb -i seed_game_coins_and_updates.sql
-- Edit the coin packs and posts later in the Admin site (Products / Site updates).

SET NOCOUNT ON;

-- 1) (Coin packs are NOT sold any more: customers earn coins with every order, see Game:CoinsPerTenDollars in appsettings.json.)
--    If an older version of this script created the packs, take them off sale:
UPDATE Products SET Status = 'Inactive' WHERE Type = 'GameCurrency';

-- 3) First posts for the Updates page
IF NOT EXISTS (SELECT 1 FROM SiteUpdates WHERE Title = 'Welcome to our shop')
    INSERT INTO SiteUpdates (Title, Body, CreatedAt, AuthorName) VALUES
    ('Welcome to our shop',
     'Our web site is open! Browse the shop, create an account and collect loyalty points with every order. This page will list everything that is new on the web site.',
     DATEADD(second, 0, SYSUTCDATETIME()), 'Shop team');

IF NOT EXISTS (SELECT 1 FROM SiteUpdates WHERE Title = 'Loyalty points and rewards')
    INSERT INTO SiteUpdates (Title, Body, CreatedAt, AuthorName) VALUES
    ('Loyalty points and rewards',
     'You now earn 1 point for every full $5 you spend. Spend your points on rewards on the Rewards page and use them at checkout.',
     DATEADD(second, 1, SYSUTCDATETIME()), 'Shop team');

IF NOT EXISTS (SELECT 1 FROM SiteUpdates WHERE Title = 'Our game, special coins and new ways to pay')
    INSERT INTO SiteUpdates (Title, Body, CreatedAt, AuthorName) VALUES
    ('Our game, special coins and new ways to pay',
     'You can now buy our game application on the Game page - it is paid with special coins only. Buy coin packs in the shop (you need an account). At checkout choose to pay with cash (we give exact change) or with the card you added in Settings.',
     DATEADD(second, 2, SYSUTCDATETIME()), 'Shop team');

-- Game points packs (for the fox merchant in the game). Customers buy them in the shop; the points land on their game account.
IF NOT EXISTS (SELECT 1 FROM Categories WHERE Name = 'Game points')
    INSERT INTO Categories (Name, ParentId, Description) VALUES ('Game points', NULL, 'Points to spend at the fox merchant in our game');
DECLARE @pcat int = (SELECT TOP 1 Id FROM Categories WHERE Name = 'Game points');
IF NOT EXISTS (SELECT 1 FROM Products WHERE Name = '50 Game Points')
    INSERT INTO Products (Name, Description, Price, Stock, MinStock, CategoryId, Category, Type, CoinAmount, GamePointsAmount, Status, CreatedAt)
    VALUES ('50 Game Points', 'A small bag of 50 points to spend at the fox merchant in the game.', 2.99, 1000000, 0, @pcat, 'Game points', 'GamePoints', 0, 50, 'Active', SYSUTCDATETIME());
IF NOT EXISTS (SELECT 1 FROM Products WHERE Name = '150 Game Points')
    INSERT INTO Products (Name, Description, Price, Stock, MinStock, CategoryId, Category, Type, CoinAmount, GamePointsAmount, Status, CreatedAt)
    VALUES ('150 Game Points', '150 points for potions and food from the fox merchant.', 7.99, 1000000, 0, @pcat, 'Game points', 'GamePoints', 0, 150, 'Active', SYSUTCDATETIME());
IF NOT EXISTS (SELECT 1 FROM Products WHERE Name = '400 Game Points')
    INSERT INTO Products (Name, Description, Price, Stock, MinStock, CategoryId, Category, Type, CoinAmount, GamePointsAmount, Status, CreatedAt)
    VALUES ('400 Game Points', 'Best value: 400 points for the fox merchant.', 17.99, 1000000, 0, @pcat, 'Game points', 'GamePoints', 0, 400, 'Active', SYSUTCDATETIME());

-- Exercice 5 : objets T-SQL. À exécuter après la migration EF Core (dotnet ef database update).
USE TradingPlatformDB;
GO

-- 1. Procédure stockée : ordres d'un utilisateur
CREATE OR ALTER PROCEDURE dbo.AfficherOrdres @UserId INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT o.Id, a.Symbol, o.Type, o.Quantity, o.Price, o.CreatedAt
    FROM dbo.Orders o
    JOIN dbo.Assets a ON a.Id = o.AssetId
    WHERE o.UserId = @UserId
    ORDER BY o.Id DESC;
END
GO

EXEC dbo.AfficherOrdres @UserId = 1;
SELECT name FROM sys.tables ORDER BY name;
GO

-- 2. Fonction (UDF) : valeur totale du portefeuille au dernier prix connu
CREATE OR ALTER FUNCTION dbo.ValeurPortefeuille (@UserId INT)
RETURNS DECIMAL(24, 8)
AS
BEGIN
    RETURN (
        SELECT ISNULL(SUM(p.Quantity * prix.Price), 0)
        FROM dbo.Portfolio p
        CROSS APPLY (SELECT TOP 1 Price FROM dbo.MarketPrices
                     WHERE AssetId = p.AssetId ORDER BY CapturedAt DESC) prix
        WHERE p.UserId = @UserId);
END
GO

SELECT dbo.ValeurPortefeuille(1) AS ValeurTotale;
GO

-- 3. Trigger : refuse un achat si le solde est insuffisant
CREATE OR ALTER TRIGGER dbo.trg_VerifierSolde ON dbo.Orders
AFTER INSERT
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (
        SELECT 1
        FROM (SELECT UserId, SUM(Quantity * Price) AS Total
              FROM inserted WHERE Type = 'Achat' GROUP BY UserId) i
        LEFT JOIN dbo.Wallets w ON w.UserId = i.UserId
        WHERE ISNULL(w.Balance, 0) < i.Total)
    BEGIN
        ROLLBACK TRANSACTION;
        THROW 50001, N'Solde insuffisant : achat annulé.', 1;
    END
END
GO

-- 4. ON DELETE CASCADE : vérifie la règle créée par EF Core sur WalletTransactions
SELECT name, delete_referential_action_desc
FROM sys.foreign_keys
WHERE parent_object_id = OBJECT_ID('dbo.WalletTransactions');
GO

-- 5 à 7. Curseur : parcourt les ordres un par un
DECLARE @Id INT, @Type NVARCHAR(10), @Quantity DECIMAL(24, 8);

DECLARE curseur_ordres CURSOR LOCAL FAST_FORWARD FOR
    SELECT Id, Type, Quantity FROM dbo.Orders ORDER BY Id;

OPEN curseur_ordres;
FETCH NEXT FROM curseur_ordres INTO @Id, @Type, @Quantity;

WHILE @@FETCH_STATUS = 0
BEGIN
    PRINT CONCAT(N'Ordre ', @Id, N' : ', @Type, N' ', @Quantity);
    FETCH NEXT FROM curseur_ordres INTO @Id, @Type, @Quantity;
END

CLOSE curseur_ordres;
DEALLOCATE curseur_ordres;
GO

/*
 Danisa / Shopera - Phase 4 database preflight
 SQL Server. READ-ONLY: this script does not alter application data or schema.
 Run against a restored backup / staging database first.
*/
SET NOCOUNT ON;

SELECT DB_NAME() AS DatabaseName, SYSDATETIMEOFFSET() AS CheckedAt;

SELECT MigrationId, ProductVersion
FROM dbo.__EFMigrationsHistory
ORDER BY MigrationId;

DECLARE @RequiredTables TABLE (TableName sysname);
INSERT INTO @RequiredTables(TableName)
VALUES
(N'AspNetUsers'), (N'Products'), (N'ProductDetails'), (N'ProductImages'),
(N'Categories'), (N'Orders'), (N'OrderDetails'), (N'Invoices'),
(N'InvoiceDetails'), (N'Carts'), (N'CartItems');

SELECT r.TableName,
       CASE WHEN OBJECT_ID(QUOTENAME(N'dbo') + N'.' + QUOTENAME(r.TableName), N'U') IS NULL
            THEN N'MISSING' ELSE N'PRESENT' END AS TableStatus
FROM @RequiredTables r
ORDER BY r.TableName;

SELECT CONVERT(nvarchar(128), DATABASEPROPERTYEX(DB_NAME(), 'Collation')) AS DatabaseCollation;

SELECT N'Products.CategoryId' AS ModelColumn,
       CASE WHEN COL_LENGTH(N'dbo.Products', N'CategoryId') IS NULL THEN N'MISSING' ELSE N'PRESENT' END AS ColumnStatus
UNION ALL
SELECT N'Orders.Status',
       CASE WHEN COL_LENGTH(N'dbo.Orders', N'Status') IS NULL THEN N'MISSING' ELSE N'PRESENT' END;

IF OBJECT_ID(N'dbo.Products', N'U') IS NOT NULL
BEGIN
    SELECT N'Products.Title exceeds 200 characters' AS CheckName, COUNT_BIG(*) AS Violations
    FROM dbo.Products WHERE DATALENGTH(Title) > 400
    UNION ALL
    SELECT N'Products.Description exceeds 5000 characters', COUNT_BIG(*)
    FROM dbo.Products WHERE DATALENGTH(Description) > 10000
    UNION ALL
    SELECT N'Products has non-positive price', COUNT_BIG(*)
    FROM dbo.Products WHERE Price <= 0
    UNION ALL
    SELECT N'Products has negative stock', COUNT_BIG(*)
    FROM dbo.Products WHERE Stock < 0;
END;

IF OBJECT_ID(N'dbo.ProductDetails', N'U') IS NOT NULL
BEGIN
    SELECT N'ProductDetails.Key exceeds 100 characters' AS CheckName, COUNT_BIG(*) AS Violations
    FROM dbo.ProductDetails WHERE DATALENGTH([Key]) > 200
    UNION ALL
    SELECT N'ProductDetails.Value exceeds 1000 characters', COUNT_BIG(*)
    FROM dbo.ProductDetails WHERE DATALENGTH([Value]) > 2000;

    SELECT ProductId, LOWER(LTRIM(RTRIM([Key]))) AS NormalizedKey, COUNT_BIG(*) AS DuplicateCount
    FROM dbo.ProductDetails
    GROUP BY ProductId, LOWER(LTRIM(RTRIM([Key])))
    HAVING COUNT_BIG(*) > 1;
END;

IF OBJECT_ID(N'dbo.Carts', N'U') IS NOT NULL
BEGIN
    SELECT UserId, COUNT_BIG(*) AS DuplicateCount
    FROM dbo.Carts
    GROUP BY UserId
    HAVING COUNT_BIG(*) > 1;
END;

IF OBJECT_ID(N'dbo.Invoices', N'U') IS NOT NULL
BEGIN
    SELECT OrderId, COUNT_BIG(*) AS DuplicateCount
    FROM dbo.Invoices
    GROUP BY OrderId
    HAVING COUNT_BIG(*) > 1;
END;

IF OBJECT_ID(N'dbo.Categories', N'U') IS NOT NULL
    EXEC(N'SELECT N''Categories has null/blank or overlength name/slug'' AS CheckName, COUNT_BIG(*) AS Violations FROM dbo.Categories WHERE Name IS NULL OR Slug IS NULL OR LTRIM(RTRIM(Name)) = N'''' OR LTRIM(RTRIM(Slug)) = N'''' OR DATALENGTH(Name) > 300 OR DATALENGTH(Slug) > 360;
           SELECT LOWER(LTRIM(RTRIM(Slug))) AS NormalizedSlug, COUNT_BIG(*) AS DuplicateCount FROM dbo.Categories GROUP BY LOWER(LTRIM(RTRIM(Slug))) HAVING COUNT_BIG(*) > 1;');

IF OBJECT_ID(N'dbo.ProductImages', N'U') IS NOT NULL
    EXEC(N'SELECT N''ProductImages.ImageUrl exceeds 2048 characters'' AS CheckName, COUNT_BIG(*) AS Violations FROM dbo.ProductImages WHERE DATALENGTH(ImageUrl) > 4096;');


IF OBJECT_ID(N'dbo.CartItems', N'U') IS NOT NULL
    SELECT N'CartItems has non-positive quantity' AS CheckName, COUNT_BIG(*) AS Violations
    FROM dbo.CartItems WHERE Quantity <= 0;

IF OBJECT_ID(N'dbo.OrderDetails', N'U') IS NOT NULL
    SELECT N'OrderDetails has invalid count/price' AS CheckName, COUNT_BIG(*) AS Violations
    FROM dbo.OrderDetails WHERE [Count] <= 0 OR Price <= 0;

IF OBJECT_ID(N'dbo.InvoiceDetails', N'U') IS NOT NULL
    SELECT N'InvoiceDetails has invalid quantity/unit price/total' AS CheckName, COUNT_BIG(*) AS Violations
    FROM dbo.InvoiceDetails WHERE Quantity <= 0 OR UnitPrice <= 0 OR TotalPrice < 0;

IF COL_LENGTH(N'dbo.Orders', N'Status') IS NOT NULL
    EXEC(N'SELECT N''Orders has unknown status value'' AS CheckName, COUNT_BIG(*) AS Violations FROM dbo.Orders WHERE Status NOT BETWEEN 1 AND 6;');

IF OBJECT_ID(N'dbo.Invoices', N'U') IS NOT NULL
    SELECT N'Invoices has invalid amount/status' AS CheckName, COUNT_BIG(*) AS Violations
    FROM dbo.Invoices WHERE TotalAmount < 0 OR Status NOT BETWEEN 1 AND 3;

-- Existing foreign keys and their delete actions, for explicit review.
SELECT
    fk.name AS ForeignKeyName,
    OBJECT_NAME(fk.parent_object_id) AS ChildTable,
    OBJECT_NAME(fk.referenced_object_id) AS ParentTable,
    fk.delete_referential_action_desc AS DeleteAction
FROM sys.foreign_keys fk
WHERE fk.parent_object_id IN
(
    OBJECT_ID(N'dbo.Orders'), OBJECT_ID(N'dbo.Invoices'),
    OBJECT_ID(N'dbo.InvoiceDetails'), OBJECT_ID(N'dbo.Products'),
    OBJECT_ID(N'dbo.ProductDetails'), OBJECT_ID(N'dbo.Carts')
)
ORDER BY ChildTable, ForeignKeyName;

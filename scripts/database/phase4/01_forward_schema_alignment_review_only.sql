/*
 Danisa / Shopera - Phase 4 forward schema alignment draft
 SQL Server only. REVIEW-ONLY until approved against a restored database backup.
 This script is transactional and fails closed on data that would be truncated
 or on duplicate values that would violate the new unique constraints.
 It is NOT an EF migration and does NOT write __EFMigrationsHistory.
*/
SET XACT_ABORT ON;
SET NOCOUNT ON;

IF OBJECT_ID(N'dbo.Products', N'U') IS NULL
    THROW 51000, 'Required table dbo.Products is missing.', 1;
IF OBJECT_ID(N'dbo.ProductDetails', N'U') IS NULL
    THROW 51001, 'Required table dbo.ProductDetails is missing.', 1;
IF OBJECT_ID(N'dbo.Orders', N'U') IS NULL
    THROW 51002, 'Required table dbo.Orders is missing.', 1;
IF OBJECT_ID(N'dbo.Invoices', N'U') IS NULL
    THROW 51003, 'Required table dbo.Invoices is missing.', 1;
IF OBJECT_ID(N'dbo.Carts', N'U') IS NULL
    THROW 51004, 'Required table dbo.Carts is missing.', 1;
IF OBJECT_ID(N'dbo.CartItems', N'U') IS NULL
    THROW 51017, 'Required table dbo.CartItems is missing.', 1;
IF OBJECT_ID(N'dbo.OrderDetails', N'U') IS NULL
    THROW 51018, 'Required table dbo.OrderDetails is missing.', 1;
IF OBJECT_ID(N'dbo.InvoiceDetails', N'U') IS NULL
    THROW 51019, 'Required table dbo.InvoiceDetails is missing.', 1;
IF OBJECT_ID(N'dbo.AspNetUsers', N'U') IS NULL
    THROW 51020, 'Required table dbo.AspNetUsers is missing.', 1;

-- Refuse implicit truncation.
IF EXISTS (SELECT 1 FROM dbo.Products WHERE DATALENGTH(Title) > 400 OR DATALENGTH(Description) > 10000)
    THROW 51005, 'Products contains values exceeding the target column lengths. Clean data first.', 1;
IF EXISTS (SELECT 1 FROM dbo.ProductDetails WHERE DATALENGTH([Key]) > 200 OR DATALENGTH([Value]) > 2000)
    THROW 51006, 'ProductDetails contains values exceeding target column lengths. Clean data first.', 1;
IF OBJECT_ID(N'dbo.ProductImages', N'U') IS NOT NULL
    EXEC(N'IF EXISTS (SELECT 1 FROM dbo.ProductImages WHERE DATALENGTH(ImageUrl) > 4096)
              THROW 51023, ''ProductImages contains URLs exceeding 2048 characters.'', 1;');
IF CONVERT(nvarchar(128), DATABASEPROPERTYEX(DB_NAME(), 'Collation')) NOT LIKE N'%CI%'
    THROW 51010, 'Database collation is case-sensitive; ProductDetail key uniqueness needs a normalized persisted-key design before applying this script.', 1;
IF EXISTS (SELECT 1 FROM dbo.Products WHERE Price <= 0 OR Stock < 0)
    THROW 51011, 'Products has invalid price or stock values.', 1;
IF EXISTS (SELECT 1 FROM dbo.CartItems WHERE Quantity <= 0)
    THROW 51012, 'CartItems has non-positive quantities.', 1;
IF EXISTS (SELECT 1 FROM dbo.OrderDetails WHERE [Count] <= 0 OR Price <= 0)
    THROW 51013, 'OrderDetails has invalid count or price values.', 1;
IF EXISTS (SELECT 1 FROM dbo.InvoiceDetails WHERE Quantity <= 0 OR UnitPrice <= 0 OR TotalPrice < 0)
    THROW 51014, 'InvoiceDetails has invalid quantity or price values.', 1;
IF EXISTS (SELECT 1 FROM dbo.Invoices WHERE TotalAmount < 0 OR Status NOT BETWEEN 1 AND 3)
    THROW 51016, 'Invoices has invalid amount or status values.', 1;
IF EXISTS (SELECT 1 FROM dbo.Carts GROUP BY UserId HAVING COUNT_BIG(*) > 1)
    THROW 51007, 'Duplicate carts exist for one or more users. Resolve before adding the unique index.', 1;
IF EXISTS (SELECT 1 FROM dbo.Invoices GROUP BY OrderId HAVING COUNT_BIG(*) > 1)
    THROW 51008, 'Multiple invoices exist for an order. Resolve before adding the unique index.', 1;
IF EXISTS
(
    SELECT 1 FROM dbo.ProductDetails
    GROUP BY ProductId, LOWER(LTRIM(RTRIM([Key])))
    HAVING COUNT_BIG(*) > 1
)
    THROW 51009, 'Duplicate product-detail keys exist within a product. Resolve before adding the unique index.', 1;
BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID(N'dbo.Categories', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.Categories
        (
            Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Categories PRIMARY KEY,
            Name nvarchar(150) NOT NULL,
            Slug nvarchar(180) NOT NULL,
            CreateDate datetime2 NOT NULL
        );
    END;

    IF EXISTS
    (
        SELECT 1 FROM dbo.Categories
        GROUP BY LOWER(LTRIM(RTRIM(Slug)))
        HAVING COUNT_BIG(*) > 1
    )
        THROW 51021, 'Duplicate category slugs exist. Resolve before adding the unique index.', 1;
    IF EXISTS (SELECT 1 FROM dbo.Categories WHERE Name IS NULL OR Slug IS NULL OR LTRIM(RTRIM(Name)) = N'' OR LTRIM(RTRIM(Slug)) = N'' OR DATALENGTH(Name) > 300 OR DATALENGTH(Slug) > 360)
        THROW 51022, 'Categories contains null/blank or overlength names/slugs.', 1;
    ALTER TABLE dbo.Categories ALTER COLUMN Name nvarchar(150) NOT NULL;
    ALTER TABLE dbo.Categories ALTER COLUMN Slug nvarchar(180) NOT NULL;

    IF COL_LENGTH(N'dbo.Products', N'CategoryId') IS NULL
        ALTER TABLE dbo.Products ADD CategoryId int NULL;

    IF COL_LENGTH(N'dbo.Orders', N'Status') IS NULL
    BEGIN
        ALTER TABLE dbo.Orders
            ADD Status int NOT NULL
                CONSTRAINT DF_Orders_Status DEFAULT (1) WITH VALUES;
    END;

    IF COL_LENGTH(N'dbo.Invoices', N'Status') IS NOT NULL
       AND NOT EXISTS
       (
           SELECT 1 FROM sys.default_constraints dc
           JOIN sys.columns c ON c.object_id = dc.parent_object_id
                             AND c.column_id = dc.parent_column_id
           WHERE dc.parent_object_id = OBJECT_ID(N'dbo.Invoices')
             AND c.name = N'Status'
       )
    BEGIN
        ALTER TABLE dbo.Invoices
            ADD CONSTRAINT DF_Invoices_Status DEFAULT (1) FOR Status;
    END;

    IF OBJECT_ID(N'dbo.ProductImages', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.ProductImages
        (
            Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ProductImages PRIMARY KEY,
            ImageUrl nvarchar(2048) NOT NULL,
            ProductId int NOT NULL,
            CONSTRAINT FK_ProductImages_Products_ProductId
                FOREIGN KEY (ProductId) REFERENCES dbo.Products(Id) ON DELETE CASCADE
        );
    END;
    ALTER TABLE dbo.ProductImages ALTER COLUMN ImageUrl nvarchar(2048) NOT NULL;
    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.ProductImages') AND name = N'IX_ProductImages_ProductId')
        CREATE INDEX IX_ProductImages_ProductId ON dbo.ProductImages(ProductId);

    -- Align bounded string columns only after the length guards above.
    ALTER TABLE dbo.Products ALTER COLUMN Title nvarchar(200) NOT NULL;
    ALTER TABLE dbo.Products ALTER COLUMN Description nvarchar(5000) NOT NULL;
    ALTER TABLE dbo.ProductDetails ALTER COLUMN [Key] nvarchar(100) NOT NULL;
    ALTER TABLE dbo.ProductDetails ALTER COLUMN [Value] nvarchar(1000) NOT NULL;

    IF EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Categories') AND name = N'IX_Categories_Slug' AND is_unique = 0)
        DROP INDEX IX_Categories_Slug ON dbo.Categories;
    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Categories') AND name = N'IX_Categories_Slug' AND is_unique = 1)
        CREATE UNIQUE INDEX IX_Categories_Slug ON dbo.Categories(Slug);

    IF EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.ProductDetails') AND name = N'IX_ProductDetails_ProductId_Key' AND is_unique = 0)
        DROP INDEX IX_ProductDetails_ProductId_Key ON dbo.ProductDetails;
    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.ProductDetails') AND name = N'IX_ProductDetails_ProductId_Key' AND is_unique = 1)
        CREATE UNIQUE INDEX IX_ProductDetails_ProductId_Key ON dbo.ProductDetails(ProductId, [Key]);

    IF EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Carts') AND name = N'IX_Carts_UserId' AND is_unique = 0)
        DROP INDEX IX_Carts_UserId ON dbo.Carts;
    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Carts') AND name = N'IX_Carts_UserId' AND is_unique = 1)
        CREATE UNIQUE INDEX IX_Carts_UserId ON dbo.Carts(UserId);

    IF EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Invoices') AND name = N'IX_Invoices_OrderId' AND is_unique = 0)
        DROP INDEX IX_Invoices_OrderId ON dbo.Invoices;
    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Invoices') AND name = N'IX_Invoices_OrderId' AND is_unique = 1)
        CREATE UNIQUE INDEX IX_Invoices_OrderId ON dbo.Invoices(OrderId);

    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Products') AND name = N'IX_Products_CategoryId')
        CREATE INDEX IX_Products_CategoryId ON dbo.Products(CategoryId);

    IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Products_Categories_CategoryId')
        ALTER TABLE dbo.Products DROP CONSTRAINT FK_Products_Categories_CategoryId;
    ALTER TABLE dbo.Products WITH CHECK
        ADD CONSTRAINT FK_Products_Categories_CategoryId
        FOREIGN KEY (CategoryId) REFERENCES dbo.Categories(Id) ON DELETE NO ACTION;

    -- Align historical delete behavior with current model configuration.
    IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Orders_AspNetUsers_UserId')
        ALTER TABLE dbo.Orders DROP CONSTRAINT FK_Orders_AspNetUsers_UserId;
    ALTER TABLE dbo.Orders WITH CHECK
        ADD CONSTRAINT FK_Orders_AspNetUsers_UserId
        FOREIGN KEY (UserId) REFERENCES dbo.AspNetUsers(Id) ON DELETE NO ACTION;

    IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Invoices_Orders_OrderId')
        ALTER TABLE dbo.Invoices DROP CONSTRAINT FK_Invoices_Orders_OrderId;
    ALTER TABLE dbo.Invoices WITH CHECK
        ADD CONSTRAINT FK_Invoices_Orders_OrderId
        FOREIGN KEY (OrderId) REFERENCES dbo.Orders(Id) ON DELETE NO ACTION;

    IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_InvoiceDetails_Products_ProductId')
        ALTER TABLE dbo.InvoiceDetails DROP CONSTRAINT FK_InvoiceDetails_Products_ProductId;
    ALTER TABLE dbo.InvoiceDetails WITH CHECK
        ADD CONSTRAINT FK_InvoiceDetails_Products_ProductId
        FOREIGN KEY (ProductId) REFERENCES dbo.Products(Id) ON DELETE NO ACTION;

    IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Products_Price_Positive')
        ALTER TABLE dbo.Products WITH CHECK ADD CONSTRAINT CK_Products_Price_Positive CHECK (Price > 0);
    IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Products_Stock_NonNegative')
        ALTER TABLE dbo.Products WITH CHECK ADD CONSTRAINT CK_Products_Stock_NonNegative CHECK (Stock >= 0);
    IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_CartItems_Quantity_Positive')
        ALTER TABLE dbo.CartItems WITH CHECK ADD CONSTRAINT CK_CartItems_Quantity_Positive CHECK (Quantity > 0);
    IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_OrderDetails_Count_Positive')
        ALTER TABLE dbo.OrderDetails WITH CHECK ADD CONSTRAINT CK_OrderDetails_Count_Positive CHECK ([Count] > 0);
    IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_OrderDetails_Price_Positive')
        ALTER TABLE dbo.OrderDetails WITH CHECK ADD CONSTRAINT CK_OrderDetails_Price_Positive CHECK (Price > 0);
    IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Orders_TotalPrice_NonNegative')
        ALTER TABLE dbo.Orders WITH CHECK ADD CONSTRAINT CK_Orders_TotalPrice_NonNegative CHECK (TotalPrice >= 0);
    IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Orders_Status_Valid')
        ALTER TABLE dbo.Orders WITH CHECK ADD CONSTRAINT CK_Orders_Status_Valid CHECK (Status BETWEEN 1 AND 6);
    IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Invoices_TotalAmount_NonNegative')
        ALTER TABLE dbo.Invoices WITH CHECK ADD CONSTRAINT CK_Invoices_TotalAmount_NonNegative CHECK (TotalAmount >= 0);
    IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Invoices_Status_Valid')
        ALTER TABLE dbo.Invoices WITH CHECK ADD CONSTRAINT CK_Invoices_Status_Valid CHECK (Status BETWEEN 1 AND 3);
    IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_InvoiceDetails_Quantity_Positive')
        ALTER TABLE dbo.InvoiceDetails WITH CHECK ADD CONSTRAINT CK_InvoiceDetails_Quantity_Positive CHECK (Quantity > 0);
    IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_InvoiceDetails_UnitPrice_Positive')
        ALTER TABLE dbo.InvoiceDetails WITH CHECK ADD CONSTRAINT CK_InvoiceDetails_UnitPrice_Positive CHECK (UnitPrice > 0);
    IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_InvoiceDetails_TotalPrice_NonNegative')
        ALTER TABLE dbo.InvoiceDetails WITH CHECK ADD CONSTRAINT CK_InvoiceDetails_TotalPrice_NonNegative CHECK (TotalPrice >= 0);

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;


/*
    NexTech Store - SQL Server Database
    Target: SQL Server
    Demo data included.

    Important:
    - Passwords are NOT stored as plain text.
    - The application/backend will create real password hashes.
    - Demo users below use placeholder hashes that are intended to be
      replaced by the ASP.NET Core authentication seed.
*/

IF DB_ID(N'NexTechStoreDB') IS NULL
BEGIN
    CREATE DATABASE NexTechStoreDB;
END
GO

USE NexTechStoreDB;
GO

/* =========================================================
   1. Roles
   ========================================================= */
IF OBJECT_ID(N'dbo.Roles', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Roles
    (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        Name NVARCHAR(50) NOT NULL UNIQUE
    );
END
GO

/* =========================================================
   2. Users
   ========================================================= */
IF OBJECT_ID(N'dbo.Users', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Users
    (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        FullName NVARCHAR(150) NOT NULL,
        Email NVARCHAR(255) NOT NULL UNIQUE,
        Phone NVARCHAR(30) NOT NULL,
        PasswordHash NVARCHAR(500) NULL,
        GoogleId NVARCHAR(255) NULL,
        RoleId INT NOT NULL,
        IsActive BIT NOT NULL CONSTRAINT DF_Users_IsActive DEFAULT 1,
        CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_Users_CreatedAt DEFAULT SYSUTCDATETIME(),

        CONSTRAINT FK_Users_Roles
            FOREIGN KEY (RoleId) REFERENCES dbo.Roles(Id)
    );

    CREATE INDEX IX_Users_RoleId ON dbo.Users(RoleId);
    CREATE UNIQUE INDEX IX_Users_GoogleId ON dbo.Users(GoogleId)
        WHERE GoogleId IS NOT NULL;
END
GO

/* =========================================================
   3. Refresh Tokens
   ========================================================= */
IF OBJECT_ID(N'dbo.RefreshTokens', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.RefreshTokens
    (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        UserId INT NOT NULL,
        Token NVARCHAR(500) NOT NULL UNIQUE,
        ExpiresAt DATETIME2 NOT NULL,
        CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_RefreshTokens_CreatedAt DEFAULT SYSUTCDATETIME(),
        RevokedAt DATETIME2 NULL,

        CONSTRAINT FK_RefreshTokens_Users
            FOREIGN KEY (UserId) REFERENCES dbo.Users(Id)
    );

    CREATE INDEX IX_RefreshTokens_UserId ON dbo.RefreshTokens(UserId);
END
GO

/* =========================================================
   4. Categories
   ========================================================= */
IF OBJECT_ID(N'dbo.Categories', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Categories
    (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        Name NVARCHAR(100) NOT NULL UNIQUE,
        IsActive BIT NOT NULL CONSTRAINT DF_Categories_IsActive DEFAULT 1,
        CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_Categories_CreatedAt DEFAULT SYSUTCDATETIME()
    );
END
GO

/* =========================================================
   5. Products
   ========================================================= */
IF OBJECT_ID(N'dbo.Products', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Products
    (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        Name NVARCHAR(200) NOT NULL,
        Description NVARCHAR(MAX) NULL,
        Price DECIMAL(18,2) NOT NULL,
        OldPrice DECIMAL(18,2) NULL,
        Stock INT NOT NULL CONSTRAINT DF_Products_Stock DEFAULT 0,
        CategoryId INT NOT NULL,
        IsActive BIT NOT NULL CONSTRAINT DF_Products_IsActive DEFAULT 1,
        CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_Products_CreatedAt DEFAULT SYSUTCDATETIME(),

        CONSTRAINT CK_Products_Price CHECK (Price >= 0),
        CONSTRAINT CK_Products_OldPrice CHECK (OldPrice IS NULL OR OldPrice >= 0),
        CONSTRAINT CK_Products_Stock CHECK (Stock >= 0),

        CONSTRAINT FK_Products_Categories
            FOREIGN KEY (CategoryId) REFERENCES dbo.Categories(Id)
    );

    CREATE INDEX IX_Products_CategoryId ON dbo.Products(CategoryId);
    CREATE INDEX IX_Products_Name ON dbo.Products(Name);
END
GO

/* =========================================================
   6. Product Images
   ========================================================= */
IF OBJECT_ID(N'dbo.ProductImages', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ProductImages
    (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        ProductId INT NOT NULL,
        ImageUrl NVARCHAR(1000) NOT NULL,
        IsMain BIT NOT NULL CONSTRAINT DF_ProductImages_IsMain DEFAULT 0,
        DisplayOrder INT NOT NULL CONSTRAINT DF_ProductImages_DisplayOrder DEFAULT 0,

        CONSTRAINT FK_ProductImages_Products
            FOREIGN KEY (ProductId) REFERENCES dbo.Products(Id)
            ON DELETE CASCADE
    );

    CREATE INDEX IX_ProductImages_ProductId ON dbo.ProductImages(ProductId);
END
GO

/* =========================================================
   7. Customer Addresses
   ========================================================= */
IF OBJECT_ID(N'dbo.Addresses', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Addresses
    (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        UserId INT NOT NULL,
        FullName NVARCHAR(150) NOT NULL,
        PhoneNumber NVARCHAR(30) NOT NULL,
        CountryCode NVARCHAR(2) NOT NULL CONSTRAINT DF_Addresses_CountryCode DEFAULT N'SA',
        City NVARCHAR(100) NOT NULL,
        StateProvinceRegion NVARCHAR(150) NOT NULL,
        [Address] NVARCHAR(500) NOT NULL,
        PostalCode NVARCHAR(60) NOT NULL,
        IsDefault BIT NOT NULL CONSTRAINT DF_Addresses_IsDefault DEFAULT 0,

        CONSTRAINT FK_Addresses_Users
            FOREIGN KEY (UserId) REFERENCES dbo.Users(Id)
            ON DELETE CASCADE
    );

    CREATE INDEX IX_Addresses_UserId ON dbo.Addresses(UserId);
END
GO

/* =========================================================
   7.1 Address schema upgrade for existing databases
   ========================================================= */
IF OBJECT_ID(N'dbo.Addresses', N'U') IS NOT NULL
BEGIN
    IF COL_LENGTH(N'dbo.Addresses', N'FullName') IS NULL
        ALTER TABLE dbo.Addresses ADD FullName NVARCHAR(150) NULL;

    IF COL_LENGTH(N'dbo.Addresses', N'PhoneNumber') IS NULL
        ALTER TABLE dbo.Addresses ADD PhoneNumber NVARCHAR(30) NULL;

    IF COL_LENGTH(N'dbo.Addresses', N'CountryCode') IS NULL
        ALTER TABLE dbo.Addresses ADD CountryCode NVARCHAR(2) NULL;

    IF COL_LENGTH(N'dbo.Addresses', N'StateProvinceRegion') IS NULL
        ALTER TABLE dbo.Addresses ADD StateProvinceRegion NVARCHAR(150) NULL;

    IF COL_LENGTH(N'dbo.Addresses', N'Address') IS NULL
        ALTER TABLE dbo.Addresses ADD [Address] NVARCHAR(500) NULL;

    IF COL_LENGTH(N'dbo.Addresses', N'PostalCode') IS NULL
        ALTER TABLE dbo.Addresses ADD PostalCode NVARCHAR(60) NULL;

    IF COL_LENGTH(N'dbo.Addresses', N'Title') IS NOT NULL
    BEGIN
        UPDATE a
        SET
            FullName = COALESCE(NULLIF(a.FullName, N''), u.FullName),
            PhoneNumber = COALESCE(NULLIF(a.PhoneNumber, N''), u.Phone),
            CountryCode = COALESCE(NULLIF(a.CountryCode, N''), N'SA'),
            StateProvinceRegion = COALESCE(NULLIF(a.StateProvinceRegion, N''), ISNULL(a.District, N'')),
            [Address] = COALESCE(NULLIF(a.[Address], N''),
                LTRIM(RTRIM(COALESCE(a.Street, N'') + CASE
                    WHEN NULLIF(a.BuildingNumber, N'') IS NULL THEN N''
                    ELSE N' ' + a.BuildingNumber
                END))),
            PostalCode = COALESCE(NULLIF(a.PostalCode, N''), N'')
        FROM dbo.Addresses a
        INNER JOIN dbo.Users u ON u.Id = a.UserId;
    END
    ELSE
    BEGIN
        UPDATE a
        SET
            FullName = COALESCE(NULLIF(a.FullName, N''), u.FullName),
            PhoneNumber = COALESCE(NULLIF(a.PhoneNumber, N''), u.Phone),
            CountryCode = COALESCE(NULLIF(a.CountryCode, N''), N'SA'),
            StateProvinceRegion = COALESCE(NULLIF(a.StateProvinceRegion, N''), N''),
            PostalCode = COALESCE(NULLIF(a.PostalCode, N''), N'')
        FROM dbo.Addresses a
        INNER JOIN dbo.Users u ON u.Id = a.UserId;
    END

    UPDATE dbo.Addresses
    SET
        FullName = COALESCE(FullName, N''),
        PhoneNumber = COALESCE(PhoneNumber, N''),
        CountryCode = COALESCE(NULLIF(CountryCode, N''), N'SA'),
        StateProvinceRegion = COALESCE(StateProvinceRegion, N''),
        [Address] = COALESCE([Address], N''),
        PostalCode = COALESCE(PostalCode, N'');

    ALTER TABLE dbo.Addresses ALTER COLUMN FullName NVARCHAR(150) NOT NULL;
    ALTER TABLE dbo.Addresses ALTER COLUMN PhoneNumber NVARCHAR(30) NOT NULL;
    ALTER TABLE dbo.Addresses ALTER COLUMN CountryCode NVARCHAR(2) NOT NULL;
    ALTER TABLE dbo.Addresses ALTER COLUMN StateProvinceRegion NVARCHAR(150) NOT NULL;
    ALTER TABLE dbo.Addresses ALTER COLUMN [Address] NVARCHAR(500) NOT NULL;
    ALTER TABLE dbo.Addresses ALTER COLUMN PostalCode NVARCHAR(60) NOT NULL;

    IF COL_LENGTH(N'dbo.Addresses', N'Title') IS NOT NULL
        ALTER TABLE dbo.Addresses DROP COLUMN Title;

    IF COL_LENGTH(N'dbo.Addresses', N'District') IS NOT NULL
        ALTER TABLE dbo.Addresses DROP COLUMN District;

    IF COL_LENGTH(N'dbo.Addresses', N'Street') IS NOT NULL
        ALTER TABLE dbo.Addresses DROP COLUMN Street;

    IF COL_LENGTH(N'dbo.Addresses', N'BuildingNumber') IS NOT NULL
        ALTER TABLE dbo.Addresses DROP COLUMN BuildingNumber;

    IF COL_LENGTH(N'dbo.Addresses', N'AdditionalInfo') IS NOT NULL
        ALTER TABLE dbo.Addresses DROP COLUMN AdditionalInfo;
END
GO

/* =========================================================
   8. Orders
   ========================================================= */
IF OBJECT_ID(N'dbo.Orders', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Orders
    (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        UserId INT NOT NULL,

        CustomerName NVARCHAR(150) NOT NULL,
        Phone NVARCHAR(30) NOT NULL,
        CountryCode NVARCHAR(2) NOT NULL CONSTRAINT DF_Orders_CountryCode DEFAULT N'SA',
        City NVARCHAR(100) NOT NULL,
        StateProvinceRegion NVARCHAR(150) NOT NULL CONSTRAINT DF_Orders_StateProvinceRegion DEFAULT N'',
        Address NVARCHAR(500) NOT NULL,
        PostalCode NVARCHAR(60) NOT NULL CONSTRAINT DF_Orders_PostalCode DEFAULT N'', 

        SubTotal DECIMAL(18,2) NOT NULL,
        ShippingCost DECIMAL(18,2) NOT NULL,
        Total DECIMAL(18,2) NOT NULL,

        CurrencyCode NVARCHAR(3) NOT NULL CONSTRAINT DF_Orders_CurrencyCode DEFAULT N'SAR',
        ExchangeRate DECIMAL(18,8) NOT NULL CONSTRAINT DF_Orders_ExchangeRate DEFAULT 1,
        ConvertedSubTotal DECIMAL(18,2) NOT NULL CONSTRAINT DF_Orders_ConvertedSubTotal DEFAULT 0,
        ConvertedShippingCost DECIMAL(18,2) NOT NULL CONSTRAINT DF_Orders_ConvertedShippingCost DEFAULT 0,
        ConvertedTotal DECIMAL(18,2) NOT NULL CONSTRAINT DF_Orders_ConvertedTotal DEFAULT 0,
        PayPalOrderId NVARCHAR(100) NULL,

        PaymentMethod NVARCHAR(50) NOT NULL,
        PaymentStatus NVARCHAR(50) NOT NULL,
        OrderStatus NVARCHAR(50) NOT NULL,

        CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_Orders_CreatedAt DEFAULT SYSUTCDATETIME(),

        CONSTRAINT FK_Orders_Users
            FOREIGN KEY (UserId) REFERENCES dbo.Users(Id),

        CONSTRAINT CK_Orders_SubTotal CHECK (SubTotal >= 0),
        CONSTRAINT CK_Orders_ShippingCost CHECK (ShippingCost >= 0),
        CONSTRAINT CK_Orders_Total CHECK (Total >= 0),
        CONSTRAINT CK_Orders_ExchangeRate CHECK (ExchangeRate > 0),
        CONSTRAINT CK_Orders_ConvertedSubTotal CHECK (ConvertedSubTotal >= 0),
        CONSTRAINT CK_Orders_ConvertedShippingCost CHECK (ConvertedShippingCost >= 0),
        CONSTRAINT CK_Orders_ConvertedTotal CHECK (ConvertedTotal >= 0)
    );

    CREATE INDEX IX_Orders_UserId ON dbo.Orders(UserId);
    CREATE INDEX IX_Orders_CreatedAt ON dbo.Orders(CreatedAt);
    CREATE UNIQUE INDEX IX_Orders_PayPalOrderId ON dbo.Orders(PayPalOrderId)
        WHERE PayPalOrderId IS NOT NULL;
END
GO

/* =========================================================
   8.1 Order address schema upgrade
   ========================================================= */
IF OBJECT_ID(N'dbo.Orders', N'U') IS NOT NULL
BEGIN
    IF COL_LENGTH(N'dbo.Orders', N'CountryCode') IS NULL
        ALTER TABLE dbo.Orders ADD CountryCode NVARCHAR(2) NOT NULL CONSTRAINT DF_Orders_CountryCode DEFAULT N'SA';

    IF COL_LENGTH(N'dbo.Orders', N'StateProvinceRegion') IS NULL
        ALTER TABLE dbo.Orders ADD StateProvinceRegion NVARCHAR(150) NOT NULL CONSTRAINT DF_Orders_StateProvinceRegion DEFAULT N'';

    IF COL_LENGTH(N'dbo.Orders', N'PostalCode') IS NULL
        ALTER TABLE dbo.Orders ADD PostalCode NVARCHAR(60) NOT NULL CONSTRAINT DF_Orders_PostalCode DEFAULT N'';
END
GO

/* =========================================================
   9. Order Items
   ProductName and Price are snapshots at purchase time.
   ========================================================= */
IF OBJECT_ID(N'dbo.OrderItems', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.OrderItems
    (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        OrderId INT NOT NULL,
        ProductId INT NOT NULL,
        ProductName NVARCHAR(200) NOT NULL,
        Price DECIMAL(18,2) NOT NULL,
        Quantity INT NOT NULL,

        CONSTRAINT FK_OrderItems_Orders
            FOREIGN KEY (OrderId) REFERENCES dbo.Orders(Id)
            ON DELETE CASCADE,

        CONSTRAINT FK_OrderItems_Products
            FOREIGN KEY (ProductId) REFERENCES dbo.Products(Id),

        CONSTRAINT CK_OrderItems_Price CHECK (Price >= 0),
        CONSTRAINT CK_OrderItems_Quantity CHECK (Quantity > 0)
    );

    CREATE INDEX IX_OrderItems_OrderId ON dbo.OrderItems(OrderId);
    CREATE INDEX IX_OrderItems_ProductId ON dbo.OrderItems(ProductId);
END
GO

/* =========================================================
   10. Reviews
   ========================================================= */
IF OBJECT_ID(N'dbo.Reviews', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Reviews
    (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        ProductId INT NOT NULL,
        UserId INT NOT NULL,
        Rating INT NOT NULL,
        Comment NVARCHAR(1000) NULL,
        IsApproved BIT NOT NULL CONSTRAINT DF_Reviews_IsApproved DEFAULT 1,
        CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_Reviews_CreatedAt DEFAULT SYSUTCDATETIME(),

        CONSTRAINT FK_Reviews_Products
            FOREIGN KEY (ProductId) REFERENCES dbo.Products(Id)
            ON DELETE CASCADE,

        CONSTRAINT FK_Reviews_Users
            FOREIGN KEY (UserId) REFERENCES dbo.Users(Id),

        CONSTRAINT CK_Reviews_Rating CHECK (Rating BETWEEN 1 AND 5),

        CONSTRAINT UQ_Reviews_Product_User UNIQUE (ProductId, UserId)
    );

    CREATE INDEX IX_Reviews_ProductId ON dbo.Reviews(ProductId);
END
GO

/* =========================================================
   11. Store Settings
   ========================================================= */
IF OBJECT_ID(N'dbo.StoreSettings', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.StoreSettings
    (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        ShippingCost DECIMAL(18,2) NOT NULL,
        FreeShippingMinimum DECIMAL(18,2) NULL,

        CONSTRAINT CK_StoreSettings_Shipping CHECK (ShippingCost >= 0),
        CONSTRAINT CK_StoreSettings_FreeShipping CHECK
            (FreeShippingMinimum IS NULL OR FreeShippingMinimum >= 0)
    );
END
GO

/* =========================================================
   12. PayPal Payment Sessions
   ========================================================= */
IF OBJECT_ID(N'dbo.PaymentSessions', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PaymentSessions
    (
        Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
        UserId INT NOT NULL,
        PayPalOrderId NVARCHAR(100) NULL,
        PayPalAuthorizationId NVARCHAR(100) NULL,
        ItemsJson NVARCHAR(MAX) NOT NULL,
        CustomerName NVARCHAR(150) NOT NULL,
        Phone NVARCHAR(30) NOT NULL,
        CountryCode NVARCHAR(2) NOT NULL CONSTRAINT DF_PaymentSessions_CountryCode DEFAULT N'SA',
        City NVARCHAR(100) NOT NULL,
        StateProvinceRegion NVARCHAR(150) NOT NULL CONSTRAINT DF_PaymentSessions_StateProvinceRegion DEFAULT N'',
        Address NVARCHAR(500) NOT NULL,
        PostalCode NVARCHAR(60) NOT NULL CONSTRAINT DF_PaymentSessions_PostalCode DEFAULT N'', 

        BaseSubTotalSar DECIMAL(18,2) NOT NULL,
        BaseShippingCostSar DECIMAL(18,2) NOT NULL,
        BaseTotalSar DECIMAL(18,2) NOT NULL,

        DisplayCurrencyCode NVARCHAR(3) NOT NULL,
        DisplayExchangeRate DECIMAL(18,8) NOT NULL,
        DisplayTotal DECIMAL(18,2) NOT NULL,

        PaymentCurrencyCode NVARCHAR(3) NOT NULL,
        PaymentExchangeRate DECIMAL(18,8) NOT NULL,
        PaymentAmount DECIMAL(18,2) NOT NULL,

        Status NVARCHAR(30) NOT NULL,
        ExpiresAt DATETIME2 NOT NULL,
        CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_PaymentSessions_CreatedAt DEFAULT SYSUTCDATETIME(),
        CapturedAt DATETIME2 NULL,

        CONSTRAINT FK_PaymentSessions_Users
            FOREIGN KEY (UserId) REFERENCES dbo.Users(Id) ON DELETE CASCADE,
        CONSTRAINT CK_PaymentSessions_Amounts CHECK
            (BaseSubTotalSar >= 0 AND BaseShippingCostSar >= 0 AND BaseTotalSar >= 0 AND
             DisplayTotal >= 0 AND PaymentAmount >= 0),
        CONSTRAINT CK_PaymentSessions_Rates CHECK
            (DisplayExchangeRate > 0 AND PaymentExchangeRate > 0)
    );

    CREATE UNIQUE INDEX IX_PaymentSessions_PayPalOrderId
        ON dbo.PaymentSessions(PayPalOrderId)
        WHERE PayPalOrderId IS NOT NULL;

    CREATE INDEX IX_PaymentSessions_UserId_Status
        ON dbo.PaymentSessions(UserId, Status);
END
GO

IF OBJECT_ID(N'dbo.PaymentSessions', N'U') IS NOT NULL
   AND COL_LENGTH(N'dbo.PaymentSessions', N'PayPalAuthorizationId') IS NULL
BEGIN
    ALTER TABLE dbo.PaymentSessions ADD PayPalAuthorizationId NVARCHAR(100) NULL;
END
GO

/* =========================================================
   12.1 Payment session address schema upgrade
   ========================================================= */
IF OBJECT_ID(N'dbo.PaymentSessions', N'U') IS NOT NULL
BEGIN
    IF COL_LENGTH(N'dbo.PaymentSessions', N'CountryCode') IS NULL
        ALTER TABLE dbo.PaymentSessions ADD CountryCode NVARCHAR(2) NOT NULL CONSTRAINT DF_PaymentSessions_CountryCode DEFAULT N'SA';

    IF COL_LENGTH(N'dbo.PaymentSessions', N'StateProvinceRegion') IS NULL
        ALTER TABLE dbo.PaymentSessions ADD StateProvinceRegion NVARCHAR(150) NOT NULL CONSTRAINT DF_PaymentSessions_StateProvinceRegion DEFAULT N'';

    IF COL_LENGTH(N'dbo.PaymentSessions', N'PostalCode') IS NULL
        ALTER TABLE dbo.PaymentSessions ADD PostalCode NVARCHAR(60) NOT NULL CONSTRAINT DF_PaymentSessions_PostalCode DEFAULT N'';
END
GO

/* =========================================================
   13. Schema upgrades for existing NexTechStoreDB databases
   ========================================================= */
IF COL_LENGTH(N'dbo.Users', N'GoogleId') IS NULL
BEGIN
    ALTER TABLE dbo.Users ADD GoogleId NVARCHAR(255) NULL;
END
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE name = N'IX_Users_GoogleId'
      AND object_id = OBJECT_ID(N'dbo.Users')
)
BEGIN
    CREATE UNIQUE INDEX IX_Users_GoogleId ON dbo.Users(GoogleId)
        WHERE GoogleId IS NOT NULL;
END
GO

IF COL_LENGTH(N'dbo.Users', N'PasswordHash') IS NOT NULL
BEGIN
    ALTER TABLE dbo.Users ALTER COLUMN PasswordHash NVARCHAR(500) NULL;
END
GO

IF COL_LENGTH(N'dbo.Orders', N'VatAmount') IS NOT NULL
BEGIN
    IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Orders_VatAmount' AND parent_object_id = OBJECT_ID(N'dbo.Orders'))
        ALTER TABLE dbo.Orders DROP CONSTRAINT CK_Orders_VatAmount;

    ALTER TABLE dbo.Orders DROP COLUMN VatPercentage, VatAmount;
END
GO

IF COL_LENGTH(N'dbo.Orders', N'CurrencyCode') IS NULL
    ALTER TABLE dbo.Orders ADD CurrencyCode NVARCHAR(3) NOT NULL CONSTRAINT DF_Orders_CurrencyCode_Upgrade DEFAULT N'SAR';
GO

IF COL_LENGTH(N'dbo.Orders', N'ExchangeRate') IS NULL
    ALTER TABLE dbo.Orders ADD ExchangeRate DECIMAL(18,8) NOT NULL CONSTRAINT DF_Orders_ExchangeRate_Upgrade DEFAULT 1;
GO

IF COL_LENGTH(N'dbo.Orders', N'ConvertedSubTotal') IS NULL
    ALTER TABLE dbo.Orders ADD ConvertedSubTotal DECIMAL(18,2) NOT NULL CONSTRAINT DF_Orders_ConvertedSubTotal_Upgrade DEFAULT 0;
GO

IF COL_LENGTH(N'dbo.Orders', N'ConvertedShippingCost') IS NULL
    ALTER TABLE dbo.Orders ADD ConvertedShippingCost DECIMAL(18,2) NOT NULL CONSTRAINT DF_Orders_ConvertedShippingCost_Upgrade DEFAULT 0;
GO

IF COL_LENGTH(N'dbo.Orders', N'ConvertedTotal') IS NULL
    ALTER TABLE dbo.Orders ADD ConvertedTotal DECIMAL(18,2) NOT NULL CONSTRAINT DF_Orders_ConvertedTotal_Upgrade DEFAULT 0;
GO

IF COL_LENGTH(N'dbo.Orders', N'PayPalOrderId') IS NULL
    ALTER TABLE dbo.Orders ADD PayPalOrderId NVARCHAR(100) NULL;
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE name = N'IX_Orders_PayPalOrderId'
      AND object_id = OBJECT_ID(N'dbo.Orders')
)
BEGIN
    CREATE UNIQUE INDEX IX_Orders_PayPalOrderId ON dbo.Orders(PayPalOrderId)
        WHERE PayPalOrderId IS NOT NULL;
END
GO

UPDATE dbo.Orders
SET ConvertedSubTotal = SubTotal,
    ConvertedShippingCost = ShippingCost,
    ConvertedTotal = Total
WHERE ConvertedTotal = 0 AND Total > 0;
GO

IF COL_LENGTH(N'dbo.StoreSettings', N'VatPercentage') IS NOT NULL
BEGIN
    IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_StoreSettings_Vat' AND parent_object_id = OBJECT_ID(N'dbo.StoreSettings'))
        ALTER TABLE dbo.StoreSettings DROP CONSTRAINT CK_StoreSettings_Vat;

    ALTER TABLE dbo.StoreSettings DROP COLUMN VatPercentage;
END
GO

IF OBJECT_ID(N'dbo.PaymentSessions', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PaymentSessions
    (
        Id UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
        UserId INT NOT NULL,
        PayPalOrderId NVARCHAR(100) NULL,
        PayPalAuthorizationId NVARCHAR(100) NULL,
        ItemsJson NVARCHAR(MAX) NOT NULL,
        CustomerName NVARCHAR(150) NOT NULL,
        Phone NVARCHAR(30) NOT NULL,
        CountryCode NVARCHAR(2) NOT NULL CONSTRAINT DF_Orders_CountryCode DEFAULT N'SA',
        City NVARCHAR(100) NOT NULL,
        StateProvinceRegion NVARCHAR(150) NOT NULL CONSTRAINT DF_Orders_StateProvinceRegion DEFAULT N'',
        Address NVARCHAR(500) NOT NULL,
        PostalCode NVARCHAR(60) NOT NULL CONSTRAINT DF_Orders_PostalCode DEFAULT N'', 
        BaseSubTotalSar DECIMAL(18,2) NOT NULL,
        BaseShippingCostSar DECIMAL(18,2) NOT NULL,
        BaseTotalSar DECIMAL(18,2) NOT NULL,
        DisplayCurrencyCode NVARCHAR(3) NOT NULL,
        DisplayExchangeRate DECIMAL(18,8) NOT NULL,
        DisplayTotal DECIMAL(18,2) NOT NULL,
        PaymentCurrencyCode NVARCHAR(3) NOT NULL,
        PaymentExchangeRate DECIMAL(18,8) NOT NULL,
        PaymentAmount DECIMAL(18,2) NOT NULL,
        Status NVARCHAR(30) NOT NULL,
        ExpiresAt DATETIME2 NOT NULL,
        CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_PaymentSessions_CreatedAt_Upgrade DEFAULT SYSUTCDATETIME(),
        CapturedAt DATETIME2 NULL,
        CONSTRAINT FK_PaymentSessions_Users_Upgrade FOREIGN KEY (UserId) REFERENCES dbo.Users(Id) ON DELETE CASCADE
    );

    CREATE UNIQUE INDEX IX_PaymentSessions_PayPalOrderId
        ON dbo.PaymentSessions(PayPalOrderId)
        WHERE PayPalOrderId IS NOT NULL;

    CREATE INDEX IX_PaymentSessions_UserId_Status
        ON dbo.PaymentSessions(UserId, Status);
END
GO

/* =========================================================
   12. Home Hero Banner
   ========================================================= */
IF OBJECT_ID(N'dbo.HomeBanners', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.HomeBanners
    (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        IsActive BIT NOT NULL CONSTRAINT DF_HomeBanners_IsActive DEFAULT 1,
        Badge NVARCHAR(100) NULL,
        Title NVARCHAR(250) NOT NULL,
        Description NVARCHAR(1000) NULL,
        ButtonText NVARCHAR(100) NULL,
        ButtonLink NVARCHAR(500) NULL,

        BackgroundType NVARCHAR(30) NOT NULL,
        BackgroundColor NVARCHAR(50) NULL,
        GradientColor1 NVARCHAR(50) NULL,
        GradientColor2 NVARCHAR(50) NULL,
        BackgroundImageUrl NVARCHAR(1000) NULL,

        TitleColor NVARCHAR(50) NULL,
        TextColor NVARCHAR(50) NULL,
        ButtonColor NVARCHAR(50) NULL,

        CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_HomeBanners_CreatedAt DEFAULT SYSUTCDATETIME()
    );
END
GO

/* =========================================================
   13. Featured Product Banner
   ========================================================= */
IF OBJECT_ID(N'dbo.FeaturedBanners', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.FeaturedBanners
    (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        IsActive BIT NOT NULL CONSTRAINT DF_FeaturedBanners_IsActive DEFAULT 1,

        Badge NVARCHAR(100) NULL,
        Title NVARCHAR(250) NOT NULL,
        Description NVARCHAR(1000) NULL,

        ProductId INT NULL,

        BackgroundColor NVARCHAR(50) NULL,
        BorderColor NVARCHAR(50) NULL,
        TitleColor NVARCHAR(50) NULL,
        TextColor NVARCHAR(50) NULL,
        ButtonColor NVARCHAR(50) NULL,
        ButtonTextColor NVARCHAR(50) NULL,

        ImageUrl NVARCHAR(1000) NULL,

        CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_FeaturedBanners_CreatedAt DEFAULT SYSUTCDATETIME(),

        CONSTRAINT FK_FeaturedBanners_Products
            FOREIGN KEY (ProductId) REFERENCES dbo.Products(Id)
    );
END
GO

/* =========================================================
   14. Seed Roles
   ========================================================= */
IF NOT EXISTS (SELECT 1 FROM dbo.Roles WHERE Name = N'Admin')
    INSERT INTO dbo.Roles (Name) VALUES (N'Admin');

IF NOT EXISTS (SELECT 1 FROM dbo.Roles WHERE Name = N'Customer')
    INSERT INTO dbo.Roles (Name) VALUES (N'Customer');
GO

/* =========================================================
   15. Demo Users
   PasswordHash values are placeholders.
   The .NET 8 backend should replace/create these using its
   password hashing implementation.
   ========================================================= */
DECLARE @AdminRoleId INT = (SELECT Id FROM dbo.Roles WHERE Name = N'Admin');
DECLARE @CustomerRoleId INT = (SELECT Id FROM dbo.Roles WHERE Name = N'Customer');

IF NOT EXISTS (SELECT 1 FROM dbo.Users WHERE Email = N'admin@nextech.sa')
BEGIN
    INSERT INTO dbo.Users
        (FullName, Email, Phone, PasswordHash, RoleId, IsActive)
    VALUES
        (N'مدير المتجر', N'admin@nextech.sa', N'0500000000',
         N'REPLACE_WITH_ASPNET_CORE_PASSWORD_HASH',
         @AdminRoleId, 1);
END

IF NOT EXISTS (SELECT 1 FROM dbo.Users WHERE Email = N'customer@nextech.sa')
BEGIN
    INSERT INTO dbo.Users
        (FullName, Email, Phone, PasswordHash, RoleId, IsActive)
    VALUES
        (N'عميل تجريبي', N'customer@nextech.sa', N'0500000001',
         N'REPLACE_WITH_ASPNET_CORE_PASSWORD_HASH',
         @CustomerRoleId, 1);
END
GO

/* =========================================================
   16. Seed Categories
   ========================================================= */
IF NOT EXISTS (SELECT 1 FROM dbo.Categories WHERE Name = N'الجوالات')
    INSERT INTO dbo.Categories (Name) VALUES (N'الجوالات');

IF NOT EXISTS (SELECT 1 FROM dbo.Categories WHERE Name = N'اللابتوبات')
    INSERT INTO dbo.Categories (Name) VALUES (N'اللابتوبات');

IF NOT EXISTS (SELECT 1 FROM dbo.Categories WHERE Name = N'السماعات')
    INSERT INTO dbo.Categories (Name) VALUES (N'السماعات');

IF NOT EXISTS (SELECT 1 FROM dbo.Categories WHERE Name = N'الإكسسوارات')
    INSERT INTO dbo.Categories (Name) VALUES (N'الإكسسوارات');
GO

/* =========================================================
   17. Seed Products
   ========================================================= */
DECLARE @Phones INT = (SELECT Id FROM dbo.Categories WHERE Name = N'الجوالات');
DECLARE @Laptops INT = (SELECT Id FROM dbo.Categories WHERE Name = N'اللابتوبات');
DECLARE @Headsets INT = (SELECT Id FROM dbo.Categories WHERE Name = N'السماعات');
DECLARE @Accessories INT = (SELECT Id FROM dbo.Categories WHERE Name = N'الإكسسوارات');

IF NOT EXISTS (SELECT 1 FROM dbo.Products WHERE Name = N'iPhone 15 Pro')
BEGIN
    INSERT INTO dbo.Products
        (Name, Description, Price, OldPrice, Stock, CategoryId)
    VALUES
        (N'iPhone 15 Pro',
         N'هاتف ذكي بمعالج قوي وكاميرا احترافية.',
         3999.00, 4499.00, 15, @Phones);
END

IF NOT EXISTS (SELECT 1 FROM dbo.Products WHERE Name = N'Samsung Galaxy S24')
BEGIN
    INSERT INTO dbo.Products
        (Name, Description, Price, OldPrice, Stock, CategoryId)
    VALUES
        (N'Samsung Galaxy S24',
         N'هاتف سامسونج حديث بشاشة عالية الجودة وأداء ممتاز.',
         2999.00, 3299.00, 20, @Phones);
END

IF NOT EXISTS (SELECT 1 FROM dbo.Products WHERE Name = N'MacBook Air M3')
BEGIN
    INSERT INTO dbo.Products
        (Name, Description, Price, OldPrice, Stock, CategoryId)
    VALUES
        (N'MacBook Air M3',
         N'لابتوب خفيف وسريع مناسب للعمل والدراسة.',
         4599.00, NULL, 8, @Laptops);
END

IF NOT EXISTS (SELECT 1 FROM dbo.Products WHERE Name = N'Sony WH-1000XM5')
BEGIN
    INSERT INTO dbo.Products
        (Name, Description, Price, OldPrice, Stock, CategoryId)
    VALUES
        (N'Sony WH-1000XM5',
         N'سماعة لاسلكية بإلغاء ضوضاء نشط.',
         1299.00, 1499.00, 12, @Headsets);
END

IF NOT EXISTS (SELECT 1 FROM dbo.Products WHERE Name = N'Apple AirPods Pro 2')
BEGIN
    INSERT INTO dbo.Products
        (Name, Description, Price, OldPrice, Stock, CategoryId)
    VALUES
        (N'Apple AirPods Pro 2',
         N'سماعات لاسلكية صغيرة مع عزل ضوضاء.',
         899.00, 999.00, 25, @Headsets);
END

IF NOT EXISTS (SELECT 1 FROM dbo.Products WHERE Name = N'Anker USB-C Hub')
BEGIN
    INSERT INTO dbo.Products
        (Name, Description, Price, OldPrice, Stock, CategoryId)
    VALUES
        (N'Anker USB-C Hub',
         N'موزع منافذ USB-C متعدد الاستخدامات.',
         199.00, NULL, 30, @Accessories);
END
GO

/* =========================================================
   18. Seed Product Images
   ========================================================= */
DECLARE @ProductId INT;

SELECT @ProductId = Id FROM dbo.Products WHERE Name = N'iPhone 15 Pro';
IF @ProductId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.ProductImages WHERE ProductId = @ProductId)
BEGIN
    INSERT INTO dbo.ProductImages (ProductId, ImageUrl, IsMain, DisplayOrder)
    VALUES
        (@ProductId, N'https://placehold.co/800x800?text=iPhone+15+Pro', 1, 1),
        (@ProductId, N'https://placehold.co/800x800?text=iPhone+15+Pro+2', 0, 2);
END

SELECT @ProductId = Id FROM dbo.Products WHERE Name = N'Samsung Galaxy S24';
IF @ProductId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.ProductImages WHERE ProductId = @ProductId)
BEGIN
    INSERT INTO dbo.ProductImages (ProductId, ImageUrl, IsMain, DisplayOrder)
    VALUES
        (@ProductId, N'https://placehold.co/800x800?text=Galaxy+S24', 1, 1);
END

SELECT @ProductId = Id FROM dbo.Products WHERE Name = N'MacBook Air M3';
IF @ProductId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.ProductImages WHERE ProductId = @ProductId)
BEGIN
    INSERT INTO dbo.ProductImages (ProductId, ImageUrl, IsMain, DisplayOrder)
    VALUES
        (@ProductId, N'https://placehold.co/1000x700?text=MacBook+Air+M3', 1, 1);
END

SELECT @ProductId = Id FROM dbo.Products WHERE Name = N'Sony WH-1000XM5';
IF @ProductId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.ProductImages WHERE ProductId = @ProductId)
BEGIN
    INSERT INTO dbo.ProductImages (ProductId, ImageUrl, IsMain, DisplayOrder)
    VALUES
        (@ProductId, N'https://placehold.co/800x800?text=Sony+WH-1000XM5', 1, 1);
END

SELECT @ProductId = Id FROM dbo.Products WHERE Name = N'Apple AirPods Pro 2';
IF @ProductId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.ProductImages WHERE ProductId = @ProductId)
BEGIN
    INSERT INTO dbo.ProductImages (ProductId, ImageUrl, IsMain, DisplayOrder)
    VALUES
        (@ProductId, N'https://placehold.co/800x800?text=AirPods+Pro+2', 1, 1);
END

SELECT @ProductId = Id FROM dbo.Products WHERE Name = N'Anker USB-C Hub';
IF @ProductId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.ProductImages WHERE ProductId = @ProductId)
BEGIN
    INSERT INTO dbo.ProductImages (ProductId, ImageUrl, IsMain, DisplayOrder)
    VALUES
        (@ProductId, N'https://placehold.co/800x800?text=Anker+USB-C+Hub', 1, 1);
END
GO

/* =========================================================
   19. Store Settings
   ========================================================= */
IF NOT EXISTS (SELECT 1 FROM dbo.StoreSettings)
BEGIN
    INSERT INTO dbo.StoreSettings
        (ShippingCost, FreeShippingMinimum)
    VALUES
        (25.00, 300.00);
END
GO

/* =========================================================
   20. Demo Address
   ========================================================= */
DECLARE @CustomerId INT = (SELECT Id FROM dbo.Users WHERE Email = N'customer@nextech.sa');

IF @CustomerId IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM dbo.Addresses WHERE UserId = @CustomerId)
BEGIN
    INSERT INTO dbo.Addresses
        (UserId, FullName, PhoneNumber, CountryCode, City, StateProvinceRegion, [Address], PostalCode, IsDefault)
    VALUES
        (@CustomerId, N'العميل التجريبي', N'0500000000', N'SA', N'جدة', N'منطقة مكة المكرمة',
         N'شارع تجريبي 1234', N'00000', 1);
END
GO

/* =========================================================
   21. Home Banner
   ========================================================= */
IF NOT EXISTS (SELECT 1 FROM dbo.HomeBanners)
BEGIN
    INSERT INTO dbo.HomeBanners
    (
        IsActive, Badge, Title, Description,
        ButtonText, ButtonLink,
        BackgroundType, BackgroundColor,
        GradientColor1, GradientColor2,
        BackgroundImageUrl,
        TitleColor, TextColor, ButtonColor
    )
    VALUES
    (
        1,
        N'عروض مميزة',
        N'أفضل الإلكترونيات في مكان واحد',
        N'اكتشف أحدث الأجهزة والإكسسوارات بأسعار مميزة.',
        N'تسوق الآن',
        N'/products',
        N'gradient',
        NULL,
        N'#111827',
        N'#2563EB',
        NULL,
        N'#FFFFFF',
        N'#E5E7EB',
        N'#2563EB'
    );
END
GO

/* =========================================================
   22. Featured Product Banner
   ========================================================= */
IF NOT EXISTS (SELECT 1 FROM dbo.FeaturedBanners)
BEGIN
    DECLARE @FeaturedProductId INT =
        (SELECT TOP 1 Id FROM dbo.Products WHERE Name = N'iPhone 15 Pro');

    INSERT INTO dbo.FeaturedBanners
    (
        IsActive, Badge, Title, Description, ProductId,
        BackgroundColor, BorderColor, TitleColor,
        TextColor, ButtonColor, ButtonTextColor, ImageUrl
    )
    VALUES
    (
        1,
        N'المنتج المميز',
        N'iPhone 15 Pro',
        N'احصل على تجربة مميزة مع أحدث أجهزة Apple.',
        @FeaturedProductId,
        N'#F8FAFC',
        N'#E5E7EB',
        N'#111827',
        N'#4B5563',
        N'#2563EB',
        N'#FFFFFF',
        N'https://placehold.co/800x800?text=iPhone+15+Pro'
    );
END
GO

/* =========================================================
   23. Demo Order and Review
   ========================================================= */
DECLARE @DemoCustomerId INT = (SELECT Id FROM dbo.Users WHERE Email = N'customer@nextech.sa');
DECLARE @DemoProductId INT = (SELECT Id FROM dbo.Products WHERE Name = N'iPhone 15 Pro');
DECLARE @DemoOrderId INT;

IF @DemoCustomerId IS NOT NULL
   AND @DemoProductId IS NOT NULL
   AND NOT EXISTS
   (
       SELECT 1
       FROM dbo.Orders
       WHERE UserId = @DemoCustomerId
         AND CustomerName = N'عميل تجريبي'
   )
BEGIN
    INSERT INTO dbo.Orders
    (
        UserId, CustomerName, Phone, City, Address,
        SubTotal, ShippingCost, Total,
        CurrencyCode, ExchangeRate, ConvertedSubTotal, ConvertedShippingCost, ConvertedTotal,
        PaymentMethod, PaymentStatus, OrderStatus
    )
    VALUES
    (
        @DemoCustomerId,
        N'عميل تجريبي',
        N'0500000001',
        N'جدة',
        N'الصفا - شارع تجريبي - مبنى 1234',
        3999.00,
        0.00,
        3999.00,
        N'SAR',
        1.00,
        3999.00,
        0.00,
        3999.00,
        N'CashOnDelivery',
        N'Paid',
        N'Delivered'
    );

    SET @DemoOrderId = SCOPE_IDENTITY();

    INSERT INTO dbo.OrderItems
        (OrderId, ProductId, ProductName, Price, Quantity)
    VALUES
        (@DemoOrderId, @DemoProductId, N'iPhone 15 Pro', 3999.00, 1);

    UPDATE dbo.Products
    SET Stock = Stock - 1
    WHERE Id = @DemoProductId AND Stock > 0;

    IF NOT EXISTS
    (
        SELECT 1
        FROM dbo.Reviews
        WHERE ProductId = @DemoProductId
          AND UserId = @DemoCustomerId
    )
    BEGIN
        INSERT INTO dbo.Reviews
            (ProductId, UserId, Rating, Comment, IsApproved)
        VALUES
            (@DemoProductId, @DemoCustomerId, 5, N'منتج ممتاز وتجربة رائعة.', 1);
    END
END
GO

PRINT N'NexTechStoreDB database and demo data are ready.';
GO

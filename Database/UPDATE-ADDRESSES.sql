/* =========================================================
   تحديث جدول Addresses ليتوافق مع نظام العناوين الجديد
   شغّل هذا السكربت مرة واحدة على قاعدة NexTechStoreDB الحالية
   ========================================================= */

IF OBJECT_ID(N'dbo.Addresses', N'U') IS NULL
BEGIN
    THROW 50001, N'جدول Addresses غير موجود في قاعدة البيانات.', 1;
END;

/* إضافة الأعمدة الجديدة إذا كانت غير موجودة */
IF COL_LENGTH(N'dbo.Addresses', N'FullName') IS NULL
    ALTER TABLE dbo.Addresses ADD FullName NVARCHAR(150) NULL;

IF COL_LENGTH(N'dbo.Addresses', N'PhoneNumber') IS NULL
    ALTER TABLE dbo.Addresses ADD PhoneNumber NVARCHAR(30) NULL;

IF COL_LENGTH(N'dbo.Addresses', N'CountryCode') IS NULL
    ALTER TABLE dbo.Addresses ADD CountryCode NVARCHAR(2) NULL CONSTRAINT DF_Addresses_CountryCode_Upgrade DEFAULT N'SA';

IF COL_LENGTH(N'dbo.Addresses', N'StateProvinceRegion') IS NULL
    ALTER TABLE dbo.Addresses ADD StateProvinceRegion NVARCHAR(150) NULL;

IF COL_LENGTH(N'dbo.Addresses', N'Address') IS NULL
    ALTER TABLE dbo.Addresses ADD [Address] NVARCHAR(500) NULL;

IF COL_LENGTH(N'dbo.Addresses', N'PostalCode') IS NULL
    ALTER TABLE dbo.Addresses ADD PostalCode NVARCHAR(60) NULL;

/* ترحيل البيانات القديمة إلى الحقول الجديدة عند وجود الحقول القديمة */
IF COL_LENGTH(N'dbo.Addresses', N'Title') IS NOT NULL
   AND COL_LENGTH(N'dbo.Addresses', N'District') IS NOT NULL
   AND COL_LENGTH(N'dbo.Addresses', N'Street') IS NOT NULL
   AND COL_LENGTH(N'dbo.Addresses', N'BuildingNumber') IS NOT NULL
   AND COL_LENGTH(N'dbo.Addresses', N'AdditionalInfo') IS NOT NULL
BEGIN
    EXEC(N'
        UPDATE a
        SET
            FullName = COALESCE(NULLIF(a.FullName, N''''), u.FullName),
            PhoneNumber = COALESCE(NULLIF(a.PhoneNumber, N''''), u.Phone),
            CountryCode = COALESCE(NULLIF(a.CountryCode, N''''), N''SA''),
            StateProvinceRegion = COALESCE(NULLIF(a.StateProvinceRegion, N''''), ISNULL(a.District, N'''')),
            [Address] = COALESCE(NULLIF(a.[Address], N''''),
                LTRIM(RTRIM(COALESCE(a.Street, N'''') + CASE
                    WHEN NULLIF(a.BuildingNumber, N'''') IS NULL THEN N''''
                    ELSE N'' '' + a.BuildingNumber
                END))),
            PostalCode = COALESCE(NULLIF(a.PostalCode, N''''), N'''')
        FROM dbo.Addresses a
        INNER JOIN dbo.Users u ON u.Id = a.UserId;
    ');
END
ELSE
BEGIN
    /* ترحيل آمن عندما تكون بعض الحقول القديمة غير موجودة */
    UPDATE a
    SET
        FullName = COALESCE(NULLIF(a.FullName, N''), u.FullName),
        PhoneNumber = COALESCE(NULLIF(a.PhoneNumber, N''), u.Phone),
        CountryCode = COALESCE(NULLIF(a.CountryCode, N''), N'SA'),
        StateProvinceRegion = COALESCE(a.StateProvinceRegion, N''),
        [Address] = COALESCE(a.[Address], N''),
        PostalCode = COALESCE(a.PostalCode, N'')
    FROM dbo.Addresses a
    INNER JOIN dbo.Users u ON u.Id = a.UserId;
END;

/* التأكد من عدم وجود NULL قبل تحويل الأعمدة إلى NOT NULL */
UPDATE dbo.Addresses
SET
    FullName = COALESCE(FullName, N''),
    PhoneNumber = COALESCE(PhoneNumber, N''),
    CountryCode = COALESCE(NULLIF(CountryCode, N''), N'SA'),
    StateProvinceRegion = COALESCE(StateProvinceRegion, N''),
    [Address] = COALESCE([Address], N''),
    PostalCode = COALESCE(PostalCode, N'');

/* جعل الحقول الأساسية مطابقة للـEntity في C# */
ALTER TABLE dbo.Addresses ALTER COLUMN FullName NVARCHAR(150) NOT NULL;
ALTER TABLE dbo.Addresses ALTER COLUMN PhoneNumber NVARCHAR(30) NOT NULL;
ALTER TABLE dbo.Addresses ALTER COLUMN CountryCode NVARCHAR(2) NOT NULL;
ALTER TABLE dbo.Addresses ALTER COLUMN StateProvinceRegion NVARCHAR(150) NOT NULL;
ALTER TABLE dbo.Addresses ALTER COLUMN [Address] NVARCHAR(500) NOT NULL;
ALTER TABLE dbo.Addresses ALTER COLUMN PostalCode NVARCHAR(60) NOT NULL;

/* حذف الحقول القديمة بعد ترحيل بياناتها */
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

PRINT N'تم تحديث جدول Addresses بنجاح.';

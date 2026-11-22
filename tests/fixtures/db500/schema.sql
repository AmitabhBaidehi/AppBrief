-- ===========================================================================
-- AppBrief 500-Table Test Fixture (db500)
-- Generated deterministically by tools/generate-db500-fixture.py
-- Strictly DDL: No data rows (no INSERT INTO ... VALUES)
-- ===========================================================================

SET ANSI_NULLS ON;
GO
SET QUOTED_IDENTIFIER ON;
GO

-- 1. Schemas
IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = 'sales')
    EXEC('CREATE SCHEMA [sales];');
GO
IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = 'inventory')
    EXEC('CREATE SCHEMA [inventory];');
GO
IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = 'hr')
    EXEC('CREATE SCHEMA [hr];');
GO
IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = 'finance')
    EXEC('CREATE SCHEMA [finance];');
GO
IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = 'logistics')
    EXEC('CREATE SCHEMA [logistics];');
GO
IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = 'crm')
    EXEC('CREATE SCHEMA [crm];');
GO
IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = 'procurement')
    EXEC('CREATE SCHEMA [procurement];');
GO
IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = 'catalog')
    EXEC('CREATE SCHEMA [catalog];');
GO
IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = 'billing')
    EXEC('CREATE SCHEMA [billing];');
GO
IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = 'support')
    EXEC('CREATE SCHEMA [support];');
GO
IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = 'analytics')
    EXEC('CREATE SCHEMA [analytics];');
GO
IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = 'compliance')
    EXEC('CREATE SCHEMA [compliance];');
GO

-- 2. Roles
IF NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE name = 'app_reader' AND type = 'R')
    CREATE ROLE [app_reader];
GO
IF NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE name = 'app_writer' AND type = 'R')
    CREATE ROLE [app_writer];
GO
IF NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE name = 'app_analyst' AND type = 'R')
    CREATE ROLE [app_analyst];
GO
IF NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE name = 'app_admin' AND type = 'R')
    CREATE ROLE [app_admin];
GO

-- 3. Tables
IF OBJECT_ID('[sales].[Orders]', 'U') IS NOT NULL DROP TABLE [sales].[Orders];
GO
CREATE TABLE [sales].[Orders] (
    [OrdersTenantId] int NOT NULL,
    [OrdersId] bigint NOT NULL,
    [StatusCode_0] int NOT NULL,
    [Col_2] bigint NULL,
    [Name_2] nvarchar(100) NULL,
    [Col_4] nvarchar(255) NOT NULL,
    [Col_5] nvarchar(max) NULL,
    CONSTRAINT [PK_sales_Orders] PRIMARY KEY CLUSTERED ([OrdersTenantId] ASC, [OrdersId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for sales.Orders', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Orders';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Tenant partition identifier for Orders', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Orders', @level2type=N'COLUMN', @level2name=N'OrdersTenantId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary identity key for Orders', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Orders', @level2type=N'COLUMN', @level2name=N'OrdersId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute StatusCode_0 for Orders', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Orders', @level2type=N'COLUMN', @level2name=N'StatusCode_0';
GO
IF OBJECT_ID('[sales].[Items]', 'U') IS NOT NULL DROP TABLE [sales].[Items];
GO
CREATE TABLE [sales].[Items] (
    [ItemsId] int IDENTITY(1,1) NOT NULL,
    [Col_1] bigint NOT NULL,
    [Name_1] nvarchar(100) NULL,
    [Col_3] nvarchar(255) NULL,
    [Col_4] nvarchar(max) NOT NULL,
    [Col_5] varchar(50) NULL,
    [Col_6] varchar(max) NULL,
    CONSTRAINT [PK_sales_Items] PRIMARY KEY CLUSTERED ([ItemsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for sales.Items', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Items';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_5 for Items', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Items', @level2type=N'COLUMN', @level2name=N'Col_5';
GO
IF OBJECT_ID('[sales].[Transactions]', 'U') IS NOT NULL DROP TABLE [sales].[Transactions];
GO
CREATE TABLE [sales].[Transactions] (
    [TransactionsId] int IDENTITY(1,1) NOT NULL,
    [Name_0] nvarchar(100) NOT NULL,
    [Col_2] nvarchar(255) NULL,
    [Col_3] nvarchar(max) NULL,
    [Col_4] varchar(50) NOT NULL,
    [Col_5] varchar(max) NULL,
    [Amount_5] decimal(18,2) NULL,
    [Amount_6] decimal(10,4) NOT NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[TransactionsId])) PERSISTED,
    [ItemsId_FK] int NULL,
    CONSTRAINT [PK_sales_Transactions] PRIMARY KEY CLUSTERED ([TransactionsId] ASC),
    CONSTRAINT [CK_sales_Transactions_PositiveStatus] CHECK ([TotalWithTax] IS NULL OR [Name_0] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Transactions', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Transactions', @level2type=N'COLUMN', @level2name=N'TransactionsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_4 for Transactions', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Transactions', @level2type=N'COLUMN', @level2name=N'Col_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Transactions', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to sales.Items', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Transactions', @level2type=N'COLUMN', @level2name=N'ItemsId_FK';
GO
IF OBJECT_ID('[sales].[Batches]', 'U') IS NOT NULL DROP TABLE [sales].[Batches];
GO
CREATE TABLE [sales].[Batches] (
    [BatchesId] uniqueidentifier NOT NULL DEFAULT (newsequentialid()),
    [Col_1] nvarchar(255) NOT NULL,
    [Col_2] nvarchar(max) NULL,
    [Col_3] varchar(50) NULL,
    [Col_4] varchar(max) NOT NULL,
    [Amount_4] decimal(18,2) NULL,
    [Amount_5] decimal(10,4) NULL,
    [EventTimestamp_6] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [Flag_7] bit NULL DEFAULT ((0)),
    CONSTRAINT [PK_sales_Batches] PRIMARY KEY CLUSTERED ([BatchesId] ASC),
    CONSTRAINT [UQ_sales_Batches_Col_1] UNIQUE ([Col_1] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_3 for Batches', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Batches', @level2type=N'COLUMN', @level2name=N'Col_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Flag_7 for Batches', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Batches', @level2type=N'COLUMN', @level2name=N'Flag_7';
GO
IF OBJECT_ID('[sales].[Categories]', 'U') IS NOT NULL DROP TABLE [sales].[Categories];
GO
CREATE TABLE [sales].[Categories] (
    [CategoriesId] bigint IDENTITY(1,1) NOT NULL,
    [Col_1] nvarchar(max) NOT NULL,
    [Col_2] varchar(50) NULL,
    [Col_3] varchar(max) NULL,
    [Amount_3] decimal(18,2) NOT NULL,
    [Amount_4] decimal(10,4) NULL,
    [EventTimestamp_5] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_6] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_7] uniqueidentifier NULL,
    [HashBytes_8] varbinary(max) NULL,
    [TransactionsId_FK] int NULL,
    CONSTRAINT [PK_sales_Categories] PRIMARY KEY CLUSTERED ([CategoriesId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Categories', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Categories', @level2type=N'COLUMN', @level2name=N'CategoriesId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_2 for Categories', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Categories', @level2type=N'COLUMN', @level2name=N'Col_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Flag_6 for Categories', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Categories', @level2type=N'COLUMN', @level2name=N'Flag_6';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to sales.Transactions', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Categories', @level2type=N'COLUMN', @level2name=N'TransactionsId_FK';
GO
IF OBJECT_ID('[sales].[Entries]', 'U') IS NOT NULL DROP TABLE [sales].[Entries];
GO
CREATE TABLE [sales].[Entries] (
    [RowIdentifier] bigint NULL,
    [Col_1] varchar(50) NOT NULL,
    [Col_2] varchar(max) NULL,
    [Amount_2] decimal(18,2) NULL,
    [Amount_3] decimal(10,4) NOT NULL,
    [EventTimestamp_4] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_5] bit NULL DEFAULT ((0)),
    [CorrelationGuid_6] uniqueidentifier NOT NULL,
    [HashBytes_7] varbinary(max) NULL,
    [PayloadXml_8] xml NULL,
    [StatusCode_9] int NOT NULL
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for sales.Entries', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Entries';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Legacy staging row identifier without PK constraint', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Entries', @level2type=N'COLUMN', @level2name=N'RowIdentifier';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_1 for Entries', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Entries', @level2type=N'COLUMN', @level2name=N'Col_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Flag_5 for Entries', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Entries', @level2type=N'COLUMN', @level2name=N'Flag_5';
GO
IF OBJECT_ID('[sales].[Records]', 'U') IS NOT NULL DROP TABLE [sales].[Records];
GO
CREATE TABLE [sales].[Records] (
    [RecordsId] int IDENTITY(1,1) NOT NULL,
    [Col_1] varchar(max) NOT NULL,
    [Amount_1] decimal(18,2) NULL,
    [Amount_2] decimal(10,4) NULL,
    [EventTimestamp_3] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [Flag_4] bit NULL DEFAULT ((0)),
    [CorrelationGuid_5] uniqueidentifier NULL,
    [HashBytes_6] varbinary(max) NOT NULL,
    [PayloadXml_7] xml NULL,
    [StatusCode_8] int NULL,
    [Col_10] bigint NOT NULL,
    [Name_10] nvarchar(100) NULL,
    CONSTRAINT [PK_sales_Records] PRIMARY KEY CLUSTERED ([RecordsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for sales.Records', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Records';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Records', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Records', @level2type=N'COLUMN', @level2name=N'RecordsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Flag_4 for Records', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Records', @level2type=N'COLUMN', @level2name=N'Flag_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_10 for Records', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Records', @level2type=N'COLUMN', @level2name=N'Col_10';
GO
IF OBJECT_ID('[sales].[Events]', 'U') IS NOT NULL DROP TABLE [sales].[Events];
GO
CREATE TABLE [sales].[Events] (
    [EventsId] int IDENTITY(1,1) NOT NULL,
    [Amount_0] decimal(18,2) NOT NULL,
    [Amount_1] decimal(10,4) NULL,
    [EventTimestamp_2] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_3] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_4] uniqueidentifier NULL,
    [HashBytes_5] varbinary(max) NULL,
    [PayloadXml_6] xml NOT NULL,
    [StatusCode_7] int NULL,
    [Col_9] bigint NULL,
    [Name_9] nvarchar(100) NOT NULL,
    [Col_11] nvarchar(255) NULL,
    [Col_12] nvarchar(max) NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[EventsId])),
    [BatchesId_FK] uniqueidentifier NULL,
    CONSTRAINT [PK_sales_Events] PRIMARY KEY CLUSTERED ([EventsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Flag_3 for Events', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Events', @level2type=N'COLUMN', @level2name=N'Flag_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_9 for Events', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Events', @level2type=N'COLUMN', @level2name=N'Col_9';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Events', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to sales.Batches', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Events', @level2type=N'COLUMN', @level2name=N'BatchesId_FK';
GO
IF OBJECT_ID('[sales].[Profiles]', 'U') IS NOT NULL DROP TABLE [sales].[Profiles];
GO
CREATE TABLE [sales].[Profiles] (
    [ProfilesId] bigint IDENTITY(1,1) NOT NULL,
    [Amount_0] decimal(10,4) NOT NULL,
    [EventTimestamp_1] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_2] bit NULL DEFAULT ((0)),
    [CorrelationGuid_3] uniqueidentifier NOT NULL,
    [HashBytes_4] varbinary(max) NULL,
    [BatchesId_FK] uniqueidentifier NULL,
    CONSTRAINT [PK_sales_Profiles] PRIMARY KEY CLUSTERED ([ProfilesId] ASC),
    CONSTRAINT [CK_sales_Profiles_PositiveStatus] CHECK ([HashBytes_4] IS NULL OR [Amount_0] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Profiles', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Profiles', @level2type=N'COLUMN', @level2name=N'ProfilesId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Flag_2 for Profiles', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Profiles', @level2type=N'COLUMN', @level2name=N'Flag_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to sales.Batches', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Profiles', @level2type=N'COLUMN', @level2name=N'BatchesId_FK';
GO
IF OBJECT_ID('[sales].[Documents]', 'U') IS NOT NULL DROP TABLE [sales].[Documents];
GO
CREATE TABLE [sales].[Documents] (
    [DocumentsId] int IDENTITY(1,1) NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [IsActive] bit NULL DEFAULT ((0)),
    [CorrelationGuid_2] uniqueidentifier NULL,
    [HashBytes_3] varbinary(max) NOT NULL,
    [PayloadXml_4] xml NULL,
    [StatusCode_5] int NULL,
    CONSTRAINT [PK_sales_Documents] PRIMARY KEY CLUSTERED ([DocumentsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute IsActive for Documents', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Documents', @level2type=N'COLUMN', @level2name=N'IsActive';
GO
IF OBJECT_ID('[sales].[Contracts]', 'U') IS NOT NULL DROP TABLE [sales].[Contracts];
GO
CREATE TABLE [sales].[Contracts] (
    [ContractsId] int IDENTITY(1,1) NOT NULL,
    [Flag_0] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_1] uniqueidentifier NULL,
    [HashBytes_2] varbinary(max) NULL,
    [PayloadXml_3] xml NOT NULL,
    [StatusCode_4] int NULL,
    [Col_6] bigint NULL,
    [Name_6] nvarchar(100) NOT NULL,
    [BatchesId_FK] uniqueidentifier NULL,
    [ParentContractsId] int NULL,
    CONSTRAINT [PK_sales_Contracts] PRIMARY KEY CLUSTERED ([ContractsId] ASC),
    CONSTRAINT [UQ_sales_Contracts_Flag_0] UNIQUE ([Flag_0] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for sales.Contracts', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Contracts';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Contracts', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Contracts', @level2type=N'COLUMN', @level2name=N'ContractsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Flag_0 for Contracts', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Contracts', @level2type=N'COLUMN', @level2name=N'Flag_0';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_6 for Contracts', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Contracts', @level2type=N'COLUMN', @level2name=N'Col_6';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to sales.Batches', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Contracts', @level2type=N'COLUMN', @level2name=N'BatchesId_FK';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Hierarchical self-reference in Contracts', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Contracts', @level2type=N'COLUMN', @level2name=N'ParentContractsId';
GO
IF OBJECT_ID('[sales].[Shipments]', 'U') IS NOT NULL DROP TABLE [sales].[Shipments];
GO
CREATE TABLE [sales].[Shipments] (
    [ShipmentsId] int IDENTITY(1,1) NOT NULL,
    [CorrelationGuid_0] uniqueidentifier NOT NULL,
    [HashBytes_1] varbinary(max) NULL,
    [PayloadXml_2] xml NULL,
    [StatusCode_3] int NOT NULL,
    [Col_5] bigint NULL,
    [Name_5] nvarchar(100) NULL,
    [Col_7] nvarchar(255) NOT NULL,
    [Col_8] nvarchar(max) NULL,
    [BatchesId_FK] uniqueidentifier NULL,
    CONSTRAINT [PK_sales_Shipments] PRIMARY KEY CLUSTERED ([ShipmentsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for sales.Shipments', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Shipments';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_5 for Shipments', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Shipments', @level2type=N'COLUMN', @level2name=N'Col_5';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to sales.Batches', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Shipments', @level2type=N'COLUMN', @level2name=N'BatchesId_FK';
GO
IF OBJECT_ID('[sales].[tbl_SalesAuditStaging]', 'U') IS NOT NULL DROP TABLE [sales].[tbl_SalesAuditStaging];
GO
CREATE TABLE [sales].[tbl_SalesAuditStaging] (
    [tbl_SalesAuditStagingId] bigint IDENTITY(1,1) NOT NULL,
    [HashBytes_0] varbinary(max) NOT NULL,
    [PayloadXml_1] xml NULL,
    [StatusCode_2] int NULL,
    [Col_4] bigint NOT NULL,
    [Name_4] nvarchar(100) NULL,
    [Col_6] nvarchar(255) NULL,
    [Col_7] nvarchar(max) NOT NULL,
    [Col_8] varchar(50) NULL,
    [Col_9] varchar(max) NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[tbl_SalesAuditStagingId])) PERSISTED,
    CONSTRAINT [PK_sales_tbl_SalesAuditStaging] PRIMARY KEY CLUSTERED ([tbl_SalesAuditStagingId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of tbl_SalesAuditStaging', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'tbl_SalesAuditStaging', @level2type=N'COLUMN', @level2name=N'tbl_SalesAuditStagingId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_4 for tbl_SalesAuditStaging', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'tbl_SalesAuditStaging', @level2type=N'COLUMN', @level2name=N'Col_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_9 for tbl_SalesAuditStaging', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'tbl_SalesAuditStaging', @level2type=N'COLUMN', @level2name=N'Col_9';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'tbl_SalesAuditStaging', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
IF OBJECT_ID('[sales].[Adjustments]', 'U') IS NOT NULL DROP TABLE [sales].[Adjustments];
GO
CREATE TABLE [sales].[Adjustments] (
    [AdjustmentsId] uniqueidentifier NOT NULL DEFAULT (newsequentialid()),
    [PayloadXml_0] xml NOT NULL,
    [StatusCode_1] int NULL,
    [Col_3] bigint NULL,
    [Name_3] nvarchar(100) NOT NULL,
    [Col_5] nvarchar(255) NULL,
    [Col_6] nvarchar(max) NULL,
    [Col_7] varchar(50) NOT NULL,
    [Col_8] varchar(max) NULL,
    [Amount_8] decimal(18,2) NULL,
    [Amount_9] decimal(10,4) NOT NULL,
    [BatchesId_FK] uniqueidentifier NULL,
    CONSTRAINT [PK_sales_Adjustments] PRIMARY KEY CLUSTERED ([AdjustmentsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_3 for Adjustments', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Adjustments', @level2type=N'COLUMN', @level2name=N'Col_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_8 for Adjustments', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Adjustments', @level2type=N'COLUMN', @level2name=N'Col_8';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to sales.Batches', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Adjustments', @level2type=N'COLUMN', @level2name=N'BatchesId_FK';
GO
IF OBJECT_ID('[sales].[Allocations]', 'U') IS NOT NULL DROP TABLE [sales].[Allocations];
GO
CREATE TABLE [sales].[Allocations] (
    [AllocationsId] int IDENTITY(1,1) NOT NULL,
    [StatusCode_0] int NOT NULL,
    [Col_2] bigint NULL,
    [Name_2] nvarchar(100) NULL,
    [Col_4] nvarchar(255) NOT NULL,
    [Col_5] nvarchar(max) NULL,
    [Col_6] varchar(50) NULL,
    [Col_7] varchar(max) NOT NULL,
    [Amount_7] decimal(18,2) NULL,
    [Amount_8] decimal(10,4) NULL,
    [EventTimestamp_9] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [Flag_10] bit NULL DEFAULT ((0)),
    [BatchesId_FK] uniqueidentifier NULL,
    CONSTRAINT [PK_sales_Allocations] PRIMARY KEY CLUSTERED ([AllocationsId] ASC),
    CONSTRAINT [CK_sales_Allocations_PositiveStatus] CHECK ([Flag_10] IS NULL OR [StatusCode_0] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Allocations', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Allocations', @level2type=N'COLUMN', @level2name=N'AllocationsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_2 for Allocations', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Allocations', @level2type=N'COLUMN', @level2name=N'Col_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_7 for Allocations', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Allocations', @level2type=N'COLUMN', @level2name=N'Col_7';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to sales.Batches', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Allocations', @level2type=N'COLUMN', @level2name=N'BatchesId_FK';
GO
IF OBJECT_ID('[sales].[Schedules]', 'U') IS NOT NULL DROP TABLE [sales].[Schedules];
GO
CREATE TABLE [sales].[Schedules] (
    [SchedulesId] int IDENTITY(1,1) NOT NULL,
    [Col_1] bigint NOT NULL,
    [Name_1] nvarchar(100) NULL,
    [Col_3] nvarchar(255) NULL,
    [Col_4] nvarchar(max) NOT NULL,
    [Col_5] varchar(50) NULL,
    [Col_6] varchar(max) NULL,
    [Amount_6] decimal(18,2) NOT NULL,
    [Amount_7] decimal(10,4) NULL,
    [EventTimestamp_8] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_9] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_10] uniqueidentifier NULL,
    [HashBytes_11] varbinary(max) NULL,
    CONSTRAINT [PK_sales_Schedules] PRIMARY KEY CLUSTERED ([SchedulesId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for sales.Schedules', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Schedules';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_1 for Schedules', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Schedules', @level2type=N'COLUMN', @level2name=N'Col_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_6 for Schedules', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Schedules', @level2type=N'COLUMN', @level2name=N'Col_6';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute CorrelationGuid_10 for Schedules', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Schedules', @level2type=N'COLUMN', @level2name=N'CorrelationGuid_10';
GO
IF OBJECT_ID('[sales].[Metrics]', 'U') IS NOT NULL DROP TABLE [sales].[Metrics];
GO
CREATE TABLE [sales].[Metrics] (
    [MetricsId] bigint IDENTITY(1,1) NOT NULL,
    [Name_0] nvarchar(100) NOT NULL,
    [Col_2] nvarchar(255) NULL,
    [Col_3] nvarchar(max) NULL,
    [Col_4] varchar(50) NOT NULL,
    [Col_5] varchar(max) NULL,
    [BatchesId_FK] uniqueidentifier NULL,
    CONSTRAINT [PK_sales_Metrics] PRIMARY KEY CLUSTERED ([MetricsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for sales.Metrics', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Metrics';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Metrics', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Metrics', @level2type=N'COLUMN', @level2name=N'MetricsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_5 for Metrics', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Metrics', @level2type=N'COLUMN', @level2name=N'Col_5';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to sales.Batches', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Metrics', @level2type=N'COLUMN', @level2name=N'BatchesId_FK';
GO
IF OBJECT_ID('[sales].[Parameters]', 'U') IS NOT NULL DROP TABLE [sales].[Parameters];
GO
CREATE TABLE [sales].[Parameters] (
    [ParametersId] int IDENTITY(1,1) NOT NULL,
    [Col_1] nvarchar(255) NOT NULL,
    [Col_2] nvarchar(max) NULL,
    [Col_3] varchar(50) NULL,
    [Col_4] varchar(max) NOT NULL,
    [Amount_4] decimal(18,2) NULL,
    [Amount_5] decimal(10,4) NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[ParametersId])),
    [BatchesId_FK] uniqueidentifier NULL,
    CONSTRAINT [PK_sales_Parameters] PRIMARY KEY CLUSTERED ([ParametersId] ASC),
    CONSTRAINT [UQ_sales_Parameters_Col_1] UNIQUE ([Col_1] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_4 for Parameters', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Parameters', @level2type=N'COLUMN', @level2name=N'Col_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Parameters', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to sales.Batches', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Parameters', @level2type=N'COLUMN', @level2name=N'BatchesId_FK';
GO
IF OBJECT_ID('[sales].[Settings]', 'U') IS NOT NULL DROP TABLE [sales].[Settings];
GO
CREATE TABLE [sales].[Settings] (
    [SettingsId] int IDENTITY(1,1) NOT NULL,
    [Col_1] nvarchar(max) NOT NULL,
    [Col_2] varchar(50) NULL,
    [Col_3] varchar(max) NULL,
    [Amount_3] decimal(18,2) NOT NULL,
    [Amount_4] decimal(10,4) NULL,
    [EventTimestamp_5] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_6] bit NOT NULL DEFAULT ((0)),
    CONSTRAINT [PK_sales_Settings] PRIMARY KEY CLUSTERED ([SettingsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Settings', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Settings', @level2type=N'COLUMN', @level2name=N'SettingsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_3 for Settings', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Settings', @level2type=N'COLUMN', @level2name=N'Col_3';
GO
IF OBJECT_ID('[sales].[Snapshots]', 'U') IS NOT NULL DROP TABLE [sales].[Snapshots];
GO
CREATE TABLE [sales].[Snapshots] (
    [SnapshotsId] int IDENTITY(1,1) NOT NULL,
    [Col_1] varchar(50) NOT NULL,
    [Col_2] varchar(max) NULL,
    [Amount_2] decimal(18,2) NULL,
    [Amount_3] decimal(10,4) NOT NULL,
    [EventTimestamp_4] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_5] bit NULL DEFAULT ((0)),
    [CorrelationGuid_6] uniqueidentifier NOT NULL,
    [HashBytes_7] varbinary(max) NULL,
    [BatchesId_FK] uniqueidentifier NULL,
    CONSTRAINT [PK_sales_Snapshots] PRIMARY KEY CLUSTERED ([SnapshotsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_2 for Snapshots', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Snapshots', @level2type=N'COLUMN', @level2name=N'Col_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute CorrelationGuid_6 for Snapshots', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Snapshots', @level2type=N'COLUMN', @level2name=N'CorrelationGuid_6';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to sales.Batches', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Snapshots', @level2type=N'COLUMN', @level2name=N'BatchesId_FK';
GO
IF OBJECT_ID('[sales].[Audits]', 'U') IS NOT NULL DROP TABLE [sales].[Audits];
GO
CREATE TABLE [sales].[Audits] (
    [AuditsId] bigint IDENTITY(1,1) NOT NULL,
    [Col_1] varchar(max) NOT NULL,
    [Amount_1] decimal(18,2) NULL,
    [Amount_2] decimal(10,4) NULL,
    [EventTimestamp_3] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [Flag_4] bit NULL DEFAULT ((0)),
    [CorrelationGuid_5] uniqueidentifier NULL,
    [HashBytes_6] varbinary(max) NOT NULL,
    [PayloadXml_7] xml NULL,
    [StatusCode_8] int NULL,
    [BatchesId_FK] uniqueidentifier NULL,
    CONSTRAINT [PK_sales_Audits] PRIMARY KEY CLUSTERED ([AuditsId] ASC),
    CONSTRAINT [CK_sales_Audits_PositiveStatus] CHECK ([StatusCode_8] IS NULL OR [Col_1] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for sales.Audits', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Audits';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Audits', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Audits', @level2type=N'COLUMN', @level2name=N'AuditsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_1 for Audits', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Audits', @level2type=N'COLUMN', @level2name=N'Col_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute CorrelationGuid_5 for Audits', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Audits', @level2type=N'COLUMN', @level2name=N'CorrelationGuid_5';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to sales.Batches', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Audits', @level2type=N'COLUMN', @level2name=N'BatchesId_FK';
GO
IF OBJECT_ID('[sales].[Ledgers]', 'U') IS NOT NULL DROP TABLE [sales].[Ledgers];
GO
CREATE TABLE [sales].[Ledgers] (
    [LedgersId] int IDENTITY(1,1) NOT NULL,
    [Amount_0] decimal(18,2) NOT NULL,
    [Amount_1] decimal(10,4) NULL,
    [EventTimestamp_2] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_3] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_4] uniqueidentifier NULL,
    [HashBytes_5] varbinary(max) NULL,
    [PayloadXml_6] xml NOT NULL,
    [StatusCode_7] int NULL,
    [Col_9] bigint NULL,
    [Name_9] nvarchar(100) NOT NULL,
    CONSTRAINT [PK_sales_Ledgers] PRIMARY KEY CLUSTERED ([LedgersId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for sales.Ledgers', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Ledgers';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute CorrelationGuid_4 for Ledgers', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Ledgers', @level2type=N'COLUMN', @level2name=N'CorrelationGuid_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Name_9 for Ledgers', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Ledgers', @level2type=N'COLUMN', @level2name=N'Name_9';
GO
IF OBJECT_ID('[sales].[Accounts]', 'U') IS NOT NULL DROP TABLE [sales].[Accounts];
GO
CREATE TABLE [sales].[Accounts] (
    [AccountsId] int IDENTITY(1,1) NOT NULL,
    [Amount_0] decimal(10,4) NOT NULL,
    [EventTimestamp_1] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_2] bit NULL DEFAULT ((0)),
    [CorrelationGuid_3] uniqueidentifier NOT NULL,
    [HashBytes_4] varbinary(max) NULL,
    [PayloadXml_5] xml NULL,
    [StatusCode_6] int NOT NULL,
    [Col_8] bigint NULL,
    [Name_8] nvarchar(100) NULL,
    [Col_10] nvarchar(255) NOT NULL,
    [Col_11] nvarchar(max) NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[AccountsId])) PERSISTED,
    [BatchesId_FK] uniqueidentifier NULL,
    CONSTRAINT [PK_sales_Accounts] PRIMARY KEY CLUSTERED ([AccountsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Accounts', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Accounts', @level2type=N'COLUMN', @level2name=N'AccountsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute CorrelationGuid_3 for Accounts', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Accounts', @level2type=N'COLUMN', @level2name=N'CorrelationGuid_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Name_8 for Accounts', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Accounts', @level2type=N'COLUMN', @level2name=N'Name_8';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Accounts', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to sales.Batches', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Accounts', @level2type=N'COLUMN', @level2name=N'BatchesId_FK';
GO
IF OBJECT_ID('[sales].[Vouchers]', 'U') IS NOT NULL DROP TABLE [sales].[Vouchers];
GO
CREATE TABLE [sales].[Vouchers] (
    [VouchersId] uniqueidentifier NOT NULL DEFAULT (newsequentialid()),
    [CreatedAtUtc] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [IsActive] bit NULL DEFAULT ((0)),
    [CorrelationGuid_2] uniqueidentifier NULL,
    [HashBytes_3] varbinary(max) NOT NULL,
    [PayloadXml_4] xml NULL,
    [StatusCode_5] int NULL,
    [Col_7] bigint NOT NULL,
    [Name_7] nvarchar(100) NULL,
    [Col_9] nvarchar(255) NULL,
    [Col_10] nvarchar(max) NOT NULL,
    [Col_11] varchar(50) NULL,
    [Col_12] varchar(max) NULL,
    [BatchesId_FK] uniqueidentifier NULL,
    CONSTRAINT [PK_sales_Vouchers] PRIMARY KEY CLUSTERED ([VouchersId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute CorrelationGuid_2 for Vouchers', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Vouchers', @level2type=N'COLUMN', @level2name=N'CorrelationGuid_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Name_7 for Vouchers', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Vouchers', @level2type=N'COLUMN', @level2name=N'Name_7';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to sales.Batches', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Vouchers', @level2type=N'COLUMN', @level2name=N'BatchesId_FK';
GO
IF OBJECT_ID('[sales].[Settlements]', 'U') IS NOT NULL DROP TABLE [sales].[Settlements];
GO
CREATE TABLE [sales].[Settlements] (
    [SettlementsId] bigint IDENTITY(1,1) NOT NULL,
    [Flag_0] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_1] uniqueidentifier NULL,
    [HashBytes_2] varbinary(max) NULL,
    [PayloadXml_3] xml NOT NULL,
    [StatusCode_4] int NULL,
    CONSTRAINT [PK_sales_Settlements] PRIMARY KEY CLUSTERED ([SettlementsId] ASC),
    CONSTRAINT [UQ_sales_Settlements_Flag_0] UNIQUE ([Flag_0] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Settlements', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Settlements', @level2type=N'COLUMN', @level2name=N'SettlementsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute CorrelationGuid_1 for Settlements', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Settlements', @level2type=N'COLUMN', @level2name=N'CorrelationGuid_1';
GO
IF OBJECT_ID('[sales].[Disputes]', 'U') IS NOT NULL DROP TABLE [sales].[Disputes];
GO
CREATE TABLE [sales].[Disputes] (
    [DisputesTenantId] int NOT NULL,
    [DisputesId] bigint NOT NULL,
    [CorrelationGuid_0] uniqueidentifier NOT NULL,
    [HashBytes_1] varbinary(max) NULL,
    [PayloadXml_2] xml NULL,
    [StatusCode_3] int NOT NULL,
    [Col_5] bigint NULL,
    [Name_5] nvarchar(100) NULL,
    [BatchesId_FK] uniqueidentifier NULL,
    CONSTRAINT [PK_sales_Disputes] PRIMARY KEY CLUSTERED ([DisputesTenantId] ASC, [DisputesId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for sales.Disputes', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Disputes';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute CorrelationGuid_0 for Disputes', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Disputes', @level2type=N'COLUMN', @level2name=N'CorrelationGuid_0';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Name_5 for Disputes', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Disputes', @level2type=N'COLUMN', @level2name=N'Name_5';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to sales.Batches', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Disputes', @level2type=N'COLUMN', @level2name=N'BatchesId_FK';
GO
IF OBJECT_ID('[sales].[Invoices]', 'U') IS NOT NULL DROP TABLE [sales].[Invoices];
GO
CREATE TABLE [sales].[Invoices] (
    [InvoicesId] int IDENTITY(1,1) NOT NULL,
    [HashBytes_0] varbinary(max) NOT NULL,
    [PayloadXml_1] xml NULL,
    [StatusCode_2] int NULL,
    [Col_4] bigint NOT NULL,
    [Name_4] nvarchar(100) NULL,
    [Col_6] nvarchar(255) NULL,
    [Col_7] nvarchar(max) NOT NULL,
    [CategoriesId_FK] bigint NULL,
    CONSTRAINT [PK_sales_Invoices] PRIMARY KEY CLUSTERED ([InvoicesId] ASC),
    CONSTRAINT [CK_sales_Invoices_PositiveStatus] CHECK ([Col_7] IS NULL OR [HashBytes_0] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for sales.Invoices', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Invoices';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Invoices', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Invoices', @level2type=N'COLUMN', @level2name=N'InvoicesId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Name_4 for Invoices', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Invoices', @level2type=N'COLUMN', @level2name=N'Name_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to sales.Categories', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Invoices', @level2type=N'COLUMN', @level2name=N'CategoriesId_FK';
GO
IF OBJECT_ID('[sales].[Statements]', 'U') IS NOT NULL DROP TABLE [sales].[Statements];
GO
CREATE TABLE [sales].[Statements] (
    [StatementsId] int IDENTITY(1,1) NOT NULL,
    [PayloadXml_0] xml NOT NULL,
    [StatusCode_1] int NULL,
    [Col_3] bigint NULL,
    [Name_3] nvarchar(100) NOT NULL,
    [Col_5] nvarchar(255) NULL,
    [Col_6] nvarchar(max) NULL,
    [Col_7] varchar(50) NOT NULL,
    [Col_8] varchar(max) NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[StatementsId])),
    CONSTRAINT [PK_sales_Statements] PRIMARY KEY CLUSTERED ([StatementsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Name_3 for Statements', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Statements', @level2type=N'COLUMN', @level2name=N'Name_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Statements', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
IF OBJECT_ID('[sales].[Receipts]', 'U') IS NOT NULL DROP TABLE [sales].[Receipts];
GO
CREATE TABLE [sales].[Receipts] (
    [ReceiptsId] bigint IDENTITY(1,1) NOT NULL,
    [StatusCode_0] int NOT NULL,
    [Col_2] bigint NULL,
    [Name_2] nvarchar(100) NULL,
    [Col_4] nvarchar(255) NOT NULL,
    [Col_5] nvarchar(max) NULL,
    [Col_6] varchar(50) NULL,
    [Col_7] varchar(max) NOT NULL,
    [Amount_7] decimal(18,2) NULL,
    [Amount_8] decimal(10,4) NULL,
    [CategoriesId_FK] bigint NULL,
    CONSTRAINT [PK_sales_Receipts] PRIMARY KEY CLUSTERED ([ReceiptsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Receipts', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Receipts', @level2type=N'COLUMN', @level2name=N'ReceiptsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Name_2 for Receipts', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Receipts', @level2type=N'COLUMN', @level2name=N'Name_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_7 for Receipts', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Receipts', @level2type=N'COLUMN', @level2name=N'Amount_7';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to sales.Categories', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Receipts', @level2type=N'COLUMN', @level2name=N'CategoriesId_FK';
GO
IF OBJECT_ID('[sales].[Discounts]', 'U') IS NOT NULL DROP TABLE [sales].[Discounts];
GO
CREATE TABLE [sales].[Discounts] (
    [DiscountsId] int IDENTITY(1,1) NOT NULL,
    [Col_1] bigint NOT NULL,
    [Name_1] nvarchar(100) NULL,
    [Col_3] nvarchar(255) NULL,
    [Col_4] nvarchar(max) NOT NULL,
    [Col_5] varchar(50) NULL,
    [Col_6] varchar(max) NULL,
    [Amount_6] decimal(18,2) NOT NULL,
    [Amount_7] decimal(10,4) NULL,
    [EventTimestamp_8] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_9] bit NOT NULL DEFAULT ((0)),
    [CategoriesId_FK] bigint NULL,
    CONSTRAINT [PK_sales_Discounts] PRIMARY KEY CLUSTERED ([DiscountsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Name_1 for Discounts', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Discounts', @level2type=N'COLUMN', @level2name=N'Name_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_6 for Discounts', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Discounts', @level2type=N'COLUMN', @level2name=N'Amount_6';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to sales.Categories', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Discounts', @level2type=N'COLUMN', @level2name=N'CategoriesId_FK';
GO
IF OBJECT_ID('[sales].[Coupons]', 'U') IS NOT NULL DROP TABLE [sales].[Coupons];
GO
CREATE TABLE [sales].[Coupons] (
    [CouponsId] int IDENTITY(1,1) NOT NULL,
    [Name_0] nvarchar(100) NOT NULL,
    [Col_2] nvarchar(255) NULL,
    [Col_3] nvarchar(max) NULL,
    [Col_4] varchar(50) NOT NULL,
    [Col_5] varchar(max) NULL,
    [Amount_5] decimal(18,2) NULL,
    [Amount_6] decimal(10,4) NOT NULL,
    [EventTimestamp_7] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_8] bit NULL DEFAULT ((0)),
    [CorrelationGuid_9] uniqueidentifier NOT NULL,
    [HashBytes_10] varbinary(max) NULL,
    CONSTRAINT [PK_sales_Coupons] PRIMARY KEY CLUSTERED ([CouponsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for sales.Coupons', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Coupons';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Coupons', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Coupons', @level2type=N'COLUMN', @level2name=N'CouponsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Name_0 for Coupons', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Coupons', @level2type=N'COLUMN', @level2name=N'Name_0';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_5 for Coupons', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Coupons', @level2type=N'COLUMN', @level2name=N'Amount_5';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute HashBytes_10 for Coupons', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Coupons', @level2type=N'COLUMN', @level2name=N'HashBytes_10';
GO
IF OBJECT_ID('[sales].[Promotions]', 'U') IS NOT NULL DROP TABLE [sales].[Promotions];
GO
CREATE TABLE [sales].[Promotions] (
    [PromotionsId] int IDENTITY(1,1) NOT NULL,
    [Col_1] nvarchar(255) NOT NULL,
    [Col_2] nvarchar(max) NULL,
    [Col_3] varchar(50) NULL,
    [Col_4] varchar(max) NOT NULL,
    [Amount_4] decimal(18,2) NULL,
    [Amount_5] decimal(10,4) NULL,
    [EventTimestamp_6] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [Flag_7] bit NULL DEFAULT ((0)),
    [CorrelationGuid_8] uniqueidentifier NULL,
    [HashBytes_9] varbinary(max) NOT NULL,
    [PayloadXml_10] xml NULL,
    [StatusCode_11] int NULL,
    [CategoriesId_FK] bigint NULL,
    CONSTRAINT [PK_sales_Promotions] PRIMARY KEY CLUSTERED ([PromotionsId] ASC),
    CONSTRAINT [UQ_sales_Promotions_Col_1] UNIQUE ([Col_1] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for sales.Promotions', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Promotions';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_4 for Promotions', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Promotions', @level2type=N'COLUMN', @level2name=N'Amount_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute HashBytes_9 for Promotions', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Promotions', @level2type=N'COLUMN', @level2name=N'HashBytes_9';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to sales.Categories', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Promotions', @level2type=N'COLUMN', @level2name=N'CategoriesId_FK';
GO
IF OBJECT_ID('[sales].[Quotes]', 'U') IS NOT NULL DROP TABLE [sales].[Quotes];
GO
CREATE TABLE [sales].[Quotes] (
    [QuotesId] bigint IDENTITY(1,1) NOT NULL,
    [Col_1] nvarchar(max) NOT NULL,
    [Col_2] varchar(50) NULL,
    [Col_3] varchar(max) NULL,
    [Amount_3] decimal(18,2) NOT NULL,
    [Amount_4] decimal(10,4) NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[QuotesId])) PERSISTED,
    [CategoriesId_FK] bigint NULL,
    CONSTRAINT [PK_sales_Quotes] PRIMARY KEY CLUSTERED ([QuotesId] ASC),
    CONSTRAINT [CK_sales_Quotes_PositiveStatus] CHECK ([TotalWithTax] IS NULL OR [Col_1] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Quotes', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Quotes', @level2type=N'COLUMN', @level2name=N'QuotesId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_3 for Quotes', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Quotes', @level2type=N'COLUMN', @level2name=N'Amount_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Quotes', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to sales.Categories', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Quotes', @level2type=N'COLUMN', @level2name=N'CategoriesId_FK';
GO
IF OBJECT_ID('[sales].[Estimates]', 'U') IS NOT NULL DROP TABLE [sales].[Estimates];
GO
CREATE TABLE [sales].[Estimates] (
    [EstimatesId] uniqueidentifier NOT NULL DEFAULT (newsequentialid()),
    [Col_1] varchar(50) NOT NULL,
    [Col_2] varchar(max) NULL,
    [Amount_2] decimal(18,2) NULL,
    [Amount_3] decimal(10,4) NOT NULL,
    [EventTimestamp_4] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_5] bit NULL DEFAULT ((0)),
    CONSTRAINT [PK_sales_Estimates] PRIMARY KEY CLUSTERED ([EstimatesId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_2 for Estimates', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Estimates', @level2type=N'COLUMN', @level2name=N'Amount_2';
GO
IF OBJECT_ID('[sales].[Proposals]', 'U') IS NOT NULL DROP TABLE [sales].[Proposals];
GO
CREATE TABLE [sales].[Proposals] (
    [ProposalsId] int IDENTITY(1,1) NOT NULL,
    [Col_1] varchar(max) NOT NULL,
    [Amount_1] decimal(18,2) NULL,
    [Amount_2] decimal(10,4) NULL,
    [EventTimestamp_3] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [Flag_4] bit NULL DEFAULT ((0)),
    [CorrelationGuid_5] uniqueidentifier NULL,
    [HashBytes_6] varbinary(max) NOT NULL,
    [CategoriesId_FK] bigint NULL,
    CONSTRAINT [PK_sales_Proposals] PRIMARY KEY CLUSTERED ([ProposalsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Proposals', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Proposals', @level2type=N'COLUMN', @level2name=N'ProposalsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_1 for Proposals', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Proposals', @level2type=N'COLUMN', @level2name=N'Amount_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute HashBytes_6 for Proposals', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Proposals', @level2type=N'COLUMN', @level2name=N'HashBytes_6';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to sales.Categories', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Proposals', @level2type=N'COLUMN', @level2name=N'CategoriesId_FK';
GO
IF OBJECT_ID('[sales].[Suppliers]', 'U') IS NOT NULL DROP TABLE [sales].[Suppliers];
GO
CREATE TABLE [sales].[Suppliers] (
    [SuppliersId] int IDENTITY(1,1) NOT NULL,
    [Amount_0] decimal(18,2) NOT NULL,
    [Amount_1] decimal(10,4) NULL,
    [EventTimestamp_2] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_3] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_4] uniqueidentifier NULL,
    [HashBytes_5] varbinary(max) NULL,
    [PayloadXml_6] xml NOT NULL,
    [StatusCode_7] int NULL,
    [CategoriesId_FK] bigint NULL,
    CONSTRAINT [PK_sales_Suppliers] PRIMARY KEY CLUSTERED ([SuppliersId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for sales.Suppliers', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Suppliers';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_0 for Suppliers', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Suppliers', @level2type=N'COLUMN', @level2name=N'Amount_0';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute HashBytes_5 for Suppliers', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Suppliers', @level2type=N'COLUMN', @level2name=N'HashBytes_5';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to sales.Categories', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Suppliers', @level2type=N'COLUMN', @level2name=N'CategoriesId_FK';
GO
IF OBJECT_ID('[sales].[Vendors]', 'U') IS NOT NULL DROP TABLE [sales].[Vendors];
GO
CREATE TABLE [sales].[Vendors] (
    [VendorsId] bigint IDENTITY(1,1) NOT NULL,
    [Amount_0] decimal(10,4) NOT NULL,
    [EventTimestamp_1] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_2] bit NULL DEFAULT ((0)),
    [CorrelationGuid_3] uniqueidentifier NOT NULL,
    [HashBytes_4] varbinary(max) NULL,
    [PayloadXml_5] xml NULL,
    [StatusCode_6] int NOT NULL,
    [Col_8] bigint NULL,
    [Name_8] nvarchar(100) NULL,
    CONSTRAINT [PK_sales_Vendors] PRIMARY KEY CLUSTERED ([VendorsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for sales.Vendors', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Vendors';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Vendors', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Vendors', @level2type=N'COLUMN', @level2name=N'VendorsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute HashBytes_4 for Vendors', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Vendors', @level2type=N'COLUMN', @level2name=N'HashBytes_4';
GO
IF OBJECT_ID('[sales].[Customers]', 'U') IS NOT NULL DROP TABLE [sales].[Customers];
GO
CREATE TABLE [sales].[Customers] (
    [CustomersId] int IDENTITY(1,1) NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [IsActive] bit NULL DEFAULT ((0)),
    [CorrelationGuid_2] uniqueidentifier NULL,
    [HashBytes_3] varbinary(max) NOT NULL,
    [PayloadXml_4] xml NULL,
    [StatusCode_5] int NULL,
    [Col_7] bigint NOT NULL,
    [Name_7] nvarchar(100) NULL,
    [Col_9] nvarchar(255) NULL,
    [Col_10] nvarchar(max) NOT NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[CustomersId])),
    [CategoriesId_FK] bigint NULL,
    CONSTRAINT [PK_sales_Customers] PRIMARY KEY CLUSTERED ([CustomersId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute HashBytes_3 for Customers', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Customers', @level2type=N'COLUMN', @level2name=N'HashBytes_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_9 for Customers', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Customers', @level2type=N'COLUMN', @level2name=N'Col_9';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Customers', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to sales.Categories', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Customers', @level2type=N'COLUMN', @level2name=N'CategoriesId_FK';
GO
IF OBJECT_ID('[sales].[Partners]', 'U') IS NOT NULL DROP TABLE [sales].[Partners];
GO
CREATE TABLE [sales].[Partners] (
    [PartnersId] int IDENTITY(1,1) NOT NULL,
    [Flag_0] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_1] uniqueidentifier NULL,
    [HashBytes_2] varbinary(max) NULL,
    [PayloadXml_3] xml NOT NULL,
    [StatusCode_4] int NULL,
    [Col_6] bigint NULL,
    [Name_6] nvarchar(100) NOT NULL,
    [Col_8] nvarchar(255) NULL,
    [Col_9] nvarchar(max) NULL,
    [Col_10] varchar(50) NOT NULL,
    [Col_11] varchar(max) NULL,
    [CategoriesId_FK] bigint NULL,
    CONSTRAINT [PK_sales_Partners] PRIMARY KEY CLUSTERED ([PartnersId] ASC),
    CONSTRAINT [UQ_sales_Partners_Flag_0] UNIQUE ([Flag_0] ASC),
    CONSTRAINT [CK_sales_Partners_PositiveStatus] CHECK ([Col_11] IS NULL OR [Flag_0] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Partners', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Partners', @level2type=N'COLUMN', @level2name=N'PartnersId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute HashBytes_2 for Partners', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Partners', @level2type=N'COLUMN', @level2name=N'HashBytes_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_8 for Partners', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Partners', @level2type=N'COLUMN', @level2name=N'Col_8';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to sales.Categories', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Partners', @level2type=N'COLUMN', @level2name=N'CategoriesId_FK';
GO
IF OBJECT_ID('[sales].[Agents]', 'U') IS NOT NULL DROP TABLE [sales].[Agents];
GO
CREATE TABLE [sales].[Agents] (
    [AgentsId] int IDENTITY(1,1) NOT NULL,
    [CorrelationGuid_0] uniqueidentifier NOT NULL,
    [HashBytes_1] varbinary(max) NULL,
    [PayloadXml_2] xml NULL,
    [StatusCode_3] int NOT NULL,
    [Col_5] bigint NULL,
    [Name_5] nvarchar(100) NULL,
    [Col_7] nvarchar(255) NOT NULL,
    [Col_8] nvarchar(max) NULL,
    [Col_9] varchar(50) NULL,
    [Col_10] varchar(max) NOT NULL,
    [Amount_10] decimal(18,2) NULL,
    [Amount_11] decimal(10,4) NULL,
    CONSTRAINT [PK_sales_Agents] PRIMARY KEY CLUSTERED ([AgentsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute HashBytes_1 for Agents', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Agents', @level2type=N'COLUMN', @level2name=N'HashBytes_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_7 for Agents', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Agents', @level2type=N'COLUMN', @level2name=N'Col_7';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_11 for Agents', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Agents', @level2type=N'COLUMN', @level2name=N'Amount_11';
GO
IF OBJECT_ID('[sales].[Notifications]', 'U') IS NOT NULL DROP TABLE [sales].[Notifications];
GO
CREATE TABLE [sales].[Notifications] (
    [NotificationsId] bigint IDENTITY(1,1) NOT NULL,
    [HashBytes_0] varbinary(max) NOT NULL,
    [PayloadXml_1] xml NULL,
    [StatusCode_2] int NULL,
    [Col_4] bigint NOT NULL,
    [Name_4] nvarchar(100) NULL,
    [CategoriesId_FK] bigint NULL,
    [ParentNotificationsId] bigint NULL,
    CONSTRAINT [PK_sales_Notifications] PRIMARY KEY CLUSTERED ([NotificationsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for sales.Notifications', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Notifications';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Notifications', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Notifications', @level2type=N'COLUMN', @level2name=N'NotificationsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute HashBytes_0 for Notifications', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Notifications', @level2type=N'COLUMN', @level2name=N'HashBytes_0';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to sales.Categories', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Notifications', @level2type=N'COLUMN', @level2name=N'CategoriesId_FK';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Hierarchical self-reference in Notifications', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Notifications', @level2type=N'COLUMN', @level2name=N'ParentNotificationsId';
GO
IF OBJECT_ID('[sales].[Messages]', 'U') IS NOT NULL DROP TABLE [sales].[Messages];
GO
CREATE TABLE [sales].[Messages] (
    [MessagesId] int IDENTITY(1,1) NOT NULL,
    [PayloadXml_0] xml NOT NULL,
    [StatusCode_1] int NULL,
    [Col_3] bigint NULL,
    [Name_3] nvarchar(100) NOT NULL,
    [Col_5] nvarchar(255) NULL,
    [Col_6] nvarchar(max) NULL,
    [CategoriesId_FK] bigint NULL,
    CONSTRAINT [PK_sales_Messages] PRIMARY KEY CLUSTERED ([MessagesId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for sales.Messages', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Messages';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_5 for Messages', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Messages', @level2type=N'COLUMN', @level2name=N'Col_5';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to sales.Categories', @level0type=N'SCHEMA', @level0name=N'sales', @level1type=N'TABLE', @level1name=N'Messages', @level2type=N'COLUMN', @level2name=N'CategoriesId_FK';
GO
IF OBJECT_ID('[inventory].[Orders]', 'U') IS NOT NULL DROP TABLE [inventory].[Orders];
GO
CREATE TABLE [inventory].[Orders] (
    [OrdersId] int IDENTITY(1,1) NOT NULL,
    [StatusCode_0] int NOT NULL,
    [Col_2] bigint NULL,
    [Name_2] nvarchar(100) NULL,
    [Col_4] nvarchar(255) NOT NULL,
    [Col_5] nvarchar(max) NULL,
    [Col_6] varchar(50) NULL,
    [Col_7] varchar(max) NOT NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[OrdersId])) PERSISTED,
    CONSTRAINT [PK_inventory_Orders] PRIMARY KEY CLUSTERED ([OrdersId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Orders', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Orders', @level2type=N'COLUMN', @level2name=N'OrdersId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_4 for Orders', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Orders', @level2type=N'COLUMN', @level2name=N'Col_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Orders', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
IF OBJECT_ID('[inventory].[Items]', 'U') IS NOT NULL DROP TABLE [inventory].[Items];
GO
CREATE TABLE [inventory].[Items] (
    [ItemsId] uniqueidentifier NOT NULL DEFAULT (newsequentialid()),
    [Col_1] bigint NOT NULL,
    [Name_1] nvarchar(100) NULL,
    [Col_3] nvarchar(255) NULL,
    [Col_4] nvarchar(max) NOT NULL,
    [Col_5] varchar(50) NULL,
    [Col_6] varchar(max) NULL,
    [Amount_6] decimal(18,2) NOT NULL,
    [Amount_7] decimal(10,4) NULL,
    [OrdersId_FK] int NULL,
    CONSTRAINT [PK_inventory_Items] PRIMARY KEY CLUSTERED ([ItemsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_3 for Items', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Items', @level2type=N'COLUMN', @level2name=N'Col_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_7 for Items', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Items', @level2type=N'COLUMN', @level2name=N'Amount_7';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to inventory.Orders', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Items', @level2type=N'COLUMN', @level2name=N'OrdersId_FK';
GO
IF OBJECT_ID('[inventory].[Transactions]', 'U') IS NOT NULL DROP TABLE [inventory].[Transactions];
GO
CREATE TABLE [inventory].[Transactions] (
    [TransactionsId] bigint IDENTITY(1,1) NOT NULL,
    [Name_0] nvarchar(100) NOT NULL,
    [Col_2] nvarchar(255) NULL,
    [Col_3] nvarchar(max) NULL,
    [Col_4] varchar(50) NOT NULL,
    [Col_5] varchar(max) NULL,
    [Amount_5] decimal(18,2) NULL,
    [Amount_6] decimal(10,4) NOT NULL,
    [EventTimestamp_7] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_8] bit NULL DEFAULT ((0)),
    [OrdersId_FK] int NULL,
    CONSTRAINT [PK_inventory_Transactions] PRIMARY KEY CLUSTERED ([TransactionsId] ASC),
    CONSTRAINT [CK_inventory_Transactions_PositiveStatus] CHECK ([Flag_8] IS NULL OR [Name_0] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Transactions', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Transactions', @level2type=N'COLUMN', @level2name=N'TransactionsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_2 for Transactions', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Transactions', @level2type=N'COLUMN', @level2name=N'Col_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_6 for Transactions', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Transactions', @level2type=N'COLUMN', @level2name=N'Amount_6';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to inventory.Orders', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Transactions', @level2type=N'COLUMN', @level2name=N'OrdersId_FK';
GO
IF OBJECT_ID('[inventory].[Batches]', 'U') IS NOT NULL DROP TABLE [inventory].[Batches];
GO
CREATE TABLE [inventory].[Batches] (
    [RowIdentifier] bigint NULL,
    [Col_1] nvarchar(255) NOT NULL,
    [Col_2] nvarchar(max) NULL,
    [Col_3] varchar(50) NULL,
    [Col_4] varchar(max) NOT NULL,
    [Amount_4] decimal(18,2) NULL,
    [Amount_5] decimal(10,4) NULL,
    [EventTimestamp_6] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [Flag_7] bit NULL DEFAULT ((0)),
    [CorrelationGuid_8] uniqueidentifier NULL,
    [HashBytes_9] varbinary(max) NOT NULL,
    CONSTRAINT [UQ_inventory_Batches_Col_1] UNIQUE ([Col_1] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for inventory.Batches', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Batches';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Legacy staging row identifier without PK constraint', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Batches', @level2type=N'COLUMN', @level2name=N'RowIdentifier';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_1 for Batches', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Batches', @level2type=N'COLUMN', @level2name=N'Col_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_5 for Batches', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Batches', @level2type=N'COLUMN', @level2name=N'Amount_5';
GO
IF OBJECT_ID('[inventory].[Categories]', 'U') IS NOT NULL DROP TABLE [inventory].[Categories];
GO
CREATE TABLE [inventory].[Categories] (
    [CategoriesId] int IDENTITY(1,1) NOT NULL,
    [Col_1] nvarchar(max) NOT NULL,
    [Col_2] varchar(50) NULL,
    [Col_3] varchar(max) NULL,
    [Amount_3] decimal(18,2) NOT NULL,
    [Amount_4] decimal(10,4) NULL,
    [EventTimestamp_5] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_6] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_7] uniqueidentifier NULL,
    [HashBytes_8] varbinary(max) NULL,
    [PayloadXml_9] xml NOT NULL,
    [StatusCode_10] int NULL,
    [ItemsId_FK] uniqueidentifier NULL,
    CONSTRAINT [PK_inventory_Categories] PRIMARY KEY CLUSTERED ([CategoriesId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for inventory.Categories', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Categories';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Categories', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Categories', @level2type=N'COLUMN', @level2name=N'CategoriesId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_4 for Categories', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Categories', @level2type=N'COLUMN', @level2name=N'Amount_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute PayloadXml_9 for Categories', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Categories', @level2type=N'COLUMN', @level2name=N'PayloadXml_9';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to inventory.Items', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Categories', @level2type=N'COLUMN', @level2name=N'ItemsId_FK';
GO
IF OBJECT_ID('[inventory].[Entries]', 'U') IS NOT NULL DROP TABLE [inventory].[Entries];
GO
CREATE TABLE [inventory].[Entries] (
    [EntriesId] int IDENTITY(1,1) NOT NULL,
    [Col_1] varchar(50) NOT NULL,
    [Col_2] varchar(max) NULL,
    [Amount_2] decimal(18,2) NULL,
    [Amount_3] decimal(10,4) NOT NULL,
    [EventTimestamp_4] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_5] bit NULL DEFAULT ((0)),
    [CorrelationGuid_6] uniqueidentifier NOT NULL,
    [HashBytes_7] varbinary(max) NULL,
    [PayloadXml_8] xml NULL,
    [StatusCode_9] int NOT NULL,
    [Col_11] bigint NULL,
    [Name_11] nvarchar(100) NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[EntriesId])),
    [CategoriesId_FK] int NULL,
    CONSTRAINT [PK_inventory_Entries] PRIMARY KEY CLUSTERED ([EntriesId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_3 for Entries', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Entries', @level2type=N'COLUMN', @level2name=N'Amount_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute PayloadXml_8 for Entries', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Entries', @level2type=N'COLUMN', @level2name=N'PayloadXml_8';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Entries', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to inventory.Categories', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Entries', @level2type=N'COLUMN', @level2name=N'CategoriesId_FK';
GO
IF OBJECT_ID('[inventory].[Records]', 'U') IS NOT NULL DROP TABLE [inventory].[Records];
GO
CREATE TABLE [inventory].[Records] (
    [RecordsId] bigint IDENTITY(1,1) NOT NULL,
    [Col_1] varchar(max) NOT NULL,
    [Amount_1] decimal(18,2) NULL,
    [Amount_2] decimal(10,4) NULL,
    [EventTimestamp_3] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [Flag_4] bit NULL DEFAULT ((0)),
    CONSTRAINT [PK_inventory_Records] PRIMARY KEY CLUSTERED ([RecordsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Records', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Records', @level2type=N'COLUMN', @level2name=N'RecordsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_2 for Records', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Records', @level2type=N'COLUMN', @level2name=N'Amount_2';
GO
IF OBJECT_ID('[inventory].[Events]', 'U') IS NOT NULL DROP TABLE [inventory].[Events];
GO
CREATE TABLE [inventory].[Events] (
    [EventsId] int IDENTITY(1,1) NOT NULL,
    [Amount_0] decimal(18,2) NOT NULL,
    [Amount_1] decimal(10,4) NULL,
    [EventTimestamp_2] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_3] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_4] uniqueidentifier NULL,
    [HashBytes_5] varbinary(max) NULL,
    [ItemsId_FK] uniqueidentifier NULL,
    CONSTRAINT [PK_inventory_Events] PRIMARY KEY CLUSTERED ([EventsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_1 for Events', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Events', @level2type=N'COLUMN', @level2name=N'Amount_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to inventory.Items', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Events', @level2type=N'COLUMN', @level2name=N'ItemsId_FK';
GO
IF OBJECT_ID('[inventory].[Profiles]', 'U') IS NOT NULL DROP TABLE [inventory].[Profiles];
GO
CREATE TABLE [inventory].[Profiles] (
    [ProfilesTenantId] int NOT NULL,
    [ProfilesId] bigint NOT NULL,
    [Amount_0] decimal(10,4) NOT NULL,
    [EventTimestamp_1] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_2] bit NULL DEFAULT ((0)),
    [CorrelationGuid_3] uniqueidentifier NOT NULL,
    [HashBytes_4] varbinary(max) NULL,
    [PayloadXml_5] xml NULL,
    [StatusCode_6] int NOT NULL,
    [ItemsId_FK] uniqueidentifier NULL,
    CONSTRAINT [PK_inventory_Profiles] PRIMARY KEY CLUSTERED ([ProfilesTenantId] ASC, [ProfilesId] ASC),
    CONSTRAINT [CK_inventory_Profiles_PositiveStatus] CHECK ([StatusCode_6] IS NULL OR [ProfilesId] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for inventory.Profiles', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Profiles';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Tenant partition identifier for Profiles', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Profiles', @level2type=N'COLUMN', @level2name=N'ProfilesTenantId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary identity key for Profiles', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Profiles', @level2type=N'COLUMN', @level2name=N'ProfilesId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_0 for Profiles', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Profiles', @level2type=N'COLUMN', @level2name=N'Amount_0';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute PayloadXml_5 for Profiles', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Profiles', @level2type=N'COLUMN', @level2name=N'PayloadXml_5';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to inventory.Items', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Profiles', @level2type=N'COLUMN', @level2name=N'ItemsId_FK';
GO
IF OBJECT_ID('[inventory].[Documents]', 'U') IS NOT NULL DROP TABLE [inventory].[Documents];
GO
CREATE TABLE [inventory].[Documents] (
    [DocumentsId] int IDENTITY(1,1) NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [IsActive] bit NULL DEFAULT ((0)),
    [CorrelationGuid_2] uniqueidentifier NULL,
    [HashBytes_3] varbinary(max) NOT NULL,
    [PayloadXml_4] xml NULL,
    [StatusCode_5] int NULL,
    [Col_7] bigint NOT NULL,
    [Name_7] nvarchar(100) NULL,
    CONSTRAINT [PK_inventory_Documents] PRIMARY KEY CLUSTERED ([DocumentsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for inventory.Documents', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Documents';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute PayloadXml_4 for Documents', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Documents', @level2type=N'COLUMN', @level2name=N'PayloadXml_4';
GO
IF OBJECT_ID('[inventory].[Contracts]', 'U') IS NOT NULL DROP TABLE [inventory].[Contracts];
GO
CREATE TABLE [inventory].[Contracts] (
    [ContractsId] bigint IDENTITY(1,1) NOT NULL,
    [Flag_0] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_1] uniqueidentifier NULL,
    [HashBytes_2] varbinary(max) NULL,
    [PayloadXml_3] xml NOT NULL,
    [StatusCode_4] int NULL,
    [Col_6] bigint NULL,
    [Name_6] nvarchar(100) NOT NULL,
    [Col_8] nvarchar(255) NULL,
    [Col_9] nvarchar(max) NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[ContractsId])) PERSISTED,
    [EntriesId_FK] int NULL,
    CONSTRAINT [PK_inventory_Contracts] PRIMARY KEY CLUSTERED ([ContractsId] ASC),
    CONSTRAINT [UQ_inventory_Contracts_Flag_0] UNIQUE ([Flag_0] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Contracts', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Contracts', @level2type=N'COLUMN', @level2name=N'ContractsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute PayloadXml_3 for Contracts', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Contracts', @level2type=N'COLUMN', @level2name=N'PayloadXml_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_9 for Contracts', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Contracts', @level2type=N'COLUMN', @level2name=N'Col_9';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Contracts', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to inventory.Entries', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Contracts', @level2type=N'COLUMN', @level2name=N'EntriesId_FK';
GO
IF OBJECT_ID('[inventory].[Shipments]', 'U') IS NOT NULL DROP TABLE [inventory].[Shipments];
GO
CREATE TABLE [inventory].[Shipments] (
    [ShipmentsId] uniqueidentifier NOT NULL DEFAULT (newsequentialid()),
    [CorrelationGuid_0] uniqueidentifier NOT NULL,
    [HashBytes_1] varbinary(max) NULL,
    [PayloadXml_2] xml NULL,
    [StatusCode_3] int NOT NULL,
    [Col_5] bigint NULL,
    [Name_5] nvarchar(100) NULL,
    [Col_7] nvarchar(255) NOT NULL,
    [Col_8] nvarchar(max) NULL,
    [Col_9] varchar(50) NULL,
    [Col_10] varchar(max) NOT NULL,
    [ContractsId_FK] bigint NULL,
    CONSTRAINT [PK_inventory_Shipments] PRIMARY KEY CLUSTERED ([ShipmentsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute PayloadXml_2 for Shipments', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Shipments', @level2type=N'COLUMN', @level2name=N'PayloadXml_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_8 for Shipments', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Shipments', @level2type=N'COLUMN', @level2name=N'Col_8';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to inventory.Contracts', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Shipments', @level2type=N'COLUMN', @level2name=N'ContractsId_FK';
GO
IF OBJECT_ID('[inventory].[Parcels]', 'U') IS NOT NULL DROP TABLE [inventory].[Parcels];
GO
CREATE TABLE [inventory].[Parcels] (
    [ParcelsId] int IDENTITY(1,1) NOT NULL,
    [HashBytes_0] varbinary(max) NOT NULL,
    [PayloadXml_1] xml NULL,
    [StatusCode_2] int NULL,
    [Col_4] bigint NOT NULL,
    [Name_4] nvarchar(100) NULL,
    [Col_6] nvarchar(255) NULL,
    [Col_7] nvarchar(max) NOT NULL,
    [Col_8] varchar(50) NULL,
    [Col_9] varchar(max) NULL,
    [Amount_9] decimal(18,2) NOT NULL,
    [Amount_10] decimal(10,4) NULL,
    CONSTRAINT [PK_inventory_Parcels] PRIMARY KEY CLUSTERED ([ParcelsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Parcels', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Parcels', @level2type=N'COLUMN', @level2name=N'ParcelsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute PayloadXml_1 for Parcels', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Parcels', @level2type=N'COLUMN', @level2name=N'PayloadXml_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_7 for Parcels', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Parcels', @level2type=N'COLUMN', @level2name=N'Col_7';
GO
IF OBJECT_ID('[inventory].[Adjustments]', 'U') IS NOT NULL DROP TABLE [inventory].[Adjustments];
GO
CREATE TABLE [inventory].[Adjustments] (
    [AdjustmentsId] int IDENTITY(1,1) NOT NULL,
    [PayloadXml_0] xml NOT NULL,
    [StatusCode_1] int NULL,
    [Col_3] bigint NULL,
    [Name_3] nvarchar(100) NOT NULL,
    [Col_5] nvarchar(255) NULL,
    [Col_6] nvarchar(max) NULL,
    [Col_7] varchar(50) NOT NULL,
    [Col_8] varchar(max) NULL,
    [Amount_8] decimal(18,2) NULL,
    [Amount_9] decimal(10,4) NOT NULL,
    [EventTimestamp_10] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_11] bit NULL DEFAULT ((0)),
    [OrdersId_FK] int NULL,
    CONSTRAINT [PK_inventory_Adjustments] PRIMARY KEY CLUSTERED ([AdjustmentsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for inventory.Adjustments', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Adjustments';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute PayloadXml_0 for Adjustments', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Adjustments', @level2type=N'COLUMN', @level2name=N'PayloadXml_0';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_6 for Adjustments', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Adjustments', @level2type=N'COLUMN', @level2name=N'Col_6';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute EventTimestamp_10 for Adjustments', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Adjustments', @level2type=N'COLUMN', @level2name=N'EventTimestamp_10';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to inventory.Orders', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Adjustments', @level2type=N'COLUMN', @level2name=N'OrdersId_FK';
GO
IF OBJECT_ID('[inventory].[Allocations]', 'U') IS NOT NULL DROP TABLE [inventory].[Allocations];
GO
CREATE TABLE [inventory].[Allocations] (
    [AllocationsId] bigint IDENTITY(1,1) NOT NULL,
    [StatusCode_0] int NOT NULL,
    [Col_2] bigint NULL,
    [Name_2] nvarchar(100) NULL,
    [Col_4] nvarchar(255) NOT NULL,
    [Col_5] nvarchar(max) NULL,
    [ContractsId_FK] bigint NULL,
    CONSTRAINT [PK_inventory_Allocations] PRIMARY KEY CLUSTERED ([AllocationsId] ASC),
    CONSTRAINT [CK_inventory_Allocations_PositiveStatus] CHECK ([Col_5] IS NULL OR [StatusCode_0] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for inventory.Allocations', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Allocations';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Allocations', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Allocations', @level2type=N'COLUMN', @level2name=N'AllocationsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_5 for Allocations', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Allocations', @level2type=N'COLUMN', @level2name=N'Col_5';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to inventory.Contracts', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Allocations', @level2type=N'COLUMN', @level2name=N'ContractsId_FK';
GO
IF OBJECT_ID('[inventory].[Schedules]', 'U') IS NOT NULL DROP TABLE [inventory].[Schedules];
GO
CREATE TABLE [inventory].[Schedules] (
    [SchedulesId] int IDENTITY(1,1) NOT NULL,
    [Col_1] bigint NOT NULL,
    [Name_1] nvarchar(100) NULL,
    [Col_3] nvarchar(255) NULL,
    [Col_4] nvarchar(max) NOT NULL,
    [Col_5] varchar(50) NULL,
    [Col_6] varchar(max) NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[SchedulesId])),
    CONSTRAINT [PK_inventory_Schedules] PRIMARY KEY CLUSTERED ([SchedulesId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_4 for Schedules', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Schedules', @level2type=N'COLUMN', @level2name=N'Col_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Schedules', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
IF OBJECT_ID('[inventory].[Metrics]', 'U') IS NOT NULL DROP TABLE [inventory].[Metrics];
GO
CREATE TABLE [inventory].[Metrics] (
    [MetricsId] int IDENTITY(1,1) NOT NULL,
    [Name_0] nvarchar(100) NOT NULL,
    [Col_2] nvarchar(255) NULL,
    [Col_3] nvarchar(max) NULL,
    [Col_4] varchar(50) NOT NULL,
    [Col_5] varchar(max) NULL,
    [Amount_5] decimal(18,2) NULL,
    [Amount_6] decimal(10,4) NOT NULL,
    [TransactionsId_FK] bigint NULL,
    CONSTRAINT [PK_inventory_Metrics] PRIMARY KEY CLUSTERED ([MetricsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Metrics', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Metrics', @level2type=N'COLUMN', @level2name=N'MetricsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_3 for Metrics', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Metrics', @level2type=N'COLUMN', @level2name=N'Col_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to inventory.Transactions', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Metrics', @level2type=N'COLUMN', @level2name=N'TransactionsId_FK';
GO
IF OBJECT_ID('[inventory].[Parameters]', 'U') IS NOT NULL DROP TABLE [inventory].[Parameters];
GO
CREATE TABLE [inventory].[Parameters] (
    [ParametersId] int IDENTITY(1,1) NOT NULL,
    [Col_1] nvarchar(255) NOT NULL,
    [Col_2] nvarchar(max) NULL,
    [Col_3] varchar(50) NULL,
    [Col_4] varchar(max) NOT NULL,
    [Amount_4] decimal(18,2) NULL,
    [Amount_5] decimal(10,4) NULL,
    [EventTimestamp_6] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [Flag_7] bit NULL DEFAULT ((0)),
    [MetricsId_FK] int NULL,
    CONSTRAINT [PK_inventory_Parameters] PRIMARY KEY CLUSTERED ([ParametersId] ASC),
    CONSTRAINT [UQ_inventory_Parameters_Col_1] UNIQUE ([Col_1] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_2 for Parameters', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Parameters', @level2type=N'COLUMN', @level2name=N'Col_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute EventTimestamp_6 for Parameters', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Parameters', @level2type=N'COLUMN', @level2name=N'EventTimestamp_6';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to inventory.Metrics', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Parameters', @level2type=N'COLUMN', @level2name=N'MetricsId_FK';
GO
IF OBJECT_ID('[inventory].[Settings]', 'U') IS NOT NULL DROP TABLE [inventory].[Settings];
GO
CREATE TABLE [inventory].[Settings] (
    [SettingsId] bigint IDENTITY(1,1) NOT NULL,
    [Col_1] nvarchar(max) NOT NULL,
    [Col_2] varchar(50) NULL,
    [Col_3] varchar(max) NULL,
    [Amount_3] decimal(18,2) NOT NULL,
    [Amount_4] decimal(10,4) NULL,
    [EventTimestamp_5] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_6] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_7] uniqueidentifier NULL,
    [HashBytes_8] varbinary(max) NULL,
    CONSTRAINT [PK_inventory_Settings] PRIMARY KEY CLUSTERED ([SettingsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for inventory.Settings', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Settings';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Settings', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Settings', @level2type=N'COLUMN', @level2name=N'SettingsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_1 for Settings', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Settings', @level2type=N'COLUMN', @level2name=N'Col_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute EventTimestamp_5 for Settings', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Settings', @level2type=N'COLUMN', @level2name=N'EventTimestamp_5';
GO
IF OBJECT_ID('[inventory].[Snapshots]', 'U') IS NOT NULL DROP TABLE [inventory].[Snapshots];
GO
CREATE TABLE [inventory].[Snapshots] (
    [SnapshotsId] int IDENTITY(1,1) NOT NULL,
    [Col_1] varchar(50) NOT NULL,
    [Col_2] varchar(max) NULL,
    [Amount_2] decimal(18,2) NULL,
    [Amount_3] decimal(10,4) NOT NULL,
    [EventTimestamp_4] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_5] bit NULL DEFAULT ((0)),
    [CorrelationGuid_6] uniqueidentifier NOT NULL,
    [HashBytes_7] varbinary(max) NULL,
    [PayloadXml_8] xml NULL,
    [StatusCode_9] int NOT NULL,
    [ParcelsId_FK] int NULL,
    CONSTRAINT [PK_inventory_Snapshots] PRIMARY KEY CLUSTERED ([SnapshotsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for inventory.Snapshots', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Snapshots';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute EventTimestamp_4 for Snapshots', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Snapshots', @level2type=N'COLUMN', @level2name=N'EventTimestamp_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute StatusCode_9 for Snapshots', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Snapshots', @level2type=N'COLUMN', @level2name=N'StatusCode_9';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to inventory.Parcels', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Snapshots', @level2type=N'COLUMN', @level2name=N'ParcelsId_FK';
GO
IF OBJECT_ID('[inventory].[Audits]', 'U') IS NOT NULL DROP TABLE [inventory].[Audits];
GO
CREATE TABLE [inventory].[Audits] (
    [AuditsId] int IDENTITY(1,1) NOT NULL,
    [Col_1] varchar(max) NOT NULL,
    [Amount_1] decimal(18,2) NULL,
    [Amount_2] decimal(10,4) NULL,
    [EventTimestamp_3] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [Flag_4] bit NULL DEFAULT ((0)),
    [CorrelationGuid_5] uniqueidentifier NULL,
    [HashBytes_6] varbinary(max) NOT NULL,
    [PayloadXml_7] xml NULL,
    [StatusCode_8] int NULL,
    [Col_10] bigint NOT NULL,
    [Name_10] nvarchar(100) NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[AuditsId])) PERSISTED,
    [ContractsId_FK] bigint NULL,
    CONSTRAINT [PK_inventory_Audits] PRIMARY KEY CLUSTERED ([AuditsId] ASC),
    CONSTRAINT [CK_inventory_Audits_PositiveStatus] CHECK ([TotalWithTax] IS NULL OR [Col_1] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Audits', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Audits', @level2type=N'COLUMN', @level2name=N'AuditsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute EventTimestamp_3 for Audits', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Audits', @level2type=N'COLUMN', @level2name=N'EventTimestamp_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute StatusCode_8 for Audits', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Audits', @level2type=N'COLUMN', @level2name=N'StatusCode_8';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Audits', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to inventory.Contracts', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Audits', @level2type=N'COLUMN', @level2name=N'ContractsId_FK';
GO
IF OBJECT_ID('[inventory].[Ledgers]', 'U') IS NOT NULL DROP TABLE [inventory].[Ledgers];
GO
CREATE TABLE [inventory].[Ledgers] (
    [LedgersId] uniqueidentifier NOT NULL DEFAULT (newsequentialid()),
    [Amount_0] decimal(18,2) NOT NULL,
    [Amount_1] decimal(10,4) NULL,
    [EventTimestamp_2] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_3] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_4] uniqueidentifier NULL,
    [HashBytes_5] varbinary(max) NULL,
    [PayloadXml_6] xml NOT NULL,
    [StatusCode_7] int NULL,
    [Col_9] bigint NULL,
    [Name_9] nvarchar(100) NOT NULL,
    [Col_11] nvarchar(255) NULL,
    [Col_12] nvarchar(max) NULL,
    CONSTRAINT [PK_inventory_Ledgers] PRIMARY KEY CLUSTERED ([LedgersId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute EventTimestamp_2 for Ledgers', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Ledgers', @level2type=N'COLUMN', @level2name=N'EventTimestamp_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute StatusCode_7 for Ledgers', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Ledgers', @level2type=N'COLUMN', @level2name=N'StatusCode_7';
GO
IF OBJECT_ID('[inventory].[Accounts]', 'U') IS NOT NULL DROP TABLE [inventory].[Accounts];
GO
CREATE TABLE [inventory].[Accounts] (
    [AccountsId] bigint IDENTITY(1,1) NOT NULL,
    [Amount_0] decimal(10,4) NOT NULL,
    [EventTimestamp_1] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_2] bit NULL DEFAULT ((0)),
    [CorrelationGuid_3] uniqueidentifier NOT NULL,
    [HashBytes_4] varbinary(max) NULL,
    [EntriesId_FK] int NULL,
    CONSTRAINT [PK_inventory_Accounts] PRIMARY KEY CLUSTERED ([AccountsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Accounts', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Accounts', @level2type=N'COLUMN', @level2name=N'AccountsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute EventTimestamp_1 for Accounts', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Accounts', @level2type=N'COLUMN', @level2name=N'EventTimestamp_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to inventory.Entries', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Accounts', @level2type=N'COLUMN', @level2name=N'EntriesId_FK';
GO
IF OBJECT_ID('[inventory].[Vouchers]', 'U') IS NOT NULL DROP TABLE [inventory].[Vouchers];
GO
CREATE TABLE [inventory].[Vouchers] (
    [VouchersId] int IDENTITY(1,1) NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [IsActive] bit NULL DEFAULT ((0)),
    [CorrelationGuid_2] uniqueidentifier NULL,
    [HashBytes_3] varbinary(max) NOT NULL,
    [PayloadXml_4] xml NULL,
    [StatusCode_5] int NULL,
    [TransactionsId_FK] bigint NULL,
    CONSTRAINT [PK_inventory_Vouchers] PRIMARY KEY CLUSTERED ([VouchersId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for inventory.Vouchers', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Vouchers';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute CreatedAtUtc for Vouchers', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Vouchers', @level2type=N'COLUMN', @level2name=N'CreatedAtUtc';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute StatusCode_5 for Vouchers', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Vouchers', @level2type=N'COLUMN', @level2name=N'StatusCode_5';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to inventory.Transactions', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Vouchers', @level2type=N'COLUMN', @level2name=N'TransactionsId_FK';
GO
IF OBJECT_ID('[inventory].[Settlements]', 'U') IS NOT NULL DROP TABLE [inventory].[Settlements];
GO
CREATE TABLE [inventory].[Settlements] (
    [SettlementsId] int IDENTITY(1,1) NOT NULL,
    [Flag_0] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_1] uniqueidentifier NULL,
    [HashBytes_2] varbinary(max) NULL,
    [PayloadXml_3] xml NOT NULL,
    [StatusCode_4] int NULL,
    [Col_6] bigint NULL,
    [Name_6] nvarchar(100) NOT NULL,
    CONSTRAINT [PK_inventory_Settlements] PRIMARY KEY CLUSTERED ([SettlementsId] ASC),
    CONSTRAINT [UQ_inventory_Settlements_Flag_0] UNIQUE ([Flag_0] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for inventory.Settlements', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Settlements';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Settlements', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Settlements', @level2type=N'COLUMN', @level2name=N'SettlementsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute StatusCode_4 for Settlements', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Settlements', @level2type=N'COLUMN', @level2name=N'StatusCode_4';
GO
IF OBJECT_ID('[inventory].[Disputes]', 'U') IS NOT NULL DROP TABLE [inventory].[Disputes];
GO
CREATE TABLE [inventory].[Disputes] (
    [DisputesId] int IDENTITY(1,1) NOT NULL,
    [CorrelationGuid_0] uniqueidentifier NOT NULL,
    [HashBytes_1] varbinary(max) NULL,
    [PayloadXml_2] xml NULL,
    [StatusCode_3] int NOT NULL,
    [Col_5] bigint NULL,
    [Name_5] nvarchar(100) NULL,
    [Col_7] nvarchar(255) NOT NULL,
    [Col_8] nvarchar(max) NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[DisputesId])),
    [VouchersId_FK] int NULL,
    CONSTRAINT [PK_inventory_Disputes] PRIMARY KEY CLUSTERED ([DisputesId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute StatusCode_3 for Disputes', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Disputes', @level2type=N'COLUMN', @level2name=N'StatusCode_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Disputes', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to inventory.Vouchers', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Disputes', @level2type=N'COLUMN', @level2name=N'VouchersId_FK';
GO
IF OBJECT_ID('[inventory].[Invoices]', 'U') IS NOT NULL DROP TABLE [inventory].[Invoices];
GO
CREATE TABLE [inventory].[Invoices] (
    [InvoicesId] bigint IDENTITY(1,1) NOT NULL,
    [HashBytes_0] varbinary(max) NOT NULL,
    [PayloadXml_1] xml NULL,
    [StatusCode_2] int NULL,
    [Col_4] bigint NOT NULL,
    [Name_4] nvarchar(100) NULL,
    [Col_6] nvarchar(255) NULL,
    [Col_7] nvarchar(max) NOT NULL,
    [Col_8] varchar(50) NULL,
    [Col_9] varchar(max) NULL,
    [AccountsId_FK] bigint NULL,
    CONSTRAINT [PK_inventory_Invoices] PRIMARY KEY CLUSTERED ([InvoicesId] ASC),
    CONSTRAINT [CK_inventory_Invoices_PositiveStatus] CHECK ([Col_9] IS NULL OR [HashBytes_0] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Invoices', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Invoices', @level2type=N'COLUMN', @level2name=N'InvoicesId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute StatusCode_2 for Invoices', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Invoices', @level2type=N'COLUMN', @level2name=N'StatusCode_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_8 for Invoices', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Invoices', @level2type=N'COLUMN', @level2name=N'Col_8';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to inventory.Accounts', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Invoices', @level2type=N'COLUMN', @level2name=N'AccountsId_FK';
GO
IF OBJECT_ID('[inventory].[Statements]', 'U') IS NOT NULL DROP TABLE [inventory].[Statements];
GO
CREATE TABLE [inventory].[Statements] (
    [StatementsId] int IDENTITY(1,1) NOT NULL,
    [PayloadXml_0] xml NOT NULL,
    [StatusCode_1] int NULL,
    [Col_3] bigint NULL,
    [Name_3] nvarchar(100) NOT NULL,
    [Col_5] nvarchar(255) NULL,
    [Col_6] nvarchar(max) NULL,
    [Col_7] varchar(50) NOT NULL,
    [Col_8] varchar(max) NULL,
    [Amount_8] decimal(18,2) NULL,
    [Amount_9] decimal(10,4) NOT NULL,
    CONSTRAINT [PK_inventory_Statements] PRIMARY KEY CLUSTERED ([StatementsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute StatusCode_1 for Statements', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Statements', @level2type=N'COLUMN', @level2name=N'StatusCode_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_7 for Statements', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Statements', @level2type=N'COLUMN', @level2name=N'Col_7';
GO
IF OBJECT_ID('[inventory].[Receipts]', 'U') IS NOT NULL DROP TABLE [inventory].[Receipts];
GO
CREATE TABLE [inventory].[Receipts] (
    [ReceiptsId] int IDENTITY(1,1) NOT NULL,
    [StatusCode_0] int NOT NULL,
    [Col_2] bigint NULL,
    [Name_2] nvarchar(100) NULL,
    [Col_4] nvarchar(255) NOT NULL,
    [Col_5] nvarchar(max) NULL,
    [Col_6] varchar(50) NULL,
    [Col_7] varchar(max) NOT NULL,
    [Amount_7] decimal(18,2) NULL,
    [Amount_8] decimal(10,4) NULL,
    [EventTimestamp_9] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [Flag_10] bit NULL DEFAULT ((0)),
    [AuditsId_FK] int NULL,
    [ParentReceiptsId] int NULL,
    CONSTRAINT [PK_inventory_Receipts] PRIMARY KEY CLUSTERED ([ReceiptsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for inventory.Receipts', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Receipts';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Receipts', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Receipts', @level2type=N'COLUMN', @level2name=N'ReceiptsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute StatusCode_0 for Receipts', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Receipts', @level2type=N'COLUMN', @level2name=N'StatusCode_0';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_6 for Receipts', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Receipts', @level2type=N'COLUMN', @level2name=N'Col_6';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Flag_10 for Receipts', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Receipts', @level2type=N'COLUMN', @level2name=N'Flag_10';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to inventory.Audits', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Receipts', @level2type=N'COLUMN', @level2name=N'AuditsId_FK';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Hierarchical self-reference in Receipts', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Receipts', @level2type=N'COLUMN', @level2name=N'ParentReceiptsId';
GO
IF OBJECT_ID('[inventory].[Discounts]', 'U') IS NOT NULL DROP TABLE [inventory].[Discounts];
GO
CREATE TABLE [inventory].[Discounts] (
    [DiscountsId] int IDENTITY(1,1) NOT NULL,
    [Col_1] bigint NOT NULL,
    [Name_1] nvarchar(100) NULL,
    [Col_3] nvarchar(255) NULL,
    [Col_4] nvarchar(max) NOT NULL,
    [Col_5] varchar(50) NULL,
    [Col_6] varchar(max) NULL,
    [Amount_6] decimal(18,2) NOT NULL,
    [Amount_7] decimal(10,4) NULL,
    [EventTimestamp_8] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_9] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_10] uniqueidentifier NULL,
    [HashBytes_11] varbinary(max) NULL,
    [SnapshotsId_FK] int NULL,
    CONSTRAINT [PK_inventory_Discounts] PRIMARY KEY CLUSTERED ([DiscountsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for inventory.Discounts', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Discounts';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_5 for Discounts', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Discounts', @level2type=N'COLUMN', @level2name=N'Col_5';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Flag_9 for Discounts', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Discounts', @level2type=N'COLUMN', @level2name=N'Flag_9';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to inventory.Snapshots', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Discounts', @level2type=N'COLUMN', @level2name=N'SnapshotsId_FK';
GO
IF OBJECT_ID('[inventory].[Coupons]', 'U') IS NOT NULL DROP TABLE [inventory].[Coupons];
GO
CREATE TABLE [inventory].[Coupons] (
    [CouponsId] bigint IDENTITY(1,1) NOT NULL,
    [Name_0] nvarchar(100) NOT NULL,
    [Col_2] nvarchar(255) NULL,
    [Col_3] nvarchar(max) NULL,
    [Col_4] varchar(50) NOT NULL,
    [Col_5] varchar(max) NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[CouponsId])) PERSISTED,
    CONSTRAINT [PK_inventory_Coupons] PRIMARY KEY CLUSTERED ([CouponsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Coupons', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Coupons', @level2type=N'COLUMN', @level2name=N'CouponsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_4 for Coupons', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Coupons', @level2type=N'COLUMN', @level2name=N'Col_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Coupons', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
IF OBJECT_ID('[inventory].[Promotions]', 'U') IS NOT NULL DROP TABLE [inventory].[Promotions];
GO
CREATE TABLE [inventory].[Promotions] (
    [PromotionsId] uniqueidentifier NOT NULL DEFAULT (newsequentialid()),
    [Col_1] nvarchar(255) NOT NULL,
    [Col_2] nvarchar(max) NULL,
    [Col_3] varchar(50) NULL,
    [Col_4] varchar(max) NOT NULL,
    [Amount_4] decimal(18,2) NULL,
    [Amount_5] decimal(10,4) NULL,
    [ParametersId_FK] int NULL,
    CONSTRAINT [PK_inventory_Promotions] PRIMARY KEY CLUSTERED ([PromotionsId] ASC),
    CONSTRAINT [UQ_inventory_Promotions_Col_1] UNIQUE ([Col_1] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_3 for Promotions', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Promotions', @level2type=N'COLUMN', @level2name=N'Col_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to inventory.Parameters', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Promotions', @level2type=N'COLUMN', @level2name=N'ParametersId_FK';
GO
IF OBJECT_ID('[inventory].[Quotes]', 'U') IS NOT NULL DROP TABLE [inventory].[Quotes];
GO
CREATE TABLE [inventory].[Quotes] (
    [QuotesId] int IDENTITY(1,1) NOT NULL,
    [Col_1] nvarchar(max) NOT NULL,
    [Col_2] varchar(50) NULL,
    [Col_3] varchar(max) NULL,
    [Amount_3] decimal(18,2) NOT NULL,
    [Amount_4] decimal(10,4) NULL,
    [EventTimestamp_5] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_6] bit NOT NULL DEFAULT ((0)),
    [MetricsId_FK] int NULL,
    CONSTRAINT [PK_inventory_Quotes] PRIMARY KEY CLUSTERED ([QuotesId] ASC),
    CONSTRAINT [CK_inventory_Quotes_PositiveStatus] CHECK ([Flag_6] IS NULL OR [Col_1] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Quotes', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Quotes', @level2type=N'COLUMN', @level2name=N'QuotesId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_2 for Quotes', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Quotes', @level2type=N'COLUMN', @level2name=N'Col_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Flag_6 for Quotes', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Quotes', @level2type=N'COLUMN', @level2name=N'Flag_6';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to inventory.Metrics', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Quotes', @level2type=N'COLUMN', @level2name=N'MetricsId_FK';
GO
IF OBJECT_ID('[inventory].[Estimates]', 'U') IS NOT NULL DROP TABLE [inventory].[Estimates];
GO
CREATE TABLE [inventory].[Estimates] (
    [EstimatesTenantId] int NOT NULL,
    [EstimatesId] bigint NOT NULL,
    [Col_1] varchar(50) NOT NULL,
    [Col_2] varchar(max) NULL,
    [Amount_2] decimal(18,2) NULL,
    [Amount_3] decimal(10,4) NOT NULL,
    [EventTimestamp_4] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_5] bit NULL DEFAULT ((0)),
    [CorrelationGuid_6] uniqueidentifier NOT NULL,
    [HashBytes_7] varbinary(max) NULL,
    CONSTRAINT [PK_inventory_Estimates] PRIMARY KEY CLUSTERED ([EstimatesTenantId] ASC, [EstimatesId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for inventory.Estimates', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Estimates';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_1 for Estimates', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Estimates', @level2type=N'COLUMN', @level2name=N'Col_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Flag_5 for Estimates', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Estimates', @level2type=N'COLUMN', @level2name=N'Flag_5';
GO
IF OBJECT_ID('[inventory].[Proposals]', 'U') IS NOT NULL DROP TABLE [inventory].[Proposals];
GO
CREATE TABLE [inventory].[Proposals] (
    [ProposalsId] bigint IDENTITY(1,1) NOT NULL,
    [Col_1] varchar(max) NOT NULL,
    [Amount_1] decimal(18,2) NULL,
    [Amount_2] decimal(10,4) NULL,
    [EventTimestamp_3] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [Flag_4] bit NULL DEFAULT ((0)),
    [CorrelationGuid_5] uniqueidentifier NULL,
    [HashBytes_6] varbinary(max) NOT NULL,
    [PayloadXml_7] xml NULL,
    [StatusCode_8] int NULL,
    [MetricsId_FK] int NULL,
    CONSTRAINT [PK_inventory_Proposals] PRIMARY KEY CLUSTERED ([ProposalsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for inventory.Proposals', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Proposals';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Proposals', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Proposals', @level2type=N'COLUMN', @level2name=N'ProposalsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Flag_4 for Proposals', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Proposals', @level2type=N'COLUMN', @level2name=N'Flag_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to inventory.Metrics', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Proposals', @level2type=N'COLUMN', @level2name=N'MetricsId_FK';
GO
IF OBJECT_ID('[inventory].[Suppliers]', 'U') IS NOT NULL DROP TABLE [inventory].[Suppliers];
GO
CREATE TABLE [inventory].[Suppliers] (
    [SuppliersId] int IDENTITY(1,1) NOT NULL,
    [Amount_0] decimal(18,2) NOT NULL,
    [Amount_1] decimal(10,4) NULL,
    [EventTimestamp_2] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_3] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_4] uniqueidentifier NULL,
    [HashBytes_5] varbinary(max) NULL,
    [PayloadXml_6] xml NOT NULL,
    [StatusCode_7] int NULL,
    [Col_9] bigint NULL,
    [Name_9] nvarchar(100) NOT NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[SuppliersId])),
    [SchedulesId_FK] int NULL,
    CONSTRAINT [PK_inventory_Suppliers] PRIMARY KEY CLUSTERED ([SuppliersId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Flag_3 for Suppliers', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Suppliers', @level2type=N'COLUMN', @level2name=N'Flag_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_9 for Suppliers', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Suppliers', @level2type=N'COLUMN', @level2name=N'Col_9';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Suppliers', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to inventory.Schedules', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Suppliers', @level2type=N'COLUMN', @level2name=N'SchedulesId_FK';
GO
IF OBJECT_ID('[inventory].[Vendors]', 'U') IS NOT NULL DROP TABLE [inventory].[Vendors];
GO
CREATE TABLE [inventory].[Vendors] (
    [VendorsId] int IDENTITY(1,1) NOT NULL,
    [Amount_0] decimal(10,4) NOT NULL,
    [EventTimestamp_1] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_2] bit NULL DEFAULT ((0)),
    [CorrelationGuid_3] uniqueidentifier NOT NULL,
    [HashBytes_4] varbinary(max) NULL,
    [PayloadXml_5] xml NULL,
    [StatusCode_6] int NOT NULL,
    [Col_8] bigint NULL,
    [Name_8] nvarchar(100) NULL,
    [Col_10] nvarchar(255) NOT NULL,
    [Col_11] nvarchar(max) NULL,
    CONSTRAINT [PK_inventory_Vendors] PRIMARY KEY CLUSTERED ([VendorsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Vendors', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Vendors', @level2type=N'COLUMN', @level2name=N'VendorsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Flag_2 for Vendors', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Vendors', @level2type=N'COLUMN', @level2name=N'Flag_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_8 for Vendors', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Vendors', @level2type=N'COLUMN', @level2name=N'Col_8';
GO
IF OBJECT_ID('[inventory].[Customers]', 'U') IS NOT NULL DROP TABLE [inventory].[Customers];
GO
CREATE TABLE [inventory].[Customers] (
    [CustomersId] int IDENTITY(1,1) NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [IsActive] bit NULL DEFAULT ((0)),
    [CorrelationGuid_2] uniqueidentifier NULL,
    [HashBytes_3] varbinary(max) NOT NULL,
    [PayloadXml_4] xml NULL,
    [StatusCode_5] int NULL,
    [Col_7] bigint NOT NULL,
    [Name_7] nvarchar(100) NULL,
    [Col_9] nvarchar(255) NULL,
    [Col_10] nvarchar(max) NOT NULL,
    [Col_11] varchar(50) NULL,
    [Col_12] varchar(max) NULL,
    [AdjustmentsId_FK] int NULL,
    CONSTRAINT [PK_inventory_Customers] PRIMARY KEY CLUSTERED ([CustomersId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute IsActive for Customers', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Customers', @level2type=N'COLUMN', @level2name=N'IsActive';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_7 for Customers', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Customers', @level2type=N'COLUMN', @level2name=N'Col_7';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_12 for Customers', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Customers', @level2type=N'COLUMN', @level2name=N'Col_12';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to inventory.Adjustments', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Customers', @level2type=N'COLUMN', @level2name=N'AdjustmentsId_FK';
GO
IF OBJECT_ID('[inventory].[Partners]', 'U') IS NOT NULL DROP TABLE [inventory].[Partners];
GO
CREATE TABLE [inventory].[Partners] (
    [PartnersId] bigint IDENTITY(1,1) NOT NULL,
    [Flag_0] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_1] uniqueidentifier NULL,
    [HashBytes_2] varbinary(max) NULL,
    [PayloadXml_3] xml NOT NULL,
    [StatusCode_4] int NULL,
    [ParcelsId_FK] int NULL,
    CONSTRAINT [PK_inventory_Partners] PRIMARY KEY CLUSTERED ([PartnersId] ASC),
    CONSTRAINT [UQ_inventory_Partners_Flag_0] UNIQUE ([Flag_0] ASC),
    CONSTRAINT [CK_inventory_Partners_PositiveStatus] CHECK ([StatusCode_4] IS NULL OR [Flag_0] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for inventory.Partners', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Partners';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Partners', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Partners', @level2type=N'COLUMN', @level2name=N'PartnersId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Flag_0 for Partners', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Partners', @level2type=N'COLUMN', @level2name=N'Flag_0';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to inventory.Parcels', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Partners', @level2type=N'COLUMN', @level2name=N'ParcelsId_FK';
GO
IF OBJECT_ID('[inventory].[Agents]', 'U') IS NOT NULL DROP TABLE [inventory].[Agents];
GO
CREATE TABLE [inventory].[Agents] (
    [AgentsId] int IDENTITY(1,1) NOT NULL,
    [CorrelationGuid_0] uniqueidentifier NOT NULL,
    [HashBytes_1] varbinary(max) NULL,
    [PayloadXml_2] xml NULL,
    [StatusCode_3] int NOT NULL,
    [Col_5] bigint NULL,
    [Name_5] nvarchar(100) NULL,
    [Cross_sales_CategoriesId] bigint NULL,
    CONSTRAINT [PK_inventory_Agents] PRIMARY KEY CLUSTERED ([AgentsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for inventory.Agents', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Agents';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_5 for Agents', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Agents', @level2type=N'COLUMN', @level2name=N'Col_5';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Cross-domain link to sales.Categories', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Agents', @level2type=N'COLUMN', @level2name=N'Cross_sales_CategoriesId';
GO
IF OBJECT_ID('[inventory].[Notifications]', 'U') IS NOT NULL DROP TABLE [inventory].[Notifications];
GO
CREATE TABLE [inventory].[Notifications] (
    [NotificationsId] int IDENTITY(1,1) NOT NULL,
    [HashBytes_0] varbinary(max) NOT NULL,
    [PayloadXml_1] xml NULL,
    [StatusCode_2] int NULL,
    [Col_4] bigint NOT NULL,
    [Name_4] nvarchar(100) NULL,
    [Col_6] nvarchar(255) NULL,
    [Col_7] nvarchar(max) NOT NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[NotificationsId])) PERSISTED,
    [ContractsId_FK] bigint NULL,
    CONSTRAINT [PK_inventory_Notifications] PRIMARY KEY CLUSTERED ([NotificationsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Notifications', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Notifications', @level2type=N'COLUMN', @level2name=N'NotificationsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_4 for Notifications', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Notifications', @level2type=N'COLUMN', @level2name=N'Col_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Notifications', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to inventory.Contracts', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Notifications', @level2type=N'COLUMN', @level2name=N'ContractsId_FK';
GO
IF OBJECT_ID('[inventory].[Messages]', 'U') IS NOT NULL DROP TABLE [inventory].[Messages];
GO
CREATE TABLE [inventory].[Messages] (
    [MessagesId] uniqueidentifier NOT NULL DEFAULT (newsequentialid()),
    [PayloadXml_0] xml NOT NULL,
    [StatusCode_1] int NULL,
    [Col_3] bigint NULL,
    [Name_3] nvarchar(100) NOT NULL,
    [Col_5] nvarchar(255) NULL,
    [Col_6] nvarchar(max) NULL,
    [Col_7] varchar(50) NOT NULL,
    [Col_8] varchar(max) NULL,
    [DocumentsId_FK] int NULL,
    CONSTRAINT [PK_inventory_Messages] PRIMARY KEY CLUSTERED ([MessagesId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_3 for Messages', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Messages', @level2type=N'COLUMN', @level2name=N'Col_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_8 for Messages', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Messages', @level2type=N'COLUMN', @level2name=N'Col_8';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to inventory.Documents', @level0type=N'SCHEMA', @level0name=N'inventory', @level1type=N'TABLE', @level1name=N'Messages', @level2type=N'COLUMN', @level2name=N'DocumentsId_FK';
GO
IF OBJECT_ID('[hr].[Orders]', 'U') IS NOT NULL DROP TABLE [hr].[Orders];
GO
CREATE TABLE [hr].[Orders] (
    [OrdersId] bigint IDENTITY(1,1) NOT NULL,
    [StatusCode_0] int NOT NULL,
    [Col_2] bigint NULL,
    [Name_2] nvarchar(100) NULL,
    [Col_4] nvarchar(255) NOT NULL,
    [Col_5] nvarchar(max) NULL,
    [Col_6] varchar(50) NULL,
    [Col_7] varchar(max) NOT NULL,
    [Amount_7] decimal(18,2) NULL,
    [Amount_8] decimal(10,4) NULL,
    CONSTRAINT [PK_hr_Orders] PRIMARY KEY CLUSTERED ([OrdersId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Orders', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Orders', @level2type=N'COLUMN', @level2name=N'OrdersId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_2 for Orders', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Orders', @level2type=N'COLUMN', @level2name=N'Col_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_7 for Orders', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Orders', @level2type=N'COLUMN', @level2name=N'Col_7';
GO
IF OBJECT_ID('[hr].[Items]', 'U') IS NOT NULL DROP TABLE [hr].[Items];
GO
CREATE TABLE [hr].[Items] (
    [ItemsId] int IDENTITY(1,1) NOT NULL,
    [Col_1] bigint NOT NULL,
    [Name_1] nvarchar(100) NULL,
    [Col_3] nvarchar(255) NULL,
    [Col_4] nvarchar(max) NOT NULL,
    [Col_5] varchar(50) NULL,
    [Col_6] varchar(max) NULL,
    [Amount_6] decimal(18,2) NOT NULL,
    [Amount_7] decimal(10,4) NULL,
    [EventTimestamp_8] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_9] bit NOT NULL DEFAULT ((0)),
    [OrdersId_FK] bigint NULL,
    CONSTRAINT [PK_hr_Items] PRIMARY KEY CLUSTERED ([ItemsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for hr.Items', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Items';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_1 for Items', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Items', @level2type=N'COLUMN', @level2name=N'Col_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_6 for Items', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Items', @level2type=N'COLUMN', @level2name=N'Col_6';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to hr.Orders', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Items', @level2type=N'COLUMN', @level2name=N'OrdersId_FK';
GO
IF OBJECT_ID('[hr].[Transactions]', 'U') IS NOT NULL DROP TABLE [hr].[Transactions];
GO
CREATE TABLE [hr].[Transactions] (
    [TransactionsId] int IDENTITY(1,1) NOT NULL,
    [Name_0] nvarchar(100) NOT NULL,
    [Col_2] nvarchar(255) NULL,
    [Col_3] nvarchar(max) NULL,
    [Col_4] varchar(50) NOT NULL,
    [Col_5] varchar(max) NULL,
    [Amount_5] decimal(18,2) NULL,
    [Amount_6] decimal(10,4) NOT NULL,
    [EventTimestamp_7] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_8] bit NULL DEFAULT ((0)),
    [CorrelationGuid_9] uniqueidentifier NOT NULL,
    [HashBytes_10] varbinary(max) NULL,
    [OrdersId_FK] bigint NULL,
    CONSTRAINT [PK_hr_Transactions] PRIMARY KEY CLUSTERED ([TransactionsId] ASC),
    CONSTRAINT [CK_hr_Transactions_PositiveStatus] CHECK ([HashBytes_10] IS NULL OR [Name_0] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for hr.Transactions', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Transactions';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Transactions', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Transactions', @level2type=N'COLUMN', @level2name=N'TransactionsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_5 for Transactions', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Transactions', @level2type=N'COLUMN', @level2name=N'Col_5';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute CorrelationGuid_9 for Transactions', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Transactions', @level2type=N'COLUMN', @level2name=N'CorrelationGuid_9';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to hr.Orders', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Transactions', @level2type=N'COLUMN', @level2name=N'OrdersId_FK';
GO
IF OBJECT_ID('[hr].[Batches]', 'U') IS NOT NULL DROP TABLE [hr].[Batches];
GO
CREATE TABLE [hr].[Batches] (
    [BatchesId] int IDENTITY(1,1) NOT NULL,
    [Col_1] nvarchar(255) NOT NULL,
    [Col_2] nvarchar(max) NULL,
    [Col_3] varchar(50) NULL,
    [Col_4] varchar(max) NOT NULL,
    [Amount_4] decimal(18,2) NULL,
    [Amount_5] decimal(10,4) NULL,
    [EventTimestamp_6] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [Flag_7] bit NULL DEFAULT ((0)),
    [CorrelationGuid_8] uniqueidentifier NULL,
    [HashBytes_9] varbinary(max) NOT NULL,
    [PayloadXml_10] xml NULL,
    [StatusCode_11] int NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[BatchesId])),
    CONSTRAINT [PK_hr_Batches] PRIMARY KEY CLUSTERED ([BatchesId] ASC),
    CONSTRAINT [UQ_hr_Batches_Col_1] UNIQUE ([Col_1] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_4 for Batches', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Batches', @level2type=N'COLUMN', @level2name=N'Col_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute CorrelationGuid_8 for Batches', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Batches', @level2type=N'COLUMN', @level2name=N'CorrelationGuid_8';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Batches', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
IF OBJECT_ID('[hr].[INVENTORY_STAGING_TEMP]', 'U') IS NOT NULL DROP TABLE [hr].[INVENTORY_STAGING_TEMP];
GO
CREATE TABLE [hr].[INVENTORY_STAGING_TEMP] (
    [INVENTORY_STAGING_TEMPId] bigint IDENTITY(1,1) NOT NULL,
    [Col_1] nvarchar(max) NOT NULL,
    [Col_2] varchar(50) NULL,
    [Col_3] varchar(max) NULL,
    [Amount_3] decimal(18,2) NOT NULL,
    [Amount_4] decimal(10,4) NULL,
    [OrdersId_FK] bigint NULL,
    CONSTRAINT [PK_hr_INVENTORY_STAGING_TEMP] PRIMARY KEY CLUSTERED ([INVENTORY_STAGING_TEMPId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of INVENTORY_STAGING_TEMP', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'INVENTORY_STAGING_TEMP', @level2type=N'COLUMN', @level2name=N'INVENTORY_STAGING_TEMPId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_3 for INVENTORY_STAGING_TEMP', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'INVENTORY_STAGING_TEMP', @level2type=N'COLUMN', @level2name=N'Col_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to hr.Orders', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'INVENTORY_STAGING_TEMP', @level2type=N'COLUMN', @level2name=N'OrdersId_FK';
GO
IF OBJECT_ID('[hr].[Entries]', 'U') IS NOT NULL DROP TABLE [hr].[Entries];
GO
CREATE TABLE [hr].[Entries] (
    [EntriesId] int IDENTITY(1,1) NOT NULL,
    [Col_1] varchar(50) NOT NULL,
    [Col_2] varchar(max) NULL,
    [Amount_2] decimal(18,2) NULL,
    [Amount_3] decimal(10,4) NOT NULL,
    [EventTimestamp_4] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_5] bit NULL DEFAULT ((0)),
    [INVENTORY_STAGING_TEMPId_FK] bigint NULL,
    CONSTRAINT [PK_hr_Entries] PRIMARY KEY CLUSTERED ([EntriesId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_2 for Entries', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Entries', @level2type=N'COLUMN', @level2name=N'Col_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to hr.INVENTORY_STAGING_TEMP', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Entries', @level2type=N'COLUMN', @level2name=N'INVENTORY_STAGING_TEMPId_FK';
GO
IF OBJECT_ID('[hr].[Records]', 'U') IS NOT NULL DROP TABLE [hr].[Records];
GO
CREATE TABLE [hr].[Records] (
    [RecordsId] int IDENTITY(1,1) NOT NULL,
    [Col_1] varchar(max) NOT NULL,
    [Amount_1] decimal(18,2) NULL,
    [Amount_2] decimal(10,4) NULL,
    [EventTimestamp_3] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [Flag_4] bit NULL DEFAULT ((0)),
    [CorrelationGuid_5] uniqueidentifier NULL,
    [HashBytes_6] varbinary(max) NOT NULL,
    CONSTRAINT [PK_hr_Records] PRIMARY KEY CLUSTERED ([RecordsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for hr.Records', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Records';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Records', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Records', @level2type=N'COLUMN', @level2name=N'RecordsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_1 for Records', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Records', @level2type=N'COLUMN', @level2name=N'Col_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute CorrelationGuid_5 for Records', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Records', @level2type=N'COLUMN', @level2name=N'CorrelationGuid_5';
GO
IF OBJECT_ID('[hr].[Events]', 'U') IS NOT NULL DROP TABLE [hr].[Events];
GO
CREATE TABLE [hr].[Events] (
    [EventsId] int IDENTITY(1,1) NOT NULL,
    [Amount_0] decimal(18,2) NOT NULL,
    [Amount_1] decimal(10,4) NULL,
    [EventTimestamp_2] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_3] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_4] uniqueidentifier NULL,
    [HashBytes_5] varbinary(max) NULL,
    [PayloadXml_6] xml NOT NULL,
    [StatusCode_7] int NULL,
    [OrdersId_FK] bigint NULL,
    CONSTRAINT [PK_hr_Events] PRIMARY KEY CLUSTERED ([EventsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for hr.Events', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Events';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute CorrelationGuid_4 for Events', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Events', @level2type=N'COLUMN', @level2name=N'CorrelationGuid_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to hr.Orders', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Events', @level2type=N'COLUMN', @level2name=N'OrdersId_FK';
GO
IF OBJECT_ID('[hr].[Profiles]', 'U') IS NOT NULL DROP TABLE [hr].[Profiles];
GO
CREATE TABLE [hr].[Profiles] (
    [ProfilesId] bigint IDENTITY(1,1) NOT NULL,
    [Amount_0] decimal(10,4) NOT NULL,
    [EventTimestamp_1] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_2] bit NULL DEFAULT ((0)),
    [CorrelationGuid_3] uniqueidentifier NOT NULL,
    [HashBytes_4] varbinary(max) NULL,
    [PayloadXml_5] xml NULL,
    [StatusCode_6] int NOT NULL,
    [Col_8] bigint NULL,
    [Name_8] nvarchar(100) NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[ProfilesId])) PERSISTED,
    [INVENTORY_STAGING_TEMPId_FK] bigint NULL,
    CONSTRAINT [PK_hr_Profiles] PRIMARY KEY CLUSTERED ([ProfilesId] ASC),
    CONSTRAINT [CK_hr_Profiles_PositiveStatus] CHECK ([TotalWithTax] IS NULL OR [Amount_0] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Profiles', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Profiles', @level2type=N'COLUMN', @level2name=N'ProfilesId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute CorrelationGuid_3 for Profiles', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Profiles', @level2type=N'COLUMN', @level2name=N'CorrelationGuid_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Name_8 for Profiles', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Profiles', @level2type=N'COLUMN', @level2name=N'Name_8';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Profiles', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to hr.INVENTORY_STAGING_TEMP', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Profiles', @level2type=N'COLUMN', @level2name=N'INVENTORY_STAGING_TEMPId_FK';
GO
IF OBJECT_ID('[hr].[Documents]', 'U') IS NOT NULL DROP TABLE [hr].[Documents];
GO
CREATE TABLE [hr].[Documents] (
    [DocumentsId] uniqueidentifier NOT NULL DEFAULT (newsequentialid()),
    [CreatedAtUtc] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [IsActive] bit NULL DEFAULT ((0)),
    [CorrelationGuid_2] uniqueidentifier NULL,
    [HashBytes_3] varbinary(max) NOT NULL,
    [PayloadXml_4] xml NULL,
    [StatusCode_5] int NULL,
    [Col_7] bigint NOT NULL,
    [Name_7] nvarchar(100) NULL,
    [Col_9] nvarchar(255) NULL,
    [Col_10] nvarchar(max) NOT NULL,
    CONSTRAINT [PK_hr_Documents] PRIMARY KEY CLUSTERED ([DocumentsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute CorrelationGuid_2 for Documents', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Documents', @level2type=N'COLUMN', @level2name=N'CorrelationGuid_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Name_7 for Documents', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Documents', @level2type=N'COLUMN', @level2name=N'Name_7';
GO
IF OBJECT_ID('[hr].[Contracts]', 'U') IS NOT NULL DROP TABLE [hr].[Contracts];
GO
CREATE TABLE [hr].[Contracts] (
    [ContractsId] int IDENTITY(1,1) NOT NULL,
    [Flag_0] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_1] uniqueidentifier NULL,
    [HashBytes_2] varbinary(max) NULL,
    [PayloadXml_3] xml NOT NULL,
    [StatusCode_4] int NULL,
    [Col_6] bigint NULL,
    [Name_6] nvarchar(100) NOT NULL,
    [Col_8] nvarchar(255) NULL,
    [Col_9] nvarchar(max) NULL,
    [Col_10] varchar(50) NOT NULL,
    [Col_11] varchar(max) NULL,
    [INVENTORY_STAGING_TEMPId_FK] bigint NULL,
    CONSTRAINT [PK_hr_Contracts] PRIMARY KEY CLUSTERED ([ContractsId] ASC),
    CONSTRAINT [UQ_hr_Contracts_Flag_0] UNIQUE ([Flag_0] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Contracts', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Contracts', @level2type=N'COLUMN', @level2name=N'ContractsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute CorrelationGuid_1 for Contracts', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Contracts', @level2type=N'COLUMN', @level2name=N'CorrelationGuid_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Name_6 for Contracts', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Contracts', @level2type=N'COLUMN', @level2name=N'Name_6';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to hr.INVENTORY_STAGING_TEMP', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Contracts', @level2type=N'COLUMN', @level2name=N'INVENTORY_STAGING_TEMPId_FK';
GO
IF OBJECT_ID('[hr].[Shipments]', 'U') IS NOT NULL DROP TABLE [hr].[Shipments];
GO
CREATE TABLE [hr].[Shipments] (
    [ShipmentsId] int IDENTITY(1,1) NOT NULL,
    [CorrelationGuid_0] uniqueidentifier NOT NULL,
    [HashBytes_1] varbinary(max) NULL,
    [PayloadXml_2] xml NULL,
    [StatusCode_3] int NOT NULL,
    [Col_5] bigint NULL,
    [Name_5] nvarchar(100) NULL,
    [Col_7] nvarchar(255) NOT NULL,
    [Col_8] nvarchar(max) NULL,
    [Col_9] varchar(50) NULL,
    [Col_10] varchar(max) NOT NULL,
    [Amount_10] decimal(18,2) NULL,
    [Amount_11] decimal(10,4) NULL,
    [EventsId_FK] int NULL,
    CONSTRAINT [PK_hr_Shipments] PRIMARY KEY CLUSTERED ([ShipmentsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for hr.Shipments', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Shipments';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute CorrelationGuid_0 for Shipments', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Shipments', @level2type=N'COLUMN', @level2name=N'CorrelationGuid_0';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Name_5 for Shipments', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Shipments', @level2type=N'COLUMN', @level2name=N'Name_5';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_10 for Shipments', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Shipments', @level2type=N'COLUMN', @level2name=N'Amount_10';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to hr.Events', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Shipments', @level2type=N'COLUMN', @level2name=N'EventsId_FK';
GO
IF OBJECT_ID('[hr].[Parcels]', 'U') IS NOT NULL DROP TABLE [hr].[Parcels];
GO
CREATE TABLE [hr].[Parcels] (
    [ParcelsId] bigint IDENTITY(1,1) NOT NULL,
    [HashBytes_0] varbinary(max) NOT NULL,
    [PayloadXml_1] xml NULL,
    [StatusCode_2] int NULL,
    [Col_4] bigint NOT NULL,
    [Name_4] nvarchar(100) NULL,
    CONSTRAINT [PK_hr_Parcels] PRIMARY KEY CLUSTERED ([ParcelsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for hr.Parcels', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Parcels';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Parcels', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Parcels', @level2type=N'COLUMN', @level2name=N'ParcelsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Name_4 for Parcels', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Parcels', @level2type=N'COLUMN', @level2name=N'Name_4';
GO
IF OBJECT_ID('[hr].[Adjustments]', 'U') IS NOT NULL DROP TABLE [hr].[Adjustments];
GO
CREATE TABLE [hr].[Adjustments] (
    [AdjustmentsId] int IDENTITY(1,1) NOT NULL,
    [PayloadXml_0] xml NOT NULL,
    [StatusCode_1] int NULL,
    [Col_3] bigint NULL,
    [Name_3] nvarchar(100) NOT NULL,
    [Col_5] nvarchar(255) NULL,
    [Col_6] nvarchar(max) NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[AdjustmentsId])),
    [RecordsId_FK] int NULL,
    CONSTRAINT [PK_hr_Adjustments] PRIMARY KEY CLUSTERED ([AdjustmentsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Name_3 for Adjustments', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Adjustments', @level2type=N'COLUMN', @level2name=N'Name_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Adjustments', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to hr.Records', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Adjustments', @level2type=N'COLUMN', @level2name=N'RecordsId_FK';
GO
IF OBJECT_ID('[hr].[Allocations]', 'U') IS NOT NULL DROP TABLE [hr].[Allocations];
GO
CREATE TABLE [hr].[Allocations] (
    [AllocationsId] int IDENTITY(1,1) NOT NULL,
    [StatusCode_0] int NOT NULL,
    [Col_2] bigint NULL,
    [Name_2] nvarchar(100) NULL,
    [Col_4] nvarchar(255) NOT NULL,
    [Col_5] nvarchar(max) NULL,
    [Col_6] varchar(50) NULL,
    [Col_7] varchar(max) NOT NULL,
    [OrdersId_FK] bigint NULL,
    CONSTRAINT [PK_hr_Allocations] PRIMARY KEY CLUSTERED ([AllocationsId] ASC),
    CONSTRAINT [CK_hr_Allocations_PositiveStatus] CHECK ([Col_7] IS NULL OR [StatusCode_0] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Allocations', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Allocations', @level2type=N'COLUMN', @level2name=N'AllocationsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Name_2 for Allocations', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Allocations', @level2type=N'COLUMN', @level2name=N'Name_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to hr.Orders', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Allocations', @level2type=N'COLUMN', @level2name=N'OrdersId_FK';
GO
IF OBJECT_ID('[hr].[Schedules]', 'U') IS NOT NULL DROP TABLE [hr].[Schedules];
GO
CREATE TABLE [hr].[Schedules] (
    [SchedulesId] int IDENTITY(1,1) NOT NULL,
    [Col_1] bigint NOT NULL,
    [Name_1] nvarchar(100) NULL,
    [Col_3] nvarchar(255) NULL,
    [Col_4] nvarchar(max) NOT NULL,
    [Col_5] varchar(50) NULL,
    [Col_6] varchar(max) NULL,
    [Amount_6] decimal(18,2) NOT NULL,
    [Amount_7] decimal(10,4) NULL,
    CONSTRAINT [PK_hr_Schedules] PRIMARY KEY CLUSTERED ([SchedulesId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Name_1 for Schedules', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Schedules', @level2type=N'COLUMN', @level2name=N'Name_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_6 for Schedules', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Schedules', @level2type=N'COLUMN', @level2name=N'Amount_6';
GO
IF OBJECT_ID('[hr].[Metrics]', 'U') IS NOT NULL DROP TABLE [hr].[Metrics];
GO
CREATE TABLE [hr].[Metrics] (
    [MetricsTenantId] int NOT NULL,
    [MetricsId] bigint NOT NULL,
    [Name_0] nvarchar(100) NOT NULL,
    [Col_2] nvarchar(255) NULL,
    [Col_3] nvarchar(max) NULL,
    [Col_4] varchar(50) NOT NULL,
    [Col_5] varchar(max) NULL,
    [Amount_5] decimal(18,2) NULL,
    [Amount_6] decimal(10,4) NOT NULL,
    [EventTimestamp_7] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_8] bit NULL DEFAULT ((0)),
    [INVENTORY_STAGING_TEMPId_FK] bigint NULL,
    CONSTRAINT [PK_hr_Metrics] PRIMARY KEY CLUSTERED ([MetricsTenantId] ASC, [MetricsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for hr.Metrics', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Metrics';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Tenant partition identifier for Metrics', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Metrics', @level2type=N'COLUMN', @level2name=N'MetricsTenantId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary identity key for Metrics', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Metrics', @level2type=N'COLUMN', @level2name=N'MetricsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Name_0 for Metrics', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Metrics', @level2type=N'COLUMN', @level2name=N'Name_0';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_5 for Metrics', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Metrics', @level2type=N'COLUMN', @level2name=N'Amount_5';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to hr.INVENTORY_STAGING_TEMP', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Metrics', @level2type=N'COLUMN', @level2name=N'INVENTORY_STAGING_TEMPId_FK';
GO
IF OBJECT_ID('[hr].[Parameters]', 'U') IS NOT NULL DROP TABLE [hr].[Parameters];
GO
CREATE TABLE [hr].[Parameters] (
    [ParametersId] int IDENTITY(1,1) NOT NULL,
    [Col_1] nvarchar(255) NOT NULL,
    [Col_2] nvarchar(max) NULL,
    [Col_3] varchar(50) NULL,
    [Col_4] varchar(max) NOT NULL,
    [Amount_4] decimal(18,2) NULL,
    [Amount_5] decimal(10,4) NULL,
    [EventTimestamp_6] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [Flag_7] bit NULL DEFAULT ((0)),
    [CorrelationGuid_8] uniqueidentifier NULL,
    [HashBytes_9] varbinary(max) NOT NULL,
    [EntriesId_FK] int NULL,
    CONSTRAINT [PK_hr_Parameters] PRIMARY KEY CLUSTERED ([ParametersId] ASC),
    CONSTRAINT [UQ_hr_Parameters_Col_1] UNIQUE ([Col_1] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for hr.Parameters', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Parameters';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_4 for Parameters', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Parameters', @level2type=N'COLUMN', @level2name=N'Amount_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute HashBytes_9 for Parameters', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Parameters', @level2type=N'COLUMN', @level2name=N'HashBytes_9';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to hr.Entries', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Parameters', @level2type=N'COLUMN', @level2name=N'EntriesId_FK';
GO
IF OBJECT_ID('[hr].[Settings]', 'U') IS NOT NULL DROP TABLE [hr].[Settings];
GO
CREATE TABLE [hr].[Settings] (
    [SettingsId] int IDENTITY(1,1) NOT NULL,
    [Col_1] nvarchar(max) NOT NULL,
    [Col_2] varchar(50) NULL,
    [Col_3] varchar(max) NULL,
    [Amount_3] decimal(18,2) NOT NULL,
    [Amount_4] decimal(10,4) NULL,
    [EventTimestamp_5] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_6] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_7] uniqueidentifier NULL,
    [HashBytes_8] varbinary(max) NULL,
    [PayloadXml_9] xml NOT NULL,
    [StatusCode_10] int NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[SettingsId])) PERSISTED,
    CONSTRAINT [PK_hr_Settings] PRIMARY KEY CLUSTERED ([SettingsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Settings', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Settings', @level2type=N'COLUMN', @level2name=N'SettingsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_3 for Settings', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Settings', @level2type=N'COLUMN', @level2name=N'Amount_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute HashBytes_8 for Settings', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Settings', @level2type=N'COLUMN', @level2name=N'HashBytes_8';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Settings', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
IF OBJECT_ID('[hr].[Snapshots]', 'U') IS NOT NULL DROP TABLE [hr].[Snapshots];
GO
CREATE TABLE [hr].[Snapshots] (
    [SnapshotsId] uniqueidentifier NOT NULL DEFAULT (newsequentialid()),
    [Col_1] varchar(50) NOT NULL,
    [Col_2] varchar(max) NULL,
    [Amount_2] decimal(18,2) NULL,
    [Amount_3] decimal(10,4) NOT NULL,
    [EventTimestamp_4] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_5] bit NULL DEFAULT ((0)),
    [CorrelationGuid_6] uniqueidentifier NOT NULL,
    [HashBytes_7] varbinary(max) NULL,
    [PayloadXml_8] xml NULL,
    [StatusCode_9] int NOT NULL,
    [Col_11] bigint NULL,
    [Name_11] nvarchar(100) NULL,
    [AdjustmentsId_FK] int NULL,
    CONSTRAINT [PK_hr_Snapshots] PRIMARY KEY CLUSTERED ([SnapshotsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_2 for Snapshots', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Snapshots', @level2type=N'COLUMN', @level2name=N'Amount_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute HashBytes_7 for Snapshots', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Snapshots', @level2type=N'COLUMN', @level2name=N'HashBytes_7';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to hr.Adjustments', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Snapshots', @level2type=N'COLUMN', @level2name=N'AdjustmentsId_FK';
GO
IF OBJECT_ID('[hr].[Audits]', 'U') IS NOT NULL DROP TABLE [hr].[Audits];
GO
CREATE TABLE [hr].[Audits] (
    [AuditsId] bigint IDENTITY(1,1) NOT NULL,
    [Col_1] varchar(max) NOT NULL,
    [Amount_1] decimal(18,2) NULL,
    [Amount_2] decimal(10,4) NULL,
    [EventTimestamp_3] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [Flag_4] bit NULL DEFAULT ((0)),
    [DocumentsId_FK] uniqueidentifier NULL,
    CONSTRAINT [PK_hr_Audits] PRIMARY KEY CLUSTERED ([AuditsId] ASC),
    CONSTRAINT [CK_hr_Audits_PositiveStatus] CHECK ([Flag_4] IS NULL OR [Col_1] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Audits', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Audits', @level2type=N'COLUMN', @level2name=N'AuditsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_1 for Audits', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Audits', @level2type=N'COLUMN', @level2name=N'Amount_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to hr.Documents', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Audits', @level2type=N'COLUMN', @level2name=N'DocumentsId_FK';
GO
IF OBJECT_ID('[hr].[Ledgers]', 'U') IS NOT NULL DROP TABLE [hr].[Ledgers];
GO
CREATE TABLE [hr].[Ledgers] (
    [LedgersId] int IDENTITY(1,1) NOT NULL,
    [Amount_0] decimal(18,2) NOT NULL,
    [Amount_1] decimal(10,4) NULL,
    [EventTimestamp_2] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_3] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_4] uniqueidentifier NULL,
    [HashBytes_5] varbinary(max) NULL,
    CONSTRAINT [PK_hr_Ledgers] PRIMARY KEY CLUSTERED ([LedgersId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for hr.Ledgers', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Ledgers';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_0 for Ledgers', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Ledgers', @level2type=N'COLUMN', @level2name=N'Amount_0';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute HashBytes_5 for Ledgers', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Ledgers', @level2type=N'COLUMN', @level2name=N'HashBytes_5';
GO
IF OBJECT_ID('[hr].[Accounts]', 'U') IS NOT NULL DROP TABLE [hr].[Accounts];
GO
CREATE TABLE [hr].[Accounts] (
    [AccountsId] int IDENTITY(1,1) NOT NULL,
    [Amount_0] decimal(10,4) NOT NULL,
    [EventTimestamp_1] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_2] bit NULL DEFAULT ((0)),
    [CorrelationGuid_3] uniqueidentifier NOT NULL,
    [HashBytes_4] varbinary(max) NULL,
    [PayloadXml_5] xml NULL,
    [StatusCode_6] int NOT NULL,
    [ItemsId_FK] int NULL,
    CONSTRAINT [PK_hr_Accounts] PRIMARY KEY CLUSTERED ([AccountsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for hr.Accounts', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Accounts';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Accounts', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Accounts', @level2type=N'COLUMN', @level2name=N'AccountsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute HashBytes_4 for Accounts', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Accounts', @level2type=N'COLUMN', @level2name=N'HashBytes_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to hr.Items', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Accounts', @level2type=N'COLUMN', @level2name=N'ItemsId_FK';
GO
IF OBJECT_ID('[hr].[Vouchers]', 'U') IS NOT NULL DROP TABLE [hr].[Vouchers];
GO
CREATE TABLE [hr].[Vouchers] (
    [VouchersId] int IDENTITY(1,1) NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [IsActive] bit NULL DEFAULT ((0)),
    [CorrelationGuid_2] uniqueidentifier NULL,
    [HashBytes_3] varbinary(max) NOT NULL,
    [PayloadXml_4] xml NULL,
    [StatusCode_5] int NULL,
    [Col_7] bigint NOT NULL,
    [Name_7] nvarchar(100) NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[VouchersId])),
    [AuditsId_FK] bigint NULL,
    CONSTRAINT [PK_hr_Vouchers] PRIMARY KEY CLUSTERED ([VouchersId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute HashBytes_3 for Vouchers', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Vouchers', @level2type=N'COLUMN', @level2name=N'HashBytes_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Vouchers', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to hr.Audits', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Vouchers', @level2type=N'COLUMN', @level2name=N'AuditsId_FK';
GO
IF OBJECT_ID('[hr].[Settlements]', 'U') IS NOT NULL DROP TABLE [hr].[Settlements];
GO
CREATE TABLE [hr].[Settlements] (
    [SettlementsId] bigint IDENTITY(1,1) NOT NULL,
    [Flag_0] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_1] uniqueidentifier NULL,
    [HashBytes_2] varbinary(max) NULL,
    [PayloadXml_3] xml NOT NULL,
    [StatusCode_4] int NULL,
    [Col_6] bigint NULL,
    [Name_6] nvarchar(100) NOT NULL,
    [Col_8] nvarchar(255) NULL,
    [Col_9] nvarchar(max) NULL,
    CONSTRAINT [PK_hr_Settlements] PRIMARY KEY CLUSTERED ([SettlementsId] ASC),
    CONSTRAINT [UQ_hr_Settlements_Flag_0] UNIQUE ([Flag_0] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Settlements', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Settlements', @level2type=N'COLUMN', @level2name=N'SettlementsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute HashBytes_2 for Settlements', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Settlements', @level2type=N'COLUMN', @level2name=N'HashBytes_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_8 for Settlements', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Settlements', @level2type=N'COLUMN', @level2name=N'Col_8';
GO
IF OBJECT_ID('[hr].[Disputes]', 'U') IS NOT NULL DROP TABLE [hr].[Disputes];
GO
CREATE TABLE [hr].[Disputes] (
    [DisputesId] int IDENTITY(1,1) NOT NULL,
    [CorrelationGuid_0] uniqueidentifier NOT NULL,
    [HashBytes_1] varbinary(max) NULL,
    [PayloadXml_2] xml NULL,
    [StatusCode_3] int NOT NULL,
    [Col_5] bigint NULL,
    [Name_5] nvarchar(100) NULL,
    [Col_7] nvarchar(255) NOT NULL,
    [Col_8] nvarchar(max) NULL,
    [Col_9] varchar(50) NULL,
    [Col_10] varchar(max) NOT NULL,
    [AdjustmentsId_FK] int NULL,
    CONSTRAINT [PK_hr_Disputes] PRIMARY KEY CLUSTERED ([DisputesId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute HashBytes_1 for Disputes', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Disputes', @level2type=N'COLUMN', @level2name=N'HashBytes_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_7 for Disputes', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Disputes', @level2type=N'COLUMN', @level2name=N'Col_7';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to hr.Adjustments', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Disputes', @level2type=N'COLUMN', @level2name=N'AdjustmentsId_FK';
GO
IF OBJECT_ID('[hr].[Invoices]', 'U') IS NOT NULL DROP TABLE [hr].[Invoices];
GO
CREATE TABLE [hr].[Invoices] (
    [InvoicesId] int IDENTITY(1,1) NOT NULL,
    [HashBytes_0] varbinary(max) NOT NULL,
    [PayloadXml_1] xml NULL,
    [StatusCode_2] int NULL,
    [Col_4] bigint NOT NULL,
    [Name_4] nvarchar(100) NULL,
    [Col_6] nvarchar(255) NULL,
    [Col_7] nvarchar(max) NOT NULL,
    [Col_8] varchar(50) NULL,
    [Col_9] varchar(max) NULL,
    [Amount_9] decimal(18,2) NOT NULL,
    [Amount_10] decimal(10,4) NULL,
    [ContractsId_FK] int NULL,
    CONSTRAINT [PK_hr_Invoices] PRIMARY KEY CLUSTERED ([InvoicesId] ASC),
    CONSTRAINT [CK_hr_Invoices_PositiveStatus] CHECK ([Amount_10] IS NULL OR [HashBytes_0] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for hr.Invoices', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Invoices';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Invoices', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Invoices', @level2type=N'COLUMN', @level2name=N'InvoicesId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute HashBytes_0 for Invoices', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Invoices', @level2type=N'COLUMN', @level2name=N'HashBytes_0';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_6 for Invoices', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Invoices', @level2type=N'COLUMN', @level2name=N'Col_6';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_10 for Invoices', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Invoices', @level2type=N'COLUMN', @level2name=N'Amount_10';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to hr.Contracts', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Invoices', @level2type=N'COLUMN', @level2name=N'ContractsId_FK';
GO
IF OBJECT_ID('[hr].[Statements]', 'U') IS NOT NULL DROP TABLE [hr].[Statements];
GO
CREATE TABLE [hr].[Statements] (
    [StatementsId] int IDENTITY(1,1) NOT NULL,
    [PayloadXml_0] xml NOT NULL,
    [StatusCode_1] int NULL,
    [Col_3] bigint NULL,
    [Name_3] nvarchar(100) NOT NULL,
    [Col_5] nvarchar(255) NULL,
    [Col_6] nvarchar(max) NULL,
    [Col_7] varchar(50) NOT NULL,
    [Col_8] varchar(max) NULL,
    [Amount_8] decimal(18,2) NULL,
    [Amount_9] decimal(10,4) NOT NULL,
    [EventTimestamp_10] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_11] bit NULL DEFAULT ((0)),
    CONSTRAINT [PK_hr_Statements] PRIMARY KEY CLUSTERED ([StatementsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for hr.Statements', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Statements';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_5 for Statements', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Statements', @level2type=N'COLUMN', @level2name=N'Col_5';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_9 for Statements', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Statements', @level2type=N'COLUMN', @level2name=N'Amount_9';
GO
IF OBJECT_ID('[hr].[Receipts]', 'U') IS NOT NULL DROP TABLE [hr].[Receipts];
GO
CREATE TABLE [hr].[Receipts] (
    [ReceiptsId] bigint IDENTITY(1,1) NOT NULL,
    [StatusCode_0] int NOT NULL,
    [Col_2] bigint NULL,
    [Name_2] nvarchar(100) NULL,
    [Col_4] nvarchar(255) NOT NULL,
    [Col_5] nvarchar(max) NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[ReceiptsId])) PERSISTED,
    [INVENTORY_STAGING_TEMPId_FK] bigint NULL,
    CONSTRAINT [PK_hr_Receipts] PRIMARY KEY CLUSTERED ([ReceiptsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Receipts', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Receipts', @level2type=N'COLUMN', @level2name=N'ReceiptsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_4 for Receipts', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Receipts', @level2type=N'COLUMN', @level2name=N'Col_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Receipts', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to hr.INVENTORY_STAGING_TEMP', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Receipts', @level2type=N'COLUMN', @level2name=N'INVENTORY_STAGING_TEMPId_FK';
GO
IF OBJECT_ID('[hr].[Discounts]', 'U') IS NOT NULL DROP TABLE [hr].[Discounts];
GO
CREATE TABLE [hr].[Discounts] (
    [DiscountsId] uniqueidentifier NOT NULL DEFAULT (newsequentialid()),
    [Col_1] bigint NOT NULL,
    [Name_1] nvarchar(100) NULL,
    [Col_3] nvarchar(255) NULL,
    [Col_4] nvarchar(max) NOT NULL,
    [Col_5] varchar(50) NULL,
    [Col_6] varchar(max) NULL,
    [ItemsId_FK] int NULL,
    CONSTRAINT [PK_hr_Discounts] PRIMARY KEY CLUSTERED ([DiscountsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_3 for Discounts', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Discounts', @level2type=N'COLUMN', @level2name=N'Col_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to hr.Items', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Discounts', @level2type=N'COLUMN', @level2name=N'ItemsId_FK';
GO
IF OBJECT_ID('[hr].[Coupons]', 'U') IS NOT NULL DROP TABLE [hr].[Coupons];
GO
CREATE TABLE [hr].[Coupons] (
    [CouponsId] int IDENTITY(1,1) NOT NULL,
    [Name_0] nvarchar(100) NOT NULL,
    [Col_2] nvarchar(255) NULL,
    [Col_3] nvarchar(max) NULL,
    [Col_4] varchar(50) NOT NULL,
    [Col_5] varchar(max) NULL,
    [Amount_5] decimal(18,2) NULL,
    [Amount_6] decimal(10,4) NOT NULL,
    [Cross_sales_AgentsId] int NULL,
    CONSTRAINT [PK_hr_Coupons] PRIMARY KEY CLUSTERED ([CouponsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Coupons', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Coupons', @level2type=N'COLUMN', @level2name=N'CouponsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_2 for Coupons', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Coupons', @level2type=N'COLUMN', @level2name=N'Col_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_6 for Coupons', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Coupons', @level2type=N'COLUMN', @level2name=N'Amount_6';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Cross-domain link to sales.Agents', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Coupons', @level2type=N'COLUMN', @level2name=N'Cross_sales_AgentsId';
GO
IF OBJECT_ID('[hr].[Promotions]', 'U') IS NOT NULL DROP TABLE [hr].[Promotions];
GO
CREATE TABLE [hr].[Promotions] (
    [PromotionsId] int IDENTITY(1,1) NOT NULL,
    [Col_1] nvarchar(255) NOT NULL,
    [Col_2] nvarchar(max) NULL,
    [Col_3] varchar(50) NULL,
    [Col_4] varchar(max) NOT NULL,
    [Amount_4] decimal(18,2) NULL,
    [Amount_5] decimal(10,4) NULL,
    [EventTimestamp_6] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [Flag_7] bit NULL DEFAULT ((0)),
    [InvoicesId_FK] int NULL,
    CONSTRAINT [PK_hr_Promotions] PRIMARY KEY CLUSTERED ([PromotionsId] ASC),
    CONSTRAINT [UQ_hr_Promotions_Col_1] UNIQUE ([Col_1] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for hr.Promotions', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Promotions';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_1 for Promotions', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Promotions', @level2type=N'COLUMN', @level2name=N'Col_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_5 for Promotions', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Promotions', @level2type=N'COLUMN', @level2name=N'Amount_5';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to hr.Invoices', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Promotions', @level2type=N'COLUMN', @level2name=N'InvoicesId_FK';
GO
IF OBJECT_ID('[hr].[Quotes]', 'U') IS NOT NULL DROP TABLE [hr].[Quotes];
GO
CREATE TABLE [hr].[Quotes] (
    [QuotesId] bigint IDENTITY(1,1) NOT NULL,
    [Col_1] nvarchar(max) NOT NULL,
    [Col_2] varchar(50) NULL,
    [Col_3] varchar(max) NULL,
    [Amount_3] decimal(18,2) NOT NULL,
    [Amount_4] decimal(10,4) NULL,
    [EventTimestamp_5] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_6] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_7] uniqueidentifier NULL,
    [HashBytes_8] varbinary(max) NULL,
    [SettlementsId_FK] bigint NULL,
    CONSTRAINT [PK_hr_Quotes] PRIMARY KEY CLUSTERED ([QuotesId] ASC),
    CONSTRAINT [CK_hr_Quotes_PositiveStatus] CHECK ([HashBytes_8] IS NULL OR [Col_1] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for hr.Quotes', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Quotes';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Quotes', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Quotes', @level2type=N'COLUMN', @level2name=N'QuotesId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_4 for Quotes', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Quotes', @level2type=N'COLUMN', @level2name=N'Amount_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to hr.Settlements', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Quotes', @level2type=N'COLUMN', @level2name=N'SettlementsId_FK';
GO
IF OBJECT_ID('[hr].[Estimates]', 'U') IS NOT NULL DROP TABLE [hr].[Estimates];
GO
CREATE TABLE [hr].[Estimates] (
    [EstimatesId] int IDENTITY(1,1) NOT NULL,
    [Col_1] varchar(50) NOT NULL,
    [Col_2] varchar(max) NULL,
    [Amount_2] decimal(18,2) NULL,
    [Amount_3] decimal(10,4) NOT NULL,
    [EventTimestamp_4] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_5] bit NULL DEFAULT ((0)),
    [CorrelationGuid_6] uniqueidentifier NOT NULL,
    [HashBytes_7] varbinary(max) NULL,
    [PayloadXml_8] xml NULL,
    [StatusCode_9] int NOT NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[EstimatesId])),
    CONSTRAINT [PK_hr_Estimates] PRIMARY KEY CLUSTERED ([EstimatesId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_3 for Estimates', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Estimates', @level2type=N'COLUMN', @level2name=N'Amount_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute PayloadXml_8 for Estimates', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Estimates', @level2type=N'COLUMN', @level2name=N'PayloadXml_8';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Estimates', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
IF OBJECT_ID('[hr].[Proposals]', 'U') IS NOT NULL DROP TABLE [hr].[Proposals];
GO
CREATE TABLE [hr].[Proposals] (
    [ProposalsId] int IDENTITY(1,1) NOT NULL,
    [Col_1] varchar(max) NOT NULL,
    [Amount_1] decimal(18,2) NULL,
    [Amount_2] decimal(10,4) NULL,
    [EventTimestamp_3] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [Flag_4] bit NULL DEFAULT ((0)),
    [CorrelationGuid_5] uniqueidentifier NULL,
    [HashBytes_6] varbinary(max) NOT NULL,
    [PayloadXml_7] xml NULL,
    [StatusCode_8] int NULL,
    [Col_10] bigint NOT NULL,
    [Name_10] nvarchar(100) NULL,
    [AuditsId_FK] bigint NULL,
    CONSTRAINT [PK_hr_Proposals] PRIMARY KEY CLUSTERED ([ProposalsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Proposals', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Proposals', @level2type=N'COLUMN', @level2name=N'ProposalsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_2 for Proposals', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Proposals', @level2type=N'COLUMN', @level2name=N'Amount_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute PayloadXml_7 for Proposals', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Proposals', @level2type=N'COLUMN', @level2name=N'PayloadXml_7';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to hr.Audits', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Proposals', @level2type=N'COLUMN', @level2name=N'AuditsId_FK';
GO
IF OBJECT_ID('[hr].[Suppliers]', 'U') IS NOT NULL DROP TABLE [hr].[Suppliers];
GO
CREATE TABLE [hr].[Suppliers] (
    [SuppliersId] int IDENTITY(1,1) NOT NULL,
    [Amount_0] decimal(18,2) NOT NULL,
    [Amount_1] decimal(10,4) NULL,
    [EventTimestamp_2] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_3] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_4] uniqueidentifier NULL,
    [HashBytes_5] varbinary(max) NULL,
    [PayloadXml_6] xml NOT NULL,
    [StatusCode_7] int NULL,
    [Col_9] bigint NULL,
    [Name_9] nvarchar(100) NOT NULL,
    [Col_11] nvarchar(255) NULL,
    [Col_12] nvarchar(max) NULL,
    [SettingsId_FK] int NULL,
    CONSTRAINT [PK_hr_Suppliers] PRIMARY KEY CLUSTERED ([SuppliersId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_1 for Suppliers', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Suppliers', @level2type=N'COLUMN', @level2name=N'Amount_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute PayloadXml_6 for Suppliers', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Suppliers', @level2type=N'COLUMN', @level2name=N'PayloadXml_6';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_12 for Suppliers', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Suppliers', @level2type=N'COLUMN', @level2name=N'Col_12';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to hr.Settings', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Suppliers', @level2type=N'COLUMN', @level2name=N'SettingsId_FK';
GO
IF OBJECT_ID('[hr].[Vendors]', 'U') IS NOT NULL DROP TABLE [hr].[Vendors];
GO
CREATE TABLE [hr].[Vendors] (
    [RowIdentifier] bigint NULL,
    [Amount_0] decimal(10,4) NOT NULL,
    [EventTimestamp_1] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_2] bit NULL DEFAULT ((0)),
    [CorrelationGuid_3] uniqueidentifier NOT NULL,
    [HashBytes_4] varbinary(max) NULL
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for hr.Vendors', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Vendors';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Legacy staging row identifier without PK constraint', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Vendors', @level2type=N'COLUMN', @level2name=N'RowIdentifier';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_0 for Vendors', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Vendors', @level2type=N'COLUMN', @level2name=N'Amount_0';
GO
IF OBJECT_ID('[hr].[Customers]', 'U') IS NOT NULL DROP TABLE [hr].[Customers];
GO
CREATE TABLE [hr].[Customers] (
    [CustomersId] int IDENTITY(1,1) NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [IsActive] bit NULL DEFAULT ((0)),
    [CorrelationGuid_2] uniqueidentifier NULL,
    [HashBytes_3] varbinary(max) NOT NULL,
    [PayloadXml_4] xml NULL,
    [StatusCode_5] int NULL,
    [ParametersId_FK] int NULL,
    CONSTRAINT [PK_hr_Customers] PRIMARY KEY CLUSTERED ([CustomersId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for hr.Customers', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Customers';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute PayloadXml_4 for Customers', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Customers', @level2type=N'COLUMN', @level2name=N'PayloadXml_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to hr.Parameters', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Customers', @level2type=N'COLUMN', @level2name=N'ParametersId_FK';
GO
IF OBJECT_ID('[hr].[Partners]', 'U') IS NOT NULL DROP TABLE [hr].[Partners];
GO
CREATE TABLE [hr].[Partners] (
    [PartnersId] int IDENTITY(1,1) NOT NULL,
    [Flag_0] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_1] uniqueidentifier NULL,
    [HashBytes_2] varbinary(max) NULL,
    [PayloadXml_3] xml NOT NULL,
    [StatusCode_4] int NULL,
    [Col_6] bigint NULL,
    [Name_6] nvarchar(100) NOT NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[PartnersId])) PERSISTED,
    [AllocationsId_FK] int NULL,
    CONSTRAINT [PK_hr_Partners] PRIMARY KEY CLUSTERED ([PartnersId] ASC),
    CONSTRAINT [UQ_hr_Partners_Flag_0] UNIQUE ([Flag_0] ASC),
    CONSTRAINT [CK_hr_Partners_PositiveStatus] CHECK ([TotalWithTax] IS NULL OR [Flag_0] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Partners', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Partners', @level2type=N'COLUMN', @level2name=N'PartnersId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute PayloadXml_3 for Partners', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Partners', @level2type=N'COLUMN', @level2name=N'PayloadXml_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Partners', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to hr.Allocations', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Partners', @level2type=N'COLUMN', @level2name=N'AllocationsId_FK';
GO
IF OBJECT_ID('[hr].[Agents]', 'U') IS NOT NULL DROP TABLE [hr].[Agents];
GO
CREATE TABLE [hr].[Agents] (
    [AgentsId] uniqueidentifier NOT NULL DEFAULT (newsequentialid()),
    [CorrelationGuid_0] uniqueidentifier NOT NULL,
    [HashBytes_1] varbinary(max) NULL,
    [PayloadXml_2] xml NULL,
    [StatusCode_3] int NOT NULL,
    [Col_5] bigint NULL,
    [Name_5] nvarchar(100) NULL,
    [Col_7] nvarchar(255) NOT NULL,
    [Col_8] nvarchar(max) NULL,
    CONSTRAINT [PK_hr_Agents] PRIMARY KEY CLUSTERED ([AgentsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute PayloadXml_2 for Agents', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Agents', @level2type=N'COLUMN', @level2name=N'PayloadXml_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_8 for Agents', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Agents', @level2type=N'COLUMN', @level2name=N'Col_8';
GO
IF OBJECT_ID('[hr].[Notifications]', 'U') IS NOT NULL DROP TABLE [hr].[Notifications];
GO
CREATE TABLE [hr].[Notifications] (
    [NotificationsId] bigint IDENTITY(1,1) NOT NULL,
    [HashBytes_0] varbinary(max) NOT NULL,
    [PayloadXml_1] xml NULL,
    [StatusCode_2] int NULL,
    [Col_4] bigint NOT NULL,
    [Name_4] nvarchar(100) NULL,
    [Col_6] nvarchar(255) NULL,
    [Col_7] nvarchar(max) NOT NULL,
    [Col_8] varchar(50) NULL,
    [Col_9] varchar(max) NULL,
    [ContractsId_FK] int NULL,
    CONSTRAINT [PK_hr_Notifications] PRIMARY KEY CLUSTERED ([NotificationsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Notifications', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Notifications', @level2type=N'COLUMN', @level2name=N'NotificationsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute PayloadXml_1 for Notifications', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Notifications', @level2type=N'COLUMN', @level2name=N'PayloadXml_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_7 for Notifications', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Notifications', @level2type=N'COLUMN', @level2name=N'Col_7';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to hr.Contracts', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Notifications', @level2type=N'COLUMN', @level2name=N'ContractsId_FK';
GO
IF OBJECT_ID('[hr].[Messages]', 'U') IS NOT NULL DROP TABLE [hr].[Messages];
GO
CREATE TABLE [hr].[Messages] (
    [MessagesTenantId] int NOT NULL,
    [MessagesId] bigint NOT NULL,
    [PayloadXml_0] xml NOT NULL,
    [StatusCode_1] int NULL,
    [Col_3] bigint NULL,
    [Name_3] nvarchar(100) NOT NULL,
    [Col_5] nvarchar(255) NULL,
    [Col_6] nvarchar(max) NULL,
    [Col_7] varchar(50) NOT NULL,
    [Col_8] varchar(max) NULL,
    [Amount_8] decimal(18,2) NULL,
    [Amount_9] decimal(10,4) NOT NULL,
    [ProfilesId_FK] bigint NULL,
    CONSTRAINT [PK_hr_Messages] PRIMARY KEY CLUSTERED ([MessagesTenantId] ASC, [MessagesId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for hr.Messages', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Messages';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute PayloadXml_0 for Messages', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Messages', @level2type=N'COLUMN', @level2name=N'PayloadXml_0';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_6 for Messages', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Messages', @level2type=N'COLUMN', @level2name=N'Col_6';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to hr.Profiles', @level0type=N'SCHEMA', @level0name=N'hr', @level1type=N'TABLE', @level1name=N'Messages', @level2type=N'COLUMN', @level2name=N'ProfilesId_FK';
GO
IF OBJECT_ID('[finance].[Orders]', 'U') IS NOT NULL DROP TABLE [finance].[Orders];
GO
CREATE TABLE [finance].[Orders] (
    [OrdersId] int IDENTITY(1,1) NOT NULL,
    [StatusCode_0] int NOT NULL,
    [Col_2] bigint NULL,
    [Name_2] nvarchar(100) NULL,
    [Col_4] nvarchar(255) NOT NULL,
    [Col_5] nvarchar(max) NULL,
    [Col_6] varchar(50) NULL,
    [Col_7] varchar(max) NOT NULL,
    [Amount_7] decimal(18,2) NULL,
    [Amount_8] decimal(10,4) NULL,
    [EventTimestamp_9] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [Flag_10] bit NULL DEFAULT ((0)),
    CONSTRAINT [PK_finance_Orders] PRIMARY KEY CLUSTERED ([OrdersId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for finance.Orders', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Orders';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Orders', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Orders', @level2type=N'COLUMN', @level2name=N'OrdersId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_5 for Orders', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Orders', @level2type=N'COLUMN', @level2name=N'Col_5';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute EventTimestamp_9 for Orders', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Orders', @level2type=N'COLUMN', @level2name=N'EventTimestamp_9';
GO
IF OBJECT_ID('[finance].[Items]', 'U') IS NOT NULL DROP TABLE [finance].[Items];
GO
CREATE TABLE [finance].[Items] (
    [ItemsId] int IDENTITY(1,1) NOT NULL,
    [Col_1] bigint NOT NULL,
    [Name_1] nvarchar(100) NULL,
    [Col_3] nvarchar(255) NULL,
    [Col_4] nvarchar(max) NOT NULL,
    [Col_5] varchar(50) NULL,
    [Col_6] varchar(max) NULL,
    [Amount_6] decimal(18,2) NOT NULL,
    [Amount_7] decimal(10,4) NULL,
    [EventTimestamp_8] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_9] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_10] uniqueidentifier NULL,
    [HashBytes_11] varbinary(max) NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[ItemsId])),
    [OrdersId_FK] int NULL,
    CONSTRAINT [PK_finance_Items] PRIMARY KEY CLUSTERED ([ItemsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_4 for Items', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Items', @level2type=N'COLUMN', @level2name=N'Col_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute EventTimestamp_8 for Items', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Items', @level2type=N'COLUMN', @level2name=N'EventTimestamp_8';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Items', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to finance.Orders', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Items', @level2type=N'COLUMN', @level2name=N'OrdersId_FK';
GO
IF OBJECT_ID('[finance].[Transactions]', 'U') IS NOT NULL DROP TABLE [finance].[Transactions];
GO
CREATE TABLE [finance].[Transactions] (
    [TransactionsId] bigint IDENTITY(1,1) NOT NULL,
    [Name_0] nvarchar(100) NOT NULL,
    [Col_2] nvarchar(255) NULL,
    [Col_3] nvarchar(max) NULL,
    [Col_4] varchar(50) NOT NULL,
    [Col_5] varchar(max) NULL,
    [OrdersId_FK] int NULL,
    CONSTRAINT [PK_finance_Transactions] PRIMARY KEY CLUSTERED ([TransactionsId] ASC),
    CONSTRAINT [CK_finance_Transactions_PositiveStatus] CHECK ([Col_5] IS NULL OR [Name_0] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Transactions', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Transactions', @level2type=N'COLUMN', @level2name=N'TransactionsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_3 for Transactions', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Transactions', @level2type=N'COLUMN', @level2name=N'Col_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to finance.Orders', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Transactions', @level2type=N'COLUMN', @level2name=N'OrdersId_FK';
GO
IF OBJECT_ID('[finance].[Batches]', 'U') IS NOT NULL DROP TABLE [finance].[Batches];
GO
CREATE TABLE [finance].[Batches] (
    [BatchesId] int IDENTITY(1,1) NOT NULL,
    [Col_1] nvarchar(255) NOT NULL,
    [Col_2] nvarchar(max) NULL,
    [Col_3] varchar(50) NULL,
    [Col_4] varchar(max) NOT NULL,
    [Amount_4] decimal(18,2) NULL,
    [Amount_5] decimal(10,4) NULL,
    CONSTRAINT [PK_finance_Batches] PRIMARY KEY CLUSTERED ([BatchesId] ASC),
    CONSTRAINT [UQ_finance_Batches_Col_1] UNIQUE ([Col_1] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_2 for Batches', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Batches', @level2type=N'COLUMN', @level2name=N'Col_2';
GO
IF OBJECT_ID('[finance].[Categories]', 'U') IS NOT NULL DROP TABLE [finance].[Categories];
GO
CREATE TABLE [finance].[Categories] (
    [CategoriesId] int IDENTITY(1,1) NOT NULL,
    [Col_1] nvarchar(max) NOT NULL,
    [Col_2] varchar(50) NULL,
    [Col_3] varchar(max) NULL,
    [Amount_3] decimal(18,2) NOT NULL,
    [Amount_4] decimal(10,4) NULL,
    [EventTimestamp_5] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_6] bit NOT NULL DEFAULT ((0)),
    [TransactionsId_FK] bigint NULL,
    [ParentCategoriesId] int NULL,
    CONSTRAINT [PK_finance_Categories] PRIMARY KEY CLUSTERED ([CategoriesId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for finance.Categories', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Categories';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Categories', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Categories', @level2type=N'COLUMN', @level2name=N'CategoriesId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_1 for Categories', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Categories', @level2type=N'COLUMN', @level2name=N'Col_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute EventTimestamp_5 for Categories', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Categories', @level2type=N'COLUMN', @level2name=N'EventTimestamp_5';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to finance.Transactions', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Categories', @level2type=N'COLUMN', @level2name=N'TransactionsId_FK';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Hierarchical self-reference in Categories', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Categories', @level2type=N'COLUMN', @level2name=N'ParentCategoriesId';
GO
IF OBJECT_ID('[finance].[Entries]', 'U') IS NOT NULL DROP TABLE [finance].[Entries];
GO
CREATE TABLE [finance].[Entries] (
    [EntriesId] int IDENTITY(1,1) NOT NULL,
    [Col_1] varchar(50) NOT NULL,
    [Col_2] varchar(max) NULL,
    [Amount_2] decimal(18,2) NULL,
    [Amount_3] decimal(10,4) NOT NULL,
    [EventTimestamp_4] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_5] bit NULL DEFAULT ((0)),
    [CorrelationGuid_6] uniqueidentifier NOT NULL,
    [HashBytes_7] varbinary(max) NULL,
    [ItemsId_FK] int NULL,
    CONSTRAINT [PK_finance_Entries] PRIMARY KEY CLUSTERED ([EntriesId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for finance.Entries', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Entries';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute EventTimestamp_4 for Entries', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Entries', @level2type=N'COLUMN', @level2name=N'EventTimestamp_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to finance.Items', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Entries', @level2type=N'COLUMN', @level2name=N'ItemsId_FK';
GO
IF OBJECT_ID('[finance].[Records]', 'U') IS NOT NULL DROP TABLE [finance].[Records];
GO
CREATE TABLE [finance].[Records] (
    [RecordsId] bigint IDENTITY(1,1) NOT NULL,
    [Col_1] varchar(max) NOT NULL,
    [Amount_1] decimal(18,2) NULL,
    [Amount_2] decimal(10,4) NULL,
    [EventTimestamp_3] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [Flag_4] bit NULL DEFAULT ((0)),
    [CorrelationGuid_5] uniqueidentifier NULL,
    [HashBytes_6] varbinary(max) NOT NULL,
    [PayloadXml_7] xml NULL,
    [StatusCode_8] int NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[RecordsId])) PERSISTED,
    CONSTRAINT [PK_finance_Records] PRIMARY KEY CLUSTERED ([RecordsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Records', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Records', @level2type=N'COLUMN', @level2name=N'RecordsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute EventTimestamp_3 for Records', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Records', @level2type=N'COLUMN', @level2name=N'EventTimestamp_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute StatusCode_8 for Records', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Records', @level2type=N'COLUMN', @level2name=N'StatusCode_8';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Records', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
IF OBJECT_ID('[finance].[Events]', 'U') IS NOT NULL DROP TABLE [finance].[Events];
GO
CREATE TABLE [finance].[Events] (
    [EventsId] uniqueidentifier NOT NULL DEFAULT (newsequentialid()),
    [Amount_0] decimal(18,2) NOT NULL,
    [Amount_1] decimal(10,4) NULL,
    [EventTimestamp_2] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_3] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_4] uniqueidentifier NULL,
    [HashBytes_5] varbinary(max) NULL,
    [PayloadXml_6] xml NOT NULL,
    [StatusCode_7] int NULL,
    [Col_9] bigint NULL,
    [Name_9] nvarchar(100) NOT NULL,
    [OrdersId_FK] int NULL,
    CONSTRAINT [PK_finance_Events] PRIMARY KEY CLUSTERED ([EventsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute EventTimestamp_2 for Events', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Events', @level2type=N'COLUMN', @level2name=N'EventTimestamp_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute StatusCode_7 for Events', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Events', @level2type=N'COLUMN', @level2name=N'StatusCode_7';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to finance.Orders', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Events', @level2type=N'COLUMN', @level2name=N'OrdersId_FK';
GO
IF OBJECT_ID('[finance].[Profiles]', 'U') IS NOT NULL DROP TABLE [finance].[Profiles];
GO
CREATE TABLE [finance].[Profiles] (
    [ProfilesId] int IDENTITY(1,1) NOT NULL,
    [Amount_0] decimal(10,4) NOT NULL,
    [EventTimestamp_1] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_2] bit NULL DEFAULT ((0)),
    [CorrelationGuid_3] uniqueidentifier NOT NULL,
    [HashBytes_4] varbinary(max) NULL,
    [PayloadXml_5] xml NULL,
    [StatusCode_6] int NOT NULL,
    [Col_8] bigint NULL,
    [Name_8] nvarchar(100) NULL,
    [Col_10] nvarchar(255) NOT NULL,
    [Col_11] nvarchar(max) NULL,
    [RecordsId_FK] bigint NULL,
    CONSTRAINT [PK_finance_Profiles] PRIMARY KEY CLUSTERED ([ProfilesId] ASC),
    CONSTRAINT [CK_finance_Profiles_PositiveStatus] CHECK ([Col_11] IS NULL OR [Amount_0] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Profiles', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Profiles', @level2type=N'COLUMN', @level2name=N'ProfilesId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute EventTimestamp_1 for Profiles', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Profiles', @level2type=N'COLUMN', @level2name=N'EventTimestamp_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute StatusCode_6 for Profiles', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Profiles', @level2type=N'COLUMN', @level2name=N'StatusCode_6';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to finance.Records', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Profiles', @level2type=N'COLUMN', @level2name=N'RecordsId_FK';
GO
IF OBJECT_ID('[finance].[Documents]', 'U') IS NOT NULL DROP TABLE [finance].[Documents];
GO
CREATE TABLE [finance].[Documents] (
    [DocumentsId] int IDENTITY(1,1) NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [IsActive] bit NULL DEFAULT ((0)),
    [CorrelationGuid_2] uniqueidentifier NULL,
    [HashBytes_3] varbinary(max) NOT NULL,
    [PayloadXml_4] xml NULL,
    [StatusCode_5] int NULL,
    [Col_7] bigint NOT NULL,
    [Name_7] nvarchar(100) NULL,
    [Col_9] nvarchar(255) NULL,
    [Col_10] nvarchar(max) NOT NULL,
    [Col_11] varchar(50) NULL,
    [Col_12] varchar(max) NULL,
    CONSTRAINT [PK_finance_Documents] PRIMARY KEY CLUSTERED ([DocumentsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for finance.Documents', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Documents';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute CreatedAtUtc for Documents', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Documents', @level2type=N'COLUMN', @level2name=N'CreatedAtUtc';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute StatusCode_5 for Documents', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Documents', @level2type=N'COLUMN', @level2name=N'StatusCode_5';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_11 for Documents', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Documents', @level2type=N'COLUMN', @level2name=N'Col_11';
GO
IF OBJECT_ID('[finance].[Contracts]', 'U') IS NOT NULL DROP TABLE [finance].[Contracts];
GO
CREATE TABLE [finance].[Contracts] (
    [ContractsId] bigint IDENTITY(1,1) NOT NULL,
    [Flag_0] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_1] uniqueidentifier NULL,
    [HashBytes_2] varbinary(max) NULL,
    [PayloadXml_3] xml NOT NULL,
    [StatusCode_4] int NULL,
    [RecordsId_FK] bigint NULL,
    CONSTRAINT [PK_finance_Contracts] PRIMARY KEY CLUSTERED ([ContractsId] ASC),
    CONSTRAINT [UQ_finance_Contracts_Flag_0] UNIQUE ([Flag_0] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for finance.Contracts', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Contracts';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Contracts', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Contracts', @level2type=N'COLUMN', @level2name=N'ContractsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute StatusCode_4 for Contracts', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Contracts', @level2type=N'COLUMN', @level2name=N'StatusCode_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to finance.Records', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Contracts', @level2type=N'COLUMN', @level2name=N'RecordsId_FK';
GO
IF OBJECT_ID('[finance].[Shipments]', 'U') IS NOT NULL DROP TABLE [finance].[Shipments];
GO
CREATE TABLE [finance].[Shipments] (
    [ShipmentsId] int IDENTITY(1,1) NOT NULL,
    [CorrelationGuid_0] uniqueidentifier NOT NULL,
    [HashBytes_1] varbinary(max) NULL,
    [PayloadXml_2] xml NULL,
    [StatusCode_3] int NOT NULL,
    [Col_5] bigint NULL,
    [Name_5] nvarchar(100) NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[ShipmentsId])),
    [EntriesId_FK] int NULL,
    CONSTRAINT [PK_finance_Shipments] PRIMARY KEY CLUSTERED ([ShipmentsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute StatusCode_3 for Shipments', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Shipments', @level2type=N'COLUMN', @level2name=N'StatusCode_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Shipments', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to finance.Entries', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Shipments', @level2type=N'COLUMN', @level2name=N'EntriesId_FK';
GO
IF OBJECT_ID('[finance].[Parcels]', 'U') IS NOT NULL DROP TABLE [finance].[Parcels];
GO
CREATE TABLE [finance].[Parcels] (
    [ParcelsId] int IDENTITY(1,1) NOT NULL,
    [HashBytes_0] varbinary(max) NOT NULL,
    [PayloadXml_1] xml NULL,
    [StatusCode_2] int NULL,
    [Col_4] bigint NOT NULL,
    [Name_4] nvarchar(100) NULL,
    [Col_6] nvarchar(255) NULL,
    [Col_7] nvarchar(max) NOT NULL,
    CONSTRAINT [PK_finance_Parcels] PRIMARY KEY CLUSTERED ([ParcelsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Parcels', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Parcels', @level2type=N'COLUMN', @level2name=N'ParcelsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute StatusCode_2 for Parcels', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Parcels', @level2type=N'COLUMN', @level2name=N'StatusCode_2';
GO
IF OBJECT_ID('[finance].[Adjustments]', 'U') IS NOT NULL DROP TABLE [finance].[Adjustments];
GO
CREATE TABLE [finance].[Adjustments] (
    [AdjustmentsId] int IDENTITY(1,1) NOT NULL,
    [PayloadXml_0] xml NOT NULL,
    [StatusCode_1] int NULL,
    [Col_3] bigint NULL,
    [Name_3] nvarchar(100) NOT NULL,
    [Col_5] nvarchar(255) NULL,
    [Col_6] nvarchar(max) NULL,
    [Col_7] varchar(50) NOT NULL,
    [Col_8] varchar(max) NULL,
    [DocumentsId_FK] int NULL,
    CONSTRAINT [PK_finance_Adjustments] PRIMARY KEY CLUSTERED ([AdjustmentsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute StatusCode_1 for Adjustments', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Adjustments', @level2type=N'COLUMN', @level2name=N'StatusCode_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_7 for Adjustments', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Adjustments', @level2type=N'COLUMN', @level2name=N'Col_7';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to finance.Documents', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Adjustments', @level2type=N'COLUMN', @level2name=N'DocumentsId_FK';
GO
IF OBJECT_ID('[finance].[Allocations]', 'U') IS NOT NULL DROP TABLE [finance].[Allocations];
GO
CREATE TABLE [finance].[Allocations] (
    [AllocationsId] bigint IDENTITY(1,1) NOT NULL,
    [StatusCode_0] int NOT NULL,
    [Col_2] bigint NULL,
    [Name_2] nvarchar(100) NULL,
    [Col_4] nvarchar(255) NOT NULL,
    [Col_5] nvarchar(max) NULL,
    [Col_6] varchar(50) NULL,
    [Col_7] varchar(max) NOT NULL,
    [Amount_7] decimal(18,2) NULL,
    [Amount_8] decimal(10,4) NULL,
    [OrdersId_FK] int NULL,
    CONSTRAINT [PK_finance_Allocations] PRIMARY KEY CLUSTERED ([AllocationsId] ASC),
    CONSTRAINT [CK_finance_Allocations_PositiveStatus] CHECK ([Amount_8] IS NULL OR [StatusCode_0] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for finance.Allocations', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Allocations';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Allocations', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Allocations', @level2type=N'COLUMN', @level2name=N'AllocationsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute StatusCode_0 for Allocations', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Allocations', @level2type=N'COLUMN', @level2name=N'StatusCode_0';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_6 for Allocations', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Allocations', @level2type=N'COLUMN', @level2name=N'Col_6';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to finance.Orders', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Allocations', @level2type=N'COLUMN', @level2name=N'OrdersId_FK';
GO
IF OBJECT_ID('[finance].[Schedules]', 'U') IS NOT NULL DROP TABLE [finance].[Schedules];
GO
CREATE TABLE [finance].[Schedules] (
    [SchedulesId] int IDENTITY(1,1) NOT NULL,
    [Col_1] bigint NOT NULL,
    [Name_1] nvarchar(100) NULL,
    [Col_3] nvarchar(255) NULL,
    [Col_4] nvarchar(max) NOT NULL,
    [Col_5] varchar(50) NULL,
    [Col_6] varchar(max) NULL,
    [Amount_6] decimal(18,2) NOT NULL,
    [Amount_7] decimal(10,4) NULL,
    [EventTimestamp_8] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_9] bit NOT NULL DEFAULT ((0)),
    CONSTRAINT [PK_finance_Schedules] PRIMARY KEY CLUSTERED ([SchedulesId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for finance.Schedules', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Schedules';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_5 for Schedules', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Schedules', @level2type=N'COLUMN', @level2name=N'Col_5';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Flag_9 for Schedules', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Schedules', @level2type=N'COLUMN', @level2name=N'Flag_9';
GO
IF OBJECT_ID('[finance].[Metrics]', 'U') IS NOT NULL DROP TABLE [finance].[Metrics];
GO
CREATE TABLE [finance].[Metrics] (
    [MetricsId] int IDENTITY(1,1) NOT NULL,
    [Name_0] nvarchar(100) NOT NULL,
    [Col_2] nvarchar(255) NULL,
    [Col_3] nvarchar(max) NULL,
    [Col_4] varchar(50) NOT NULL,
    [Col_5] varchar(max) NULL,
    [Amount_5] decimal(18,2) NULL,
    [Amount_6] decimal(10,4) NOT NULL,
    [EventTimestamp_7] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_8] bit NULL DEFAULT ((0)),
    [CorrelationGuid_9] uniqueidentifier NOT NULL,
    [HashBytes_10] varbinary(max) NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[MetricsId])) PERSISTED,
    [AllocationsId_FK] bigint NULL,
    CONSTRAINT [PK_finance_Metrics] PRIMARY KEY CLUSTERED ([MetricsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Metrics', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Metrics', @level2type=N'COLUMN', @level2name=N'MetricsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_4 for Metrics', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Metrics', @level2type=N'COLUMN', @level2name=N'Col_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Flag_8 for Metrics', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Metrics', @level2type=N'COLUMN', @level2name=N'Flag_8';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Metrics', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to finance.Allocations', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Metrics', @level2type=N'COLUMN', @level2name=N'AllocationsId_FK';
GO
IF OBJECT_ID('[finance].[Parameters]', 'U') IS NOT NULL DROP TABLE [finance].[Parameters];
GO
CREATE TABLE [finance].[Parameters] (
    [ParametersId] uniqueidentifier NOT NULL DEFAULT (newsequentialid()),
    [Col_1] nvarchar(255) NOT NULL,
    [Col_2] nvarchar(max) NULL,
    [Col_3] varchar(50) NULL,
    [Col_4] varchar(max) NOT NULL,
    [Amount_4] decimal(18,2) NULL,
    [Amount_5] decimal(10,4) NULL,
    [EventTimestamp_6] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [Flag_7] bit NULL DEFAULT ((0)),
    [CorrelationGuid_8] uniqueidentifier NULL,
    [HashBytes_9] varbinary(max) NOT NULL,
    [PayloadXml_10] xml NULL,
    [StatusCode_11] int NULL,
    [EventsId_FK] uniqueidentifier NULL,
    CONSTRAINT [PK_finance_Parameters] PRIMARY KEY CLUSTERED ([ParametersId] ASC),
    CONSTRAINT [UQ_finance_Parameters_Col_1] UNIQUE ([Col_1] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_3 for Parameters', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Parameters', @level2type=N'COLUMN', @level2name=N'Col_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Flag_7 for Parameters', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Parameters', @level2type=N'COLUMN', @level2name=N'Flag_7';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to finance.Events', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Parameters', @level2type=N'COLUMN', @level2name=N'EventsId_FK';
GO
IF OBJECT_ID('[finance].[Settings]', 'U') IS NOT NULL DROP TABLE [finance].[Settings];
GO
CREATE TABLE [finance].[Settings] (
    [SettingsId] bigint IDENTITY(1,1) NOT NULL,
    [Col_1] nvarchar(max) NOT NULL,
    [Col_2] varchar(50) NULL,
    [Col_3] varchar(max) NULL,
    [Amount_3] decimal(18,2) NOT NULL,
    [Amount_4] decimal(10,4) NULL,
    CONSTRAINT [PK_finance_Settings] PRIMARY KEY CLUSTERED ([SettingsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Settings', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Settings', @level2type=N'COLUMN', @level2name=N'SettingsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_2 for Settings', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Settings', @level2type=N'COLUMN', @level2name=N'Col_2';
GO
IF OBJECT_ID('[finance].[Snapshots]', 'U') IS NOT NULL DROP TABLE [finance].[Snapshots];
GO
CREATE TABLE [finance].[Snapshots] (
    [SnapshotsId] int IDENTITY(1,1) NOT NULL,
    [Col_1] varchar(50) NOT NULL,
    [Col_2] varchar(max) NULL,
    [Amount_2] decimal(18,2) NULL,
    [Amount_3] decimal(10,4) NOT NULL,
    [EventTimestamp_4] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_5] bit NULL DEFAULT ((0)),
    [ParcelsId_FK] int NULL,
    CONSTRAINT [PK_finance_Snapshots] PRIMARY KEY CLUSTERED ([SnapshotsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for finance.Snapshots', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Snapshots';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_1 for Snapshots', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Snapshots', @level2type=N'COLUMN', @level2name=N'Col_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Flag_5 for Snapshots', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Snapshots', @level2type=N'COLUMN', @level2name=N'Flag_5';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to finance.Parcels', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Snapshots', @level2type=N'COLUMN', @level2name=N'ParcelsId_FK';
GO
IF OBJECT_ID('[finance].[Audits]', 'U') IS NOT NULL DROP TABLE [finance].[Audits];
GO
CREATE TABLE [finance].[Audits] (
    [AuditsId] int IDENTITY(1,1) NOT NULL,
    [Col_1] varchar(max) NOT NULL,
    [Amount_1] decimal(18,2) NULL,
    [Amount_2] decimal(10,4) NULL,
    [EventTimestamp_3] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [Flag_4] bit NULL DEFAULT ((0)),
    [CorrelationGuid_5] uniqueidentifier NULL,
    [HashBytes_6] varbinary(max) NOT NULL,
    [RecordsId_FK] bigint NULL,
    CONSTRAINT [PK_finance_Audits] PRIMARY KEY CLUSTERED ([AuditsId] ASC),
    CONSTRAINT [CK_finance_Audits_PositiveStatus] CHECK ([HashBytes_6] IS NULL OR [Col_1] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for finance.Audits', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Audits';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Audits', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Audits', @level2type=N'COLUMN', @level2name=N'AuditsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Flag_4 for Audits', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Audits', @level2type=N'COLUMN', @level2name=N'Flag_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to finance.Records', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Audits', @level2type=N'COLUMN', @level2name=N'RecordsId_FK';
GO
IF OBJECT_ID('[finance].[Ledgers]', 'U') IS NOT NULL DROP TABLE [finance].[Ledgers];
GO
CREATE TABLE [finance].[Ledgers] (
    [LedgersId] int IDENTITY(1,1) NOT NULL,
    [Amount_0] decimal(18,2) NOT NULL,
    [Amount_1] decimal(10,4) NULL,
    [EventTimestamp_2] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_3] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_4] uniqueidentifier NULL,
    [HashBytes_5] varbinary(max) NULL,
    [PayloadXml_6] xml NOT NULL,
    [StatusCode_7] int NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[LedgersId])),
    [Cross_sales_EstimatesId] uniqueidentifier NULL,
    CONSTRAINT [PK_finance_Ledgers] PRIMARY KEY CLUSTERED ([LedgersId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Flag_3 for Ledgers', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Ledgers', @level2type=N'COLUMN', @level2name=N'Flag_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Ledgers', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Cross-domain link to sales.Estimates', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Ledgers', @level2type=N'COLUMN', @level2name=N'Cross_sales_EstimatesId';
GO
IF OBJECT_ID('[finance].[Accounts]', 'U') IS NOT NULL DROP TABLE [finance].[Accounts];
GO
CREATE TABLE [finance].[Accounts] (
    [AccountsId] bigint IDENTITY(1,1) NOT NULL,
    [Amount_0] decimal(10,4) NOT NULL,
    [EventTimestamp_1] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_2] bit NULL DEFAULT ((0)),
    [CorrelationGuid_3] uniqueidentifier NOT NULL,
    [HashBytes_4] varbinary(max) NULL,
    [PayloadXml_5] xml NULL,
    [StatusCode_6] int NOT NULL,
    [Col_8] bigint NULL,
    [Name_8] nvarchar(100) NULL,
    [MetricsId_FK] int NULL,
    CONSTRAINT [PK_finance_Accounts] PRIMARY KEY CLUSTERED ([AccountsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Accounts', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Accounts', @level2type=N'COLUMN', @level2name=N'AccountsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Flag_2 for Accounts', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Accounts', @level2type=N'COLUMN', @level2name=N'Flag_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_8 for Accounts', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Accounts', @level2type=N'COLUMN', @level2name=N'Col_8';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to finance.Metrics', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Accounts', @level2type=N'COLUMN', @level2name=N'MetricsId_FK';
GO
IF OBJECT_ID('[finance].[Vouchers]', 'U') IS NOT NULL DROP TABLE [finance].[Vouchers];
GO
CREATE TABLE [finance].[Vouchers] (
    [VouchersId] int IDENTITY(1,1) NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [IsActive] bit NULL DEFAULT ((0)),
    [CorrelationGuid_2] uniqueidentifier NULL,
    [HashBytes_3] varbinary(max) NOT NULL,
    [PayloadXml_4] xml NULL,
    [StatusCode_5] int NULL,
    [Col_7] bigint NOT NULL,
    [Name_7] nvarchar(100) NULL,
    [Col_9] nvarchar(255) NULL,
    [Col_10] nvarchar(max) NOT NULL,
    [ShipmentsId_FK] int NULL,
    CONSTRAINT [PK_finance_Vouchers] PRIMARY KEY CLUSTERED ([VouchersId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute IsActive for Vouchers', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Vouchers', @level2type=N'COLUMN', @level2name=N'IsActive';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_7 for Vouchers', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Vouchers', @level2type=N'COLUMN', @level2name=N'Col_7';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to finance.Shipments', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Vouchers', @level2type=N'COLUMN', @level2name=N'ShipmentsId_FK';
GO
IF OBJECT_ID('[finance].[z_legacy_employee_records]', 'U') IS NOT NULL DROP TABLE [finance].[z_legacy_employee_records];
GO
CREATE TABLE [finance].[z_legacy_employee_records] (
    [z_legacy_employee_recordsTenantId] int NOT NULL,
    [z_legacy_employee_recordsId] bigint NOT NULL,
    [Flag_0] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_1] uniqueidentifier NULL,
    [HashBytes_2] varbinary(max) NULL,
    [PayloadXml_3] xml NOT NULL,
    [StatusCode_4] int NULL,
    [Col_6] bigint NULL,
    [Name_6] nvarchar(100) NOT NULL,
    [Col_8] nvarchar(255) NULL,
    [Col_9] nvarchar(max) NULL,
    [Col_10] varchar(50) NOT NULL,
    [Col_11] varchar(max) NULL,
    CONSTRAINT [PK_finance_z_legacy_employee_records] PRIMARY KEY CLUSTERED ([z_legacy_employee_recordsTenantId] ASC, [z_legacy_employee_recordsId] ASC),
    CONSTRAINT [UQ_finance_z_legacy_employee_records_z_legacy_employee_recordsId] UNIQUE ([z_legacy_employee_recordsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for finance.z_legacy_employee_records', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'z_legacy_employee_records';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Tenant partition identifier for z_legacy_employee_records', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'z_legacy_employee_records', @level2type=N'COLUMN', @level2name=N'z_legacy_employee_recordsTenantId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary identity key for z_legacy_employee_records', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'z_legacy_employee_records', @level2type=N'COLUMN', @level2name=N'z_legacy_employee_recordsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Flag_0 for z_legacy_employee_records', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'z_legacy_employee_records', @level2type=N'COLUMN', @level2name=N'Flag_0';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_6 for z_legacy_employee_records', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'z_legacy_employee_records', @level2type=N'COLUMN', @level2name=N'Col_6';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_11 for z_legacy_employee_records', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'z_legacy_employee_records', @level2type=N'COLUMN', @level2name=N'Col_11';
GO
IF OBJECT_ID('[finance].[Disputes]', 'U') IS NOT NULL DROP TABLE [finance].[Disputes];
GO
CREATE TABLE [finance].[Disputes] (
    [DisputesId] int IDENTITY(1,1) NOT NULL,
    [CorrelationGuid_0] uniqueidentifier NOT NULL,
    [HashBytes_1] varbinary(max) NULL,
    [PayloadXml_2] xml NULL,
    [StatusCode_3] int NOT NULL,
    [Col_5] bigint NULL,
    [Name_5] nvarchar(100) NULL,
    [Col_7] nvarchar(255) NOT NULL,
    [Col_8] nvarchar(max) NULL,
    [Col_9] varchar(50) NULL,
    [Col_10] varchar(max) NOT NULL,
    [Amount_10] decimal(18,2) NULL,
    [Amount_11] decimal(10,4) NULL,
    [EventsId_FK] uniqueidentifier NULL,
    CONSTRAINT [PK_finance_Disputes] PRIMARY KEY CLUSTERED ([DisputesId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for finance.Disputes', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Disputes';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_5 for Disputes', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Disputes', @level2type=N'COLUMN', @level2name=N'Col_5';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_10 for Disputes', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Disputes', @level2type=N'COLUMN', @level2name=N'Col_10';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to finance.Events', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Disputes', @level2type=N'COLUMN', @level2name=N'EventsId_FK';
GO
IF OBJECT_ID('[finance].[Invoices]', 'U') IS NOT NULL DROP TABLE [finance].[Invoices];
GO
CREATE TABLE [finance].[Invoices] (
    [InvoicesId] bigint IDENTITY(1,1) NOT NULL,
    [HashBytes_0] varbinary(max) NOT NULL,
    [PayloadXml_1] xml NULL,
    [StatusCode_2] int NULL,
    [Col_4] bigint NOT NULL,
    [Name_4] nvarchar(100) NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[InvoicesId])) PERSISTED,
    [TransactionsId_FK] bigint NULL,
    CONSTRAINT [PK_finance_Invoices] PRIMARY KEY CLUSTERED ([InvoicesId] ASC),
    CONSTRAINT [CK_finance_Invoices_PositiveStatus] CHECK ([TotalWithTax] IS NULL OR [HashBytes_0] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Invoices', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Invoices', @level2type=N'COLUMN', @level2name=N'InvoicesId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_4 for Invoices', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Invoices', @level2type=N'COLUMN', @level2name=N'Col_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Invoices', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to finance.Transactions', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Invoices', @level2type=N'COLUMN', @level2name=N'TransactionsId_FK';
GO
IF OBJECT_ID('[finance].[Statements]', 'U') IS NOT NULL DROP TABLE [finance].[Statements];
GO
CREATE TABLE [finance].[Statements] (
    [StatementsId] uniqueidentifier NOT NULL DEFAULT (newsequentialid()),
    [PayloadXml_0] xml NOT NULL,
    [StatusCode_1] int NULL,
    [Col_3] bigint NULL,
    [Name_3] nvarchar(100) NOT NULL,
    [Col_5] nvarchar(255) NULL,
    [Col_6] nvarchar(max) NULL,
    CONSTRAINT [PK_finance_Statements] PRIMARY KEY CLUSTERED ([StatementsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_3 for Statements', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Statements', @level2type=N'COLUMN', @level2name=N'Col_3';
GO
IF OBJECT_ID('[finance].[Receipts]', 'U') IS NOT NULL DROP TABLE [finance].[Receipts];
GO
CREATE TABLE [finance].[Receipts] (
    [ReceiptsId] int IDENTITY(1,1) NOT NULL,
    [StatusCode_0] int NOT NULL,
    [Col_2] bigint NULL,
    [Name_2] nvarchar(100) NULL,
    [Col_4] nvarchar(255) NOT NULL,
    [Col_5] nvarchar(max) NULL,
    [Col_6] varchar(50) NULL,
    [Col_7] varchar(max) NOT NULL,
    [SnapshotsId_FK] int NULL,
    CONSTRAINT [PK_finance_Receipts] PRIMARY KEY CLUSTERED ([ReceiptsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Receipts', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Receipts', @level2type=N'COLUMN', @level2name=N'ReceiptsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_2 for Receipts', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Receipts', @level2type=N'COLUMN', @level2name=N'Col_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_7 for Receipts', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Receipts', @level2type=N'COLUMN', @level2name=N'Col_7';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to finance.Snapshots', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Receipts', @level2type=N'COLUMN', @level2name=N'SnapshotsId_FK';
GO
IF OBJECT_ID('[finance].[Discounts]', 'U') IS NOT NULL DROP TABLE [finance].[Discounts];
GO
CREATE TABLE [finance].[Discounts] (
    [DiscountsId] int IDENTITY(1,1) NOT NULL,
    [Col_1] bigint NOT NULL,
    [Name_1] nvarchar(100) NULL,
    [Col_3] nvarchar(255) NULL,
    [Col_4] nvarchar(max) NOT NULL,
    [Col_5] varchar(50) NULL,
    [Col_6] varchar(max) NULL,
    [Amount_6] decimal(18,2) NOT NULL,
    [Amount_7] decimal(10,4) NULL,
    [SchedulesId_FK] int NULL,
    CONSTRAINT [PK_finance_Discounts] PRIMARY KEY CLUSTERED ([DiscountsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for finance.Discounts', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Discounts';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_1 for Discounts', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Discounts', @level2type=N'COLUMN', @level2name=N'Col_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_6 for Discounts', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Discounts', @level2type=N'COLUMN', @level2name=N'Col_6';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to finance.Schedules', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Discounts', @level2type=N'COLUMN', @level2name=N'SchedulesId_FK';
GO
IF OBJECT_ID('[finance].[Coupons]', 'U') IS NOT NULL DROP TABLE [finance].[Coupons];
GO
CREATE TABLE [finance].[Coupons] (
    [CouponsId] bigint IDENTITY(1,1) NOT NULL,
    [Name_0] nvarchar(100) NOT NULL,
    [Col_2] nvarchar(255) NULL,
    [Col_3] nvarchar(max) NULL,
    [Col_4] varchar(50) NOT NULL,
    [Col_5] varchar(max) NULL,
    [Amount_5] decimal(18,2) NULL,
    [Amount_6] decimal(10,4) NOT NULL,
    [EventTimestamp_7] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_8] bit NULL DEFAULT ((0)),
    CONSTRAINT [PK_finance_Coupons] PRIMARY KEY CLUSTERED ([CouponsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for finance.Coupons', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Coupons';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Coupons', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Coupons', @level2type=N'COLUMN', @level2name=N'CouponsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_5 for Coupons', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Coupons', @level2type=N'COLUMN', @level2name=N'Col_5';
GO
IF OBJECT_ID('[finance].[Promotions]', 'U') IS NOT NULL DROP TABLE [finance].[Promotions];
GO
CREATE TABLE [finance].[Promotions] (
    [PromotionsId] int IDENTITY(1,1) NOT NULL,
    [Col_1] nvarchar(255) NOT NULL,
    [Col_2] nvarchar(max) NULL,
    [Col_3] varchar(50) NULL,
    [Col_4] varchar(max) NOT NULL,
    [Amount_4] decimal(18,2) NULL,
    [Amount_5] decimal(10,4) NULL,
    [EventTimestamp_6] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [Flag_7] bit NULL DEFAULT ((0)),
    [CorrelationGuid_8] uniqueidentifier NULL,
    [HashBytes_9] varbinary(max) NOT NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[PromotionsId])),
    [EventsId_FK] uniqueidentifier NULL,
    CONSTRAINT [PK_finance_Promotions] PRIMARY KEY CLUSTERED ([PromotionsId] ASC),
    CONSTRAINT [UQ_finance_Promotions_Col_1] UNIQUE ([Col_1] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_4 for Promotions', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Promotions', @level2type=N'COLUMN', @level2name=N'Col_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute CorrelationGuid_8 for Promotions', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Promotions', @level2type=N'COLUMN', @level2name=N'CorrelationGuid_8';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Promotions', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to finance.Events', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Promotions', @level2type=N'COLUMN', @level2name=N'EventsId_FK';
GO
IF OBJECT_ID('[finance].[Quotes]', 'U') IS NOT NULL DROP TABLE [finance].[Quotes];
GO
CREATE TABLE [finance].[Quotes] (
    [QuotesId] int IDENTITY(1,1) NOT NULL,
    [Col_1] nvarchar(max) NOT NULL,
    [Col_2] varchar(50) NULL,
    [Col_3] varchar(max) NULL,
    [Amount_3] decimal(18,2) NOT NULL,
    [Amount_4] decimal(10,4) NULL,
    [EventTimestamp_5] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_6] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_7] uniqueidentifier NULL,
    [HashBytes_8] varbinary(max) NULL,
    [PayloadXml_9] xml NOT NULL,
    [StatusCode_10] int NULL,
    [BatchesId_FK] int NULL,
    CONSTRAINT [PK_finance_Quotes] PRIMARY KEY CLUSTERED ([QuotesId] ASC),
    CONSTRAINT [CK_finance_Quotes_PositiveStatus] CHECK ([StatusCode_10] IS NULL OR [Col_1] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Quotes', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Quotes', @level2type=N'COLUMN', @level2name=N'QuotesId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_3 for Quotes', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Quotes', @level2type=N'COLUMN', @level2name=N'Col_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute CorrelationGuid_7 for Quotes', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Quotes', @level2type=N'COLUMN', @level2name=N'CorrelationGuid_7';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to finance.Batches', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Quotes', @level2type=N'COLUMN', @level2name=N'BatchesId_FK';
GO
IF OBJECT_ID('[finance].[Estimates]', 'U') IS NOT NULL DROP TABLE [finance].[Estimates];
GO
CREATE TABLE [finance].[Estimates] (
    [EstimatesId] int IDENTITY(1,1) NOT NULL,
    [Col_1] varchar(50) NOT NULL,
    [Col_2] varchar(max) NULL,
    [Amount_2] decimal(18,2) NULL,
    [Amount_3] decimal(10,4) NOT NULL,
    [EventTimestamp_4] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_5] bit NULL DEFAULT ((0)),
    [CorrelationGuid_6] uniqueidentifier NOT NULL,
    [HashBytes_7] varbinary(max) NULL,
    [PayloadXml_8] xml NULL,
    [StatusCode_9] int NOT NULL,
    [Col_11] bigint NULL,
    [Name_11] nvarchar(100) NULL,
    CONSTRAINT [PK_finance_Estimates] PRIMARY KEY CLUSTERED ([EstimatesId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_2 for Estimates', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Estimates', @level2type=N'COLUMN', @level2name=N'Col_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute CorrelationGuid_6 for Estimates', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Estimates', @level2type=N'COLUMN', @level2name=N'CorrelationGuid_6';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Name_11 for Estimates', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Estimates', @level2type=N'COLUMN', @level2name=N'Name_11';
GO
IF OBJECT_ID('[finance].[Proposals]', 'U') IS NOT NULL DROP TABLE [finance].[Proposals];
GO
CREATE TABLE [finance].[Proposals] (
    [ProposalsId] bigint IDENTITY(1,1) NOT NULL,
    [Col_1] varchar(max) NOT NULL,
    [Amount_1] decimal(18,2) NULL,
    [Amount_2] decimal(10,4) NULL,
    [EventTimestamp_3] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [Flag_4] bit NULL DEFAULT ((0)),
    [DiscountsId_FK] int NULL,
    [ParentProposalsId] bigint NULL,
    CONSTRAINT [PK_finance_Proposals] PRIMARY KEY CLUSTERED ([ProposalsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for finance.Proposals', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Proposals';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Proposals', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Proposals', @level2type=N'COLUMN', @level2name=N'ProposalsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_1 for Proposals', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Proposals', @level2type=N'COLUMN', @level2name=N'Col_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to finance.Discounts', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Proposals', @level2type=N'COLUMN', @level2name=N'DiscountsId_FK';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Hierarchical self-reference in Proposals', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Proposals', @level2type=N'COLUMN', @level2name=N'ParentProposalsId';
GO
IF OBJECT_ID('[finance].[Suppliers]', 'U') IS NOT NULL DROP TABLE [finance].[Suppliers];
GO
CREATE TABLE [finance].[Suppliers] (
    [SuppliersId] int IDENTITY(1,1) NOT NULL,
    [Amount_0] decimal(18,2) NOT NULL,
    [Amount_1] decimal(10,4) NULL,
    [EventTimestamp_2] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_3] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_4] uniqueidentifier NULL,
    [HashBytes_5] varbinary(max) NULL,
    [InvoicesId_FK] bigint NULL,
    CONSTRAINT [PK_finance_Suppliers] PRIMARY KEY CLUSTERED ([SuppliersId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for finance.Suppliers', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Suppliers';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute CorrelationGuid_4 for Suppliers', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Suppliers', @level2type=N'COLUMN', @level2name=N'CorrelationGuid_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to finance.Invoices', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Suppliers', @level2type=N'COLUMN', @level2name=N'InvoicesId_FK';
GO
IF OBJECT_ID('[finance].[Vendors]', 'U') IS NOT NULL DROP TABLE [finance].[Vendors];
GO
CREATE TABLE [finance].[Vendors] (
    [VendorsId] int IDENTITY(1,1) NOT NULL,
    [Amount_0] decimal(10,4) NOT NULL,
    [EventTimestamp_1] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_2] bit NULL DEFAULT ((0)),
    [CorrelationGuid_3] uniqueidentifier NOT NULL,
    [HashBytes_4] varbinary(max) NULL,
    [PayloadXml_5] xml NULL,
    [StatusCode_6] int NOT NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[VendorsId])) PERSISTED,
    CONSTRAINT [PK_finance_Vendors] PRIMARY KEY CLUSTERED ([VendorsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Vendors', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Vendors', @level2type=N'COLUMN', @level2name=N'VendorsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute CorrelationGuid_3 for Vendors', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Vendors', @level2type=N'COLUMN', @level2name=N'CorrelationGuid_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Vendors', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
IF OBJECT_ID('[finance].[Customers]', 'U') IS NOT NULL DROP TABLE [finance].[Customers];
GO
CREATE TABLE [finance].[Customers] (
    [CustomersId] uniqueidentifier NOT NULL DEFAULT (newsequentialid()),
    [CreatedAtUtc] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [IsActive] bit NULL DEFAULT ((0)),
    [CorrelationGuid_2] uniqueidentifier NULL,
    [HashBytes_3] varbinary(max) NOT NULL,
    [PayloadXml_4] xml NULL,
    [StatusCode_5] int NULL,
    [Col_7] bigint NOT NULL,
    [Name_7] nvarchar(100) NULL,
    [SnapshotsId_FK] int NULL,
    CONSTRAINT [PK_finance_Customers] PRIMARY KEY CLUSTERED ([CustomersId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute CorrelationGuid_2 for Customers', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Customers', @level2type=N'COLUMN', @level2name=N'CorrelationGuid_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Name_7 for Customers', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Customers', @level2type=N'COLUMN', @level2name=N'Name_7';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to finance.Snapshots', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Customers', @level2type=N'COLUMN', @level2name=N'SnapshotsId_FK';
GO
IF OBJECT_ID('[finance].[Partners]', 'U') IS NOT NULL DROP TABLE [finance].[Partners];
GO
CREATE TABLE [finance].[Partners] (
    [PartnersId] bigint IDENTITY(1,1) NOT NULL,
    [Flag_0] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_1] uniqueidentifier NULL,
    [HashBytes_2] varbinary(max) NULL,
    [PayloadXml_3] xml NOT NULL,
    [StatusCode_4] int NULL,
    [Col_6] bigint NULL,
    [Name_6] nvarchar(100) NOT NULL,
    [Col_8] nvarchar(255) NULL,
    [Col_9] nvarchar(max) NULL,
    [MetricsId_FK] int NULL,
    CONSTRAINT [PK_finance_Partners] PRIMARY KEY CLUSTERED ([PartnersId] ASC),
    CONSTRAINT [UQ_finance_Partners_Flag_0] UNIQUE ([Flag_0] ASC),
    CONSTRAINT [CK_finance_Partners_PositiveStatus] CHECK ([Col_9] IS NULL OR [Flag_0] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Partners', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Partners', @level2type=N'COLUMN', @level2name=N'PartnersId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute CorrelationGuid_1 for Partners', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Partners', @level2type=N'COLUMN', @level2name=N'CorrelationGuid_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Name_6 for Partners', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Partners', @level2type=N'COLUMN', @level2name=N'Name_6';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to finance.Metrics', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Partners', @level2type=N'COLUMN', @level2name=N'MetricsId_FK';
GO
IF OBJECT_ID('[finance].[Agents]', 'U') IS NOT NULL DROP TABLE [finance].[Agents];
GO
CREATE TABLE [finance].[Agents] (
    [AgentsId] int IDENTITY(1,1) NOT NULL,
    [CorrelationGuid_0] uniqueidentifier NOT NULL,
    [HashBytes_1] varbinary(max) NULL,
    [PayloadXml_2] xml NULL,
    [StatusCode_3] int NOT NULL,
    [Col_5] bigint NULL,
    [Name_5] nvarchar(100) NULL,
    [Col_7] nvarchar(255) NOT NULL,
    [Col_8] nvarchar(max) NULL,
    [Col_9] varchar(50) NULL,
    [Col_10] varchar(max) NOT NULL,
    CONSTRAINT [PK_finance_Agents] PRIMARY KEY CLUSTERED ([AgentsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for finance.Agents', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Agents';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute CorrelationGuid_0 for Agents', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Agents', @level2type=N'COLUMN', @level2name=N'CorrelationGuid_0';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Name_5 for Agents', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Agents', @level2type=N'COLUMN', @level2name=N'Name_5';
GO
IF OBJECT_ID('[finance].[Notifications]', 'U') IS NOT NULL DROP TABLE [finance].[Notifications];
GO
CREATE TABLE [finance].[Notifications] (
    [NotificationsId] int IDENTITY(1,1) NOT NULL,
    [HashBytes_0] varbinary(max) NOT NULL,
    [PayloadXml_1] xml NULL,
    [StatusCode_2] int NULL,
    [Col_4] bigint NOT NULL,
    [Name_4] nvarchar(100) NULL,
    [Col_6] nvarchar(255) NULL,
    [Col_7] nvarchar(max) NOT NULL,
    [Col_8] varchar(50) NULL,
    [Col_9] varchar(max) NULL,
    [Amount_9] decimal(18,2) NOT NULL,
    [Amount_10] decimal(10,4) NULL,
    [ContractsId_FK] bigint NULL,
    CONSTRAINT [PK_finance_Notifications] PRIMARY KEY CLUSTERED ([NotificationsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for finance.Notifications', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Notifications';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Notifications', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Notifications', @level2type=N'COLUMN', @level2name=N'NotificationsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Name_4 for Notifications', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Notifications', @level2type=N'COLUMN', @level2name=N'Name_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_9 for Notifications', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Notifications', @level2type=N'COLUMN', @level2name=N'Amount_9';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to finance.Contracts', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Notifications', @level2type=N'COLUMN', @level2name=N'ContractsId_FK';
GO
IF OBJECT_ID('[finance].[Messages]', 'U') IS NOT NULL DROP TABLE [finance].[Messages];
GO
CREATE TABLE [finance].[Messages] (
    [MessagesId] int IDENTITY(1,1) NOT NULL,
    [PayloadXml_0] xml NOT NULL,
    [StatusCode_1] int NULL,
    [Col_3] bigint NULL,
    [Name_3] nvarchar(100) NOT NULL,
    [Col_5] nvarchar(255) NULL,
    [Col_6] nvarchar(max) NULL,
    [Col_7] varchar(50) NOT NULL,
    [Col_8] varchar(max) NULL,
    [Amount_8] decimal(18,2) NULL,
    [Amount_9] decimal(10,4) NOT NULL,
    [EventTimestamp_10] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_11] bit NULL DEFAULT ((0)),
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[MessagesId])),
    [EventsId_FK] uniqueidentifier NULL,
    CONSTRAINT [PK_finance_Messages] PRIMARY KEY CLUSTERED ([MessagesId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Name_3 for Messages', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Messages', @level2type=N'COLUMN', @level2name=N'Name_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_8 for Messages', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Messages', @level2type=N'COLUMN', @level2name=N'Amount_8';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Messages', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to finance.Events', @level0type=N'SCHEMA', @level0name=N'finance', @level1type=N'TABLE', @level1name=N'Messages', @level2type=N'COLUMN', @level2name=N'EventsId_FK';
GO
IF OBJECT_ID('[logistics].[Orders]', 'U') IS NOT NULL DROP TABLE [logistics].[Orders];
GO
CREATE TABLE [logistics].[Orders] (
    [OrdersId] bigint IDENTITY(1,1) NOT NULL,
    [StatusCode_0] int NOT NULL,
    [Col_2] bigint NULL,
    [Name_2] nvarchar(100) NULL,
    [Col_4] nvarchar(255) NOT NULL,
    [Col_5] nvarchar(max) NULL,
    CONSTRAINT [PK_logistics_Orders] PRIMARY KEY CLUSTERED ([OrdersId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Orders', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Orders', @level2type=N'COLUMN', @level2name=N'OrdersId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Name_2 for Orders', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Orders', @level2type=N'COLUMN', @level2name=N'Name_2';
GO
IF OBJECT_ID('[logistics].[Items]', 'U') IS NOT NULL DROP TABLE [logistics].[Items];
GO
CREATE TABLE [logistics].[Items] (
    [ItemsId] int IDENTITY(1,1) NOT NULL,
    [Col_1] bigint NOT NULL,
    [Name_1] nvarchar(100) NULL,
    [Col_3] nvarchar(255) NULL,
    [Col_4] nvarchar(max) NOT NULL,
    [Col_5] varchar(50) NULL,
    [Col_6] varchar(max) NULL,
    [OrdersId_FK] bigint NULL,
    CONSTRAINT [PK_logistics_Items] PRIMARY KEY CLUSTERED ([ItemsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Name_1 for Items', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Items', @level2type=N'COLUMN', @level2name=N'Name_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to logistics.Orders', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Items', @level2type=N'COLUMN', @level2name=N'OrdersId_FK';
GO
IF OBJECT_ID('[logistics].[Transactions]', 'U') IS NOT NULL DROP TABLE [logistics].[Transactions];
GO
CREATE TABLE [logistics].[Transactions] (
    [TransactionsId] int IDENTITY(1,1) NOT NULL,
    [Name_0] nvarchar(100) NOT NULL,
    [Col_2] nvarchar(255) NULL,
    [Col_3] nvarchar(max) NULL,
    [Col_4] varchar(50) NOT NULL,
    [Col_5] varchar(max) NULL,
    [Amount_5] decimal(18,2) NULL,
    [Amount_6] decimal(10,4) NOT NULL,
    [OrdersId_FK] bigint NULL,
    CONSTRAINT [PK_logistics_Transactions] PRIMARY KEY CLUSTERED ([TransactionsId] ASC),
    CONSTRAINT [CK_logistics_Transactions_PositiveStatus] CHECK ([Amount_6] IS NULL OR [Name_0] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for logistics.Transactions', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Transactions';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Transactions', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Transactions', @level2type=N'COLUMN', @level2name=N'TransactionsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Name_0 for Transactions', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Transactions', @level2type=N'COLUMN', @level2name=N'Name_0';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_5 for Transactions', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Transactions', @level2type=N'COLUMN', @level2name=N'Amount_5';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to logistics.Orders', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Transactions', @level2type=N'COLUMN', @level2name=N'OrdersId_FK';
GO
IF OBJECT_ID('[logistics].[Batches]', 'U') IS NOT NULL DROP TABLE [logistics].[Batches];
GO
CREATE TABLE [logistics].[Batches] (
    [BatchesId] int IDENTITY(1,1) NOT NULL,
    [Col_1] nvarchar(255) NOT NULL,
    [Col_2] nvarchar(max) NULL,
    [Col_3] varchar(50) NULL,
    [Col_4] varchar(max) NOT NULL,
    [Amount_4] decimal(18,2) NULL,
    [Amount_5] decimal(10,4) NULL,
    [EventTimestamp_6] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [Flag_7] bit NULL DEFAULT ((0)),
    CONSTRAINT [PK_logistics_Batches] PRIMARY KEY CLUSTERED ([BatchesId] ASC),
    CONSTRAINT [UQ_logistics_Batches_Col_1] UNIQUE ([Col_1] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for logistics.Batches', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Batches';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_4 for Batches', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Batches', @level2type=N'COLUMN', @level2name=N'Amount_4';
GO
IF OBJECT_ID('[logistics].[Categories]', 'U') IS NOT NULL DROP TABLE [logistics].[Categories];
GO
CREATE TABLE [logistics].[Categories] (
    [CategoriesId] bigint IDENTITY(1,1) NOT NULL,
    [Col_1] nvarchar(max) NOT NULL,
    [Col_2] varchar(50) NULL,
    [Col_3] varchar(max) NULL,
    [Amount_3] decimal(18,2) NOT NULL,
    [Amount_4] decimal(10,4) NULL,
    [EventTimestamp_5] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_6] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_7] uniqueidentifier NULL,
    [HashBytes_8] varbinary(max) NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[CategoriesId])) PERSISTED,
    [OrdersId_FK] bigint NULL,
    CONSTRAINT [PK_logistics_Categories] PRIMARY KEY CLUSTERED ([CategoriesId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Categories', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Categories', @level2type=N'COLUMN', @level2name=N'CategoriesId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_3 for Categories', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Categories', @level2type=N'COLUMN', @level2name=N'Amount_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute HashBytes_8 for Categories', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Categories', @level2type=N'COLUMN', @level2name=N'HashBytes_8';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Categories', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to logistics.Orders', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Categories', @level2type=N'COLUMN', @level2name=N'OrdersId_FK';
GO
IF OBJECT_ID('[logistics].[Entries]', 'U') IS NOT NULL DROP TABLE [logistics].[Entries];
GO
CREATE TABLE [logistics].[Entries] (
    [EntriesId] uniqueidentifier NOT NULL DEFAULT (newsequentialid()),
    [Col_1] varchar(50) NOT NULL,
    [Col_2] varchar(max) NULL,
    [Amount_2] decimal(18,2) NULL,
    [Amount_3] decimal(10,4) NOT NULL,
    [EventTimestamp_4] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_5] bit NULL DEFAULT ((0)),
    [CorrelationGuid_6] uniqueidentifier NOT NULL,
    [HashBytes_7] varbinary(max) NULL,
    [PayloadXml_8] xml NULL,
    [StatusCode_9] int NOT NULL,
    [BatchesId_FK] int NULL,
    CONSTRAINT [PK_logistics_Entries] PRIMARY KEY CLUSTERED ([EntriesId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_2 for Entries', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Entries', @level2type=N'COLUMN', @level2name=N'Amount_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute HashBytes_7 for Entries', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Entries', @level2type=N'COLUMN', @level2name=N'HashBytes_7';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to logistics.Batches', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Entries', @level2type=N'COLUMN', @level2name=N'BatchesId_FK';
GO
IF OBJECT_ID('[logistics].[Records]', 'U') IS NOT NULL DROP TABLE [logistics].[Records];
GO
CREATE TABLE [logistics].[Records] (
    [RecordsId] int IDENTITY(1,1) NOT NULL,
    [Col_1] varchar(max) NOT NULL,
    [Amount_1] decimal(18,2) NULL,
    [Amount_2] decimal(10,4) NULL,
    [EventTimestamp_3] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [Flag_4] bit NULL DEFAULT ((0)),
    [CorrelationGuid_5] uniqueidentifier NULL,
    [HashBytes_6] varbinary(max) NOT NULL,
    [PayloadXml_7] xml NULL,
    [StatusCode_8] int NULL,
    [Col_10] bigint NOT NULL,
    [Name_10] nvarchar(100) NULL,
    CONSTRAINT [PK_logistics_Records] PRIMARY KEY CLUSTERED ([RecordsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Records', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Records', @level2type=N'COLUMN', @level2name=N'RecordsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_1 for Records', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Records', @level2type=N'COLUMN', @level2name=N'Amount_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute HashBytes_6 for Records', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Records', @level2type=N'COLUMN', @level2name=N'HashBytes_6';
GO
IF OBJECT_ID('[logistics].[Events]', 'U') IS NOT NULL DROP TABLE [logistics].[Events];
GO
CREATE TABLE [logistics].[Events] (
    [EventsTenantId] int NOT NULL,
    [EventsId] bigint NOT NULL,
    [Amount_0] decimal(18,2) NOT NULL,
    [Amount_1] decimal(10,4) NULL,
    [EventTimestamp_2] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_3] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_4] uniqueidentifier NULL,
    [HashBytes_5] varbinary(max) NULL,
    [PayloadXml_6] xml NOT NULL,
    [StatusCode_7] int NULL,
    [Col_9] bigint NULL,
    [Name_9] nvarchar(100) NOT NULL,
    [Col_11] nvarchar(255) NULL,
    [Col_12] nvarchar(max) NULL,
    [OrdersId_FK] bigint NULL,
    CONSTRAINT [PK_logistics_Events] PRIMARY KEY CLUSTERED ([EventsTenantId] ASC, [EventsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for logistics.Events', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Events';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_0 for Events', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Events', @level2type=N'COLUMN', @level2name=N'Amount_0';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute HashBytes_5 for Events', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Events', @level2type=N'COLUMN', @level2name=N'HashBytes_5';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_11 for Events', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Events', @level2type=N'COLUMN', @level2name=N'Col_11';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to logistics.Orders', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Events', @level2type=N'COLUMN', @level2name=N'OrdersId_FK';
GO
IF OBJECT_ID('[logistics].[Profiles]', 'U') IS NOT NULL DROP TABLE [logistics].[Profiles];
GO
CREATE TABLE [logistics].[Profiles] (
    [ProfilesId] bigint IDENTITY(1,1) NOT NULL,
    [Amount_0] decimal(10,4) NOT NULL,
    [EventTimestamp_1] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_2] bit NULL DEFAULT ((0)),
    [CorrelationGuid_3] uniqueidentifier NOT NULL,
    [HashBytes_4] varbinary(max) NULL,
    [ItemsId_FK] int NULL,
    CONSTRAINT [PK_logistics_Profiles] PRIMARY KEY CLUSTERED ([ProfilesId] ASC),
    CONSTRAINT [CK_logistics_Profiles_PositiveStatus] CHECK ([HashBytes_4] IS NULL OR [Amount_0] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for logistics.Profiles', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Profiles';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Profiles', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Profiles', @level2type=N'COLUMN', @level2name=N'ProfilesId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute HashBytes_4 for Profiles', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Profiles', @level2type=N'COLUMN', @level2name=N'HashBytes_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to logistics.Items', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Profiles', @level2type=N'COLUMN', @level2name=N'ItemsId_FK';
GO
IF OBJECT_ID('[logistics].[Documents]', 'U') IS NOT NULL DROP TABLE [logistics].[Documents];
GO
CREATE TABLE [logistics].[Documents] (
    [DocumentsId] int IDENTITY(1,1) NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [IsActive] bit NULL DEFAULT ((0)),
    [CorrelationGuid_2] uniqueidentifier NULL,
    [HashBytes_3] varbinary(max) NOT NULL,
    [PayloadXml_4] xml NULL,
    [StatusCode_5] int NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[DocumentsId])),
    CONSTRAINT [PK_logistics_Documents] PRIMARY KEY CLUSTERED ([DocumentsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute HashBytes_3 for Documents', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Documents', @level2type=N'COLUMN', @level2name=N'HashBytes_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Documents', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
IF OBJECT_ID('[logistics].[Contracts]', 'U') IS NOT NULL DROP TABLE [logistics].[Contracts];
GO
CREATE TABLE [logistics].[Contracts] (
    [ContractsId] int IDENTITY(1,1) NOT NULL,
    [Flag_0] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_1] uniqueidentifier NULL,
    [HashBytes_2] varbinary(max) NULL,
    [PayloadXml_3] xml NOT NULL,
    [StatusCode_4] int NULL,
    [Col_6] bigint NULL,
    [Name_6] nvarchar(100) NOT NULL,
    [ProfilesId_FK] bigint NULL,
    CONSTRAINT [PK_logistics_Contracts] PRIMARY KEY CLUSTERED ([ContractsId] ASC),
    CONSTRAINT [UQ_logistics_Contracts_Flag_0] UNIQUE ([Flag_0] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Contracts', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Contracts', @level2type=N'COLUMN', @level2name=N'ContractsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute HashBytes_2 for Contracts', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Contracts', @level2type=N'COLUMN', @level2name=N'HashBytes_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to logistics.Profiles', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Contracts', @level2type=N'COLUMN', @level2name=N'ProfilesId_FK';
GO
IF OBJECT_ID('[logistics].[Shipments]', 'U') IS NOT NULL DROP TABLE [logistics].[Shipments];
GO
CREATE TABLE [logistics].[Shipments] (
    [ShipmentsId] int IDENTITY(1,1) NOT NULL,
    [CorrelationGuid_0] uniqueidentifier NOT NULL,
    [HashBytes_1] varbinary(max) NULL,
    [PayloadXml_2] xml NULL,
    [StatusCode_3] int NOT NULL,
    [Col_5] bigint NULL,
    [Name_5] nvarchar(100) NULL,
    [Col_7] nvarchar(255) NOT NULL,
    [Col_8] nvarchar(max) NULL,
    [ContractsId_FK] int NULL,
    CONSTRAINT [PK_logistics_Shipments] PRIMARY KEY CLUSTERED ([ShipmentsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute HashBytes_1 for Shipments', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Shipments', @level2type=N'COLUMN', @level2name=N'HashBytes_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_7 for Shipments', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Shipments', @level2type=N'COLUMN', @level2name=N'Col_7';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to logistics.Contracts', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Shipments', @level2type=N'COLUMN', @level2name=N'ContractsId_FK';
GO
IF OBJECT_ID('[logistics].[Parcels]', 'U') IS NOT NULL DROP TABLE [logistics].[Parcels];
GO
CREATE TABLE [logistics].[Parcels] (
    [ParcelsId] bigint IDENTITY(1,1) NOT NULL,
    [HashBytes_0] varbinary(max) NOT NULL,
    [PayloadXml_1] xml NULL,
    [StatusCode_2] int NULL,
    [Col_4] bigint NOT NULL,
    [Name_4] nvarchar(100) NULL,
    [Col_6] nvarchar(255) NULL,
    [Col_7] nvarchar(max) NOT NULL,
    [Col_8] varchar(50) NULL,
    [Col_9] varchar(max) NULL,
    [Cross_sales_SettlementsId] bigint NULL,
    CONSTRAINT [PK_logistics_Parcels] PRIMARY KEY CLUSTERED ([ParcelsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for logistics.Parcels', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Parcels';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Parcels', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Parcels', @level2type=N'COLUMN', @level2name=N'ParcelsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute HashBytes_0 for Parcels', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Parcels', @level2type=N'COLUMN', @level2name=N'HashBytes_0';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_6 for Parcels', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Parcels', @level2type=N'COLUMN', @level2name=N'Col_6';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Cross-domain link to sales.Settlements', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Parcels', @level2type=N'COLUMN', @level2name=N'Cross_sales_SettlementsId';
GO
IF OBJECT_ID('[logistics].[Adjustments]', 'U') IS NOT NULL DROP TABLE [logistics].[Adjustments];
GO
CREATE TABLE [logistics].[Adjustments] (
    [AdjustmentsId] int IDENTITY(1,1) NOT NULL,
    [PayloadXml_0] xml NOT NULL,
    [StatusCode_1] int NULL,
    [Col_3] bigint NULL,
    [Name_3] nvarchar(100) NOT NULL,
    [Col_5] nvarchar(255) NULL,
    [Col_6] nvarchar(max) NULL,
    [Col_7] varchar(50) NOT NULL,
    [Col_8] varchar(max) NULL,
    [Amount_8] decimal(18,2) NULL,
    [Amount_9] decimal(10,4) NOT NULL,
    [ItemsId_FK] int NULL,
    CONSTRAINT [PK_logistics_Adjustments] PRIMARY KEY CLUSTERED ([AdjustmentsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for logistics.Adjustments', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Adjustments';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_5 for Adjustments', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Adjustments', @level2type=N'COLUMN', @level2name=N'Col_5';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_9 for Adjustments', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Adjustments', @level2type=N'COLUMN', @level2name=N'Amount_9';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to logistics.Items', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Adjustments', @level2type=N'COLUMN', @level2name=N'ItemsId_FK';
GO
IF OBJECT_ID('[logistics].[Allocations]', 'U') IS NOT NULL DROP TABLE [logistics].[Allocations];
GO
CREATE TABLE [logistics].[Allocations] (
    [AllocationsId] int IDENTITY(1,1) NOT NULL,
    [StatusCode_0] int NOT NULL,
    [Col_2] bigint NULL,
    [Name_2] nvarchar(100) NULL,
    [Col_4] nvarchar(255) NOT NULL,
    [Col_5] nvarchar(max) NULL,
    [Col_6] varchar(50) NULL,
    [Col_7] varchar(max) NOT NULL,
    [Amount_7] decimal(18,2) NULL,
    [Amount_8] decimal(10,4) NULL,
    [EventTimestamp_9] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [Flag_10] bit NULL DEFAULT ((0)),
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[AllocationsId])) PERSISTED,
    [OrdersId_FK] bigint NULL,
    CONSTRAINT [PK_logistics_Allocations] PRIMARY KEY CLUSTERED ([AllocationsId] ASC),
    CONSTRAINT [CK_logistics_Allocations_PositiveStatus] CHECK ([TotalWithTax] IS NULL OR [StatusCode_0] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Allocations', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Allocations', @level2type=N'COLUMN', @level2name=N'AllocationsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_4 for Allocations', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Allocations', @level2type=N'COLUMN', @level2name=N'Col_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_8 for Allocations', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Allocations', @level2type=N'COLUMN', @level2name=N'Amount_8';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Allocations', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to logistics.Orders', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Allocations', @level2type=N'COLUMN', @level2name=N'OrdersId_FK';
GO
IF OBJECT_ID('[logistics].[Schedules]', 'U') IS NOT NULL DROP TABLE [logistics].[Schedules];
GO
CREATE TABLE [logistics].[Schedules] (
    [SchedulesId] uniqueidentifier NOT NULL DEFAULT (newsequentialid()),
    [Col_1] bigint NOT NULL,
    [Name_1] nvarchar(100) NULL,
    [Col_3] nvarchar(255) NULL,
    [Col_4] nvarchar(max) NOT NULL,
    [Col_5] varchar(50) NULL,
    [Col_6] varchar(max) NULL,
    [Amount_6] decimal(18,2) NOT NULL,
    [Amount_7] decimal(10,4) NULL,
    [EventTimestamp_8] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_9] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_10] uniqueidentifier NULL,
    [HashBytes_11] varbinary(max) NULL,
    CONSTRAINT [PK_logistics_Schedules] PRIMARY KEY CLUSTERED ([SchedulesId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_3 for Schedules', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Schedules', @level2type=N'COLUMN', @level2name=N'Col_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_7 for Schedules', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Schedules', @level2type=N'COLUMN', @level2name=N'Amount_7';
GO
IF OBJECT_ID('[logistics].[Metrics]', 'U') IS NOT NULL DROP TABLE [logistics].[Metrics];
GO
CREATE TABLE [logistics].[Metrics] (
    [MetricsId] bigint IDENTITY(1,1) NOT NULL,
    [Name_0] nvarchar(100) NOT NULL,
    [Col_2] nvarchar(255) NULL,
    [Col_3] nvarchar(max) NULL,
    [Col_4] varchar(50) NOT NULL,
    [Col_5] varchar(max) NULL,
    [CategoriesId_FK] bigint NULL,
    CONSTRAINT [PK_logistics_Metrics] PRIMARY KEY CLUSTERED ([MetricsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Metrics', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Metrics', @level2type=N'COLUMN', @level2name=N'MetricsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_2 for Metrics', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Metrics', @level2type=N'COLUMN', @level2name=N'Col_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to logistics.Categories', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Metrics', @level2type=N'COLUMN', @level2name=N'CategoriesId_FK';
GO
IF OBJECT_ID('[logistics].[Parameters]', 'U') IS NOT NULL DROP TABLE [logistics].[Parameters];
GO
CREATE TABLE [logistics].[Parameters] (
    [ParametersId] int IDENTITY(1,1) NOT NULL,
    [Col_1] nvarchar(255) NOT NULL,
    [Col_2] nvarchar(max) NULL,
    [Col_3] varchar(50) NULL,
    [Col_4] varchar(max) NOT NULL,
    [Amount_4] decimal(18,2) NULL,
    [Amount_5] decimal(10,4) NULL,
    [ContractsId_FK] int NULL,
    CONSTRAINT [PK_logistics_Parameters] PRIMARY KEY CLUSTERED ([ParametersId] ASC),
    CONSTRAINT [UQ_logistics_Parameters_Col_1] UNIQUE ([Col_1] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for logistics.Parameters', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Parameters';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_1 for Parameters', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Parameters', @level2type=N'COLUMN', @level2name=N'Col_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_5 for Parameters', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Parameters', @level2type=N'COLUMN', @level2name=N'Amount_5';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to logistics.Contracts', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Parameters', @level2type=N'COLUMN', @level2name=N'ContractsId_FK';
GO
IF OBJECT_ID('[logistics].[Settings]', 'U') IS NOT NULL DROP TABLE [logistics].[Settings];
GO
CREATE TABLE [logistics].[Settings] (
    [SettingsId] int IDENTITY(1,1) NOT NULL,
    [Col_1] nvarchar(max) NOT NULL,
    [Col_2] varchar(50) NULL,
    [Col_3] varchar(max) NULL,
    [Amount_3] decimal(18,2) NOT NULL,
    [Amount_4] decimal(10,4) NULL,
    [EventTimestamp_5] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_6] bit NOT NULL DEFAULT ((0)),
    CONSTRAINT [PK_logistics_Settings] PRIMARY KEY CLUSTERED ([SettingsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for logistics.Settings', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Settings';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Settings', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Settings', @level2type=N'COLUMN', @level2name=N'SettingsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_4 for Settings', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Settings', @level2type=N'COLUMN', @level2name=N'Amount_4';
GO
IF OBJECT_ID('[logistics].[Snapshots]', 'U') IS NOT NULL DROP TABLE [logistics].[Snapshots];
GO
CREATE TABLE [logistics].[Snapshots] (
    [SnapshotsId] int IDENTITY(1,1) NOT NULL,
    [Col_1] varchar(50) NOT NULL,
    [Col_2] varchar(max) NULL,
    [Amount_2] decimal(18,2) NULL,
    [Amount_3] decimal(10,4) NOT NULL,
    [EventTimestamp_4] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_5] bit NULL DEFAULT ((0)),
    [CorrelationGuid_6] uniqueidentifier NOT NULL,
    [HashBytes_7] varbinary(max) NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[SnapshotsId])),
    [ProfilesId_FK] bigint NULL,
    CONSTRAINT [PK_logistics_Snapshots] PRIMARY KEY CLUSTERED ([SnapshotsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_3 for Snapshots', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Snapshots', @level2type=N'COLUMN', @level2name=N'Amount_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Snapshots', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to logistics.Profiles', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Snapshots', @level2type=N'COLUMN', @level2name=N'ProfilesId_FK';
GO
IF OBJECT_ID('[logistics].[Audits]', 'U') IS NOT NULL DROP TABLE [logistics].[Audits];
GO
CREATE TABLE [logistics].[Audits] (
    [AuditsId] bigint IDENTITY(1,1) NOT NULL,
    [Col_1] varchar(max) NOT NULL,
    [Amount_1] decimal(18,2) NULL,
    [Amount_2] decimal(10,4) NULL,
    [EventTimestamp_3] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [Flag_4] bit NULL DEFAULT ((0)),
    [CorrelationGuid_5] uniqueidentifier NULL,
    [HashBytes_6] varbinary(max) NOT NULL,
    [PayloadXml_7] xml NULL,
    [StatusCode_8] int NULL,
    [SettingsId_FK] int NULL,
    CONSTRAINT [PK_logistics_Audits] PRIMARY KEY CLUSTERED ([AuditsId] ASC),
    CONSTRAINT [CK_logistics_Audits_PositiveStatus] CHECK ([StatusCode_8] IS NULL OR [Col_1] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Audits', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Audits', @level2type=N'COLUMN', @level2name=N'AuditsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_2 for Audits', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Audits', @level2type=N'COLUMN', @level2name=N'Amount_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute PayloadXml_7 for Audits', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Audits', @level2type=N'COLUMN', @level2name=N'PayloadXml_7';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to logistics.Settings', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Audits', @level2type=N'COLUMN', @level2name=N'SettingsId_FK';
GO
IF OBJECT_ID('[logistics].[Ledgers]', 'U') IS NOT NULL DROP TABLE [logistics].[Ledgers];
GO
CREATE TABLE [logistics].[Ledgers] (
    [LedgersId] int IDENTITY(1,1) NOT NULL,
    [Amount_0] decimal(18,2) NOT NULL,
    [Amount_1] decimal(10,4) NULL,
    [EventTimestamp_2] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_3] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_4] uniqueidentifier NULL,
    [HashBytes_5] varbinary(max) NULL,
    [PayloadXml_6] xml NOT NULL,
    [StatusCode_7] int NULL,
    [Col_9] bigint NULL,
    [Name_9] nvarchar(100) NOT NULL,
    CONSTRAINT [PK_logistics_Ledgers] PRIMARY KEY CLUSTERED ([LedgersId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_1 for Ledgers', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Ledgers', @level2type=N'COLUMN', @level2name=N'Amount_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute PayloadXml_6 for Ledgers', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Ledgers', @level2type=N'COLUMN', @level2name=N'PayloadXml_6';
GO
IF OBJECT_ID('[logistics].[Accounts]', 'U') IS NOT NULL DROP TABLE [logistics].[Accounts];
GO
CREATE TABLE [logistics].[Accounts] (
    [AccountsId] int IDENTITY(1,1) NOT NULL,
    [Amount_0] decimal(10,4) NOT NULL,
    [EventTimestamp_1] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_2] bit NULL DEFAULT ((0)),
    [CorrelationGuid_3] uniqueidentifier NOT NULL,
    [HashBytes_4] varbinary(max) NULL,
    [PayloadXml_5] xml NULL,
    [StatusCode_6] int NOT NULL,
    [Col_8] bigint NULL,
    [Name_8] nvarchar(100) NULL,
    [Col_10] nvarchar(255) NOT NULL,
    [Col_11] nvarchar(max) NULL,
    [ItemsId_FK] int NULL,
    [ParentAccountsId] int NULL,
    CONSTRAINT [PK_logistics_Accounts] PRIMARY KEY CLUSTERED ([AccountsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for logistics.Accounts', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Accounts';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Accounts', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Accounts', @level2type=N'COLUMN', @level2name=N'AccountsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_0 for Accounts', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Accounts', @level2type=N'COLUMN', @level2name=N'Amount_0';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute PayloadXml_5 for Accounts', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Accounts', @level2type=N'COLUMN', @level2name=N'PayloadXml_5';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_11 for Accounts', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Accounts', @level2type=N'COLUMN', @level2name=N'Col_11';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to logistics.Items', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Accounts', @level2type=N'COLUMN', @level2name=N'ItemsId_FK';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Hierarchical self-reference in Accounts', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Accounts', @level2type=N'COLUMN', @level2name=N'ParentAccountsId';
GO
IF OBJECT_ID('[logistics].[Vouchers]', 'U') IS NOT NULL DROP TABLE [logistics].[Vouchers];
GO
CREATE TABLE [logistics].[Vouchers] (
    [VouchersId] int IDENTITY(1,1) NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [IsActive] bit NULL DEFAULT ((0)),
    [CorrelationGuid_2] uniqueidentifier NULL,
    [HashBytes_3] varbinary(max) NOT NULL,
    [PayloadXml_4] xml NULL,
    [StatusCode_5] int NULL,
    [Col_7] bigint NOT NULL,
    [Name_7] nvarchar(100) NULL,
    [Col_9] nvarchar(255) NULL,
    [Col_10] nvarchar(max) NOT NULL,
    [Col_11] varchar(50) NULL,
    [Col_12] varchar(max) NULL,
    [MetricsId_FK] bigint NULL,
    CONSTRAINT [PK_logistics_Vouchers] PRIMARY KEY CLUSTERED ([VouchersId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for logistics.Vouchers', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Vouchers';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute PayloadXml_4 for Vouchers', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Vouchers', @level2type=N'COLUMN', @level2name=N'PayloadXml_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_10 for Vouchers', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Vouchers', @level2type=N'COLUMN', @level2name=N'Col_10';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to logistics.Metrics', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Vouchers', @level2type=N'COLUMN', @level2name=N'MetricsId_FK';
GO
IF OBJECT_ID('[logistics].[Settlements]', 'U') IS NOT NULL DROP TABLE [logistics].[Settlements];
GO
CREATE TABLE [logistics].[Settlements] (
    [SettlementsId] bigint IDENTITY(1,1) NOT NULL,
    [Flag_0] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_1] uniqueidentifier NULL,
    [HashBytes_2] varbinary(max) NULL,
    [PayloadXml_3] xml NOT NULL,
    [StatusCode_4] int NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[SettlementsId])) PERSISTED,
    CONSTRAINT [PK_logistics_Settlements] PRIMARY KEY CLUSTERED ([SettlementsId] ASC),
    CONSTRAINT [UQ_logistics_Settlements_Flag_0] UNIQUE ([Flag_0] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Settlements', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Settlements', @level2type=N'COLUMN', @level2name=N'SettlementsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute PayloadXml_3 for Settlements', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Settlements', @level2type=N'COLUMN', @level2name=N'PayloadXml_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Settlements', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
IF OBJECT_ID('[logistics].[Disputes]', 'U') IS NOT NULL DROP TABLE [logistics].[Disputes];
GO
CREATE TABLE [logistics].[Disputes] (
    [DisputesId] uniqueidentifier NOT NULL DEFAULT (newsequentialid()),
    [CorrelationGuid_0] uniqueidentifier NOT NULL,
    [HashBytes_1] varbinary(max) NULL,
    [PayloadXml_2] xml NULL,
    [StatusCode_3] int NOT NULL,
    [Col_5] bigint NULL,
    [Name_5] nvarchar(100) NULL,
    [ItemsId_FK] int NULL,
    CONSTRAINT [PK_logistics_Disputes] PRIMARY KEY CLUSTERED ([DisputesId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute PayloadXml_2 for Disputes', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Disputes', @level2type=N'COLUMN', @level2name=N'PayloadXml_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to logistics.Items', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Disputes', @level2type=N'COLUMN', @level2name=N'ItemsId_FK';
GO
IF OBJECT_ID('[logistics].[Invoices]', 'U') IS NOT NULL DROP TABLE [logistics].[Invoices];
GO
CREATE TABLE [logistics].[Invoices] (
    [InvoicesId] int IDENTITY(1,1) NOT NULL,
    [HashBytes_0] varbinary(max) NOT NULL,
    [PayloadXml_1] xml NULL,
    [StatusCode_2] int NULL,
    [Col_4] bigint NOT NULL,
    [Name_4] nvarchar(100) NULL,
    [Col_6] nvarchar(255) NULL,
    [Col_7] nvarchar(max) NOT NULL,
    [AuditsId_FK] bigint NULL,
    CONSTRAINT [PK_logistics_Invoices] PRIMARY KEY CLUSTERED ([InvoicesId] ASC),
    CONSTRAINT [CK_logistics_Invoices_PositiveStatus] CHECK ([Col_7] IS NULL OR [HashBytes_0] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Invoices', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Invoices', @level2type=N'COLUMN', @level2name=N'InvoicesId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute PayloadXml_1 for Invoices', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Invoices', @level2type=N'COLUMN', @level2name=N'PayloadXml_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_7 for Invoices', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Invoices', @level2type=N'COLUMN', @level2name=N'Col_7';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to logistics.Audits', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Invoices', @level2type=N'COLUMN', @level2name=N'AuditsId_FK';
GO
IF OBJECT_ID('[logistics].[Statements]', 'U') IS NOT NULL DROP TABLE [logistics].[Statements];
GO
CREATE TABLE [logistics].[Statements] (
    [StatementsId] int IDENTITY(1,1) NOT NULL,
    [PayloadXml_0] xml NOT NULL,
    [StatusCode_1] int NULL,
    [Col_3] bigint NULL,
    [Name_3] nvarchar(100) NOT NULL,
    [Col_5] nvarchar(255) NULL,
    [Col_6] nvarchar(max) NULL,
    [Col_7] varchar(50) NOT NULL,
    [Col_8] varchar(max) NULL,
    CONSTRAINT [PK_logistics_Statements] PRIMARY KEY CLUSTERED ([StatementsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for logistics.Statements', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Statements';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute PayloadXml_0 for Statements', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Statements', @level2type=N'COLUMN', @level2name=N'PayloadXml_0';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_6 for Statements', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Statements', @level2type=N'COLUMN', @level2name=N'Col_6';
GO
IF OBJECT_ID('[logistics].[Receipts]', 'U') IS NOT NULL DROP TABLE [logistics].[Receipts];
GO
CREATE TABLE [logistics].[Receipts] (
    [ReceiptsId] bigint IDENTITY(1,1) NOT NULL,
    [StatusCode_0] int NOT NULL,
    [Col_2] bigint NULL,
    [Name_2] nvarchar(100) NULL,
    [Col_4] nvarchar(255) NOT NULL,
    [Col_5] nvarchar(max) NULL,
    [Col_6] varchar(50) NULL,
    [Col_7] varchar(max) NOT NULL,
    [Amount_7] decimal(18,2) NULL,
    [Amount_8] decimal(10,4) NULL,
    [ProfilesId_FK] bigint NULL,
    CONSTRAINT [PK_logistics_Receipts] PRIMARY KEY CLUSTERED ([ReceiptsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for logistics.Receipts', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Receipts';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Receipts', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Receipts', @level2type=N'COLUMN', @level2name=N'ReceiptsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_5 for Receipts', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Receipts', @level2type=N'COLUMN', @level2name=N'Col_5';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to logistics.Profiles', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Receipts', @level2type=N'COLUMN', @level2name=N'ProfilesId_FK';
GO
IF OBJECT_ID('[logistics].[Discounts]', 'U') IS NOT NULL DROP TABLE [logistics].[Discounts];
GO
CREATE TABLE [logistics].[Discounts] (
    [DiscountsId] int IDENTITY(1,1) NOT NULL,
    [Col_1] bigint NOT NULL,
    [Name_1] nvarchar(100) NULL,
    [Col_3] nvarchar(255) NULL,
    [Col_4] nvarchar(max) NOT NULL,
    [Col_5] varchar(50) NULL,
    [Col_6] varchar(max) NULL,
    [Amount_6] decimal(18,2) NOT NULL,
    [Amount_7] decimal(10,4) NULL,
    [EventTimestamp_8] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_9] bit NOT NULL DEFAULT ((0)),
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[DiscountsId])),
    [ItemsId_FK] int NULL,
    CONSTRAINT [PK_logistics_Discounts] PRIMARY KEY CLUSTERED ([DiscountsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_4 for Discounts', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Discounts', @level2type=N'COLUMN', @level2name=N'Col_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute EventTimestamp_8 for Discounts', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Discounts', @level2type=N'COLUMN', @level2name=N'EventTimestamp_8';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Discounts', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to logistics.Items', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Discounts', @level2type=N'COLUMN', @level2name=N'ItemsId_FK';
GO
IF OBJECT_ID('[logistics].[Coupons]', 'U') IS NOT NULL DROP TABLE [logistics].[Coupons];
GO
CREATE TABLE [logistics].[Coupons] (
    [CouponsId] int IDENTITY(1,1) NOT NULL,
    [Name_0] nvarchar(100) NOT NULL,
    [Col_2] nvarchar(255) NULL,
    [Col_3] nvarchar(max) NULL,
    [Col_4] varchar(50) NOT NULL,
    [Col_5] varchar(max) NULL,
    [Amount_5] decimal(18,2) NULL,
    [Amount_6] decimal(10,4) NOT NULL,
    [EventTimestamp_7] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_8] bit NULL DEFAULT ((0)),
    [CorrelationGuid_9] uniqueidentifier NOT NULL,
    [HashBytes_10] varbinary(max) NULL,
    CONSTRAINT [PK_logistics_Coupons] PRIMARY KEY CLUSTERED ([CouponsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Coupons', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Coupons', @level2type=N'COLUMN', @level2name=N'CouponsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_3 for Coupons', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Coupons', @level2type=N'COLUMN', @level2name=N'Col_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute EventTimestamp_7 for Coupons', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Coupons', @level2type=N'COLUMN', @level2name=N'EventTimestamp_7';
GO
IF OBJECT_ID('[logistics].[Promotions]', 'U') IS NOT NULL DROP TABLE [logistics].[Promotions];
GO
CREATE TABLE [logistics].[Promotions] (
    [PromotionsId] int IDENTITY(1,1) NOT NULL,
    [Col_1] nvarchar(255) NOT NULL,
    [Col_2] nvarchar(max) NULL,
    [Col_3] varchar(50) NULL,
    [Col_4] varchar(max) NOT NULL,
    [Amount_4] decimal(18,2) NULL,
    [Amount_5] decimal(10,4) NULL,
    [EventTimestamp_6] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [Flag_7] bit NULL DEFAULT ((0)),
    [CorrelationGuid_8] uniqueidentifier NULL,
    [HashBytes_9] varbinary(max) NOT NULL,
    [PayloadXml_10] xml NULL,
    [StatusCode_11] int NULL,
    [AuditsId_FK] bigint NULL,
    CONSTRAINT [PK_logistics_Promotions] PRIMARY KEY CLUSTERED ([PromotionsId] ASC),
    CONSTRAINT [UQ_logistics_Promotions_Col_1] UNIQUE ([Col_1] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_2 for Promotions', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Promotions', @level2type=N'COLUMN', @level2name=N'Col_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute EventTimestamp_6 for Promotions', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Promotions', @level2type=N'COLUMN', @level2name=N'EventTimestamp_6';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute StatusCode_11 for Promotions', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Promotions', @level2type=N'COLUMN', @level2name=N'StatusCode_11';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to logistics.Audits', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Promotions', @level2type=N'COLUMN', @level2name=N'AuditsId_FK';
GO
IF OBJECT_ID('[logistics].[Quotes]', 'U') IS NOT NULL DROP TABLE [logistics].[Quotes];
GO
CREATE TABLE [logistics].[Quotes] (
    [QuotesTenantId] int NOT NULL,
    [QuotesId] bigint NOT NULL,
    [Col_1] nvarchar(max) NOT NULL,
    [Col_2] varchar(50) NULL,
    [Col_3] varchar(max) NULL,
    [Amount_3] decimal(18,2) NOT NULL,
    [Amount_4] decimal(10,4) NULL,
    [SchedulesId_FK] uniqueidentifier NULL,
    CONSTRAINT [PK_logistics_Quotes] PRIMARY KEY CLUSTERED ([QuotesTenantId] ASC, [QuotesId] ASC),
    CONSTRAINT [CK_logistics_Quotes_PositiveStatus] CHECK ([Amount_4] IS NULL OR [QuotesId] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for logistics.Quotes', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Quotes';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Tenant partition identifier for Quotes', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Quotes', @level2type=N'COLUMN', @level2name=N'QuotesTenantId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary identity key for Quotes', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Quotes', @level2type=N'COLUMN', @level2name=N'QuotesId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_1 for Quotes', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Quotes', @level2type=N'COLUMN', @level2name=N'Col_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to logistics.Schedules', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Quotes', @level2type=N'COLUMN', @level2name=N'SchedulesId_FK';
GO
IF OBJECT_ID('[logistics].[Estimates]', 'U') IS NOT NULL DROP TABLE [logistics].[Estimates];
GO
CREATE TABLE [logistics].[Estimates] (
    [EstimatesId] int IDENTITY(1,1) NOT NULL,
    [Col_1] varchar(50) NOT NULL,
    [Col_2] varchar(max) NULL,
    [Amount_2] decimal(18,2) NULL,
    [Amount_3] decimal(10,4) NOT NULL,
    [EventTimestamp_4] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_5] bit NULL DEFAULT ((0)),
    CONSTRAINT [PK_logistics_Estimates] PRIMARY KEY CLUSTERED ([EstimatesId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for logistics.Estimates', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Estimates';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute EventTimestamp_4 for Estimates', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Estimates', @level2type=N'COLUMN', @level2name=N'EventTimestamp_4';
GO
IF OBJECT_ID('[logistics].[Proposals]', 'U') IS NOT NULL DROP TABLE [logistics].[Proposals];
GO
CREATE TABLE [logistics].[Proposals] (
    [ProposalsId] int IDENTITY(1,1) NOT NULL,
    [Col_1] varchar(max) NOT NULL,
    [Amount_1] decimal(18,2) NULL,
    [Amount_2] decimal(10,4) NULL,
    [EventTimestamp_3] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [Flag_4] bit NULL DEFAULT ((0)),
    [CorrelationGuid_5] uniqueidentifier NULL,
    [HashBytes_6] varbinary(max) NOT NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[ProposalsId])) PERSISTED,
    [ShipmentsId_FK] int NULL,
    CONSTRAINT [PK_logistics_Proposals] PRIMARY KEY CLUSTERED ([ProposalsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Proposals', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Proposals', @level2type=N'COLUMN', @level2name=N'ProposalsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute EventTimestamp_3 for Proposals', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Proposals', @level2type=N'COLUMN', @level2name=N'EventTimestamp_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Proposals', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to logistics.Shipments', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Proposals', @level2type=N'COLUMN', @level2name=N'ShipmentsId_FK';
GO
IF OBJECT_ID('[logistics].[Suppliers]', 'U') IS NOT NULL DROP TABLE [logistics].[Suppliers];
GO
CREATE TABLE [logistics].[Suppliers] (
    [SuppliersId] uniqueidentifier NOT NULL DEFAULT (newsequentialid()),
    [Amount_0] decimal(18,2) NOT NULL,
    [Amount_1] decimal(10,4) NULL,
    [EventTimestamp_2] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_3] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_4] uniqueidentifier NULL,
    [HashBytes_5] varbinary(max) NULL,
    [PayloadXml_6] xml NOT NULL,
    [StatusCode_7] int NULL,
    [EntriesId_FK] uniqueidentifier NULL,
    CONSTRAINT [PK_logistics_Suppliers] PRIMARY KEY CLUSTERED ([SuppliersId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute EventTimestamp_2 for Suppliers', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Suppliers', @level2type=N'COLUMN', @level2name=N'EventTimestamp_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute StatusCode_7 for Suppliers', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Suppliers', @level2type=N'COLUMN', @level2name=N'StatusCode_7';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to logistics.Entries', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Suppliers', @level2type=N'COLUMN', @level2name=N'EntriesId_FK';
GO
IF OBJECT_ID('[logistics].[Vendors]', 'U') IS NOT NULL DROP TABLE [logistics].[Vendors];
GO
CREATE TABLE [logistics].[Vendors] (
    [VendorsId] bigint IDENTITY(1,1) NOT NULL,
    [Amount_0] decimal(10,4) NOT NULL,
    [EventTimestamp_1] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_2] bit NULL DEFAULT ((0)),
    [CorrelationGuid_3] uniqueidentifier NOT NULL,
    [HashBytes_4] varbinary(max) NULL,
    [PayloadXml_5] xml NULL,
    [StatusCode_6] int NOT NULL,
    [Col_8] bigint NULL,
    [Name_8] nvarchar(100) NULL,
    CONSTRAINT [PK_logistics_Vendors] PRIMARY KEY CLUSTERED ([VendorsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Vendors', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Vendors', @level2type=N'COLUMN', @level2name=N'VendorsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute EventTimestamp_1 for Vendors', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Vendors', @level2type=N'COLUMN', @level2name=N'EventTimestamp_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute StatusCode_6 for Vendors', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Vendors', @level2type=N'COLUMN', @level2name=N'StatusCode_6';
GO
IF OBJECT_ID('[logistics].[Customers]', 'U') IS NOT NULL DROP TABLE [logistics].[Customers];
GO
CREATE TABLE [logistics].[Customers] (
    [CustomersId] int IDENTITY(1,1) NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [IsActive] bit NULL DEFAULT ((0)),
    [CorrelationGuid_2] uniqueidentifier NULL,
    [HashBytes_3] varbinary(max) NOT NULL,
    [PayloadXml_4] xml NULL,
    [StatusCode_5] int NULL,
    [Col_7] bigint NOT NULL,
    [Name_7] nvarchar(100) NULL,
    [Col_9] nvarchar(255) NULL,
    [Col_10] nvarchar(max) NOT NULL,
    [PromotionsId_FK] int NULL,
    CONSTRAINT [PK_logistics_Customers] PRIMARY KEY CLUSTERED ([CustomersId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for logistics.Customers', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Customers';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute CreatedAtUtc for Customers', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Customers', @level2type=N'COLUMN', @level2name=N'CreatedAtUtc';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute StatusCode_5 for Customers', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Customers', @level2type=N'COLUMN', @level2name=N'StatusCode_5';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to logistics.Promotions', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Customers', @level2type=N'COLUMN', @level2name=N'PromotionsId_FK';
GO
IF OBJECT_ID('[logistics].[Partners]', 'U') IS NOT NULL DROP TABLE [logistics].[Partners];
GO
CREATE TABLE [logistics].[Partners] (
    [PartnersId] int IDENTITY(1,1) NOT NULL,
    [Flag_0] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_1] uniqueidentifier NULL,
    [HashBytes_2] varbinary(max) NULL,
    [PayloadXml_3] xml NOT NULL,
    [StatusCode_4] int NULL,
    [Col_6] bigint NULL,
    [Name_6] nvarchar(100) NOT NULL,
    [Col_8] nvarchar(255) NULL,
    [Col_9] nvarchar(max) NULL,
    [Col_10] varchar(50) NOT NULL,
    [Col_11] varchar(max) NULL,
    [StatementsId_FK] int NULL,
    CONSTRAINT [PK_logistics_Partners] PRIMARY KEY CLUSTERED ([PartnersId] ASC),
    CONSTRAINT [UQ_logistics_Partners_Flag_0] UNIQUE ([Flag_0] ASC),
    CONSTRAINT [CK_logistics_Partners_PositiveStatus] CHECK ([Col_11] IS NULL OR [Flag_0] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for logistics.Partners', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Partners';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Partners', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Partners', @level2type=N'COLUMN', @level2name=N'PartnersId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute StatusCode_4 for Partners', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Partners', @level2type=N'COLUMN', @level2name=N'StatusCode_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_10 for Partners', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Partners', @level2type=N'COLUMN', @level2name=N'Col_10';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to logistics.Statements', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Partners', @level2type=N'COLUMN', @level2name=N'StatementsId_FK';
GO
IF OBJECT_ID('[logistics].[Agents]', 'U') IS NOT NULL DROP TABLE [logistics].[Agents];
GO
CREATE TABLE [logistics].[Agents] (
    [AgentsId] int IDENTITY(1,1) NOT NULL,
    [CorrelationGuid_0] uniqueidentifier NOT NULL,
    [HashBytes_1] varbinary(max) NULL,
    [PayloadXml_2] xml NULL,
    [StatusCode_3] int NOT NULL,
    [Col_5] bigint NULL,
    [Name_5] nvarchar(100) NULL,
    [Col_7] nvarchar(255) NOT NULL,
    [Col_8] nvarchar(max) NULL,
    [Col_9] varchar(50) NULL,
    [Col_10] varchar(max) NOT NULL,
    [Amount_10] decimal(18,2) NULL,
    [Amount_11] decimal(10,4) NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[AgentsId])),
    CONSTRAINT [PK_logistics_Agents] PRIMARY KEY CLUSTERED ([AgentsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute StatusCode_3 for Agents', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Agents', @level2type=N'COLUMN', @level2name=N'StatusCode_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_9 for Agents', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Agents', @level2type=N'COLUMN', @level2name=N'Col_9';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Agents', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
IF OBJECT_ID('[logistics].[Notifications]', 'U') IS NOT NULL DROP TABLE [logistics].[Notifications];
GO
CREATE TABLE [logistics].[Notifications] (
    [NotificationsId] bigint IDENTITY(1,1) NOT NULL,
    [HashBytes_0] varbinary(max) NOT NULL,
    [PayloadXml_1] xml NULL,
    [StatusCode_2] int NULL,
    [Col_4] bigint NOT NULL,
    [Name_4] nvarchar(100) NULL,
    [SnapshotsId_FK] int NULL,
    CONSTRAINT [PK_logistics_Notifications] PRIMARY KEY CLUSTERED ([NotificationsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Notifications', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Notifications', @level2type=N'COLUMN', @level2name=N'NotificationsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute StatusCode_2 for Notifications', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Notifications', @level2type=N'COLUMN', @level2name=N'StatusCode_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to logistics.Snapshots', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Notifications', @level2type=N'COLUMN', @level2name=N'SnapshotsId_FK';
GO
IF OBJECT_ID('[logistics].[Messages]', 'U') IS NOT NULL DROP TABLE [logistics].[Messages];
GO
CREATE TABLE [logistics].[Messages] (
    [MessagesId] int IDENTITY(1,1) NOT NULL,
    [PayloadXml_0] xml NOT NULL,
    [StatusCode_1] int NULL,
    [Col_3] bigint NULL,
    [Name_3] nvarchar(100) NOT NULL,
    [Col_5] nvarchar(255) NULL,
    [Col_6] nvarchar(max) NULL,
    [SchedulesId_FK] uniqueidentifier NULL,
    CONSTRAINT [PK_logistics_Messages] PRIMARY KEY CLUSTERED ([MessagesId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute StatusCode_1 for Messages', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Messages', @level2type=N'COLUMN', @level2name=N'StatusCode_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to logistics.Schedules', @level0type=N'SCHEMA', @level0name=N'logistics', @level1type=N'TABLE', @level1name=N'Messages', @level2type=N'COLUMN', @level2name=N'SchedulesId_FK';
GO
IF OBJECT_ID('[crm].[Orders]', 'U') IS NOT NULL DROP TABLE [crm].[Orders];
GO
CREATE TABLE [crm].[Orders] (
    [RowIdentifier] bigint NULL,
    [StatusCode_0] int NOT NULL,
    [Col_2] bigint NULL,
    [Name_2] nvarchar(100) NULL,
    [Col_4] nvarchar(255) NOT NULL,
    [Col_5] nvarchar(max) NULL,
    [Col_6] varchar(50) NULL,
    [Col_7] varchar(max) NOT NULL
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for crm.Orders', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Orders';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Legacy staging row identifier without PK constraint', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Orders', @level2type=N'COLUMN', @level2name=N'RowIdentifier';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute StatusCode_0 for Orders', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Orders', @level2type=N'COLUMN', @level2name=N'StatusCode_0';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_6 for Orders', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Orders', @level2type=N'COLUMN', @level2name=N'Col_6';
GO
IF OBJECT_ID('[crm].[Items]', 'U') IS NOT NULL DROP TABLE [crm].[Items];
GO
CREATE TABLE [crm].[Items] (
    [ItemsId] int IDENTITY(1,1) NOT NULL,
    [Col_1] bigint NOT NULL,
    [Name_1] nvarchar(100) NULL,
    [Col_3] nvarchar(255) NULL,
    [Col_4] nvarchar(max) NOT NULL,
    [Col_5] varchar(50) NULL,
    [Col_6] varchar(max) NULL,
    [Amount_6] decimal(18,2) NOT NULL,
    [Amount_7] decimal(10,4) NULL,
    CONSTRAINT [PK_crm_Items] PRIMARY KEY CLUSTERED ([ItemsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for crm.Items', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Items';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_5 for Items', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Items', @level2type=N'COLUMN', @level2name=N'Col_5';
GO
IF OBJECT_ID('[crm].[Transactions]', 'U') IS NOT NULL DROP TABLE [crm].[Transactions];
GO
CREATE TABLE [crm].[Transactions] (
    [TransactionsId] bigint IDENTITY(1,1) NOT NULL,
    [Name_0] nvarchar(100) NOT NULL,
    [Col_2] nvarchar(255) NULL,
    [Col_3] nvarchar(max) NULL,
    [Col_4] varchar(50) NOT NULL,
    [Col_5] varchar(max) NULL,
    [Amount_5] decimal(18,2) NULL,
    [Amount_6] decimal(10,4) NOT NULL,
    [EventTimestamp_7] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_8] bit NULL DEFAULT ((0)),
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[TransactionsId])) PERSISTED,
    [ItemsId_FK] int NULL,
    CONSTRAINT [PK_crm_Transactions] PRIMARY KEY CLUSTERED ([TransactionsId] ASC),
    CONSTRAINT [CK_crm_Transactions_PositiveStatus] CHECK ([TotalWithTax] IS NULL OR [Name_0] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Transactions', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Transactions', @level2type=N'COLUMN', @level2name=N'TransactionsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_4 for Transactions', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Transactions', @level2type=N'COLUMN', @level2name=N'Col_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Flag_8 for Transactions', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Transactions', @level2type=N'COLUMN', @level2name=N'Flag_8';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Transactions', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to crm.Items', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Transactions', @level2type=N'COLUMN', @level2name=N'ItemsId_FK';
GO
IF OBJECT_ID('[crm].[Batches]', 'U') IS NOT NULL DROP TABLE [crm].[Batches];
GO
CREATE TABLE [crm].[Batches] (
    [BatchesId] uniqueidentifier NOT NULL DEFAULT (newsequentialid()),
    [Col_1] nvarchar(255) NOT NULL,
    [Col_2] nvarchar(max) NULL,
    [Col_3] varchar(50) NULL,
    [Col_4] varchar(max) NOT NULL,
    [Amount_4] decimal(18,2) NULL,
    [Amount_5] decimal(10,4) NULL,
    [EventTimestamp_6] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [Flag_7] bit NULL DEFAULT ((0)),
    [CorrelationGuid_8] uniqueidentifier NULL,
    [HashBytes_9] varbinary(max) NOT NULL,
    [Cross_sales_ParametersId] int NULL,
    CONSTRAINT [PK_crm_Batches] PRIMARY KEY CLUSTERED ([BatchesId] ASC),
    CONSTRAINT [UQ_crm_Batches_Col_1] UNIQUE ([Col_1] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_3 for Batches', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Batches', @level2type=N'COLUMN', @level2name=N'Col_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Flag_7 for Batches', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Batches', @level2type=N'COLUMN', @level2name=N'Flag_7';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Cross-domain link to sales.Parameters', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Batches', @level2type=N'COLUMN', @level2name=N'Cross_sales_ParametersId';
GO
IF OBJECT_ID('[crm].[Categories]', 'U') IS NOT NULL DROP TABLE [crm].[Categories];
GO
CREATE TABLE [crm].[Categories] (
    [CategoriesId] int IDENTITY(1,1) NOT NULL,
    [Col_1] nvarchar(max) NOT NULL,
    [Col_2] varchar(50) NULL,
    [Col_3] varchar(max) NULL,
    [Amount_3] decimal(18,2) NOT NULL,
    [Amount_4] decimal(10,4) NULL,
    [EventTimestamp_5] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_6] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_7] uniqueidentifier NULL,
    [HashBytes_8] varbinary(max) NULL,
    [PayloadXml_9] xml NOT NULL,
    [StatusCode_10] int NULL,
    [TransactionsId_FK] bigint NULL,
    CONSTRAINT [PK_crm_Categories] PRIMARY KEY CLUSTERED ([CategoriesId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Categories', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Categories', @level2type=N'COLUMN', @level2name=N'CategoriesId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_2 for Categories', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Categories', @level2type=N'COLUMN', @level2name=N'Col_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Flag_6 for Categories', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Categories', @level2type=N'COLUMN', @level2name=N'Flag_6';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to crm.Transactions', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Categories', @level2type=N'COLUMN', @level2name=N'TransactionsId_FK';
GO
IF OBJECT_ID('[crm].[Entries]', 'U') IS NOT NULL DROP TABLE [crm].[Entries];
GO
CREATE TABLE [crm].[Entries] (
    [EntriesId] int IDENTITY(1,1) NOT NULL,
    [Col_1] varchar(50) NOT NULL,
    [Col_2] varchar(max) NULL,
    [Amount_2] decimal(18,2) NULL,
    [Amount_3] decimal(10,4) NOT NULL,
    [EventTimestamp_4] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_5] bit NULL DEFAULT ((0)),
    [CorrelationGuid_6] uniqueidentifier NOT NULL,
    [HashBytes_7] varbinary(max) NULL,
    [PayloadXml_8] xml NULL,
    [StatusCode_9] int NOT NULL,
    [Col_11] bigint NULL,
    [Name_11] nvarchar(100) NULL,
    [CategoriesId_FK] int NULL,
    CONSTRAINT [PK_crm_Entries] PRIMARY KEY CLUSTERED ([EntriesId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for crm.Entries', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Entries';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_1 for Entries', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Entries', @level2type=N'COLUMN', @level2name=N'Col_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Flag_5 for Entries', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Entries', @level2type=N'COLUMN', @level2name=N'Flag_5';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_11 for Entries', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Entries', @level2type=N'COLUMN', @level2name=N'Col_11';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to crm.Categories', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Entries', @level2type=N'COLUMN', @level2name=N'CategoriesId_FK';
GO
IF OBJECT_ID('[crm].[Records]', 'U') IS NOT NULL DROP TABLE [crm].[Records];
GO
CREATE TABLE [crm].[Records] (
    [RecordsId] bigint IDENTITY(1,1) NOT NULL,
    [Col_1] varchar(max) NOT NULL,
    [Amount_1] decimal(18,2) NULL,
    [Amount_2] decimal(10,4) NULL,
    [EventTimestamp_3] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [Flag_4] bit NULL DEFAULT ((0)),
    CONSTRAINT [PK_crm_Records] PRIMARY KEY CLUSTERED ([RecordsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for crm.Records', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Records';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Records', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Records', @level2type=N'COLUMN', @level2name=N'RecordsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Flag_4 for Records', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Records', @level2type=N'COLUMN', @level2name=N'Flag_4';
GO
IF OBJECT_ID('[crm].[Events]', 'U') IS NOT NULL DROP TABLE [crm].[Events];
GO
CREATE TABLE [crm].[Events] (
    [EventsId] int IDENTITY(1,1) NOT NULL,
    [Amount_0] decimal(18,2) NOT NULL,
    [Amount_1] decimal(10,4) NULL,
    [EventTimestamp_2] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_3] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_4] uniqueidentifier NULL,
    [HashBytes_5] varbinary(max) NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[EventsId])),
    [TransactionsId_FK] bigint NULL,
    CONSTRAINT [PK_crm_Events] PRIMARY KEY CLUSTERED ([EventsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Flag_3 for Events', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Events', @level2type=N'COLUMN', @level2name=N'Flag_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Events', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to crm.Transactions', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Events', @level2type=N'COLUMN', @level2name=N'TransactionsId_FK';
GO
IF OBJECT_ID('[crm].[Profiles]', 'U') IS NOT NULL DROP TABLE [crm].[Profiles];
GO
CREATE TABLE [crm].[Profiles] (
    [ProfilesId] int IDENTITY(1,1) NOT NULL,
    [Amount_0] decimal(10,4) NOT NULL,
    [EventTimestamp_1] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_2] bit NULL DEFAULT ((0)),
    [CorrelationGuid_3] uniqueidentifier NOT NULL,
    [HashBytes_4] varbinary(max) NULL,
    [PayloadXml_5] xml NULL,
    [StatusCode_6] int NOT NULL,
    [TransactionsId_FK] bigint NULL,
    CONSTRAINT [PK_crm_Profiles] PRIMARY KEY CLUSTERED ([ProfilesId] ASC),
    CONSTRAINT [CK_crm_Profiles_PositiveStatus] CHECK ([StatusCode_6] IS NULL OR [Amount_0] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Profiles', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Profiles', @level2type=N'COLUMN', @level2name=N'ProfilesId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Flag_2 for Profiles', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Profiles', @level2type=N'COLUMN', @level2name=N'Flag_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to crm.Transactions', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Profiles', @level2type=N'COLUMN', @level2name=N'TransactionsId_FK';
GO
IF OBJECT_ID('[crm].[Documents]', 'U') IS NOT NULL DROP TABLE [crm].[Documents];
GO
CREATE TABLE [crm].[Documents] (
    [DocumentsId] int IDENTITY(1,1) NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [IsActive] bit NULL DEFAULT ((0)),
    [CorrelationGuid_2] uniqueidentifier NULL,
    [HashBytes_3] varbinary(max) NOT NULL,
    [PayloadXml_4] xml NULL,
    [StatusCode_5] int NULL,
    [Col_7] bigint NOT NULL,
    [Name_7] nvarchar(100) NULL,
    CONSTRAINT [PK_crm_Documents] PRIMARY KEY CLUSTERED ([DocumentsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute IsActive for Documents', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Documents', @level2type=N'COLUMN', @level2name=N'IsActive';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_7 for Documents', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Documents', @level2type=N'COLUMN', @level2name=N'Col_7';
GO
IF OBJECT_ID('[crm].[Contracts]', 'U') IS NOT NULL DROP TABLE [crm].[Contracts];
GO
CREATE TABLE [crm].[Contracts] (
    [ContractsId] bigint IDENTITY(1,1) NOT NULL,
    [Flag_0] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_1] uniqueidentifier NULL,
    [HashBytes_2] varbinary(max) NULL,
    [PayloadXml_3] xml NOT NULL,
    [StatusCode_4] int NULL,
    [Col_6] bigint NULL,
    [Name_6] nvarchar(100) NOT NULL,
    [Col_8] nvarchar(255) NULL,
    [Col_9] nvarchar(max) NULL,
    [EntriesId_FK] int NULL,
    [ParentContractsId] bigint NULL,
    CONSTRAINT [PK_crm_Contracts] PRIMARY KEY CLUSTERED ([ContractsId] ASC),
    CONSTRAINT [UQ_crm_Contracts_Flag_0] UNIQUE ([Flag_0] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for crm.Contracts', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Contracts';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Contracts', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Contracts', @level2type=N'COLUMN', @level2name=N'ContractsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Flag_0 for Contracts', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Contracts', @level2type=N'COLUMN', @level2name=N'Flag_0';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_6 for Contracts', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Contracts', @level2type=N'COLUMN', @level2name=N'Col_6';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to crm.Entries', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Contracts', @level2type=N'COLUMN', @level2name=N'EntriesId_FK';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Hierarchical self-reference in Contracts', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Contracts', @level2type=N'COLUMN', @level2name=N'ParentContractsId';
GO
IF OBJECT_ID('[crm].[Shipments]', 'U') IS NOT NULL DROP TABLE [crm].[Shipments];
GO
CREATE TABLE [crm].[Shipments] (
    [ShipmentsId] int IDENTITY(1,1) NOT NULL,
    [CorrelationGuid_0] uniqueidentifier NOT NULL,
    [HashBytes_1] varbinary(max) NULL,
    [PayloadXml_2] xml NULL,
    [StatusCode_3] int NOT NULL,
    [Col_5] bigint NULL,
    [Name_5] nvarchar(100) NULL,
    [Col_7] nvarchar(255) NOT NULL,
    [Col_8] nvarchar(max) NULL,
    [Col_9] varchar(50) NULL,
    [Col_10] varchar(max) NOT NULL,
    [TransactionsId_FK] bigint NULL,
    CONSTRAINT [PK_crm_Shipments] PRIMARY KEY CLUSTERED ([ShipmentsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for crm.Shipments', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Shipments';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_5 for Shipments', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Shipments', @level2type=N'COLUMN', @level2name=N'Col_5';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_10 for Shipments', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Shipments', @level2type=N'COLUMN', @level2name=N'Col_10';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to crm.Transactions', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Shipments', @level2type=N'COLUMN', @level2name=N'TransactionsId_FK';
GO
IF OBJECT_ID('[crm].[Parcels]', 'U') IS NOT NULL DROP TABLE [crm].[Parcels];
GO
CREATE TABLE [crm].[Parcels] (
    [ParcelsId] int IDENTITY(1,1) NOT NULL,
    [HashBytes_0] varbinary(max) NOT NULL,
    [PayloadXml_1] xml NULL,
    [StatusCode_2] int NULL,
    [Col_4] bigint NOT NULL,
    [Name_4] nvarchar(100) NULL,
    [Col_6] nvarchar(255) NULL,
    [Col_7] nvarchar(max) NOT NULL,
    [Col_8] varchar(50) NULL,
    [Col_9] varchar(max) NULL,
    [Amount_9] decimal(18,2) NOT NULL,
    [Amount_10] decimal(10,4) NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[ParcelsId])) PERSISTED,
    CONSTRAINT [PK_crm_Parcels] PRIMARY KEY CLUSTERED ([ParcelsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Parcels', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Parcels', @level2type=N'COLUMN', @level2name=N'ParcelsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_4 for Parcels', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Parcels', @level2type=N'COLUMN', @level2name=N'Col_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_9 for Parcels', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Parcels', @level2type=N'COLUMN', @level2name=N'Col_9';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Parcels', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
IF OBJECT_ID('[crm].[Adjustments]', 'U') IS NOT NULL DROP TABLE [crm].[Adjustments];
GO
CREATE TABLE [crm].[Adjustments] (
    [AdjustmentsId] uniqueidentifier NOT NULL DEFAULT (newsequentialid()),
    [PayloadXml_0] xml NOT NULL,
    [StatusCode_1] int NULL,
    [Col_3] bigint NULL,
    [Name_3] nvarchar(100) NOT NULL,
    [Col_5] nvarchar(255) NULL,
    [Col_6] nvarchar(max) NULL,
    [Col_7] varchar(50) NOT NULL,
    [Col_8] varchar(max) NULL,
    [Amount_8] decimal(18,2) NULL,
    [Amount_9] decimal(10,4) NOT NULL,
    [EventTimestamp_10] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_11] bit NULL DEFAULT ((0)),
    [ProfilesId_FK] int NULL,
    CONSTRAINT [PK_crm_Adjustments] PRIMARY KEY CLUSTERED ([AdjustmentsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_3 for Adjustments', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Adjustments', @level2type=N'COLUMN', @level2name=N'Col_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_8 for Adjustments', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Adjustments', @level2type=N'COLUMN', @level2name=N'Col_8';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to crm.Profiles', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Adjustments', @level2type=N'COLUMN', @level2name=N'ProfilesId_FK';
GO
IF OBJECT_ID('[crm].[Allocations]', 'U') IS NOT NULL DROP TABLE [crm].[Allocations];
GO
CREATE TABLE [crm].[Allocations] (
    [AllocationsId] bigint IDENTITY(1,1) NOT NULL,
    [StatusCode_0] int NOT NULL,
    [Col_2] bigint NULL,
    [Name_2] nvarchar(100) NULL,
    [Col_4] nvarchar(255) NOT NULL,
    [Col_5] nvarchar(max) NULL,
    [CategoriesId_FK] int NULL,
    CONSTRAINT [PK_crm_Allocations] PRIMARY KEY CLUSTERED ([AllocationsId] ASC),
    CONSTRAINT [CK_crm_Allocations_PositiveStatus] CHECK ([Col_5] IS NULL OR [StatusCode_0] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Allocations', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Allocations', @level2type=N'COLUMN', @level2name=N'AllocationsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_2 for Allocations', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Allocations', @level2type=N'COLUMN', @level2name=N'Col_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to crm.Categories', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Allocations', @level2type=N'COLUMN', @level2name=N'CategoriesId_FK';
GO
IF OBJECT_ID('[crm].[Schedules]', 'U') IS NOT NULL DROP TABLE [crm].[Schedules];
GO
CREATE TABLE [crm].[Schedules] (
    [SchedulesTenantId] int NOT NULL,
    [SchedulesId] bigint NOT NULL,
    [Col_1] bigint NOT NULL,
    [Name_1] nvarchar(100) NULL,
    [Col_3] nvarchar(255) NULL,
    [Col_4] nvarchar(max) NOT NULL,
    [Col_5] varchar(50) NULL,
    [Col_6] varchar(max) NULL,
    CONSTRAINT [PK_crm_Schedules] PRIMARY KEY CLUSTERED ([SchedulesTenantId] ASC, [SchedulesId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for crm.Schedules', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Schedules';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_1 for Schedules', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Schedules', @level2type=N'COLUMN', @level2name=N'Col_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_6 for Schedules', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Schedules', @level2type=N'COLUMN', @level2name=N'Col_6';
GO
IF OBJECT_ID('[crm].[Metrics]', 'U') IS NOT NULL DROP TABLE [crm].[Metrics];
GO
CREATE TABLE [crm].[Metrics] (
    [MetricsId] int IDENTITY(1,1) NOT NULL,
    [Name_0] nvarchar(100) NOT NULL,
    [Col_2] nvarchar(255) NULL,
    [Col_3] nvarchar(max) NULL,
    [Col_4] varchar(50) NOT NULL,
    [Col_5] varchar(max) NULL,
    [Amount_5] decimal(18,2) NULL,
    [Amount_6] decimal(10,4) NOT NULL,
    [BatchesId_FK] uniqueidentifier NULL,
    CONSTRAINT [PK_crm_Metrics] PRIMARY KEY CLUSTERED ([MetricsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for crm.Metrics', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Metrics';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Metrics', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Metrics', @level2type=N'COLUMN', @level2name=N'MetricsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_5 for Metrics', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Metrics', @level2type=N'COLUMN', @level2name=N'Col_5';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to crm.Batches', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Metrics', @level2type=N'COLUMN', @level2name=N'BatchesId_FK';
GO
IF OBJECT_ID('[crm].[Parameters]', 'U') IS NOT NULL DROP TABLE [crm].[Parameters];
GO
CREATE TABLE [crm].[Parameters] (
    [ParametersId] int IDENTITY(1,1) NOT NULL,
    [Col_1] nvarchar(255) NOT NULL,
    [Col_2] nvarchar(max) NULL,
    [Col_3] varchar(50) NULL,
    [Col_4] varchar(max) NOT NULL,
    [Amount_4] decimal(18,2) NULL,
    [Amount_5] decimal(10,4) NULL,
    [EventTimestamp_6] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [Flag_7] bit NULL DEFAULT ((0)),
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[ParametersId])),
    [BatchesId_FK] uniqueidentifier NULL,
    CONSTRAINT [PK_crm_Parameters] PRIMARY KEY CLUSTERED ([ParametersId] ASC),
    CONSTRAINT [UQ_crm_Parameters_Col_1] UNIQUE ([Col_1] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_4 for Parameters', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Parameters', @level2type=N'COLUMN', @level2name=N'Col_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Parameters', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to crm.Batches', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Parameters', @level2type=N'COLUMN', @level2name=N'BatchesId_FK';
GO
IF OBJECT_ID('[crm].[Settings]', 'U') IS NOT NULL DROP TABLE [crm].[Settings];
GO
CREATE TABLE [crm].[Settings] (
    [SettingsId] bigint IDENTITY(1,1) NOT NULL,
    [Col_1] nvarchar(max) NOT NULL,
    [Col_2] varchar(50) NULL,
    [Col_3] varchar(max) NULL,
    [Amount_3] decimal(18,2) NOT NULL,
    [Amount_4] decimal(10,4) NULL,
    [EventTimestamp_5] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_6] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_7] uniqueidentifier NULL,
    [HashBytes_8] varbinary(max) NULL,
    CONSTRAINT [PK_crm_Settings] PRIMARY KEY CLUSTERED ([SettingsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Settings', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Settings', @level2type=N'COLUMN', @level2name=N'SettingsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_3 for Settings', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Settings', @level2type=N'COLUMN', @level2name=N'Col_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute CorrelationGuid_7 for Settings', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Settings', @level2type=N'COLUMN', @level2name=N'CorrelationGuid_7';
GO
IF OBJECT_ID('[crm].[Snapshots]', 'U') IS NOT NULL DROP TABLE [crm].[Snapshots];
GO
CREATE TABLE [crm].[Snapshots] (
    [SnapshotsId] int IDENTITY(1,1) NOT NULL,
    [Col_1] varchar(50) NOT NULL,
    [Col_2] varchar(max) NULL,
    [Amount_2] decimal(18,2) NULL,
    [Amount_3] decimal(10,4) NOT NULL,
    [EventTimestamp_4] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_5] bit NULL DEFAULT ((0)),
    [CorrelationGuid_6] uniqueidentifier NOT NULL,
    [HashBytes_7] varbinary(max) NULL,
    [PayloadXml_8] xml NULL,
    [StatusCode_9] int NOT NULL,
    [DocumentsId_FK] int NULL,
    CONSTRAINT [PK_crm_Snapshots] PRIMARY KEY CLUSTERED ([SnapshotsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_2 for Snapshots', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Snapshots', @level2type=N'COLUMN', @level2name=N'Col_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute CorrelationGuid_6 for Snapshots', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Snapshots', @level2type=N'COLUMN', @level2name=N'CorrelationGuid_6';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to crm.Documents', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Snapshots', @level2type=N'COLUMN', @level2name=N'DocumentsId_FK';
GO
IF OBJECT_ID('[crm].[Audits]', 'U') IS NOT NULL DROP TABLE [crm].[Audits];
GO
CREATE TABLE [crm].[Audits] (
    [AuditsId] int IDENTITY(1,1) NOT NULL,
    [Col_1] varchar(max) NOT NULL,
    [Amount_1] decimal(18,2) NULL,
    [Amount_2] decimal(10,4) NULL,
    [EventTimestamp_3] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [Flag_4] bit NULL DEFAULT ((0)),
    [CorrelationGuid_5] uniqueidentifier NULL,
    [HashBytes_6] varbinary(max) NOT NULL,
    [PayloadXml_7] xml NULL,
    [StatusCode_8] int NULL,
    [Col_10] bigint NOT NULL,
    [Name_10] nvarchar(100) NULL,
    [MetricsId_FK] int NULL,
    CONSTRAINT [PK_crm_Audits] PRIMARY KEY CLUSTERED ([AuditsId] ASC),
    CONSTRAINT [CK_crm_Audits_PositiveStatus] CHECK ([Name_10] IS NULL OR [Col_1] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for crm.Audits', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Audits';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Audits', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Audits', @level2type=N'COLUMN', @level2name=N'AuditsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_1 for Audits', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Audits', @level2type=N'COLUMN', @level2name=N'Col_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute CorrelationGuid_5 for Audits', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Audits', @level2type=N'COLUMN', @level2name=N'CorrelationGuid_5';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Name_10 for Audits', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Audits', @level2type=N'COLUMN', @level2name=N'Name_10';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to crm.Metrics', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Audits', @level2type=N'COLUMN', @level2name=N'MetricsId_FK';
GO
IF OBJECT_ID('[crm].[Ledgers]', 'U') IS NOT NULL DROP TABLE [crm].[Ledgers];
GO
CREATE TABLE [crm].[Ledgers] (
    [LedgersId] int IDENTITY(1,1) NOT NULL,
    [Amount_0] decimal(18,2) NOT NULL,
    [Amount_1] decimal(10,4) NULL,
    [EventTimestamp_2] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_3] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_4] uniqueidentifier NULL,
    [HashBytes_5] varbinary(max) NULL,
    [PayloadXml_6] xml NOT NULL,
    [StatusCode_7] int NULL,
    [Col_9] bigint NULL,
    [Name_9] nvarchar(100) NOT NULL,
    [Col_11] nvarchar(255) NULL,
    [Col_12] nvarchar(max) NULL,
    CONSTRAINT [PK_crm_Ledgers] PRIMARY KEY CLUSTERED ([LedgersId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for crm.Ledgers', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Ledgers';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute CorrelationGuid_4 for Ledgers', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Ledgers', @level2type=N'COLUMN', @level2name=N'CorrelationGuid_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Name_9 for Ledgers', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Ledgers', @level2type=N'COLUMN', @level2name=N'Name_9';
GO
IF OBJECT_ID('[crm].[Accounts]', 'U') IS NOT NULL DROP TABLE [crm].[Accounts];
GO
CREATE TABLE [crm].[Accounts] (
    [AccountsId] bigint IDENTITY(1,1) NOT NULL,
    [Amount_0] decimal(10,4) NOT NULL,
    [EventTimestamp_1] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_2] bit NULL DEFAULT ((0)),
    [CorrelationGuid_3] uniqueidentifier NOT NULL,
    [HashBytes_4] varbinary(max) NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[AccountsId])) PERSISTED,
    [AdjustmentsId_FK] uniqueidentifier NULL,
    CONSTRAINT [PK_crm_Accounts] PRIMARY KEY CLUSTERED ([AccountsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Accounts', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Accounts', @level2type=N'COLUMN', @level2name=N'AccountsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute CorrelationGuid_3 for Accounts', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Accounts', @level2type=N'COLUMN', @level2name=N'CorrelationGuid_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Accounts', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to crm.Adjustments', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Accounts', @level2type=N'COLUMN', @level2name=N'AdjustmentsId_FK';
GO
IF OBJECT_ID('[crm].[Vouchers]', 'U') IS NOT NULL DROP TABLE [crm].[Vouchers];
GO
CREATE TABLE [crm].[Vouchers] (
    [VouchersId] uniqueidentifier NOT NULL DEFAULT (newsequentialid()),
    [CreatedAtUtc] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [IsActive] bit NULL DEFAULT ((0)),
    [CorrelationGuid_2] uniqueidentifier NULL,
    [HashBytes_3] varbinary(max) NOT NULL,
    [PayloadXml_4] xml NULL,
    [StatusCode_5] int NULL,
    [BatchesId_FK] uniqueidentifier NULL,
    CONSTRAINT [PK_crm_Vouchers] PRIMARY KEY CLUSTERED ([VouchersId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute CorrelationGuid_2 for Vouchers', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Vouchers', @level2type=N'COLUMN', @level2name=N'CorrelationGuid_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to crm.Batches', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Vouchers', @level2type=N'COLUMN', @level2name=N'BatchesId_FK';
GO
IF OBJECT_ID('[crm].[Settlements]', 'U') IS NOT NULL DROP TABLE [crm].[Settlements];
GO
CREATE TABLE [crm].[Settlements] (
    [SettlementsId] int IDENTITY(1,1) NOT NULL,
    [Flag_0] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_1] uniqueidentifier NULL,
    [HashBytes_2] varbinary(max) NULL,
    [PayloadXml_3] xml NOT NULL,
    [StatusCode_4] int NULL,
    [Col_6] bigint NULL,
    [Name_6] nvarchar(100) NOT NULL,
    CONSTRAINT [PK_crm_Settlements] PRIMARY KEY CLUSTERED ([SettlementsId] ASC),
    CONSTRAINT [UQ_crm_Settlements_Flag_0] UNIQUE ([Flag_0] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Settlements', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Settlements', @level2type=N'COLUMN', @level2name=N'SettlementsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute CorrelationGuid_1 for Settlements', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Settlements', @level2type=N'COLUMN', @level2name=N'CorrelationGuid_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Name_6 for Settlements', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Settlements', @level2type=N'COLUMN', @level2name=N'Name_6';
GO
IF OBJECT_ID('[crm].[Disputes]', 'U') IS NOT NULL DROP TABLE [crm].[Disputes];
GO
CREATE TABLE [crm].[Disputes] (
    [DisputesId] int IDENTITY(1,1) NOT NULL,
    [CorrelationGuid_0] uniqueidentifier NOT NULL,
    [HashBytes_1] varbinary(max) NULL,
    [PayloadXml_2] xml NULL,
    [StatusCode_3] int NOT NULL,
    [Col_5] bigint NULL,
    [Name_5] nvarchar(100) NULL,
    [Col_7] nvarchar(255) NOT NULL,
    [Col_8] nvarchar(max) NULL,
    [RecordsId_FK] bigint NULL,
    CONSTRAINT [PK_crm_Disputes] PRIMARY KEY CLUSTERED ([DisputesId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for crm.Disputes', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Disputes';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute CorrelationGuid_0 for Disputes', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Disputes', @level2type=N'COLUMN', @level2name=N'CorrelationGuid_0';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Name_5 for Disputes', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Disputes', @level2type=N'COLUMN', @level2name=N'Name_5';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to crm.Records', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Disputes', @level2type=N'COLUMN', @level2name=N'RecordsId_FK';
GO
IF OBJECT_ID('[crm].[Invoices]', 'U') IS NOT NULL DROP TABLE [crm].[Invoices];
GO
CREATE TABLE [crm].[Invoices] (
    [InvoicesId] bigint IDENTITY(1,1) NOT NULL,
    [HashBytes_0] varbinary(max) NOT NULL,
    [PayloadXml_1] xml NULL,
    [StatusCode_2] int NULL,
    [Col_4] bigint NOT NULL,
    [Name_4] nvarchar(100) NULL,
    [Col_6] nvarchar(255) NULL,
    [Col_7] nvarchar(max) NOT NULL,
    [Col_8] varchar(50) NULL,
    [Col_9] varchar(max) NULL,
    [AccountsId_FK] bigint NULL,
    CONSTRAINT [PK_crm_Invoices] PRIMARY KEY CLUSTERED ([InvoicesId] ASC),
    CONSTRAINT [CK_crm_Invoices_PositiveStatus] CHECK ([Col_9] IS NULL OR [HashBytes_0] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for crm.Invoices', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Invoices';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Invoices', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Invoices', @level2type=N'COLUMN', @level2name=N'InvoicesId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Name_4 for Invoices', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Invoices', @level2type=N'COLUMN', @level2name=N'Name_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to crm.Accounts', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Invoices', @level2type=N'COLUMN', @level2name=N'AccountsId_FK';
GO
IF OBJECT_ID('[crm].[Statements]', 'U') IS NOT NULL DROP TABLE [crm].[Statements];
GO
CREATE TABLE [crm].[Statements] (
    [StatementsId] int IDENTITY(1,1) NOT NULL,
    [PayloadXml_0] xml NOT NULL,
    [StatusCode_1] int NULL,
    [Col_3] bigint NULL,
    [Name_3] nvarchar(100) NOT NULL,
    [Col_5] nvarchar(255) NULL,
    [Col_6] nvarchar(max) NULL,
    [Col_7] varchar(50) NOT NULL,
    [Col_8] varchar(max) NULL,
    [Amount_8] decimal(18,2) NULL,
    [Amount_9] decimal(10,4) NOT NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[StatementsId])),
    CONSTRAINT [PK_crm_Statements] PRIMARY KEY CLUSTERED ([StatementsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Name_3 for Statements', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Statements', @level2type=N'COLUMN', @level2name=N'Name_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_8 for Statements', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Statements', @level2type=N'COLUMN', @level2name=N'Amount_8';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Statements', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
IF OBJECT_ID('[crm].[Receipts]', 'U') IS NOT NULL DROP TABLE [crm].[Receipts];
GO
CREATE TABLE [crm].[Receipts] (
    [ReceiptsId] int IDENTITY(1,1) NOT NULL,
    [StatusCode_0] int NOT NULL,
    [Col_2] bigint NULL,
    [Name_2] nvarchar(100) NULL,
    [Col_4] nvarchar(255) NOT NULL,
    [Col_5] nvarchar(max) NULL,
    [Col_6] varchar(50) NULL,
    [Col_7] varchar(max) NOT NULL,
    [Amount_7] decimal(18,2) NULL,
    [Amount_8] decimal(10,4) NULL,
    [EventTimestamp_9] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [Flag_10] bit NULL DEFAULT ((0)),
    [EntriesId_FK] int NULL,
    CONSTRAINT [PK_crm_Receipts] PRIMARY KEY CLUSTERED ([ReceiptsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Receipts', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Receipts', @level2type=N'COLUMN', @level2name=N'ReceiptsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Name_2 for Receipts', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Receipts', @level2type=N'COLUMN', @level2name=N'Name_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_7 for Receipts', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Receipts', @level2type=N'COLUMN', @level2name=N'Amount_7';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to crm.Entries', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Receipts', @level2type=N'COLUMN', @level2name=N'EntriesId_FK';
GO
IF OBJECT_ID('[crm].[Discounts]', 'U') IS NOT NULL DROP TABLE [crm].[Discounts];
GO
CREATE TABLE [crm].[Discounts] (
    [DiscountsId] int IDENTITY(1,1) NOT NULL,
    [Col_1] bigint NOT NULL,
    [Name_1] nvarchar(100) NULL,
    [Col_3] nvarchar(255) NULL,
    [Col_4] nvarchar(max) NOT NULL,
    [Col_5] varchar(50) NULL,
    [Col_6] varchar(max) NULL,
    [Amount_6] decimal(18,2) NOT NULL,
    [Amount_7] decimal(10,4) NULL,
    [EventTimestamp_8] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_9] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_10] uniqueidentifier NULL,
    [HashBytes_11] varbinary(max) NULL,
    [DisputesId_FK] int NULL,
    CONSTRAINT [PK_crm_Discounts] PRIMARY KEY CLUSTERED ([DiscountsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Name_1 for Discounts', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Discounts', @level2type=N'COLUMN', @level2name=N'Name_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_6 for Discounts', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Discounts', @level2type=N'COLUMN', @level2name=N'Amount_6';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute HashBytes_11 for Discounts', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Discounts', @level2type=N'COLUMN', @level2name=N'HashBytes_11';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to crm.Disputes', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Discounts', @level2type=N'COLUMN', @level2name=N'DisputesId_FK';
GO
IF OBJECT_ID('[crm].[Tbl_GlJournalStagingRecords]', 'U') IS NOT NULL DROP TABLE [crm].[Tbl_GlJournalStagingRecords];
GO
CREATE TABLE [crm].[Tbl_GlJournalStagingRecords] (
    [Tbl_GlJournalStagingRecordsId] bigint IDENTITY(1,1) NOT NULL,
    [Name_0] nvarchar(100) NOT NULL,
    [Col_2] nvarchar(255) NULL,
    [Col_3] nvarchar(max) NULL,
    [Col_4] varchar(50) NOT NULL,
    [Col_5] varchar(max) NULL,
    CONSTRAINT [PK_crm_Tbl_GlJournalStagingRecords] PRIMARY KEY CLUSTERED ([Tbl_GlJournalStagingRecordsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for crm.Tbl_GlJournalStagingRecords', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Tbl_GlJournalStagingRecords';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Tbl_GlJournalStagingRecords', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Tbl_GlJournalStagingRecords', @level2type=N'COLUMN', @level2name=N'Tbl_GlJournalStagingRecordsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Name_0 for Tbl_GlJournalStagingRecords', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Tbl_GlJournalStagingRecords', @level2type=N'COLUMN', @level2name=N'Name_0';
GO
IF OBJECT_ID('[crm].[Promotions]', 'U') IS NOT NULL DROP TABLE [crm].[Promotions];
GO
CREATE TABLE [crm].[Promotions] (
    [PromotionsId] int IDENTITY(1,1) NOT NULL,
    [Col_1] nvarchar(255) NOT NULL,
    [Col_2] nvarchar(max) NULL,
    [Col_3] varchar(50) NULL,
    [Col_4] varchar(max) NOT NULL,
    [Amount_4] decimal(18,2) NULL,
    [Amount_5] decimal(10,4) NULL,
    [ContractsId_FK] bigint NULL,
    CONSTRAINT [PK_crm_Promotions] PRIMARY KEY CLUSTERED ([PromotionsId] ASC),
    CONSTRAINT [UQ_crm_Promotions_Col_1] UNIQUE ([Col_1] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for crm.Promotions', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Promotions';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_4 for Promotions', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Promotions', @level2type=N'COLUMN', @level2name=N'Amount_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to crm.Contracts', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Promotions', @level2type=N'COLUMN', @level2name=N'ContractsId_FK';
GO
IF OBJECT_ID('[crm].[Quotes]', 'U') IS NOT NULL DROP TABLE [crm].[Quotes];
GO
CREATE TABLE [crm].[Quotes] (
    [QuotesId] int IDENTITY(1,1) NOT NULL,
    [Col_1] nvarchar(max) NOT NULL,
    [Col_2] varchar(50) NULL,
    [Col_3] varchar(max) NULL,
    [Amount_3] decimal(18,2) NOT NULL,
    [Amount_4] decimal(10,4) NULL,
    [EventTimestamp_5] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_6] bit NOT NULL DEFAULT ((0)),
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[QuotesId])) PERSISTED,
    [BatchesId_FK] uniqueidentifier NULL,
    CONSTRAINT [PK_crm_Quotes] PRIMARY KEY CLUSTERED ([QuotesId] ASC),
    CONSTRAINT [CK_crm_Quotes_PositiveStatus] CHECK ([TotalWithTax] IS NULL OR [Col_1] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Quotes', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Quotes', @level2type=N'COLUMN', @level2name=N'QuotesId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_3 for Quotes', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Quotes', @level2type=N'COLUMN', @level2name=N'Amount_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Quotes', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to crm.Batches', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Quotes', @level2type=N'COLUMN', @level2name=N'BatchesId_FK';
GO
IF OBJECT_ID('[crm].[Estimates]', 'U') IS NOT NULL DROP TABLE [crm].[Estimates];
GO
CREATE TABLE [crm].[Estimates] (
    [EstimatesId] uniqueidentifier NOT NULL DEFAULT (newsequentialid()),
    [Col_1] varchar(50) NOT NULL,
    [Col_2] varchar(max) NULL,
    [Amount_2] decimal(18,2) NULL,
    [Amount_3] decimal(10,4) NOT NULL,
    [EventTimestamp_4] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_5] bit NULL DEFAULT ((0)),
    [CorrelationGuid_6] uniqueidentifier NOT NULL,
    [HashBytes_7] varbinary(max) NULL,
    CONSTRAINT [PK_crm_Estimates] PRIMARY KEY CLUSTERED ([EstimatesId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_2 for Estimates', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Estimates', @level2type=N'COLUMN', @level2name=N'Amount_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute HashBytes_7 for Estimates', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Estimates', @level2type=N'COLUMN', @level2name=N'HashBytes_7';
GO
IF OBJECT_ID('[crm].[Proposals]', 'U') IS NOT NULL DROP TABLE [crm].[Proposals];
GO
CREATE TABLE [crm].[Proposals] (
    [ProposalsId] bigint IDENTITY(1,1) NOT NULL,
    [Col_1] varchar(max) NOT NULL,
    [Amount_1] decimal(18,2) NULL,
    [Amount_2] decimal(10,4) NULL,
    [EventTimestamp_3] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [Flag_4] bit NULL DEFAULT ((0)),
    [CorrelationGuid_5] uniqueidentifier NULL,
    [HashBytes_6] varbinary(max) NOT NULL,
    [PayloadXml_7] xml NULL,
    [StatusCode_8] int NULL,
    [AccountsId_FK] bigint NULL,
    CONSTRAINT [PK_crm_Proposals] PRIMARY KEY CLUSTERED ([ProposalsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Proposals', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Proposals', @level2type=N'COLUMN', @level2name=N'ProposalsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_1 for Proposals', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Proposals', @level2type=N'COLUMN', @level2name=N'Amount_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute HashBytes_6 for Proposals', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Proposals', @level2type=N'COLUMN', @level2name=N'HashBytes_6';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to crm.Accounts', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Proposals', @level2type=N'COLUMN', @level2name=N'AccountsId_FK';
GO
IF OBJECT_ID('[crm].[Suppliers]', 'U') IS NOT NULL DROP TABLE [crm].[Suppliers];
GO
CREATE TABLE [crm].[Suppliers] (
    [SuppliersId] int IDENTITY(1,1) NOT NULL,
    [Amount_0] decimal(18,2) NOT NULL,
    [Amount_1] decimal(10,4) NULL,
    [EventTimestamp_2] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_3] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_4] uniqueidentifier NULL,
    [HashBytes_5] varbinary(max) NULL,
    [PayloadXml_6] xml NOT NULL,
    [StatusCode_7] int NULL,
    [Col_9] bigint NULL,
    [Name_9] nvarchar(100) NOT NULL,
    [MetricsId_FK] int NULL,
    CONSTRAINT [PK_crm_Suppliers] PRIMARY KEY CLUSTERED ([SuppliersId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for crm.Suppliers', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Suppliers';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_0 for Suppliers', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Suppliers', @level2type=N'COLUMN', @level2name=N'Amount_0';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute HashBytes_5 for Suppliers', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Suppliers', @level2type=N'COLUMN', @level2name=N'HashBytes_5';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to crm.Metrics', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Suppliers', @level2type=N'COLUMN', @level2name=N'MetricsId_FK';
GO
IF OBJECT_ID('[crm].[Vendors]', 'U') IS NOT NULL DROP TABLE [crm].[Vendors];
GO
CREATE TABLE [crm].[Vendors] (
    [VendorsId] int IDENTITY(1,1) NOT NULL,
    [Amount_0] decimal(10,4) NOT NULL,
    [EventTimestamp_1] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_2] bit NULL DEFAULT ((0)),
    [CorrelationGuid_3] uniqueidentifier NOT NULL,
    [HashBytes_4] varbinary(max) NULL,
    [PayloadXml_5] xml NULL,
    [StatusCode_6] int NOT NULL,
    [Col_8] bigint NULL,
    [Name_8] nvarchar(100) NULL,
    [Col_10] nvarchar(255) NOT NULL,
    [Col_11] nvarchar(max) NULL,
    [Cross_inventory_ShipmentsId] uniqueidentifier NULL,
    CONSTRAINT [PK_crm_Vendors] PRIMARY KEY CLUSTERED ([VendorsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for crm.Vendors', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Vendors';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Vendors', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Vendors', @level2type=N'COLUMN', @level2name=N'VendorsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute HashBytes_4 for Vendors', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Vendors', @level2type=N'COLUMN', @level2name=N'HashBytes_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_10 for Vendors', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Vendors', @level2type=N'COLUMN', @level2name=N'Col_10';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Cross-domain link to inventory.Shipments', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Vendors', @level2type=N'COLUMN', @level2name=N'Cross_inventory_ShipmentsId';
GO
IF OBJECT_ID('[crm].[Customers]', 'U') IS NOT NULL DROP TABLE [crm].[Customers];
GO
CREATE TABLE [crm].[Customers] (
    [CustomersId] int IDENTITY(1,1) NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [IsActive] bit NULL DEFAULT ((0)),
    [CorrelationGuid_2] uniqueidentifier NULL,
    [HashBytes_3] varbinary(max) NOT NULL,
    [PayloadXml_4] xml NULL,
    [StatusCode_5] int NULL,
    [Col_7] bigint NOT NULL,
    [Name_7] nvarchar(100) NULL,
    [Col_9] nvarchar(255) NULL,
    [Col_10] nvarchar(max) NOT NULL,
    [Col_11] varchar(50) NULL,
    [Col_12] varchar(max) NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[CustomersId])),
    [BatchesId_FK] uniqueidentifier NULL,
    CONSTRAINT [PK_crm_Customers] PRIMARY KEY CLUSTERED ([CustomersId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute HashBytes_3 for Customers', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Customers', @level2type=N'COLUMN', @level2name=N'HashBytes_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_9 for Customers', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Customers', @level2type=N'COLUMN', @level2name=N'Col_9';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Customers', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to crm.Batches', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Customers', @level2type=N'COLUMN', @level2name=N'BatchesId_FK';
GO
IF OBJECT_ID('[crm].[Partners]', 'U') IS NOT NULL DROP TABLE [crm].[Partners];
GO
CREATE TABLE [crm].[Partners] (
    [PartnersId] bigint IDENTITY(1,1) NOT NULL,
    [Flag_0] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_1] uniqueidentifier NULL,
    [HashBytes_2] varbinary(max) NULL,
    [PayloadXml_3] xml NOT NULL,
    [StatusCode_4] int NULL,
    [ProposalsId_FK] bigint NULL,
    CONSTRAINT [PK_crm_Partners] PRIMARY KEY CLUSTERED ([PartnersId] ASC),
    CONSTRAINT [UQ_crm_Partners_Flag_0] UNIQUE ([Flag_0] ASC),
    CONSTRAINT [CK_crm_Partners_PositiveStatus] CHECK ([StatusCode_4] IS NULL OR [Flag_0] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Partners', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Partners', @level2type=N'COLUMN', @level2name=N'PartnersId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute HashBytes_2 for Partners', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Partners', @level2type=N'COLUMN', @level2name=N'HashBytes_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to crm.Proposals', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Partners', @level2type=N'COLUMN', @level2name=N'ProposalsId_FK';
GO
IF OBJECT_ID('[crm].[Agents]', 'U') IS NOT NULL DROP TABLE [crm].[Agents];
GO
CREATE TABLE [crm].[Agents] (
    [AgentsId] int IDENTITY(1,1) NOT NULL,
    [CorrelationGuid_0] uniqueidentifier NOT NULL,
    [HashBytes_1] varbinary(max) NULL,
    [PayloadXml_2] xml NULL,
    [StatusCode_3] int NOT NULL,
    [Col_5] bigint NULL,
    [Name_5] nvarchar(100) NULL,
    CONSTRAINT [PK_crm_Agents] PRIMARY KEY CLUSTERED ([AgentsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute HashBytes_1 for Agents', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Agents', @level2type=N'COLUMN', @level2name=N'HashBytes_1';
GO
IF OBJECT_ID('[crm].[Notifications]', 'U') IS NOT NULL DROP TABLE [crm].[Notifications];
GO
CREATE TABLE [crm].[Notifications] (
    [NotificationsTenantId] int NOT NULL,
    [NotificationsId] bigint NOT NULL,
    [HashBytes_0] varbinary(max) NOT NULL,
    [PayloadXml_1] xml NULL,
    [StatusCode_2] int NULL,
    [Col_4] bigint NOT NULL,
    [Name_4] nvarchar(100) NULL,
    [Col_6] nvarchar(255) NULL,
    [Col_7] nvarchar(max) NOT NULL,
    [SettlementsId_FK] int NULL,
    CONSTRAINT [PK_crm_Notifications] PRIMARY KEY CLUSTERED ([NotificationsTenantId] ASC, [NotificationsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for crm.Notifications', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Notifications';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Tenant partition identifier for Notifications', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Notifications', @level2type=N'COLUMN', @level2name=N'NotificationsTenantId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary identity key for Notifications', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Notifications', @level2type=N'COLUMN', @level2name=N'NotificationsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute HashBytes_0 for Notifications', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Notifications', @level2type=N'COLUMN', @level2name=N'HashBytes_0';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_6 for Notifications', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Notifications', @level2type=N'COLUMN', @level2name=N'Col_6';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to crm.Settlements', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Notifications', @level2type=N'COLUMN', @level2name=N'SettlementsId_FK';
GO
IF OBJECT_ID('[crm].[Messages]', 'U') IS NOT NULL DROP TABLE [crm].[Messages];
GO
CREATE TABLE [crm].[Messages] (
    [MessagesId] int IDENTITY(1,1) NOT NULL,
    [PayloadXml_0] xml NOT NULL,
    [StatusCode_1] int NULL,
    [Col_3] bigint NULL,
    [Name_3] nvarchar(100) NOT NULL,
    [Col_5] nvarchar(255) NULL,
    [Col_6] nvarchar(max) NULL,
    [Col_7] varchar(50) NOT NULL,
    [Col_8] varchar(max) NULL,
    [DisputesId_FK] int NULL,
    CONSTRAINT [PK_crm_Messages] PRIMARY KEY CLUSTERED ([MessagesId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for crm.Messages', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Messages';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_5 for Messages', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Messages', @level2type=N'COLUMN', @level2name=N'Col_5';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to crm.Disputes', @level0type=N'SCHEMA', @level0name=N'crm', @level1type=N'TABLE', @level1name=N'Messages', @level2type=N'COLUMN', @level2name=N'DisputesId_FK';
GO
IF OBJECT_ID('[procurement].[Orders]', 'U') IS NOT NULL DROP TABLE [procurement].[Orders];
GO
CREATE TABLE [procurement].[Orders] (
    [OrdersId] bigint IDENTITY(1,1) NOT NULL,
    [StatusCode_0] int NOT NULL,
    [Col_2] bigint NULL,
    [Name_2] nvarchar(100) NULL,
    [Col_4] nvarchar(255) NOT NULL,
    [Col_5] nvarchar(max) NULL,
    [Col_6] varchar(50) NULL,
    [Col_7] varchar(max) NOT NULL,
    [Amount_7] decimal(18,2) NULL,
    [Amount_8] decimal(10,4) NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[OrdersId])) PERSISTED,
    CONSTRAINT [PK_procurement_Orders] PRIMARY KEY CLUSTERED ([OrdersId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Orders', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Orders', @level2type=N'COLUMN', @level2name=N'OrdersId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_4 for Orders', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Orders', @level2type=N'COLUMN', @level2name=N'Col_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_8 for Orders', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Orders', @level2type=N'COLUMN', @level2name=N'Amount_8';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Orders', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
IF OBJECT_ID('[procurement].[Items]', 'U') IS NOT NULL DROP TABLE [procurement].[Items];
GO
CREATE TABLE [procurement].[Items] (
    [ItemsId] uniqueidentifier NOT NULL DEFAULT (newsequentialid()),
    [Col_1] bigint NOT NULL,
    [Name_1] nvarchar(100) NULL,
    [Col_3] nvarchar(255) NULL,
    [Col_4] nvarchar(max) NOT NULL,
    [Col_5] varchar(50) NULL,
    [Col_6] varchar(max) NULL,
    [Amount_6] decimal(18,2) NOT NULL,
    [Amount_7] decimal(10,4) NULL,
    [EventTimestamp_8] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_9] bit NOT NULL DEFAULT ((0)),
    [OrdersId_FK] bigint NULL,
    CONSTRAINT [PK_procurement_Items] PRIMARY KEY CLUSTERED ([ItemsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_3 for Items', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Items', @level2type=N'COLUMN', @level2name=N'Col_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_7 for Items', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Items', @level2type=N'COLUMN', @level2name=N'Amount_7';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to procurement.Orders', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Items', @level2type=N'COLUMN', @level2name=N'OrdersId_FK';
GO
IF OBJECT_ID('[procurement].[Transactions]', 'U') IS NOT NULL DROP TABLE [procurement].[Transactions];
GO
CREATE TABLE [procurement].[Transactions] (
    [TransactionsId] int IDENTITY(1,1) NOT NULL,
    [Name_0] nvarchar(100) NOT NULL,
    [Col_2] nvarchar(255) NULL,
    [Col_3] nvarchar(max) NULL,
    [Col_4] varchar(50) NOT NULL,
    [Col_5] varchar(max) NULL,
    [Amount_5] decimal(18,2) NULL,
    [Amount_6] decimal(10,4) NOT NULL,
    [EventTimestamp_7] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_8] bit NULL DEFAULT ((0)),
    [CorrelationGuid_9] uniqueidentifier NOT NULL,
    [HashBytes_10] varbinary(max) NULL,
    [OrdersId_FK] bigint NULL,
    CONSTRAINT [PK_procurement_Transactions] PRIMARY KEY CLUSTERED ([TransactionsId] ASC),
    CONSTRAINT [CK_procurement_Transactions_PositiveStatus] CHECK ([HashBytes_10] IS NULL OR [Name_0] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Transactions', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Transactions', @level2type=N'COLUMN', @level2name=N'TransactionsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_2 for Transactions', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Transactions', @level2type=N'COLUMN', @level2name=N'Col_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_6 for Transactions', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Transactions', @level2type=N'COLUMN', @level2name=N'Amount_6';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to procurement.Orders', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Transactions', @level2type=N'COLUMN', @level2name=N'OrdersId_FK';
GO
IF OBJECT_ID('[procurement].[Batches]', 'U') IS NOT NULL DROP TABLE [procurement].[Batches];
GO
CREATE TABLE [procurement].[Batches] (
    [BatchesId] int IDENTITY(1,1) NOT NULL,
    [Col_1] nvarchar(255) NOT NULL,
    [Col_2] nvarchar(max) NULL,
    [Col_3] varchar(50) NULL,
    [Col_4] varchar(max) NOT NULL,
    [Amount_4] decimal(18,2) NULL,
    [Amount_5] decimal(10,4) NULL,
    [EventTimestamp_6] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [Flag_7] bit NULL DEFAULT ((0)),
    [CorrelationGuid_8] uniqueidentifier NULL,
    [HashBytes_9] varbinary(max) NOT NULL,
    [PayloadXml_10] xml NULL,
    [StatusCode_11] int NULL,
    CONSTRAINT [PK_procurement_Batches] PRIMARY KEY CLUSTERED ([BatchesId] ASC),
    CONSTRAINT [UQ_procurement_Batches_Col_1] UNIQUE ([Col_1] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for procurement.Batches', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Batches';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_1 for Batches', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Batches', @level2type=N'COLUMN', @level2name=N'Col_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_5 for Batches', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Batches', @level2type=N'COLUMN', @level2name=N'Amount_5';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute PayloadXml_10 for Batches', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Batches', @level2type=N'COLUMN', @level2name=N'PayloadXml_10';
GO
IF OBJECT_ID('[procurement].[Categories]', 'U') IS NOT NULL DROP TABLE [procurement].[Categories];
GO
CREATE TABLE [procurement].[Categories] (
    [CategoriesId] bigint IDENTITY(1,1) NOT NULL,
    [Col_1] nvarchar(max) NOT NULL,
    [Col_2] varchar(50) NULL,
    [Col_3] varchar(max) NULL,
    [Amount_3] decimal(18,2) NOT NULL,
    [Amount_4] decimal(10,4) NULL,
    [OrdersId_FK] bigint NULL,
    CONSTRAINT [PK_procurement_Categories] PRIMARY KEY CLUSTERED ([CategoriesId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for procurement.Categories', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Categories';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Categories', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Categories', @level2type=N'COLUMN', @level2name=N'CategoriesId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_4 for Categories', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Categories', @level2type=N'COLUMN', @level2name=N'Amount_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to procurement.Orders', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Categories', @level2type=N'COLUMN', @level2name=N'OrdersId_FK';
GO
IF OBJECT_ID('[procurement].[Entries]', 'U') IS NOT NULL DROP TABLE [procurement].[Entries];
GO
CREATE TABLE [procurement].[Entries] (
    [EntriesId] int IDENTITY(1,1) NOT NULL,
    [Col_1] varchar(50) NOT NULL,
    [Col_2] varchar(max) NULL,
    [Amount_2] decimal(18,2) NULL,
    [Amount_3] decimal(10,4) NOT NULL,
    [EventTimestamp_4] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_5] bit NULL DEFAULT ((0)),
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[EntriesId])),
    [TransactionsId_FK] int NULL,
    CONSTRAINT [PK_procurement_Entries] PRIMARY KEY CLUSTERED ([EntriesId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_3 for Entries', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Entries', @level2type=N'COLUMN', @level2name=N'Amount_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Entries', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to procurement.Transactions', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Entries', @level2type=N'COLUMN', @level2name=N'TransactionsId_FK';
GO
IF OBJECT_ID('[procurement].[Records]', 'U') IS NOT NULL DROP TABLE [procurement].[Records];
GO
CREATE TABLE [procurement].[Records] (
    [RecordsId] int IDENTITY(1,1) NOT NULL,
    [Col_1] varchar(max) NOT NULL,
    [Amount_1] decimal(18,2) NULL,
    [Amount_2] decimal(10,4) NULL,
    [EventTimestamp_3] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [Flag_4] bit NULL DEFAULT ((0)),
    [CorrelationGuid_5] uniqueidentifier NULL,
    [HashBytes_6] varbinary(max) NOT NULL,
    CONSTRAINT [PK_procurement_Records] PRIMARY KEY CLUSTERED ([RecordsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Records', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Records', @level2type=N'COLUMN', @level2name=N'RecordsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_2 for Records', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Records', @level2type=N'COLUMN', @level2name=N'Amount_2';
GO
IF OBJECT_ID('[procurement].[Events]', 'U') IS NOT NULL DROP TABLE [procurement].[Events];
GO
CREATE TABLE [procurement].[Events] (
    [EventsId] int IDENTITY(1,1) NOT NULL,
    [Amount_0] decimal(18,2) NOT NULL,
    [Amount_1] decimal(10,4) NULL,
    [EventTimestamp_2] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_3] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_4] uniqueidentifier NULL,
    [HashBytes_5] varbinary(max) NULL,
    [PayloadXml_6] xml NOT NULL,
    [StatusCode_7] int NULL,
    [OrdersId_FK] bigint NULL,
    CONSTRAINT [PK_procurement_Events] PRIMARY KEY CLUSTERED ([EventsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_1 for Events', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Events', @level2type=N'COLUMN', @level2name=N'Amount_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute PayloadXml_6 for Events', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Events', @level2type=N'COLUMN', @level2name=N'PayloadXml_6';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to procurement.Orders', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Events', @level2type=N'COLUMN', @level2name=N'OrdersId_FK';
GO
IF OBJECT_ID('[procurement].[Profiles]', 'U') IS NOT NULL DROP TABLE [procurement].[Profiles];
GO
CREATE TABLE [procurement].[Profiles] (
    [ProfilesId] bigint IDENTITY(1,1) NOT NULL,
    [Amount_0] decimal(10,4) NOT NULL,
    [EventTimestamp_1] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_2] bit NULL DEFAULT ((0)),
    [CorrelationGuid_3] uniqueidentifier NOT NULL,
    [HashBytes_4] varbinary(max) NULL,
    [PayloadXml_5] xml NULL,
    [StatusCode_6] int NOT NULL,
    [Col_8] bigint NULL,
    [Name_8] nvarchar(100) NULL,
    [CategoriesId_FK] bigint NULL,
    CONSTRAINT [PK_procurement_Profiles] PRIMARY KEY CLUSTERED ([ProfilesId] ASC),
    CONSTRAINT [CK_procurement_Profiles_PositiveStatus] CHECK ([Name_8] IS NULL OR [Amount_0] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for procurement.Profiles', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Profiles';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Profiles', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Profiles', @level2type=N'COLUMN', @level2name=N'ProfilesId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_0 for Profiles', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Profiles', @level2type=N'COLUMN', @level2name=N'Amount_0';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute PayloadXml_5 for Profiles', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Profiles', @level2type=N'COLUMN', @level2name=N'PayloadXml_5';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to procurement.Categories', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Profiles', @level2type=N'COLUMN', @level2name=N'CategoriesId_FK';
GO
IF OBJECT_ID('[procurement].[Documents]', 'U') IS NOT NULL DROP TABLE [procurement].[Documents];
GO
CREATE TABLE [procurement].[Documents] (
    [DocumentsId] int IDENTITY(1,1) NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [IsActive] bit NULL DEFAULT ((0)),
    [CorrelationGuid_2] uniqueidentifier NULL,
    [HashBytes_3] varbinary(max) NOT NULL,
    [PayloadXml_4] xml NULL,
    [StatusCode_5] int NULL,
    [Col_7] bigint NOT NULL,
    [Name_7] nvarchar(100) NULL,
    [Col_9] nvarchar(255) NULL,
    [Col_10] nvarchar(max) NOT NULL,
    CONSTRAINT [PK_procurement_Documents] PRIMARY KEY CLUSTERED ([DocumentsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for procurement.Documents', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Documents';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute PayloadXml_4 for Documents', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Documents', @level2type=N'COLUMN', @level2name=N'PayloadXml_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_10 for Documents', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Documents', @level2type=N'COLUMN', @level2name=N'Col_10';
GO
IF OBJECT_ID('[procurement].[Contracts]', 'U') IS NOT NULL DROP TABLE [procurement].[Contracts];
GO
CREATE TABLE [procurement].[Contracts] (
    [ContractsId] int IDENTITY(1,1) NOT NULL,
    [Flag_0] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_1] uniqueidentifier NULL,
    [HashBytes_2] varbinary(max) NULL,
    [PayloadXml_3] xml NOT NULL,
    [StatusCode_4] int NULL,
    [Col_6] bigint NULL,
    [Name_6] nvarchar(100) NOT NULL,
    [Col_8] nvarchar(255) NULL,
    [Col_9] nvarchar(max) NULL,
    [Col_10] varchar(50) NOT NULL,
    [Col_11] varchar(max) NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[ContractsId])) PERSISTED,
    [TransactionsId_FK] int NULL,
    CONSTRAINT [PK_procurement_Contracts] PRIMARY KEY CLUSTERED ([ContractsId] ASC),
    CONSTRAINT [UQ_procurement_Contracts_Flag_0] UNIQUE ([Flag_0] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Contracts', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Contracts', @level2type=N'COLUMN', @level2name=N'ContractsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute PayloadXml_3 for Contracts', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Contracts', @level2type=N'COLUMN', @level2name=N'PayloadXml_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_9 for Contracts', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Contracts', @level2type=N'COLUMN', @level2name=N'Col_9';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Contracts', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to procurement.Transactions', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Contracts', @level2type=N'COLUMN', @level2name=N'TransactionsId_FK';
GO
IF OBJECT_ID('[procurement].[Shipments]', 'U') IS NOT NULL DROP TABLE [procurement].[Shipments];
GO
CREATE TABLE [procurement].[Shipments] (
    [ShipmentsId] uniqueidentifier NOT NULL DEFAULT (newsequentialid()),
    [CorrelationGuid_0] uniqueidentifier NOT NULL,
    [HashBytes_1] varbinary(max) NULL,
    [PayloadXml_2] xml NULL,
    [StatusCode_3] int NOT NULL,
    [Col_5] bigint NULL,
    [Name_5] nvarchar(100) NULL,
    [Col_7] nvarchar(255) NOT NULL,
    [Col_8] nvarchar(max) NULL,
    [Col_9] varchar(50) NULL,
    [Col_10] varchar(max) NOT NULL,
    [Amount_10] decimal(18,2) NULL,
    [Amount_11] decimal(10,4) NULL,
    [ContractsId_FK] int NULL,
    CONSTRAINT [PK_procurement_Shipments] PRIMARY KEY CLUSTERED ([ShipmentsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute PayloadXml_2 for Shipments', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Shipments', @level2type=N'COLUMN', @level2name=N'PayloadXml_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_8 for Shipments', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Shipments', @level2type=N'COLUMN', @level2name=N'Col_8';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to procurement.Contracts', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Shipments', @level2type=N'COLUMN', @level2name=N'ContractsId_FK';
GO
IF OBJECT_ID('[procurement].[Parcels]', 'U') IS NOT NULL DROP TABLE [procurement].[Parcels];
GO
CREATE TABLE [procurement].[Parcels] (
    [ParcelsId] bigint IDENTITY(1,1) NOT NULL,
    [HashBytes_0] varbinary(max) NOT NULL,
    [PayloadXml_1] xml NULL,
    [StatusCode_2] int NULL,
    [Col_4] bigint NOT NULL,
    [Name_4] nvarchar(100) NULL,
    CONSTRAINT [PK_procurement_Parcels] PRIMARY KEY CLUSTERED ([ParcelsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Parcels', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Parcels', @level2type=N'COLUMN', @level2name=N'ParcelsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute PayloadXml_1 for Parcels', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Parcels', @level2type=N'COLUMN', @level2name=N'PayloadXml_1';
GO
IF OBJECT_ID('[procurement].[Adjustments]', 'U') IS NOT NULL DROP TABLE [procurement].[Adjustments];
GO
CREATE TABLE [procurement].[Adjustments] (
    [AdjustmentsId] int IDENTITY(1,1) NOT NULL,
    [PayloadXml_0] xml NOT NULL,
    [StatusCode_1] int NULL,
    [Col_3] bigint NULL,
    [Name_3] nvarchar(100) NOT NULL,
    [Col_5] nvarchar(255) NULL,
    [Col_6] nvarchar(max) NULL,
    [EntriesId_FK] int NULL,
    CONSTRAINT [PK_procurement_Adjustments] PRIMARY KEY CLUSTERED ([AdjustmentsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for procurement.Adjustments', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Adjustments';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute PayloadXml_0 for Adjustments', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Adjustments', @level2type=N'COLUMN', @level2name=N'PayloadXml_0';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_6 for Adjustments', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Adjustments', @level2type=N'COLUMN', @level2name=N'Col_6';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to procurement.Entries', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Adjustments', @level2type=N'COLUMN', @level2name=N'EntriesId_FK';
GO
IF OBJECT_ID('[procurement].[Allocations]', 'U') IS NOT NULL DROP TABLE [procurement].[Allocations];
GO
CREATE TABLE [procurement].[Allocations] (
    [AllocationsId] int IDENTITY(1,1) NOT NULL,
    [StatusCode_0] int NOT NULL,
    [Col_2] bigint NULL,
    [Name_2] nvarchar(100) NULL,
    [Col_4] nvarchar(255) NOT NULL,
    [Col_5] nvarchar(max) NULL,
    [Col_6] varchar(50) NULL,
    [Col_7] varchar(max) NOT NULL,
    [OrdersId_FK] bigint NULL,
    CONSTRAINT [PK_procurement_Allocations] PRIMARY KEY CLUSTERED ([AllocationsId] ASC),
    CONSTRAINT [CK_procurement_Allocations_PositiveStatus] CHECK ([Col_7] IS NULL OR [StatusCode_0] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for procurement.Allocations', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Allocations';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Allocations', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Allocations', @level2type=N'COLUMN', @level2name=N'AllocationsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_5 for Allocations', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Allocations', @level2type=N'COLUMN', @level2name=N'Col_5';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to procurement.Orders', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Allocations', @level2type=N'COLUMN', @level2name=N'OrdersId_FK';
GO
IF OBJECT_ID('[procurement].[Schedules]', 'U') IS NOT NULL DROP TABLE [procurement].[Schedules];
GO
CREATE TABLE [procurement].[Schedules] (
    [SchedulesId] int IDENTITY(1,1) NOT NULL,
    [Col_1] bigint NOT NULL,
    [Name_1] nvarchar(100) NULL,
    [Col_3] nvarchar(255) NULL,
    [Col_4] nvarchar(max) NOT NULL,
    [Col_5] varchar(50) NULL,
    [Col_6] varchar(max) NULL,
    [Amount_6] decimal(18,2) NOT NULL,
    [Amount_7] decimal(10,4) NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[SchedulesId])),
    CONSTRAINT [PK_procurement_Schedules] PRIMARY KEY CLUSTERED ([SchedulesId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_4 for Schedules', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Schedules', @level2type=N'COLUMN', @level2name=N'Col_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Schedules', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
IF OBJECT_ID('[procurement].[Metrics]', 'U') IS NOT NULL DROP TABLE [procurement].[Metrics];
GO
CREATE TABLE [procurement].[Metrics] (
    [MetricsId] bigint IDENTITY(1,1) NOT NULL,
    [Name_0] nvarchar(100) NOT NULL,
    [Col_2] nvarchar(255) NULL,
    [Col_3] nvarchar(max) NULL,
    [Col_4] varchar(50) NOT NULL,
    [Col_5] varchar(max) NULL,
    [Amount_5] decimal(18,2) NULL,
    [Amount_6] decimal(10,4) NOT NULL,
    [EventTimestamp_7] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_8] bit NULL DEFAULT ((0)),
    [ParcelsId_FK] bigint NULL,
    CONSTRAINT [PK_procurement_Metrics] PRIMARY KEY CLUSTERED ([MetricsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Metrics', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Metrics', @level2type=N'COLUMN', @level2name=N'MetricsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_3 for Metrics', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Metrics', @level2type=N'COLUMN', @level2name=N'Col_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute EventTimestamp_7 for Metrics', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Metrics', @level2type=N'COLUMN', @level2name=N'EventTimestamp_7';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to procurement.Parcels', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Metrics', @level2type=N'COLUMN', @level2name=N'ParcelsId_FK';
GO
IF OBJECT_ID('[procurement].[Parameters]', 'U') IS NOT NULL DROP TABLE [procurement].[Parameters];
GO
CREATE TABLE [procurement].[Parameters] (
    [ParametersId] int IDENTITY(1,1) NOT NULL,
    [Col_1] nvarchar(255) NOT NULL,
    [Col_2] nvarchar(max) NULL,
    [Col_3] varchar(50) NULL,
    [Col_4] varchar(max) NOT NULL,
    [Amount_4] decimal(18,2) NULL,
    [Amount_5] decimal(10,4) NULL,
    [EventTimestamp_6] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [Flag_7] bit NULL DEFAULT ((0)),
    [CorrelationGuid_8] uniqueidentifier NULL,
    [HashBytes_9] varbinary(max) NOT NULL,
    [AllocationsId_FK] int NULL,
    CONSTRAINT [PK_procurement_Parameters] PRIMARY KEY CLUSTERED ([ParametersId] ASC),
    CONSTRAINT [UQ_procurement_Parameters_Col_1] UNIQUE ([Col_1] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_2 for Parameters', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Parameters', @level2type=N'COLUMN', @level2name=N'Col_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute EventTimestamp_6 for Parameters', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Parameters', @level2type=N'COLUMN', @level2name=N'EventTimestamp_6';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to procurement.Allocations', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Parameters', @level2type=N'COLUMN', @level2name=N'AllocationsId_FK';
GO
IF OBJECT_ID('[procurement].[Settings]', 'U') IS NOT NULL DROP TABLE [procurement].[Settings];
GO
CREATE TABLE [procurement].[Settings] (
    [SettingsId] int IDENTITY(1,1) NOT NULL,
    [Col_1] nvarchar(max) NOT NULL,
    [Col_2] varchar(50) NULL,
    [Col_3] varchar(max) NULL,
    [Amount_3] decimal(18,2) NOT NULL,
    [Amount_4] decimal(10,4) NULL,
    [EventTimestamp_5] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_6] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_7] uniqueidentifier NULL,
    [HashBytes_8] varbinary(max) NULL,
    [PayloadXml_9] xml NOT NULL,
    [StatusCode_10] int NULL,
    CONSTRAINT [PK_procurement_Settings] PRIMARY KEY CLUSTERED ([SettingsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for procurement.Settings', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Settings';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Settings', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Settings', @level2type=N'COLUMN', @level2name=N'SettingsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_1 for Settings', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Settings', @level2type=N'COLUMN', @level2name=N'Col_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute EventTimestamp_5 for Settings', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Settings', @level2type=N'COLUMN', @level2name=N'EventTimestamp_5';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute StatusCode_10 for Settings', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Settings', @level2type=N'COLUMN', @level2name=N'StatusCode_10';
GO
IF OBJECT_ID('[procurement].[Snapshots]', 'U') IS NOT NULL DROP TABLE [procurement].[Snapshots];
GO
CREATE TABLE [procurement].[Snapshots] (
    [SnapshotsId] int IDENTITY(1,1) NOT NULL,
    [Col_1] varchar(50) NOT NULL,
    [Col_2] varchar(max) NULL,
    [Amount_2] decimal(18,2) NULL,
    [Amount_3] decimal(10,4) NOT NULL,
    [EventTimestamp_4] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_5] bit NULL DEFAULT ((0)),
    [CorrelationGuid_6] uniqueidentifier NOT NULL,
    [HashBytes_7] varbinary(max) NULL,
    [PayloadXml_8] xml NULL,
    [StatusCode_9] int NOT NULL,
    [Col_11] bigint NULL,
    [Name_11] nvarchar(100) NULL,
    [EntriesId_FK] int NULL,
    CONSTRAINT [PK_procurement_Snapshots] PRIMARY KEY CLUSTERED ([SnapshotsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for procurement.Snapshots', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Snapshots';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute EventTimestamp_4 for Snapshots', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Snapshots', @level2type=N'COLUMN', @level2name=N'EventTimestamp_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute StatusCode_9 for Snapshots', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Snapshots', @level2type=N'COLUMN', @level2name=N'StatusCode_9';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to procurement.Entries', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Snapshots', @level2type=N'COLUMN', @level2name=N'EntriesId_FK';
GO
IF OBJECT_ID('[procurement].[Audits]', 'U') IS NOT NULL DROP TABLE [procurement].[Audits];
GO
CREATE TABLE [procurement].[Audits] (
    [AuditsId] bigint IDENTITY(1,1) NOT NULL,
    [Col_1] varchar(max) NOT NULL,
    [Amount_1] decimal(18,2) NULL,
    [Amount_2] decimal(10,4) NULL,
    [EventTimestamp_3] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [Flag_4] bit NULL DEFAULT ((0)),
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[AuditsId])) PERSISTED,
    [ParcelsId_FK] bigint NULL,
    CONSTRAINT [PK_procurement_Audits] PRIMARY KEY CLUSTERED ([AuditsId] ASC),
    CONSTRAINT [CK_procurement_Audits_PositiveStatus] CHECK ([TotalWithTax] IS NULL OR [Col_1] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Audits', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Audits', @level2type=N'COLUMN', @level2name=N'AuditsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute EventTimestamp_3 for Audits', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Audits', @level2type=N'COLUMN', @level2name=N'EventTimestamp_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Audits', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to procurement.Parcels', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Audits', @level2type=N'COLUMN', @level2name=N'ParcelsId_FK';
GO
IF OBJECT_ID('[procurement].[Ledgers]', 'U') IS NOT NULL DROP TABLE [procurement].[Ledgers];
GO
CREATE TABLE [procurement].[Ledgers] (
    [LedgersId] uniqueidentifier NOT NULL DEFAULT (newsequentialid()),
    [Amount_0] decimal(18,2) NOT NULL,
    [Amount_1] decimal(10,4) NULL,
    [EventTimestamp_2] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_3] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_4] uniqueidentifier NULL,
    [HashBytes_5] varbinary(max) NULL,
    CONSTRAINT [PK_procurement_Ledgers] PRIMARY KEY CLUSTERED ([LedgersId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute EventTimestamp_2 for Ledgers', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Ledgers', @level2type=N'COLUMN', @level2name=N'EventTimestamp_2';
GO
IF OBJECT_ID('[procurement].[Accounts]', 'U') IS NOT NULL DROP TABLE [procurement].[Accounts];
GO
CREATE TABLE [procurement].[Accounts] (
    [AccountsId] int IDENTITY(1,1) NOT NULL,
    [Amount_0] decimal(10,4) NOT NULL,
    [EventTimestamp_1] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_2] bit NULL DEFAULT ((0)),
    [CorrelationGuid_3] uniqueidentifier NOT NULL,
    [HashBytes_4] varbinary(max) NULL,
    [PayloadXml_5] xml NULL,
    [StatusCode_6] int NOT NULL,
    [ContractsId_FK] int NULL,
    CONSTRAINT [PK_procurement_Accounts] PRIMARY KEY CLUSTERED ([AccountsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Accounts', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Accounts', @level2type=N'COLUMN', @level2name=N'AccountsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute EventTimestamp_1 for Accounts', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Accounts', @level2type=N'COLUMN', @level2name=N'EventTimestamp_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute StatusCode_6 for Accounts', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Accounts', @level2type=N'COLUMN', @level2name=N'StatusCode_6';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to procurement.Contracts', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Accounts', @level2type=N'COLUMN', @level2name=N'ContractsId_FK';
GO
IF OBJECT_ID('[procurement].[Vouchers]', 'U') IS NOT NULL DROP TABLE [procurement].[Vouchers];
GO
CREATE TABLE [procurement].[Vouchers] (
    [VouchersTenantId] int NOT NULL,
    [VouchersId] bigint NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [IsActive] bit NULL DEFAULT ((0)),
    [CorrelationGuid_2] uniqueidentifier NULL,
    [HashBytes_3] varbinary(max) NOT NULL,
    [PayloadXml_4] xml NULL,
    [StatusCode_5] int NULL,
    [Col_7] bigint NOT NULL,
    [Name_7] nvarchar(100) NULL,
    [AccountsId_FK] int NULL,
    CONSTRAINT [PK_procurement_Vouchers] PRIMARY KEY CLUSTERED ([VouchersTenantId] ASC, [VouchersId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for procurement.Vouchers', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Vouchers';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute CreatedAtUtc for Vouchers', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Vouchers', @level2type=N'COLUMN', @level2name=N'CreatedAtUtc';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute StatusCode_5 for Vouchers', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Vouchers', @level2type=N'COLUMN', @level2name=N'StatusCode_5';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to procurement.Accounts', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Vouchers', @level2type=N'COLUMN', @level2name=N'AccountsId_FK';
GO
IF OBJECT_ID('[procurement].[Settlements]', 'U') IS NOT NULL DROP TABLE [procurement].[Settlements];
GO
CREATE TABLE [procurement].[Settlements] (
    [SettlementsId] bigint IDENTITY(1,1) NOT NULL,
    [Flag_0] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_1] uniqueidentifier NULL,
    [HashBytes_2] varbinary(max) NULL,
    [PayloadXml_3] xml NOT NULL,
    [StatusCode_4] int NULL,
    [Col_6] bigint NULL,
    [Name_6] nvarchar(100) NOT NULL,
    [Col_8] nvarchar(255) NULL,
    [Col_9] nvarchar(max) NULL,
    CONSTRAINT [PK_procurement_Settlements] PRIMARY KEY CLUSTERED ([SettlementsId] ASC),
    CONSTRAINT [UQ_procurement_Settlements_Flag_0] UNIQUE ([Flag_0] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for procurement.Settlements', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Settlements';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Settlements', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Settlements', @level2type=N'COLUMN', @level2name=N'SettlementsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute StatusCode_4 for Settlements', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Settlements', @level2type=N'COLUMN', @level2name=N'StatusCode_4';
GO
IF OBJECT_ID('[procurement].[Disputes]', 'U') IS NOT NULL DROP TABLE [procurement].[Disputes];
GO
CREATE TABLE [procurement].[Disputes] (
    [DisputesId] int IDENTITY(1,1) NOT NULL,
    [CorrelationGuid_0] uniqueidentifier NOT NULL,
    [HashBytes_1] varbinary(max) NULL,
    [PayloadXml_2] xml NULL,
    [StatusCode_3] int NOT NULL,
    [Col_5] bigint NULL,
    [Name_5] nvarchar(100) NULL,
    [Col_7] nvarchar(255) NOT NULL,
    [Col_8] nvarchar(max) NULL,
    [Col_9] varchar(50) NULL,
    [Col_10] varchar(max) NOT NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[DisputesId])),
    [AdjustmentsId_FK] int NULL,
    CONSTRAINT [PK_procurement_Disputes] PRIMARY KEY CLUSTERED ([DisputesId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute StatusCode_3 for Disputes', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Disputes', @level2type=N'COLUMN', @level2name=N'StatusCode_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_9 for Disputes', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Disputes', @level2type=N'COLUMN', @level2name=N'Col_9';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Disputes', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to procurement.Adjustments', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Disputes', @level2type=N'COLUMN', @level2name=N'AdjustmentsId_FK';
GO
IF OBJECT_ID('[procurement].[Invoices]', 'U') IS NOT NULL DROP TABLE [procurement].[Invoices];
GO
CREATE TABLE [procurement].[Invoices] (
    [InvoicesId] int IDENTITY(1,1) NOT NULL,
    [HashBytes_0] varbinary(max) NOT NULL,
    [PayloadXml_1] xml NULL,
    [StatusCode_2] int NULL,
    [Col_4] bigint NOT NULL,
    [Name_4] nvarchar(100) NULL,
    [Col_6] nvarchar(255) NULL,
    [Col_7] nvarchar(max) NOT NULL,
    [Col_8] varchar(50) NULL,
    [Col_9] varchar(max) NULL,
    [Amount_9] decimal(18,2) NOT NULL,
    [Amount_10] decimal(10,4) NULL,
    [BatchesId_FK] int NULL,
    CONSTRAINT [PK_procurement_Invoices] PRIMARY KEY CLUSTERED ([InvoicesId] ASC),
    CONSTRAINT [CK_procurement_Invoices_PositiveStatus] CHECK ([Amount_10] IS NULL OR [HashBytes_0] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Invoices', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Invoices', @level2type=N'COLUMN', @level2name=N'InvoicesId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute StatusCode_2 for Invoices', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Invoices', @level2type=N'COLUMN', @level2name=N'StatusCode_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_8 for Invoices', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Invoices', @level2type=N'COLUMN', @level2name=N'Col_8';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to procurement.Batches', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Invoices', @level2type=N'COLUMN', @level2name=N'BatchesId_FK';
GO
IF OBJECT_ID('[procurement].[Statements]', 'U') IS NOT NULL DROP TABLE [procurement].[Statements];
GO
CREATE TABLE [procurement].[Statements] (
    [StatementsId] int IDENTITY(1,1) NOT NULL,
    [PayloadXml_0] xml NOT NULL,
    [StatusCode_1] int NULL,
    [Col_3] bigint NULL,
    [Name_3] nvarchar(100) NOT NULL,
    [Col_5] nvarchar(255) NULL,
    [Col_6] nvarchar(max) NULL,
    [Col_7] varchar(50) NOT NULL,
    [Col_8] varchar(max) NULL,
    [Amount_8] decimal(18,2) NULL,
    [Amount_9] decimal(10,4) NOT NULL,
    [EventTimestamp_10] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_11] bit NULL DEFAULT ((0)),
    [Cross_inventory_CategoriesId] int NULL,
    CONSTRAINT [PK_procurement_Statements] PRIMARY KEY CLUSTERED ([StatementsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute StatusCode_1 for Statements', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Statements', @level2type=N'COLUMN', @level2name=N'StatusCode_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_7 for Statements', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Statements', @level2type=N'COLUMN', @level2name=N'Col_7';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Flag_11 for Statements', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Statements', @level2type=N'COLUMN', @level2name=N'Flag_11';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Cross-domain link to inventory.Categories', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Statements', @level2type=N'COLUMN', @level2name=N'Cross_inventory_CategoriesId';
GO
IF OBJECT_ID('[procurement].[Receipts]', 'U') IS NOT NULL DROP TABLE [procurement].[Receipts];
GO
CREATE TABLE [procurement].[Receipts] (
    [ReceiptsId] bigint IDENTITY(1,1) NOT NULL,
    [StatusCode_0] int NOT NULL,
    [Col_2] bigint NULL,
    [Name_2] nvarchar(100) NULL,
    [Col_4] nvarchar(255) NOT NULL,
    [Col_5] nvarchar(max) NULL,
    [ContractsId_FK] int NULL,
    [ParentReceiptsId] bigint NULL,
    CONSTRAINT [PK_procurement_Receipts] PRIMARY KEY CLUSTERED ([ReceiptsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for procurement.Receipts', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Receipts';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Receipts', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Receipts', @level2type=N'COLUMN', @level2name=N'ReceiptsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute StatusCode_0 for Receipts', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Receipts', @level2type=N'COLUMN', @level2name=N'StatusCode_0';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to procurement.Contracts', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Receipts', @level2type=N'COLUMN', @level2name=N'ContractsId_FK';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Hierarchical self-reference in Receipts', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Receipts', @level2type=N'COLUMN', @level2name=N'ParentReceiptsId';
GO
IF OBJECT_ID('[procurement].[Discounts]', 'U') IS NOT NULL DROP TABLE [procurement].[Discounts];
GO
CREATE TABLE [procurement].[Discounts] (
    [DiscountsId] int IDENTITY(1,1) NOT NULL,
    [Col_1] bigint NOT NULL,
    [Name_1] nvarchar(100) NULL,
    [Col_3] nvarchar(255) NULL,
    [Col_4] nvarchar(max) NOT NULL,
    [Col_5] varchar(50) NULL,
    [Col_6] varchar(max) NULL,
    [ItemsId_FK] uniqueidentifier NULL,
    CONSTRAINT [PK_procurement_Discounts] PRIMARY KEY CLUSTERED ([DiscountsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for procurement.Discounts', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Discounts';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_5 for Discounts', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Discounts', @level2type=N'COLUMN', @level2name=N'Col_5';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to procurement.Items', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Discounts', @level2type=N'COLUMN', @level2name=N'ItemsId_FK';
GO
IF OBJECT_ID('[procurement].[Coupons]', 'U') IS NOT NULL DROP TABLE [procurement].[Coupons];
GO
CREATE TABLE [procurement].[Coupons] (
    [CouponsId] int IDENTITY(1,1) NOT NULL,
    [Name_0] nvarchar(100) NOT NULL,
    [Col_2] nvarchar(255) NULL,
    [Col_3] nvarchar(max) NULL,
    [Col_4] varchar(50) NOT NULL,
    [Col_5] varchar(max) NULL,
    [Amount_5] decimal(18,2) NULL,
    [Amount_6] decimal(10,4) NOT NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[CouponsId])) PERSISTED,
    CONSTRAINT [PK_procurement_Coupons] PRIMARY KEY CLUSTERED ([CouponsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Coupons', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Coupons', @level2type=N'COLUMN', @level2name=N'CouponsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_4 for Coupons', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Coupons', @level2type=N'COLUMN', @level2name=N'Col_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Coupons', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
IF OBJECT_ID('[procurement].[Promotions]', 'U') IS NOT NULL DROP TABLE [procurement].[Promotions];
GO
CREATE TABLE [procurement].[Promotions] (
    [PromotionsId] uniqueidentifier NOT NULL DEFAULT (newsequentialid()),
    [Col_1] nvarchar(255) NOT NULL,
    [Col_2] nvarchar(max) NULL,
    [Col_3] varchar(50) NULL,
    [Col_4] varchar(max) NOT NULL,
    [Amount_4] decimal(18,2) NULL,
    [Amount_5] decimal(10,4) NULL,
    [EventTimestamp_6] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [Flag_7] bit NULL DEFAULT ((0)),
    [AdjustmentsId_FK] int NULL,
    CONSTRAINT [PK_procurement_Promotions] PRIMARY KEY CLUSTERED ([PromotionsId] ASC),
    CONSTRAINT [UQ_procurement_Promotions_Col_1] UNIQUE ([Col_1] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_3 for Promotions', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Promotions', @level2type=N'COLUMN', @level2name=N'Col_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Flag_7 for Promotions', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Promotions', @level2type=N'COLUMN', @level2name=N'Flag_7';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to procurement.Adjustments', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Promotions', @level2type=N'COLUMN', @level2name=N'AdjustmentsId_FK';
GO
IF OBJECT_ID('[procurement].[Quotes]', 'U') IS NOT NULL DROP TABLE [procurement].[Quotes];
GO
CREATE TABLE [procurement].[Quotes] (
    [QuotesId] bigint IDENTITY(1,1) NOT NULL,
    [Col_1] nvarchar(max) NOT NULL,
    [Col_2] varchar(50) NULL,
    [Col_3] varchar(max) NULL,
    [Amount_3] decimal(18,2) NOT NULL,
    [Amount_4] decimal(10,4) NULL,
    [EventTimestamp_5] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_6] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_7] uniqueidentifier NULL,
    [HashBytes_8] varbinary(max) NULL,
    [EntriesId_FK] int NULL,
    CONSTRAINT [PK_procurement_Quotes] PRIMARY KEY CLUSTERED ([QuotesId] ASC),
    CONSTRAINT [CK_procurement_Quotes_PositiveStatus] CHECK ([HashBytes_8] IS NULL OR [Col_1] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Quotes', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Quotes', @level2type=N'COLUMN', @level2name=N'QuotesId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_2 for Quotes', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Quotes', @level2type=N'COLUMN', @level2name=N'Col_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Flag_6 for Quotes', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Quotes', @level2type=N'COLUMN', @level2name=N'Flag_6';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to procurement.Entries', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Quotes', @level2type=N'COLUMN', @level2name=N'EntriesId_FK';
GO
IF OBJECT_ID('[procurement].[Estimates]', 'U') IS NOT NULL DROP TABLE [procurement].[Estimates];
GO
CREATE TABLE [procurement].[Estimates] (
    [EstimatesId] int IDENTITY(1,1) NOT NULL,
    [Col_1] varchar(50) NOT NULL,
    [Col_2] varchar(max) NULL,
    [Amount_2] decimal(18,2) NULL,
    [Amount_3] decimal(10,4) NOT NULL,
    [EventTimestamp_4] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_5] bit NULL DEFAULT ((0)),
    [CorrelationGuid_6] uniqueidentifier NOT NULL,
    [HashBytes_7] varbinary(max) NULL,
    [PayloadXml_8] xml NULL,
    [StatusCode_9] int NOT NULL,
    CONSTRAINT [PK_procurement_Estimates] PRIMARY KEY CLUSTERED ([EstimatesId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for procurement.Estimates', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Estimates';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_1 for Estimates', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Estimates', @level2type=N'COLUMN', @level2name=N'Col_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Flag_5 for Estimates', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Estimates', @level2type=N'COLUMN', @level2name=N'Flag_5';
GO
IF OBJECT_ID('[procurement].[Proposals]', 'U') IS NOT NULL DROP TABLE [procurement].[Proposals];
GO
CREATE TABLE [procurement].[Proposals] (
    [ProposalsId] int IDENTITY(1,1) NOT NULL,
    [Col_1] varchar(max) NOT NULL,
    [Amount_1] decimal(18,2) NULL,
    [Amount_2] decimal(10,4) NULL,
    [EventTimestamp_3] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [Flag_4] bit NULL DEFAULT ((0)),
    [CorrelationGuid_5] uniqueidentifier NULL,
    [HashBytes_6] varbinary(max) NOT NULL,
    [PayloadXml_7] xml NULL,
    [StatusCode_8] int NULL,
    [Col_10] bigint NOT NULL,
    [Name_10] nvarchar(100) NULL,
    [AccountsId_FK] int NULL,
    CONSTRAINT [PK_procurement_Proposals] PRIMARY KEY CLUSTERED ([ProposalsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for procurement.Proposals', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Proposals';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Proposals', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Proposals', @level2type=N'COLUMN', @level2name=N'ProposalsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Flag_4 for Proposals', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Proposals', @level2type=N'COLUMN', @level2name=N'Flag_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_10 for Proposals', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Proposals', @level2type=N'COLUMN', @level2name=N'Col_10';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to procurement.Accounts', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Proposals', @level2type=N'COLUMN', @level2name=N'AccountsId_FK';
GO
IF OBJECT_ID('[procurement].[Suppliers]', 'U') IS NOT NULL DROP TABLE [procurement].[Suppliers];
GO
CREATE TABLE [procurement].[Suppliers] (
    [SuppliersId] int IDENTITY(1,1) NOT NULL,
    [Amount_0] decimal(18,2) NOT NULL,
    [Amount_1] decimal(10,4) NULL,
    [EventTimestamp_2] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_3] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_4] uniqueidentifier NULL,
    [HashBytes_5] varbinary(max) NULL,
    [PayloadXml_6] xml NOT NULL,
    [StatusCode_7] int NULL,
    [Col_9] bigint NULL,
    [Name_9] nvarchar(100) NOT NULL,
    [Col_11] nvarchar(255) NULL,
    [Col_12] nvarchar(max) NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[SuppliersId])),
    [SchedulesId_FK] int NULL,
    CONSTRAINT [PK_procurement_Suppliers] PRIMARY KEY CLUSTERED ([SuppliersId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Flag_3 for Suppliers', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Suppliers', @level2type=N'COLUMN', @level2name=N'Flag_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_9 for Suppliers', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Suppliers', @level2type=N'COLUMN', @level2name=N'Col_9';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Suppliers', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to procurement.Schedules', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Suppliers', @level2type=N'COLUMN', @level2name=N'SchedulesId_FK';
GO
IF OBJECT_ID('[procurement].[Vendors]', 'U') IS NOT NULL DROP TABLE [procurement].[Vendors];
GO
CREATE TABLE [procurement].[Vendors] (
    [VendorsId] bigint IDENTITY(1,1) NOT NULL,
    [Amount_0] decimal(10,4) NOT NULL,
    [EventTimestamp_1] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_2] bit NULL DEFAULT ((0)),
    [CorrelationGuid_3] uniqueidentifier NOT NULL,
    [HashBytes_4] varbinary(max) NULL,
    CONSTRAINT [PK_procurement_Vendors] PRIMARY KEY CLUSTERED ([VendorsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Vendors', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Vendors', @level2type=N'COLUMN', @level2name=N'VendorsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Flag_2 for Vendors', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Vendors', @level2type=N'COLUMN', @level2name=N'Flag_2';
GO
IF OBJECT_ID('[procurement].[Customers]', 'U') IS NOT NULL DROP TABLE [procurement].[Customers];
GO
CREATE TABLE [procurement].[Customers] (
    [CustomersId] int IDENTITY(1,1) NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [IsActive] bit NULL DEFAULT ((0)),
    [CorrelationGuid_2] uniqueidentifier NULL,
    [HashBytes_3] varbinary(max) NOT NULL,
    [PayloadXml_4] xml NULL,
    [StatusCode_5] int NULL,
    [ItemsId_FK] uniqueidentifier NULL,
    CONSTRAINT [PK_procurement_Customers] PRIMARY KEY CLUSTERED ([CustomersId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute IsActive for Customers', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Customers', @level2type=N'COLUMN', @level2name=N'IsActive';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to procurement.Items', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Customers', @level2type=N'COLUMN', @level2name=N'ItemsId_FK';
GO
IF OBJECT_ID('[procurement].[Partners]', 'U') IS NOT NULL DROP TABLE [procurement].[Partners];
GO
CREATE TABLE [procurement].[Partners] (
    [PartnersId] int IDENTITY(1,1) NOT NULL,
    [Flag_0] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_1] uniqueidentifier NULL,
    [HashBytes_2] varbinary(max) NULL,
    [PayloadXml_3] xml NOT NULL,
    [StatusCode_4] int NULL,
    [Col_6] bigint NULL,
    [Name_6] nvarchar(100) NOT NULL,
    [QuotesId_FK] bigint NULL,
    CONSTRAINT [PK_procurement_Partners] PRIMARY KEY CLUSTERED ([PartnersId] ASC),
    CONSTRAINT [UQ_procurement_Partners_Flag_0] UNIQUE ([Flag_0] ASC),
    CONSTRAINT [CK_procurement_Partners_PositiveStatus] CHECK ([Name_6] IS NULL OR [Flag_0] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for procurement.Partners', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Partners';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Partners', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Partners', @level2type=N'COLUMN', @level2name=N'PartnersId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Flag_0 for Partners', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Partners', @level2type=N'COLUMN', @level2name=N'Flag_0';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_6 for Partners', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Partners', @level2type=N'COLUMN', @level2name=N'Col_6';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to procurement.Quotes', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Partners', @level2type=N'COLUMN', @level2name=N'QuotesId_FK';
GO
IF OBJECT_ID('[procurement].[Agents]', 'U') IS NOT NULL DROP TABLE [procurement].[Agents];
GO
CREATE TABLE [procurement].[Agents] (
    [AgentsId] int IDENTITY(1,1) NOT NULL,
    [CorrelationGuid_0] uniqueidentifier NOT NULL,
    [HashBytes_1] varbinary(max) NULL,
    [PayloadXml_2] xml NULL,
    [StatusCode_3] int NOT NULL,
    [Col_5] bigint NULL,
    [Name_5] nvarchar(100) NULL,
    [Col_7] nvarchar(255) NOT NULL,
    [Col_8] nvarchar(max) NULL,
    CONSTRAINT [PK_procurement_Agents] PRIMARY KEY CLUSTERED ([AgentsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for procurement.Agents', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Agents';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_5 for Agents', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Agents', @level2type=N'COLUMN', @level2name=N'Col_5';
GO
IF OBJECT_ID('[procurement].[Notifications]', 'U') IS NOT NULL DROP TABLE [procurement].[Notifications];
GO
CREATE TABLE [procurement].[Notifications] (
    [NotificationsId] bigint IDENTITY(1,1) NOT NULL,
    [HashBytes_0] varbinary(max) NOT NULL,
    [PayloadXml_1] xml NULL,
    [StatusCode_2] int NULL,
    [Col_4] bigint NOT NULL,
    [Name_4] nvarchar(100) NULL,
    [Col_6] nvarchar(255) NULL,
    [Col_7] nvarchar(max) NOT NULL,
    [Col_8] varchar(50) NULL,
    [Col_9] varchar(max) NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[NotificationsId])) PERSISTED,
    [SnapshotsId_FK] int NULL,
    CONSTRAINT [PK_procurement_Notifications] PRIMARY KEY CLUSTERED ([NotificationsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Notifications', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Notifications', @level2type=N'COLUMN', @level2name=N'NotificationsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_4 for Notifications', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Notifications', @level2type=N'COLUMN', @level2name=N'Col_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_9 for Notifications', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Notifications', @level2type=N'COLUMN', @level2name=N'Col_9';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Notifications', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to procurement.Snapshots', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Notifications', @level2type=N'COLUMN', @level2name=N'SnapshotsId_FK';
GO
IF OBJECT_ID('[procurement].[Messages]', 'U') IS NOT NULL DROP TABLE [procurement].[Messages];
GO
CREATE TABLE [procurement].[Messages] (
    [MessagesId] uniqueidentifier NOT NULL DEFAULT (newsequentialid()),
    [PayloadXml_0] xml NOT NULL,
    [StatusCode_1] int NULL,
    [Col_3] bigint NULL,
    [Name_3] nvarchar(100) NOT NULL,
    [Col_5] nvarchar(255) NULL,
    [Col_6] nvarchar(max) NULL,
    [Col_7] varchar(50) NOT NULL,
    [Col_8] varchar(max) NULL,
    [Amount_8] decimal(18,2) NULL,
    [Amount_9] decimal(10,4) NOT NULL,
    [AdjustmentsId_FK] int NULL,
    CONSTRAINT [PK_procurement_Messages] PRIMARY KEY CLUSTERED ([MessagesId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_3 for Messages', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Messages', @level2type=N'COLUMN', @level2name=N'Col_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_8 for Messages', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Messages', @level2type=N'COLUMN', @level2name=N'Col_8';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to procurement.Adjustments', @level0type=N'SCHEMA', @level0name=N'procurement', @level1type=N'TABLE', @level1name=N'Messages', @level2type=N'COLUMN', @level2name=N'AdjustmentsId_FK';
GO
IF OBJECT_ID('[catalog].[Orders]', 'U') IS NOT NULL DROP TABLE [catalog].[Orders];
GO
CREATE TABLE [catalog].[Orders] (
    [OrdersId] int IDENTITY(1,1) NOT NULL,
    [StatusCode_0] int NOT NULL,
    [Col_2] bigint NULL,
    [Name_2] nvarchar(100) NULL,
    [Col_4] nvarchar(255) NOT NULL,
    [Col_5] nvarchar(max) NULL,
    [Col_6] varchar(50) NULL,
    [Col_7] varchar(max) NOT NULL,
    [Amount_7] decimal(18,2) NULL,
    [Amount_8] decimal(10,4) NULL,
    [EventTimestamp_9] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [Flag_10] bit NULL DEFAULT ((0)),
    CONSTRAINT [PK_catalog_Orders] PRIMARY KEY CLUSTERED ([OrdersId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Orders', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Orders', @level2type=N'COLUMN', @level2name=N'OrdersId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_2 for Orders', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Orders', @level2type=N'COLUMN', @level2name=N'Col_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_7 for Orders', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Orders', @level2type=N'COLUMN', @level2name=N'Col_7';
GO
IF OBJECT_ID('[catalog].[Items]', 'U') IS NOT NULL DROP TABLE [catalog].[Items];
GO
CREATE TABLE [catalog].[Items] (
    [ItemsId] int IDENTITY(1,1) NOT NULL,
    [Col_1] bigint NOT NULL,
    [Name_1] nvarchar(100) NULL,
    [Col_3] nvarchar(255) NULL,
    [Col_4] nvarchar(max) NOT NULL,
    [Col_5] varchar(50) NULL,
    [Col_6] varchar(max) NULL,
    [Amount_6] decimal(18,2) NOT NULL,
    [Amount_7] decimal(10,4) NULL,
    [EventTimestamp_8] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_9] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_10] uniqueidentifier NULL,
    [HashBytes_11] varbinary(max) NULL,
    [OrdersId_FK] int NULL,
    CONSTRAINT [PK_catalog_Items] PRIMARY KEY CLUSTERED ([ItemsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for catalog.Items', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Items';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_1 for Items', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Items', @level2type=N'COLUMN', @level2name=N'Col_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_6 for Items', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Items', @level2type=N'COLUMN', @level2name=N'Col_6';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute CorrelationGuid_10 for Items', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Items', @level2type=N'COLUMN', @level2name=N'CorrelationGuid_10';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to catalog.Orders', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Items', @level2type=N'COLUMN', @level2name=N'OrdersId_FK';
GO
IF OBJECT_ID('[catalog].[Transactions]', 'U') IS NOT NULL DROP TABLE [catalog].[Transactions];
GO
CREATE TABLE [catalog].[Transactions] (
    [TransactionsId] bigint IDENTITY(1,1) NOT NULL,
    [Name_0] nvarchar(100) NOT NULL,
    [Col_2] nvarchar(255) NULL,
    [Col_3] nvarchar(max) NULL,
    [Col_4] varchar(50) NOT NULL,
    [Col_5] varchar(max) NULL,
    [OrdersId_FK] int NULL,
    CONSTRAINT [PK_catalog_Transactions] PRIMARY KEY CLUSTERED ([TransactionsId] ASC),
    CONSTRAINT [CK_catalog_Transactions_PositiveStatus] CHECK ([Col_5] IS NULL OR [Name_0] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for catalog.Transactions', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Transactions';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Transactions', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Transactions', @level2type=N'COLUMN', @level2name=N'TransactionsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_5 for Transactions', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Transactions', @level2type=N'COLUMN', @level2name=N'Col_5';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to catalog.Orders', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Transactions', @level2type=N'COLUMN', @level2name=N'OrdersId_FK';
GO
IF OBJECT_ID('[catalog].[Batches]', 'U') IS NOT NULL DROP TABLE [catalog].[Batches];
GO
CREATE TABLE [catalog].[Batches] (
    [BatchesId] int IDENTITY(1,1) NOT NULL,
    [Col_1] nvarchar(255) NOT NULL,
    [Col_2] nvarchar(max) NULL,
    [Col_3] varchar(50) NULL,
    [Col_4] varchar(max) NOT NULL,
    [Amount_4] decimal(18,2) NULL,
    [Amount_5] decimal(10,4) NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[BatchesId])),
    CONSTRAINT [PK_catalog_Batches] PRIMARY KEY CLUSTERED ([BatchesId] ASC),
    CONSTRAINT [UQ_catalog_Batches_Col_1] UNIQUE ([Col_1] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_4 for Batches', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Batches', @level2type=N'COLUMN', @level2name=N'Col_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Batches', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
IF OBJECT_ID('[catalog].[Categories]', 'U') IS NOT NULL DROP TABLE [catalog].[Categories];
GO
CREATE TABLE [catalog].[Categories] (
    [CategoriesId] int IDENTITY(1,1) NOT NULL,
    [Col_1] nvarchar(max) NOT NULL,
    [Col_2] varchar(50) NULL,
    [Col_3] varchar(max) NULL,
    [Amount_3] decimal(18,2) NOT NULL,
    [Amount_4] decimal(10,4) NULL,
    [EventTimestamp_5] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_6] bit NOT NULL DEFAULT ((0)),
    [TransactionsId_FK] bigint NULL,
    CONSTRAINT [PK_catalog_Categories] PRIMARY KEY CLUSTERED ([CategoriesId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Categories', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Categories', @level2type=N'COLUMN', @level2name=N'CategoriesId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_3 for Categories', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Categories', @level2type=N'COLUMN', @level2name=N'Col_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to catalog.Transactions', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Categories', @level2type=N'COLUMN', @level2name=N'TransactionsId_FK';
GO
IF OBJECT_ID('[catalog].[Entries]', 'U') IS NOT NULL DROP TABLE [catalog].[Entries];
GO
CREATE TABLE [catalog].[Entries] (
    [EntriesId] int IDENTITY(1,1) NOT NULL,
    [Col_1] varchar(50) NOT NULL,
    [Col_2] varchar(max) NULL,
    [Amount_2] decimal(18,2) NULL,
    [Amount_3] decimal(10,4) NOT NULL,
    [EventTimestamp_4] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_5] bit NULL DEFAULT ((0)),
    [CorrelationGuid_6] uniqueidentifier NOT NULL,
    [HashBytes_7] varbinary(max) NULL,
    [CategoriesId_FK] int NULL,
    CONSTRAINT [PK_catalog_Entries] PRIMARY KEY CLUSTERED ([EntriesId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_2 for Entries', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Entries', @level2type=N'COLUMN', @level2name=N'Col_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute CorrelationGuid_6 for Entries', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Entries', @level2type=N'COLUMN', @level2name=N'CorrelationGuid_6';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to catalog.Categories', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Entries', @level2type=N'COLUMN', @level2name=N'CategoriesId_FK';
GO
IF OBJECT_ID('[catalog].[Records]', 'U') IS NOT NULL DROP TABLE [catalog].[Records];
GO
CREATE TABLE [catalog].[Records] (
    [RecordsTenantId] int NOT NULL,
    [RecordsId] bigint NOT NULL,
    [Col_1] varchar(max) NOT NULL,
    [Amount_1] decimal(18,2) NULL,
    [Amount_2] decimal(10,4) NULL,
    [EventTimestamp_3] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [Flag_4] bit NULL DEFAULT ((0)),
    [CorrelationGuid_5] uniqueidentifier NULL,
    [HashBytes_6] varbinary(max) NOT NULL,
    [PayloadXml_7] xml NULL,
    [StatusCode_8] int NULL,
    CONSTRAINT [PK_catalog_Records] PRIMARY KEY CLUSTERED ([RecordsTenantId] ASC, [RecordsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for catalog.Records', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Records';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Tenant partition identifier for Records', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Records', @level2type=N'COLUMN', @level2name=N'RecordsTenantId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary identity key for Records', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Records', @level2type=N'COLUMN', @level2name=N'RecordsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_1 for Records', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Records', @level2type=N'COLUMN', @level2name=N'Col_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute CorrelationGuid_5 for Records', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Records', @level2type=N'COLUMN', @level2name=N'CorrelationGuid_5';
GO
IF OBJECT_ID('[catalog].[Events]', 'U') IS NOT NULL DROP TABLE [catalog].[Events];
GO
CREATE TABLE [catalog].[Events] (
    [EventsId] int IDENTITY(1,1) NOT NULL,
    [Amount_0] decimal(18,2) NOT NULL,
    [Amount_1] decimal(10,4) NULL,
    [EventTimestamp_2] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_3] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_4] uniqueidentifier NULL,
    [HashBytes_5] varbinary(max) NULL,
    [PayloadXml_6] xml NOT NULL,
    [StatusCode_7] int NULL,
    [Col_9] bigint NULL,
    [Name_9] nvarchar(100) NOT NULL,
    [ItemsId_FK] int NULL,
    CONSTRAINT [PK_catalog_Events] PRIMARY KEY CLUSTERED ([EventsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for catalog.Events', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Events';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute CorrelationGuid_4 for Events', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Events', @level2type=N'COLUMN', @level2name=N'CorrelationGuid_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Name_9 for Events', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Events', @level2type=N'COLUMN', @level2name=N'Name_9';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to catalog.Items', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Events', @level2type=N'COLUMN', @level2name=N'ItemsId_FK';
GO
IF OBJECT_ID('[catalog].[Profiles]', 'U') IS NOT NULL DROP TABLE [catalog].[Profiles];
GO
CREATE TABLE [catalog].[Profiles] (
    [ProfilesId] int IDENTITY(1,1) NOT NULL,
    [Amount_0] decimal(10,4) NOT NULL,
    [EventTimestamp_1] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_2] bit NULL DEFAULT ((0)),
    [CorrelationGuid_3] uniqueidentifier NOT NULL,
    [HashBytes_4] varbinary(max) NULL,
    [PayloadXml_5] xml NULL,
    [StatusCode_6] int NOT NULL,
    [Col_8] bigint NULL,
    [Name_8] nvarchar(100) NULL,
    [Col_10] nvarchar(255) NOT NULL,
    [Col_11] nvarchar(max) NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[ProfilesId])) PERSISTED,
    [ItemsId_FK] int NULL,
    CONSTRAINT [PK_catalog_Profiles] PRIMARY KEY CLUSTERED ([ProfilesId] ASC),
    CONSTRAINT [CK_catalog_Profiles_PositiveStatus] CHECK ([TotalWithTax] IS NULL OR [Amount_0] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Profiles', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Profiles', @level2type=N'COLUMN', @level2name=N'ProfilesId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute CorrelationGuid_3 for Profiles', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Profiles', @level2type=N'COLUMN', @level2name=N'CorrelationGuid_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Name_8 for Profiles', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Profiles', @level2type=N'COLUMN', @level2name=N'Name_8';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Profiles', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to catalog.Items', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Profiles', @level2type=N'COLUMN', @level2name=N'ItemsId_FK';
GO
IF OBJECT_ID('[catalog].[Documents]', 'U') IS NOT NULL DROP TABLE [catalog].[Documents];
GO
CREATE TABLE [catalog].[Documents] (
    [DocumentsId] uniqueidentifier NOT NULL DEFAULT (newsequentialid()),
    [CreatedAtUtc] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [IsActive] bit NULL DEFAULT ((0)),
    [CorrelationGuid_2] uniqueidentifier NULL,
    [HashBytes_3] varbinary(max) NOT NULL,
    [PayloadXml_4] xml NULL,
    [StatusCode_5] int NULL,
    [Col_7] bigint NOT NULL,
    [Name_7] nvarchar(100) NULL,
    [Col_9] nvarchar(255) NULL,
    [Col_10] nvarchar(max) NOT NULL,
    [Col_11] varchar(50) NULL,
    [Col_12] varchar(max) NULL,
    CONSTRAINT [PK_catalog_Documents] PRIMARY KEY CLUSTERED ([DocumentsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute CorrelationGuid_2 for Documents', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Documents', @level2type=N'COLUMN', @level2name=N'CorrelationGuid_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Name_7 for Documents', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Documents', @level2type=N'COLUMN', @level2name=N'Name_7';
GO
IF OBJECT_ID('[catalog].[Contracts]', 'U') IS NOT NULL DROP TABLE [catalog].[Contracts];
GO
CREATE TABLE [catalog].[Contracts] (
    [ContractsId] bigint IDENTITY(1,1) NOT NULL,
    [Flag_0] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_1] uniqueidentifier NULL,
    [HashBytes_2] varbinary(max) NULL,
    [PayloadXml_3] xml NOT NULL,
    [StatusCode_4] int NULL,
    [ProfilesId_FK] int NULL,
    CONSTRAINT [PK_catalog_Contracts] PRIMARY KEY CLUSTERED ([ContractsId] ASC),
    CONSTRAINT [UQ_catalog_Contracts_Flag_0] UNIQUE ([Flag_0] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Contracts', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Contracts', @level2type=N'COLUMN', @level2name=N'ContractsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute CorrelationGuid_1 for Contracts', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Contracts', @level2type=N'COLUMN', @level2name=N'CorrelationGuid_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to catalog.Profiles', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Contracts', @level2type=N'COLUMN', @level2name=N'ProfilesId_FK';
GO
IF OBJECT_ID('[catalog].[Shipments]', 'U') IS NOT NULL DROP TABLE [catalog].[Shipments];
GO
CREATE TABLE [catalog].[Shipments] (
    [ShipmentsId] int IDENTITY(1,1) NOT NULL,
    [CorrelationGuid_0] uniqueidentifier NOT NULL,
    [HashBytes_1] varbinary(max) NULL,
    [PayloadXml_2] xml NULL,
    [StatusCode_3] int NOT NULL,
    [Col_5] bigint NULL,
    [Name_5] nvarchar(100) NULL,
    [EntriesId_FK] int NULL,
    CONSTRAINT [PK_catalog_Shipments] PRIMARY KEY CLUSTERED ([ShipmentsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for catalog.Shipments', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Shipments';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute CorrelationGuid_0 for Shipments', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Shipments', @level2type=N'COLUMN', @level2name=N'CorrelationGuid_0';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Name_5 for Shipments', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Shipments', @level2type=N'COLUMN', @level2name=N'Name_5';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to catalog.Entries', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Shipments', @level2type=N'COLUMN', @level2name=N'EntriesId_FK';
GO
IF OBJECT_ID('[catalog].[Parcels]', 'U') IS NOT NULL DROP TABLE [catalog].[Parcels];
GO
CREATE TABLE [catalog].[Parcels] (
    [ParcelsId] int IDENTITY(1,1) NOT NULL,
    [HashBytes_0] varbinary(max) NOT NULL,
    [PayloadXml_1] xml NULL,
    [StatusCode_2] int NULL,
    [Col_4] bigint NOT NULL,
    [Name_4] nvarchar(100) NULL,
    [Col_6] nvarchar(255) NULL,
    [Col_7] nvarchar(max) NOT NULL,
    CONSTRAINT [PK_catalog_Parcels] PRIMARY KEY CLUSTERED ([ParcelsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for catalog.Parcels', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Parcels';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Parcels', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Parcels', @level2type=N'COLUMN', @level2name=N'ParcelsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Name_4 for Parcels', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Parcels', @level2type=N'COLUMN', @level2name=N'Name_4';
GO
IF OBJECT_ID('[catalog].[Adjustments]', 'U') IS NOT NULL DROP TABLE [catalog].[Adjustments];
GO
CREATE TABLE [catalog].[Adjustments] (
    [AdjustmentsId] int IDENTITY(1,1) NOT NULL,
    [PayloadXml_0] xml NOT NULL,
    [StatusCode_1] int NULL,
    [Col_3] bigint NULL,
    [Name_3] nvarchar(100) NOT NULL,
    [Col_5] nvarchar(255) NULL,
    [Col_6] nvarchar(max) NULL,
    [Col_7] varchar(50) NOT NULL,
    [Col_8] varchar(max) NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[AdjustmentsId])),
    [ProfilesId_FK] int NULL,
    CONSTRAINT [PK_catalog_Adjustments] PRIMARY KEY CLUSTERED ([AdjustmentsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Name_3 for Adjustments', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Adjustments', @level2type=N'COLUMN', @level2name=N'Name_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Adjustments', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to catalog.Profiles', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Adjustments', @level2type=N'COLUMN', @level2name=N'ProfilesId_FK';
GO
IF OBJECT_ID('[catalog].[Allocations]', 'U') IS NOT NULL DROP TABLE [catalog].[Allocations];
GO
CREATE TABLE [catalog].[Allocations] (
    [AllocationsId] bigint IDENTITY(1,1) NOT NULL,
    [StatusCode_0] int NOT NULL,
    [Col_2] bigint NULL,
    [Name_2] nvarchar(100) NULL,
    [Col_4] nvarchar(255) NOT NULL,
    [Col_5] nvarchar(max) NULL,
    [Col_6] varchar(50) NULL,
    [Col_7] varchar(max) NOT NULL,
    [Amount_7] decimal(18,2) NULL,
    [Amount_8] decimal(10,4) NULL,
    [ContractsId_FK] bigint NULL,
    CONSTRAINT [PK_catalog_Allocations] PRIMARY KEY CLUSTERED ([AllocationsId] ASC),
    CONSTRAINT [CK_catalog_Allocations_PositiveStatus] CHECK ([Amount_8] IS NULL OR [StatusCode_0] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Allocations', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Allocations', @level2type=N'COLUMN', @level2name=N'AllocationsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Name_2 for Allocations', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Allocations', @level2type=N'COLUMN', @level2name=N'Name_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_7 for Allocations', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Allocations', @level2type=N'COLUMN', @level2name=N'Amount_7';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to catalog.Contracts', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Allocations', @level2type=N'COLUMN', @level2name=N'ContractsId_FK';
GO
IF OBJECT_ID('[catalog].[Schedules]', 'U') IS NOT NULL DROP TABLE [catalog].[Schedules];
GO
CREATE TABLE [catalog].[Schedules] (
    [SchedulesId] int IDENTITY(1,1) NOT NULL,
    [Col_1] bigint NOT NULL,
    [Name_1] nvarchar(100) NULL,
    [Col_3] nvarchar(255) NULL,
    [Col_4] nvarchar(max) NOT NULL,
    [Col_5] varchar(50) NULL,
    [Col_6] varchar(max) NULL,
    [Amount_6] decimal(18,2) NOT NULL,
    [Amount_7] decimal(10,4) NULL,
    [EventTimestamp_8] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_9] bit NOT NULL DEFAULT ((0)),
    CONSTRAINT [PK_catalog_Schedules] PRIMARY KEY CLUSTERED ([SchedulesId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Name_1 for Schedules', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Schedules', @level2type=N'COLUMN', @level2name=N'Name_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_6 for Schedules', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Schedules', @level2type=N'COLUMN', @level2name=N'Amount_6';
GO
IF OBJECT_ID('[catalog].[Metrics]', 'U') IS NOT NULL DROP TABLE [catalog].[Metrics];
GO
CREATE TABLE [catalog].[Metrics] (
    [MetricsId] int IDENTITY(1,1) NOT NULL,
    [Name_0] nvarchar(100) NOT NULL,
    [Col_2] nvarchar(255) NULL,
    [Col_3] nvarchar(max) NULL,
    [Col_4] varchar(50) NOT NULL,
    [Col_5] varchar(max) NULL,
    [Amount_5] decimal(18,2) NULL,
    [Amount_6] decimal(10,4) NOT NULL,
    [EventTimestamp_7] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_8] bit NULL DEFAULT ((0)),
    [CorrelationGuid_9] uniqueidentifier NOT NULL,
    [HashBytes_10] varbinary(max) NULL,
    [ShipmentsId_FK] int NULL,
    [ParentMetricsId] int NULL,
    CONSTRAINT [PK_catalog_Metrics] PRIMARY KEY CLUSTERED ([MetricsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for catalog.Metrics', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Metrics';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Metrics', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Metrics', @level2type=N'COLUMN', @level2name=N'MetricsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Name_0 for Metrics', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Metrics', @level2type=N'COLUMN', @level2name=N'Name_0';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_5 for Metrics', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Metrics', @level2type=N'COLUMN', @level2name=N'Amount_5';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute HashBytes_10 for Metrics', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Metrics', @level2type=N'COLUMN', @level2name=N'HashBytes_10';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to catalog.Shipments', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Metrics', @level2type=N'COLUMN', @level2name=N'ShipmentsId_FK';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Hierarchical self-reference in Metrics', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Metrics', @level2type=N'COLUMN', @level2name=N'ParentMetricsId';
GO
IF OBJECT_ID('[catalog].[Parameters]', 'U') IS NOT NULL DROP TABLE [catalog].[Parameters];
GO
CREATE TABLE [catalog].[Parameters] (
    [ParametersId] int IDENTITY(1,1) NOT NULL,
    [Col_1] nvarchar(255) NOT NULL,
    [Col_2] nvarchar(max) NULL,
    [Col_3] varchar(50) NULL,
    [Col_4] varchar(max) NOT NULL,
    [Amount_4] decimal(18,2) NULL,
    [Amount_5] decimal(10,4) NULL,
    [EventTimestamp_6] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [Flag_7] bit NULL DEFAULT ((0)),
    [CorrelationGuid_8] uniqueidentifier NULL,
    [HashBytes_9] varbinary(max) NOT NULL,
    [PayloadXml_10] xml NULL,
    [StatusCode_11] int NULL,
    [ProfilesId_FK] int NULL,
    CONSTRAINT [PK_catalog_Parameters] PRIMARY KEY CLUSTERED ([ParametersId] ASC),
    CONSTRAINT [UQ_catalog_Parameters_Col_1] UNIQUE ([Col_1] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for catalog.Parameters', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Parameters';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_4 for Parameters', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Parameters', @level2type=N'COLUMN', @level2name=N'Amount_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute HashBytes_9 for Parameters', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Parameters', @level2type=N'COLUMN', @level2name=N'HashBytes_9';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to catalog.Profiles', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Parameters', @level2type=N'COLUMN', @level2name=N'ProfilesId_FK';
GO
IF OBJECT_ID('[catalog].[Settings]', 'U') IS NOT NULL DROP TABLE [catalog].[Settings];
GO
CREATE TABLE [catalog].[Settings] (
    [SettingsId] bigint IDENTITY(1,1) NOT NULL,
    [Col_1] nvarchar(max) NOT NULL,
    [Col_2] varchar(50) NULL,
    [Col_3] varchar(max) NULL,
    [Amount_3] decimal(18,2) NOT NULL,
    [Amount_4] decimal(10,4) NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[SettingsId])) PERSISTED,
    [Cross_sales_CustomersId] int NULL,
    CONSTRAINT [PK_catalog_Settings] PRIMARY KEY CLUSTERED ([SettingsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Settings', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Settings', @level2type=N'COLUMN', @level2name=N'SettingsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_3 for Settings', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Settings', @level2type=N'COLUMN', @level2name=N'Amount_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Settings', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Cross-domain link to sales.Customers', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Settings', @level2type=N'COLUMN', @level2name=N'Cross_sales_CustomersId';
GO
IF OBJECT_ID('[catalog].[Snapshots]', 'U') IS NOT NULL DROP TABLE [catalog].[Snapshots];
GO
CREATE TABLE [catalog].[Snapshots] (
    [SnapshotsId] uniqueidentifier NOT NULL DEFAULT (newsequentialid()),
    [Col_1] varchar(50) NOT NULL,
    [Col_2] varchar(max) NULL,
    [Amount_2] decimal(18,2) NULL,
    [Amount_3] decimal(10,4) NOT NULL,
    [EventTimestamp_4] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_5] bit NULL DEFAULT ((0)),
    [ProfilesId_FK] int NULL,
    CONSTRAINT [PK_catalog_Snapshots] PRIMARY KEY CLUSTERED ([SnapshotsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_2 for Snapshots', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Snapshots', @level2type=N'COLUMN', @level2name=N'Amount_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to catalog.Profiles', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Snapshots', @level2type=N'COLUMN', @level2name=N'ProfilesId_FK';
GO
IF OBJECT_ID('[catalog].[Audits]', 'U') IS NOT NULL DROP TABLE [catalog].[Audits];
GO
CREATE TABLE [catalog].[Audits] (
    [AuditsId] int IDENTITY(1,1) NOT NULL,
    [Col_1] varchar(max) NOT NULL,
    [Amount_1] decimal(18,2) NULL,
    [Amount_2] decimal(10,4) NULL,
    [EventTimestamp_3] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [Flag_4] bit NULL DEFAULT ((0)),
    [CorrelationGuid_5] uniqueidentifier NULL,
    [HashBytes_6] varbinary(max) NOT NULL,
    [ShipmentsId_FK] int NULL,
    CONSTRAINT [PK_catalog_Audits] PRIMARY KEY CLUSTERED ([AuditsId] ASC),
    CONSTRAINT [CK_catalog_Audits_PositiveStatus] CHECK ([HashBytes_6] IS NULL OR [Col_1] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Audits', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Audits', @level2type=N'COLUMN', @level2name=N'AuditsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_1 for Audits', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Audits', @level2type=N'COLUMN', @level2name=N'Amount_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute HashBytes_6 for Audits', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Audits', @level2type=N'COLUMN', @level2name=N'HashBytes_6';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to catalog.Shipments', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Audits', @level2type=N'COLUMN', @level2name=N'ShipmentsId_FK';
GO
IF OBJECT_ID('[catalog].[Ledgers]', 'U') IS NOT NULL DROP TABLE [catalog].[Ledgers];
GO
CREATE TABLE [catalog].[Ledgers] (
    [RowIdentifier] bigint NULL,
    [Amount_0] decimal(18,2) NOT NULL,
    [Amount_1] decimal(10,4) NULL,
    [EventTimestamp_2] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_3] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_4] uniqueidentifier NULL,
    [HashBytes_5] varbinary(max) NULL,
    [PayloadXml_6] xml NOT NULL,
    [StatusCode_7] int NULL
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for catalog.Ledgers', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Ledgers';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Legacy staging row identifier without PK constraint', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Ledgers', @level2type=N'COLUMN', @level2name=N'RowIdentifier';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_0 for Ledgers', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Ledgers', @level2type=N'COLUMN', @level2name=N'Amount_0';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute HashBytes_5 for Ledgers', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Ledgers', @level2type=N'COLUMN', @level2name=N'HashBytes_5';
GO
IF OBJECT_ID('[catalog].[Accounts]', 'U') IS NOT NULL DROP TABLE [catalog].[Accounts];
GO
CREATE TABLE [catalog].[Accounts] (
    [AccountsId] bigint IDENTITY(1,1) NOT NULL,
    [Amount_0] decimal(10,4) NOT NULL,
    [EventTimestamp_1] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_2] bit NULL DEFAULT ((0)),
    [CorrelationGuid_3] uniqueidentifier NOT NULL,
    [HashBytes_4] varbinary(max) NULL,
    [PayloadXml_5] xml NULL,
    [StatusCode_6] int NOT NULL,
    [Col_8] bigint NULL,
    [Name_8] nvarchar(100) NULL,
    [ParametersId_FK] int NULL,
    CONSTRAINT [PK_catalog_Accounts] PRIMARY KEY CLUSTERED ([AccountsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for catalog.Accounts', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Accounts';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Accounts', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Accounts', @level2type=N'COLUMN', @level2name=N'AccountsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute HashBytes_4 for Accounts', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Accounts', @level2type=N'COLUMN', @level2name=N'HashBytes_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to catalog.Parameters', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Accounts', @level2type=N'COLUMN', @level2name=N'ParametersId_FK';
GO
IF OBJECT_ID('[catalog].[Vouchers]', 'U') IS NOT NULL DROP TABLE [catalog].[Vouchers];
GO
CREATE TABLE [catalog].[Vouchers] (
    [VouchersId] int IDENTITY(1,1) NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [IsActive] bit NULL DEFAULT ((0)),
    [CorrelationGuid_2] uniqueidentifier NULL,
    [HashBytes_3] varbinary(max) NOT NULL,
    [PayloadXml_4] xml NULL,
    [StatusCode_5] int NULL,
    [Col_7] bigint NOT NULL,
    [Name_7] nvarchar(100) NULL,
    [Col_9] nvarchar(255) NULL,
    [Col_10] nvarchar(max) NOT NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[VouchersId])),
    [TransactionsId_FK] bigint NULL,
    CONSTRAINT [PK_catalog_Vouchers] PRIMARY KEY CLUSTERED ([VouchersId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute HashBytes_3 for Vouchers', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Vouchers', @level2type=N'COLUMN', @level2name=N'HashBytes_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_9 for Vouchers', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Vouchers', @level2type=N'COLUMN', @level2name=N'Col_9';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Vouchers', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to catalog.Transactions', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Vouchers', @level2type=N'COLUMN', @level2name=N'TransactionsId_FK';
GO
IF OBJECT_ID('[catalog].[Settlements]', 'U') IS NOT NULL DROP TABLE [catalog].[Settlements];
GO
CREATE TABLE [catalog].[Settlements] (
    [SettlementsId] int IDENTITY(1,1) NOT NULL,
    [Flag_0] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_1] uniqueidentifier NULL,
    [HashBytes_2] varbinary(max) NULL,
    [PayloadXml_3] xml NOT NULL,
    [StatusCode_4] int NULL,
    [Col_6] bigint NULL,
    [Name_6] nvarchar(100) NOT NULL,
    [Col_8] nvarchar(255) NULL,
    [Col_9] nvarchar(max) NULL,
    [Col_10] varchar(50) NOT NULL,
    [Col_11] varchar(max) NULL,
    CONSTRAINT [PK_catalog_Settlements] PRIMARY KEY CLUSTERED ([SettlementsId] ASC),
    CONSTRAINT [UQ_catalog_Settlements_Flag_0] UNIQUE ([Flag_0] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Settlements', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Settlements', @level2type=N'COLUMN', @level2name=N'SettlementsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute HashBytes_2 for Settlements', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Settlements', @level2type=N'COLUMN', @level2name=N'HashBytes_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_8 for Settlements', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Settlements', @level2type=N'COLUMN', @level2name=N'Col_8';
GO
IF OBJECT_ID('[catalog].[Disputes]', 'U') IS NOT NULL DROP TABLE [catalog].[Disputes];
GO
CREATE TABLE [catalog].[Disputes] (
    [DisputesId] int IDENTITY(1,1) NOT NULL,
    [CorrelationGuid_0] uniqueidentifier NOT NULL,
    [HashBytes_1] varbinary(max) NULL,
    [PayloadXml_2] xml NULL,
    [StatusCode_3] int NOT NULL,
    [Col_5] bigint NULL,
    [Name_5] nvarchar(100) NULL,
    [Col_7] nvarchar(255) NOT NULL,
    [Col_8] nvarchar(max) NULL,
    [Col_9] varchar(50) NULL,
    [Col_10] varchar(max) NOT NULL,
    [Amount_10] decimal(18,2) NULL,
    [Amount_11] decimal(10,4) NULL,
    [AccountsId_FK] bigint NULL,
    CONSTRAINT [PK_catalog_Disputes] PRIMARY KEY CLUSTERED ([DisputesId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute HashBytes_1 for Disputes', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Disputes', @level2type=N'COLUMN', @level2name=N'HashBytes_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_7 for Disputes', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Disputes', @level2type=N'COLUMN', @level2name=N'Col_7';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_11 for Disputes', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Disputes', @level2type=N'COLUMN', @level2name=N'Amount_11';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to catalog.Accounts', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Disputes', @level2type=N'COLUMN', @level2name=N'AccountsId_FK';
GO
IF OBJECT_ID('[catalog].[Invoices]', 'U') IS NOT NULL DROP TABLE [catalog].[Invoices];
GO
CREATE TABLE [catalog].[Invoices] (
    [InvoicesId] bigint IDENTITY(1,1) NOT NULL,
    [HashBytes_0] varbinary(max) NOT NULL,
    [PayloadXml_1] xml NULL,
    [StatusCode_2] int NULL,
    [Col_4] bigint NOT NULL,
    [Name_4] nvarchar(100) NULL,
    [DocumentsId_FK] uniqueidentifier NULL,
    CONSTRAINT [PK_catalog_Invoices] PRIMARY KEY CLUSTERED ([InvoicesId] ASC),
    CONSTRAINT [CK_catalog_Invoices_PositiveStatus] CHECK ([Name_4] IS NULL OR [HashBytes_0] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for catalog.Invoices', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Invoices';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Invoices', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Invoices', @level2type=N'COLUMN', @level2name=N'InvoicesId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute HashBytes_0 for Invoices', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Invoices', @level2type=N'COLUMN', @level2name=N'HashBytes_0';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to catalog.Documents', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Invoices', @level2type=N'COLUMN', @level2name=N'DocumentsId_FK';
GO
IF OBJECT_ID('[catalog].[Statements]', 'U') IS NOT NULL DROP TABLE [catalog].[Statements];
GO
CREATE TABLE [catalog].[Statements] (
    [StatementsId] int IDENTITY(1,1) NOT NULL,
    [PayloadXml_0] xml NOT NULL,
    [StatusCode_1] int NULL,
    [Col_3] bigint NULL,
    [Name_3] nvarchar(100) NOT NULL,
    [Col_5] nvarchar(255) NULL,
    [Col_6] nvarchar(max) NULL,
    CONSTRAINT [PK_catalog_Statements] PRIMARY KEY CLUSTERED ([StatementsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for catalog.Statements', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Statements';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_5 for Statements', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Statements', @level2type=N'COLUMN', @level2name=N'Col_5';
GO
IF OBJECT_ID('[catalog].[Receipts]', 'U') IS NOT NULL DROP TABLE [catalog].[Receipts];
GO
CREATE TABLE [catalog].[Receipts] (
    [ReceiptsId] int IDENTITY(1,1) NOT NULL,
    [StatusCode_0] int NOT NULL,
    [Col_2] bigint NULL,
    [Name_2] nvarchar(100) NULL,
    [Col_4] nvarchar(255) NOT NULL,
    [Col_5] nvarchar(max) NULL,
    [Col_6] varchar(50) NULL,
    [Col_7] varchar(max) NOT NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[ReceiptsId])) PERSISTED,
    [ShipmentsId_FK] int NULL,
    CONSTRAINT [PK_catalog_Receipts] PRIMARY KEY CLUSTERED ([ReceiptsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Receipts', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Receipts', @level2type=N'COLUMN', @level2name=N'ReceiptsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_4 for Receipts', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Receipts', @level2type=N'COLUMN', @level2name=N'Col_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Receipts', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to catalog.Shipments', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Receipts', @level2type=N'COLUMN', @level2name=N'ShipmentsId_FK';
GO
IF OBJECT_ID('[catalog].[Discounts]', 'U') IS NOT NULL DROP TABLE [catalog].[Discounts];
GO
CREATE TABLE [catalog].[Discounts] (
    [DiscountsId] uniqueidentifier NOT NULL DEFAULT (newsequentialid()),
    [Col_1] bigint NOT NULL,
    [Name_1] nvarchar(100) NULL,
    [Col_3] nvarchar(255) NULL,
    [Col_4] nvarchar(max) NOT NULL,
    [Col_5] varchar(50) NULL,
    [Col_6] varchar(max) NULL,
    [Amount_6] decimal(18,2) NOT NULL,
    [Amount_7] decimal(10,4) NULL,
    [ReceiptsId_FK] int NULL,
    CONSTRAINT [PK_catalog_Discounts] PRIMARY KEY CLUSTERED ([DiscountsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_3 for Discounts', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Discounts', @level2type=N'COLUMN', @level2name=N'Col_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_7 for Discounts', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Discounts', @level2type=N'COLUMN', @level2name=N'Amount_7';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to catalog.Receipts', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Discounts', @level2type=N'COLUMN', @level2name=N'ReceiptsId_FK';
GO
IF OBJECT_ID('[catalog].[Coupons]', 'U') IS NOT NULL DROP TABLE [catalog].[Coupons];
GO
CREATE TABLE [catalog].[Coupons] (
    [CouponsId] bigint IDENTITY(1,1) NOT NULL,
    [Name_0] nvarchar(100) NOT NULL,
    [Col_2] nvarchar(255) NULL,
    [Col_3] nvarchar(max) NULL,
    [Col_4] varchar(50) NOT NULL,
    [Col_5] varchar(max) NULL,
    [Amount_5] decimal(18,2) NULL,
    [Amount_6] decimal(10,4) NOT NULL,
    [EventTimestamp_7] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_8] bit NULL DEFAULT ((0)),
    CONSTRAINT [PK_catalog_Coupons] PRIMARY KEY CLUSTERED ([CouponsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Coupons', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Coupons', @level2type=N'COLUMN', @level2name=N'CouponsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_2 for Coupons', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Coupons', @level2type=N'COLUMN', @level2name=N'Col_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_6 for Coupons', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Coupons', @level2type=N'COLUMN', @level2name=N'Amount_6';
GO
IF OBJECT_ID('[catalog].[Promotions]', 'U') IS NOT NULL DROP TABLE [catalog].[Promotions];
GO
CREATE TABLE [catalog].[Promotions] (
    [PromotionsTenantId] int NOT NULL,
    [PromotionsId] bigint NOT NULL,
    [Col_1] nvarchar(255) NOT NULL,
    [Col_2] nvarchar(max) NULL,
    [Col_3] varchar(50) NULL,
    [Col_4] varchar(max) NOT NULL,
    [Amount_4] decimal(18,2) NULL,
    [Amount_5] decimal(10,4) NULL,
    [EventTimestamp_6] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [Flag_7] bit NULL DEFAULT ((0)),
    [CorrelationGuid_8] uniqueidentifier NULL,
    [HashBytes_9] varbinary(max) NOT NULL,
    [EventsId_FK] int NULL,
    CONSTRAINT [PK_catalog_Promotions] PRIMARY KEY CLUSTERED ([PromotionsTenantId] ASC, [PromotionsId] ASC),
    CONSTRAINT [UQ_catalog_Promotions_PromotionsId] UNIQUE ([PromotionsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for catalog.Promotions', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Promotions';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_1 for Promotions', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Promotions', @level2type=N'COLUMN', @level2name=N'Col_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_5 for Promotions', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Promotions', @level2type=N'COLUMN', @level2name=N'Amount_5';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to catalog.Events', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Promotions', @level2type=N'COLUMN', @level2name=N'EventsId_FK';
GO
IF OBJECT_ID('[catalog].[Quotes]', 'U') IS NOT NULL DROP TABLE [catalog].[Quotes];
GO
CREATE TABLE [catalog].[Quotes] (
    [QuotesId] int IDENTITY(1,1) NOT NULL,
    [Col_1] nvarchar(max) NOT NULL,
    [Col_2] varchar(50) NULL,
    [Col_3] varchar(max) NULL,
    [Amount_3] decimal(18,2) NOT NULL,
    [Amount_4] decimal(10,4) NULL,
    [EventTimestamp_5] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_6] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_7] uniqueidentifier NULL,
    [HashBytes_8] varbinary(max) NULL,
    [PayloadXml_9] xml NOT NULL,
    [StatusCode_10] int NULL,
    [ProfilesId_FK] int NULL,
    CONSTRAINT [PK_catalog_Quotes] PRIMARY KEY CLUSTERED ([QuotesId] ASC),
    CONSTRAINT [CK_catalog_Quotes_PositiveStatus] CHECK ([StatusCode_10] IS NULL OR [Col_1] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for catalog.Quotes', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Quotes';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Quotes', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Quotes', @level2type=N'COLUMN', @level2name=N'QuotesId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_4 for Quotes', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Quotes', @level2type=N'COLUMN', @level2name=N'Amount_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute PayloadXml_9 for Quotes', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Quotes', @level2type=N'COLUMN', @level2name=N'PayloadXml_9';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to catalog.Profiles', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Quotes', @level2type=N'COLUMN', @level2name=N'ProfilesId_FK';
GO
IF OBJECT_ID('[catalog].[Estimates]', 'U') IS NOT NULL DROP TABLE [catalog].[Estimates];
GO
CREATE TABLE [catalog].[Estimates] (
    [EstimatesId] int IDENTITY(1,1) NOT NULL,
    [Col_1] varchar(50) NOT NULL,
    [Col_2] varchar(max) NULL,
    [Amount_2] decimal(18,2) NULL,
    [Amount_3] decimal(10,4) NOT NULL,
    [EventTimestamp_4] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_5] bit NULL DEFAULT ((0)),
    [CorrelationGuid_6] uniqueidentifier NOT NULL,
    [HashBytes_7] varbinary(max) NULL,
    [PayloadXml_8] xml NULL,
    [StatusCode_9] int NOT NULL,
    [Col_11] bigint NULL,
    [Name_11] nvarchar(100) NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[EstimatesId])),
    CONSTRAINT [PK_catalog_Estimates] PRIMARY KEY CLUSTERED ([EstimatesId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_3 for Estimates', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Estimates', @level2type=N'COLUMN', @level2name=N'Amount_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute PayloadXml_8 for Estimates', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Estimates', @level2type=N'COLUMN', @level2name=N'PayloadXml_8';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Estimates', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
IF OBJECT_ID('[catalog].[Proposals]', 'U') IS NOT NULL DROP TABLE [catalog].[Proposals];
GO
CREATE TABLE [catalog].[Proposals] (
    [ProposalsId] bigint IDENTITY(1,1) NOT NULL,
    [Col_1] varchar(max) NOT NULL,
    [Amount_1] decimal(18,2) NULL,
    [Amount_2] decimal(10,4) NULL,
    [EventTimestamp_3] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [Flag_4] bit NULL DEFAULT ((0)),
    [SnapshotsId_FK] uniqueidentifier NULL,
    CONSTRAINT [PK_catalog_Proposals] PRIMARY KEY CLUSTERED ([ProposalsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Proposals', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Proposals', @level2type=N'COLUMN', @level2name=N'ProposalsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_2 for Proposals', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Proposals', @level2type=N'COLUMN', @level2name=N'Amount_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to catalog.Snapshots', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Proposals', @level2type=N'COLUMN', @level2name=N'SnapshotsId_FK';
GO
IF OBJECT_ID('[catalog].[Suppliers]', 'U') IS NOT NULL DROP TABLE [catalog].[Suppliers];
GO
CREATE TABLE [catalog].[Suppliers] (
    [SuppliersId] int IDENTITY(1,1) NOT NULL,
    [Amount_0] decimal(18,2) NOT NULL,
    [Amount_1] decimal(10,4) NULL,
    [EventTimestamp_2] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_3] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_4] uniqueidentifier NULL,
    [HashBytes_5] varbinary(max) NULL,
    [ContractsId_FK] bigint NULL,
    CONSTRAINT [PK_catalog_Suppliers] PRIMARY KEY CLUSTERED ([SuppliersId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_1 for Suppliers', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Suppliers', @level2type=N'COLUMN', @level2name=N'Amount_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to catalog.Contracts', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Suppliers', @level2type=N'COLUMN', @level2name=N'ContractsId_FK';
GO
IF OBJECT_ID('[catalog].[Vendors]', 'U') IS NOT NULL DROP TABLE [catalog].[Vendors];
GO
CREATE TABLE [catalog].[Vendors] (
    [VendorsId] int IDENTITY(1,1) NOT NULL,
    [Amount_0] decimal(10,4) NOT NULL,
    [EventTimestamp_1] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_2] bit NULL DEFAULT ((0)),
    [CorrelationGuid_3] uniqueidentifier NOT NULL,
    [HashBytes_4] varbinary(max) NULL,
    [PayloadXml_5] xml NULL,
    [StatusCode_6] int NOT NULL,
    CONSTRAINT [PK_catalog_Vendors] PRIMARY KEY CLUSTERED ([VendorsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for catalog.Vendors', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Vendors';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Vendors', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Vendors', @level2type=N'COLUMN', @level2name=N'VendorsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_0 for Vendors', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Vendors', @level2type=N'COLUMN', @level2name=N'Amount_0';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute PayloadXml_5 for Vendors', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Vendors', @level2type=N'COLUMN', @level2name=N'PayloadXml_5';
GO
IF OBJECT_ID('[catalog].[Customers]', 'U') IS NOT NULL DROP TABLE [catalog].[Customers];
GO
CREATE TABLE [catalog].[Customers] (
    [CustomersId] int IDENTITY(1,1) NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [IsActive] bit NULL DEFAULT ((0)),
    [CorrelationGuid_2] uniqueidentifier NULL,
    [HashBytes_3] varbinary(max) NOT NULL,
    [PayloadXml_4] xml NULL,
    [StatusCode_5] int NULL,
    [Col_7] bigint NOT NULL,
    [Name_7] nvarchar(100) NULL,
    [StatementsId_FK] int NULL,
    CONSTRAINT [PK_catalog_Customers] PRIMARY KEY CLUSTERED ([CustomersId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for catalog.Customers', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Customers';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute PayloadXml_4 for Customers', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Customers', @level2type=N'COLUMN', @level2name=N'PayloadXml_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to catalog.Statements', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Customers', @level2type=N'COLUMN', @level2name=N'StatementsId_FK';
GO
IF OBJECT_ID('[catalog].[Partners]', 'U') IS NOT NULL DROP TABLE [catalog].[Partners];
GO
CREATE TABLE [catalog].[Partners] (
    [PartnersId] bigint IDENTITY(1,1) NOT NULL,
    [Flag_0] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_1] uniqueidentifier NULL,
    [HashBytes_2] varbinary(max) NULL,
    [PayloadXml_3] xml NOT NULL,
    [StatusCode_4] int NULL,
    [Col_6] bigint NULL,
    [Name_6] nvarchar(100) NOT NULL,
    [Col_8] nvarchar(255) NULL,
    [Col_9] nvarchar(max) NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[PartnersId])) PERSISTED,
    [SettingsId_FK] bigint NULL,
    CONSTRAINT [PK_catalog_Partners] PRIMARY KEY CLUSTERED ([PartnersId] ASC),
    CONSTRAINT [UQ_catalog_Partners_Flag_0] UNIQUE ([Flag_0] ASC),
    CONSTRAINT [CK_catalog_Partners_PositiveStatus] CHECK ([TotalWithTax] IS NULL OR [Flag_0] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Partners', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Partners', @level2type=N'COLUMN', @level2name=N'PartnersId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute PayloadXml_3 for Partners', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Partners', @level2type=N'COLUMN', @level2name=N'PayloadXml_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_9 for Partners', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Partners', @level2type=N'COLUMN', @level2name=N'Col_9';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Partners', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to catalog.Settings', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Partners', @level2type=N'COLUMN', @level2name=N'SettingsId_FK';
GO
IF OBJECT_ID('[catalog].[Agents]', 'U') IS NOT NULL DROP TABLE [catalog].[Agents];
GO
CREATE TABLE [catalog].[Agents] (
    [AgentsId] uniqueidentifier NOT NULL DEFAULT (newsequentialid()),
    [CorrelationGuid_0] uniqueidentifier NOT NULL,
    [HashBytes_1] varbinary(max) NULL,
    [PayloadXml_2] xml NULL,
    [StatusCode_3] int NOT NULL,
    [Col_5] bigint NULL,
    [Name_5] nvarchar(100) NULL,
    [Col_7] nvarchar(255) NOT NULL,
    [Col_8] nvarchar(max) NULL,
    [Col_9] varchar(50) NULL,
    [Col_10] varchar(max) NOT NULL,
    CONSTRAINT [PK_catalog_Agents] PRIMARY KEY CLUSTERED ([AgentsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute PayloadXml_2 for Agents', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Agents', @level2type=N'COLUMN', @level2name=N'PayloadXml_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_8 for Agents', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Agents', @level2type=N'COLUMN', @level2name=N'Col_8';
GO
IF OBJECT_ID('[catalog].[Notifications]', 'U') IS NOT NULL DROP TABLE [catalog].[Notifications];
GO
CREATE TABLE [catalog].[Notifications] (
    [NotificationsId] int IDENTITY(1,1) NOT NULL,
    [HashBytes_0] varbinary(max) NOT NULL,
    [PayloadXml_1] xml NULL,
    [StatusCode_2] int NULL,
    [Col_4] bigint NOT NULL,
    [Name_4] nvarchar(100) NULL,
    [Col_6] nvarchar(255) NULL,
    [Col_7] nvarchar(max) NOT NULL,
    [Col_8] varchar(50) NULL,
    [Col_9] varchar(max) NULL,
    [Amount_9] decimal(18,2) NOT NULL,
    [Amount_10] decimal(10,4) NULL,
    [ItemsId_FK] int NULL,
    CONSTRAINT [PK_catalog_Notifications] PRIMARY KEY CLUSTERED ([NotificationsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Notifications', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Notifications', @level2type=N'COLUMN', @level2name=N'NotificationsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute PayloadXml_1 for Notifications', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Notifications', @level2type=N'COLUMN', @level2name=N'PayloadXml_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_7 for Notifications', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Notifications', @level2type=N'COLUMN', @level2name=N'Col_7';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to catalog.Items', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Notifications', @level2type=N'COLUMN', @level2name=N'ItemsId_FK';
GO
IF OBJECT_ID('[catalog].[Messages]', 'U') IS NOT NULL DROP TABLE [catalog].[Messages];
GO
CREATE TABLE [catalog].[Messages] (
    [MessagesId] int IDENTITY(1,1) NOT NULL,
    [PayloadXml_0] xml NOT NULL,
    [StatusCode_1] int NULL,
    [Col_3] bigint NULL,
    [Name_3] nvarchar(100) NOT NULL,
    [Col_5] nvarchar(255) NULL,
    [Col_6] nvarchar(max) NULL,
    [Col_7] varchar(50) NOT NULL,
    [Col_8] varchar(max) NULL,
    [Amount_8] decimal(18,2) NULL,
    [Amount_9] decimal(10,4) NOT NULL,
    [EventTimestamp_10] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_11] bit NULL DEFAULT ((0)),
    [ProposalsId_FK] bigint NULL,
    CONSTRAINT [PK_catalog_Messages] PRIMARY KEY CLUSTERED ([MessagesId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for catalog.Messages', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Messages';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute PayloadXml_0 for Messages', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Messages', @level2type=N'COLUMN', @level2name=N'PayloadXml_0';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_6 for Messages', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Messages', @level2type=N'COLUMN', @level2name=N'Col_6';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute EventTimestamp_10 for Messages', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Messages', @level2type=N'COLUMN', @level2name=N'EventTimestamp_10';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to catalog.Proposals', @level0type=N'SCHEMA', @level0name=N'catalog', @level1type=N'TABLE', @level1name=N'Messages', @level2type=N'COLUMN', @level2name=N'ProposalsId_FK';
GO
IF OBJECT_ID('[billing].[Orders]', 'U') IS NOT NULL DROP TABLE [billing].[Orders];
GO
CREATE TABLE [billing].[Orders] (
    [OrdersId] bigint IDENTITY(1,1) NOT NULL,
    [StatusCode_0] int NOT NULL,
    [Col_2] bigint NULL,
    [Name_2] nvarchar(100) NULL,
    [Col_4] nvarchar(255) NOT NULL,
    [Col_5] nvarchar(max) NULL,
    CONSTRAINT [PK_billing_Orders] PRIMARY KEY CLUSTERED ([OrdersId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for billing.Orders', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Orders';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Orders', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Orders', @level2type=N'COLUMN', @level2name=N'OrdersId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_5 for Orders', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Orders', @level2type=N'COLUMN', @level2name=N'Col_5';
GO
IF OBJECT_ID('[billing].[Items]', 'U') IS NOT NULL DROP TABLE [billing].[Items];
GO
CREATE TABLE [billing].[Items] (
    [ItemsId] int IDENTITY(1,1) NOT NULL,
    [Col_1] bigint NOT NULL,
    [Name_1] nvarchar(100) NULL,
    [Col_3] nvarchar(255) NULL,
    [Col_4] nvarchar(max) NOT NULL,
    [Col_5] varchar(50) NULL,
    [Col_6] varchar(max) NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[ItemsId])),
    [OrdersId_FK] bigint NULL,
    CONSTRAINT [PK_billing_Items] PRIMARY KEY CLUSTERED ([ItemsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_4 for Items', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Items', @level2type=N'COLUMN', @level2name=N'Col_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Items', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to billing.Orders', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Items', @level2type=N'COLUMN', @level2name=N'OrdersId_FK';
GO
IF OBJECT_ID('[billing].[Transactions]', 'U') IS NOT NULL DROP TABLE [billing].[Transactions];
GO
CREATE TABLE [billing].[Transactions] (
    [TransactionsId] int IDENTITY(1,1) NOT NULL,
    [Name_0] nvarchar(100) NOT NULL,
    [Col_2] nvarchar(255) NULL,
    [Col_3] nvarchar(max) NULL,
    [Col_4] varchar(50) NOT NULL,
    [Col_5] varchar(max) NULL,
    [Amount_5] decimal(18,2) NULL,
    [Amount_6] decimal(10,4) NOT NULL,
    [OrdersId_FK] bigint NULL,
    CONSTRAINT [PK_billing_Transactions] PRIMARY KEY CLUSTERED ([TransactionsId] ASC),
    CONSTRAINT [CK_billing_Transactions_PositiveStatus] CHECK ([Amount_6] IS NULL OR [Name_0] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Transactions', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Transactions', @level2type=N'COLUMN', @level2name=N'TransactionsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_3 for Transactions', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Transactions', @level2type=N'COLUMN', @level2name=N'Col_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to billing.Orders', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Transactions', @level2type=N'COLUMN', @level2name=N'OrdersId_FK';
GO
IF OBJECT_ID('[billing].[Batches]', 'U') IS NOT NULL DROP TABLE [billing].[Batches];
GO
CREATE TABLE [billing].[Batches] (
    [BatchesId] int IDENTITY(1,1) NOT NULL,
    [Col_1] nvarchar(255) NOT NULL,
    [Col_2] nvarchar(max) NULL,
    [Col_3] varchar(50) NULL,
    [Col_4] varchar(max) NOT NULL,
    [Amount_4] decimal(18,2) NULL,
    [Amount_5] decimal(10,4) NULL,
    [EventTimestamp_6] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [Flag_7] bit NULL DEFAULT ((0)),
    CONSTRAINT [PK_billing_Batches] PRIMARY KEY CLUSTERED ([BatchesId] ASC),
    CONSTRAINT [UQ_billing_Batches_Col_1] UNIQUE ([Col_1] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_2 for Batches', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Batches', @level2type=N'COLUMN', @level2name=N'Col_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute EventTimestamp_6 for Batches', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Batches', @level2type=N'COLUMN', @level2name=N'EventTimestamp_6';
GO
IF OBJECT_ID('[billing].[Categories]', 'U') IS NOT NULL DROP TABLE [billing].[Categories];
GO
CREATE TABLE [billing].[Categories] (
    [CategoriesId] bigint IDENTITY(1,1) NOT NULL,
    [Col_1] nvarchar(max) NOT NULL,
    [Col_2] varchar(50) NULL,
    [Col_3] varchar(max) NULL,
    [Amount_3] decimal(18,2) NOT NULL,
    [Amount_4] decimal(10,4) NULL,
    [EventTimestamp_5] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_6] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_7] uniqueidentifier NULL,
    [HashBytes_8] varbinary(max) NULL,
    [OrdersId_FK] bigint NULL,
    [ParentCategoriesId] bigint NULL,
    CONSTRAINT [PK_billing_Categories] PRIMARY KEY CLUSTERED ([CategoriesId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for billing.Categories', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Categories';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Categories', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Categories', @level2type=N'COLUMN', @level2name=N'CategoriesId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_1 for Categories', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Categories', @level2type=N'COLUMN', @level2name=N'Col_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute EventTimestamp_5 for Categories', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Categories', @level2type=N'COLUMN', @level2name=N'EventTimestamp_5';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to billing.Orders', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Categories', @level2type=N'COLUMN', @level2name=N'OrdersId_FK';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Hierarchical self-reference in Categories', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Categories', @level2type=N'COLUMN', @level2name=N'ParentCategoriesId';
GO
IF OBJECT_ID('[billing].[Entries]', 'U') IS NOT NULL DROP TABLE [billing].[Entries];
GO
CREATE TABLE [billing].[Entries] (
    [EntriesId] int IDENTITY(1,1) NOT NULL,
    [Col_1] varchar(50) NOT NULL,
    [Col_2] varchar(max) NULL,
    [Amount_2] decimal(18,2) NULL,
    [Amount_3] decimal(10,4) NOT NULL,
    [EventTimestamp_4] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_5] bit NULL DEFAULT ((0)),
    [CorrelationGuid_6] uniqueidentifier NOT NULL,
    [HashBytes_7] varbinary(max) NULL,
    [PayloadXml_8] xml NULL,
    [StatusCode_9] int NOT NULL,
    [ItemsId_FK] int NULL,
    CONSTRAINT [PK_billing_Entries] PRIMARY KEY CLUSTERED ([EntriesId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for billing.Entries', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Entries';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute EventTimestamp_4 for Entries', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Entries', @level2type=N'COLUMN', @level2name=N'EventTimestamp_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute StatusCode_9 for Entries', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Entries', @level2type=N'COLUMN', @level2name=N'StatusCode_9';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to billing.Items', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Entries', @level2type=N'COLUMN', @level2name=N'ItemsId_FK';
GO
IF OBJECT_ID('[billing].[Records]', 'U') IS NOT NULL DROP TABLE [billing].[Records];
GO
CREATE TABLE [billing].[Records] (
    [RecordsId] int IDENTITY(1,1) NOT NULL,
    [Col_1] varchar(max) NOT NULL,
    [Amount_1] decimal(18,2) NULL,
    [Amount_2] decimal(10,4) NULL,
    [EventTimestamp_3] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [Flag_4] bit NULL DEFAULT ((0)),
    [CorrelationGuid_5] uniqueidentifier NULL,
    [HashBytes_6] varbinary(max) NOT NULL,
    [PayloadXml_7] xml NULL,
    [StatusCode_8] int NULL,
    [Col_10] bigint NOT NULL,
    [Name_10] nvarchar(100) NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[RecordsId])) PERSISTED,
    CONSTRAINT [PK_billing_Records] PRIMARY KEY CLUSTERED ([RecordsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Records', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Records', @level2type=N'COLUMN', @level2name=N'RecordsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute EventTimestamp_3 for Records', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Records', @level2type=N'COLUMN', @level2name=N'EventTimestamp_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute StatusCode_8 for Records', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Records', @level2type=N'COLUMN', @level2name=N'StatusCode_8';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Records', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
IF OBJECT_ID('[billing].[Events]', 'U') IS NOT NULL DROP TABLE [billing].[Events];
GO
CREATE TABLE [billing].[Events] (
    [EventsId] uniqueidentifier NOT NULL DEFAULT (newsequentialid()),
    [Amount_0] decimal(18,2) NOT NULL,
    [Amount_1] decimal(10,4) NULL,
    [EventTimestamp_2] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_3] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_4] uniqueidentifier NULL,
    [HashBytes_5] varbinary(max) NULL,
    [PayloadXml_6] xml NOT NULL,
    [StatusCode_7] int NULL,
    [Col_9] bigint NULL,
    [Name_9] nvarchar(100) NOT NULL,
    [Col_11] nvarchar(255) NULL,
    [Col_12] nvarchar(max) NULL,
    [OrdersId_FK] bigint NULL,
    CONSTRAINT [PK_billing_Events] PRIMARY KEY CLUSTERED ([EventsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute EventTimestamp_2 for Events', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Events', @level2type=N'COLUMN', @level2name=N'EventTimestamp_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute StatusCode_7 for Events', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Events', @level2type=N'COLUMN', @level2name=N'StatusCode_7';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to billing.Orders', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Events', @level2type=N'COLUMN', @level2name=N'OrdersId_FK';
GO
IF OBJECT_ID('[billing].[Profiles]', 'U') IS NOT NULL DROP TABLE [billing].[Profiles];
GO
CREATE TABLE [billing].[Profiles] (
    [ProfilesId] bigint IDENTITY(1,1) NOT NULL,
    [Amount_0] decimal(10,4) NOT NULL,
    [EventTimestamp_1] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_2] bit NULL DEFAULT ((0)),
    [CorrelationGuid_3] uniqueidentifier NOT NULL,
    [HashBytes_4] varbinary(max) NULL,
    [OrdersId_FK] bigint NULL,
    CONSTRAINT [PK_billing_Profiles] PRIMARY KEY CLUSTERED ([ProfilesId] ASC),
    CONSTRAINT [CK_billing_Profiles_PositiveStatus] CHECK ([HashBytes_4] IS NULL OR [Amount_0] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Profiles', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Profiles', @level2type=N'COLUMN', @level2name=N'ProfilesId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute EventTimestamp_1 for Profiles', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Profiles', @level2type=N'COLUMN', @level2name=N'EventTimestamp_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to billing.Orders', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Profiles', @level2type=N'COLUMN', @level2name=N'OrdersId_FK';
GO
IF OBJECT_ID('[billing].[Documents]', 'U') IS NOT NULL DROP TABLE [billing].[Documents];
GO
CREATE TABLE [billing].[Documents] (
    [DocumentsId] int IDENTITY(1,1) NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [IsActive] bit NULL DEFAULT ((0)),
    [CorrelationGuid_2] uniqueidentifier NULL,
    [HashBytes_3] varbinary(max) NOT NULL,
    [PayloadXml_4] xml NULL,
    [StatusCode_5] int NULL,
    [Cross_sales_PromotionsId] int NULL,
    CONSTRAINT [PK_billing_Documents] PRIMARY KEY CLUSTERED ([DocumentsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for billing.Documents', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Documents';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute CreatedAtUtc for Documents', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Documents', @level2type=N'COLUMN', @level2name=N'CreatedAtUtc';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute StatusCode_5 for Documents', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Documents', @level2type=N'COLUMN', @level2name=N'StatusCode_5';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Cross-domain link to sales.Promotions', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Documents', @level2type=N'COLUMN', @level2name=N'Cross_sales_PromotionsId';
GO
IF OBJECT_ID('[billing].[Contracts]', 'U') IS NOT NULL DROP TABLE [billing].[Contracts];
GO
CREATE TABLE [billing].[Contracts] (
    [ContractsId] int IDENTITY(1,1) NOT NULL,
    [Flag_0] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_1] uniqueidentifier NULL,
    [HashBytes_2] varbinary(max) NULL,
    [PayloadXml_3] xml NOT NULL,
    [StatusCode_4] int NULL,
    [Col_6] bigint NULL,
    [Name_6] nvarchar(100) NOT NULL,
    [RecordsId_FK] int NULL,
    CONSTRAINT [PK_billing_Contracts] PRIMARY KEY CLUSTERED ([ContractsId] ASC),
    CONSTRAINT [UQ_billing_Contracts_Flag_0] UNIQUE ([Flag_0] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for billing.Contracts', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Contracts';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Contracts', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Contracts', @level2type=N'COLUMN', @level2name=N'ContractsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute StatusCode_4 for Contracts', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Contracts', @level2type=N'COLUMN', @level2name=N'StatusCode_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to billing.Records', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Contracts', @level2type=N'COLUMN', @level2name=N'RecordsId_FK';
GO
IF OBJECT_ID('[billing].[Shipments]', 'U') IS NOT NULL DROP TABLE [billing].[Shipments];
GO
CREATE TABLE [billing].[Shipments] (
    [ShipmentsId] int IDENTITY(1,1) NOT NULL,
    [CorrelationGuid_0] uniqueidentifier NOT NULL,
    [HashBytes_1] varbinary(max) NULL,
    [PayloadXml_2] xml NULL,
    [StatusCode_3] int NOT NULL,
    [Col_5] bigint NULL,
    [Name_5] nvarchar(100) NULL,
    [Col_7] nvarchar(255) NOT NULL,
    [Col_8] nvarchar(max) NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[ShipmentsId])),
    [RecordsId_FK] int NULL,
    CONSTRAINT [PK_billing_Shipments] PRIMARY KEY CLUSTERED ([ShipmentsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute StatusCode_3 for Shipments', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Shipments', @level2type=N'COLUMN', @level2name=N'StatusCode_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Shipments', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to billing.Records', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Shipments', @level2type=N'COLUMN', @level2name=N'RecordsId_FK';
GO
IF OBJECT_ID('[billing].[Parcels]', 'U') IS NOT NULL DROP TABLE [billing].[Parcels];
GO
CREATE TABLE [billing].[Parcels] (
    [ParcelsId] bigint IDENTITY(1,1) NOT NULL,
    [HashBytes_0] varbinary(max) NOT NULL,
    [PayloadXml_1] xml NULL,
    [StatusCode_2] int NULL,
    [Col_4] bigint NOT NULL,
    [Name_4] nvarchar(100) NULL,
    [Col_6] nvarchar(255) NULL,
    [Col_7] nvarchar(max) NOT NULL,
    [Col_8] varchar(50) NULL,
    [Col_9] varchar(max) NULL,
    CONSTRAINT [PK_billing_Parcels] PRIMARY KEY CLUSTERED ([ParcelsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Parcels', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Parcels', @level2type=N'COLUMN', @level2name=N'ParcelsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute StatusCode_2 for Parcels', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Parcels', @level2type=N'COLUMN', @level2name=N'StatusCode_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_8 for Parcels', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Parcels', @level2type=N'COLUMN', @level2name=N'Col_8';
GO
IF OBJECT_ID('[billing].[Adjustments]', 'U') IS NOT NULL DROP TABLE [billing].[Adjustments];
GO
CREATE TABLE [billing].[Adjustments] (
    [AdjustmentsId] int IDENTITY(1,1) NOT NULL,
    [PayloadXml_0] xml NOT NULL,
    [StatusCode_1] int NULL,
    [Col_3] bigint NULL,
    [Name_3] nvarchar(100) NOT NULL,
    [Col_5] nvarchar(255) NULL,
    [Col_6] nvarchar(max) NULL,
    [Col_7] varchar(50) NOT NULL,
    [Col_8] varchar(max) NULL,
    [Amount_8] decimal(18,2) NULL,
    [Amount_9] decimal(10,4) NOT NULL,
    [ShipmentsId_FK] int NULL,
    CONSTRAINT [PK_billing_Adjustments] PRIMARY KEY CLUSTERED ([AdjustmentsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute StatusCode_1 for Adjustments', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Adjustments', @level2type=N'COLUMN', @level2name=N'StatusCode_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_7 for Adjustments', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Adjustments', @level2type=N'COLUMN', @level2name=N'Col_7';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to billing.Shipments', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Adjustments', @level2type=N'COLUMN', @level2name=N'ShipmentsId_FK';
GO
IF OBJECT_ID('[billing].[tbl_CustomerIntegrationKeys]', 'U') IS NOT NULL DROP TABLE [billing].[tbl_CustomerIntegrationKeys];
GO
CREATE TABLE [billing].[tbl_CustomerIntegrationKeys] (
    [tbl_CustomerIntegrationKeysTenantId] int NOT NULL,
    [tbl_CustomerIntegrationKeysId] bigint NOT NULL,
    [StatusCode_0] int NOT NULL,
    [Col_2] bigint NULL,
    [ApiKeyDefault] nvarchar(100) NOT NULL DEFAULT ('FAKE_tok_live_998877665544332211'),
    [Col_4] nvarchar(255) NOT NULL,
    [Col_5] nvarchar(max) NULL,
    [Col_6] varchar(50) NULL,
    [Col_7] varchar(max) NOT NULL,
    [Amount_7] decimal(18,2) NULL,
    [Amount_8] decimal(10,4) NULL,
    [EventTimestamp_9] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [Flag_10] bit NULL DEFAULT ((0)),
    [OrdersId_FK] bigint NULL,
    CONSTRAINT [PK_billing_tbl_CustomerIntegrationKeys] PRIMARY KEY CLUSTERED ([tbl_CustomerIntegrationKeysTenantId] ASC, [tbl_CustomerIntegrationKeysId] ASC),
    CONSTRAINT [CK_billing_tbl_CustomerIntegrationKeys_PositiveStatus] CHECK ([Flag_10] IS NULL OR [tbl_CustomerIntegrationKeysId] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for billing.tbl_CustomerIntegrationKeys', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'tbl_CustomerIntegrationKeys';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Tenant partition identifier for tbl_CustomerIntegrationKeys', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'tbl_CustomerIntegrationKeys', @level2type=N'COLUMN', @level2name=N'tbl_CustomerIntegrationKeysTenantId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary identity key for tbl_CustomerIntegrationKeys', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'tbl_CustomerIntegrationKeys', @level2type=N'COLUMN', @level2name=N'tbl_CustomerIntegrationKeysId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute StatusCode_0 for tbl_CustomerIntegrationKeys', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'tbl_CustomerIntegrationKeys', @level2type=N'COLUMN', @level2name=N'StatusCode_0';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_6 for tbl_CustomerIntegrationKeys', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'tbl_CustomerIntegrationKeys', @level2type=N'COLUMN', @level2name=N'Col_6';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Flag_10 for tbl_CustomerIntegrationKeys', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'tbl_CustomerIntegrationKeys', @level2type=N'COLUMN', @level2name=N'Flag_10';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to billing.Orders', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'tbl_CustomerIntegrationKeys', @level2type=N'COLUMN', @level2name=N'OrdersId_FK';
GO
IF OBJECT_ID('[billing].[Schedules]', 'U') IS NOT NULL DROP TABLE [billing].[Schedules];
GO
CREATE TABLE [billing].[Schedules] (
    [SchedulesId] int IDENTITY(1,1) NOT NULL,
    [Col_1] bigint NOT NULL,
    [Name_1] nvarchar(100) NULL,
    [Col_3] nvarchar(255) NULL,
    [Col_4] nvarchar(max) NOT NULL,
    [Col_5] varchar(50) NULL,
    [Col_6] varchar(max) NULL,
    [Amount_6] decimal(18,2) NOT NULL,
    [Amount_7] decimal(10,4) NULL,
    [EventTimestamp_8] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_9] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_10] uniqueidentifier NULL,
    [HashBytes_11] varbinary(max) NULL,
    CONSTRAINT [PK_billing_Schedules] PRIMARY KEY CLUSTERED ([SchedulesId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for billing.Schedules', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Schedules';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_5 for Schedules', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Schedules', @level2type=N'COLUMN', @level2name=N'Col_5';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Flag_9 for Schedules', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Schedules', @level2type=N'COLUMN', @level2name=N'Flag_9';
GO
IF OBJECT_ID('[billing].[Metrics]', 'U') IS NOT NULL DROP TABLE [billing].[Metrics];
GO
CREATE TABLE [billing].[Metrics] (
    [MetricsId] bigint IDENTITY(1,1) NOT NULL,
    [Name_0] nvarchar(100) NOT NULL,
    [Col_2] nvarchar(255) NULL,
    [Col_3] nvarchar(max) NULL,
    [Col_4] varchar(50) NOT NULL,
    [Col_5] varchar(max) NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[MetricsId])) PERSISTED,
    [EventsId_FK] uniqueidentifier NULL,
    CONSTRAINT [PK_billing_Metrics] PRIMARY KEY CLUSTERED ([MetricsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Metrics', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Metrics', @level2type=N'COLUMN', @level2name=N'MetricsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_4 for Metrics', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Metrics', @level2type=N'COLUMN', @level2name=N'Col_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Metrics', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to billing.Events', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Metrics', @level2type=N'COLUMN', @level2name=N'EventsId_FK';
GO
IF OBJECT_ID('[billing].[Parameters]', 'U') IS NOT NULL DROP TABLE [billing].[Parameters];
GO
CREATE TABLE [billing].[Parameters] (
    [ParametersId] uniqueidentifier NOT NULL DEFAULT (newsequentialid()),
    [Col_1] nvarchar(255) NOT NULL,
    [Col_2] nvarchar(max) NULL,
    [Col_3] varchar(50) NULL,
    [Col_4] varchar(max) NOT NULL,
    [Amount_4] decimal(18,2) NULL,
    [Amount_5] decimal(10,4) NULL,
    [ItemsId_FK] int NULL,
    CONSTRAINT [PK_billing_Parameters] PRIMARY KEY CLUSTERED ([ParametersId] ASC),
    CONSTRAINT [UQ_billing_Parameters_Col_1] UNIQUE ([Col_1] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_3 for Parameters', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Parameters', @level2type=N'COLUMN', @level2name=N'Col_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to billing.Items', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Parameters', @level2type=N'COLUMN', @level2name=N'ItemsId_FK';
GO
IF OBJECT_ID('[billing].[Settings]', 'U') IS NOT NULL DROP TABLE [billing].[Settings];
GO
CREATE TABLE [billing].[Settings] (
    [SettingsId] int IDENTITY(1,1) NOT NULL,
    [Col_1] nvarchar(max) NOT NULL,
    [Col_2] varchar(50) NULL,
    [Col_3] varchar(max) NULL,
    [Amount_3] decimal(18,2) NOT NULL,
    [Amount_4] decimal(10,4) NULL,
    [EventTimestamp_5] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_6] bit NOT NULL DEFAULT ((0)),
    CONSTRAINT [PK_billing_Settings] PRIMARY KEY CLUSTERED ([SettingsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Settings', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Settings', @level2type=N'COLUMN', @level2name=N'SettingsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_2 for Settings', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Settings', @level2type=N'COLUMN', @level2name=N'Col_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Flag_6 for Settings', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Settings', @level2type=N'COLUMN', @level2name=N'Flag_6';
GO
IF OBJECT_ID('[billing].[Snapshots]', 'U') IS NOT NULL DROP TABLE [billing].[Snapshots];
GO
CREATE TABLE [billing].[Snapshots] (
    [SnapshotsId] int IDENTITY(1,1) NOT NULL,
    [Col_1] varchar(50) NOT NULL,
    [Col_2] varchar(max) NULL,
    [Amount_2] decimal(18,2) NULL,
    [Amount_3] decimal(10,4) NOT NULL,
    [EventTimestamp_4] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_5] bit NULL DEFAULT ((0)),
    [CorrelationGuid_6] uniqueidentifier NOT NULL,
    [HashBytes_7] varbinary(max) NULL,
    [AdjustmentsId_FK] int NULL,
    CONSTRAINT [PK_billing_Snapshots] PRIMARY KEY CLUSTERED ([SnapshotsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for billing.Snapshots', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Snapshots';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_1 for Snapshots', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Snapshots', @level2type=N'COLUMN', @level2name=N'Col_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Flag_5 for Snapshots', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Snapshots', @level2type=N'COLUMN', @level2name=N'Flag_5';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to billing.Adjustments', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Snapshots', @level2type=N'COLUMN', @level2name=N'AdjustmentsId_FK';
GO
IF OBJECT_ID('[billing].[Audits]', 'U') IS NOT NULL DROP TABLE [billing].[Audits];
GO
CREATE TABLE [billing].[Audits] (
    [AuditsId] bigint IDENTITY(1,1) NOT NULL,
    [Col_1] varchar(max) NOT NULL,
    [Amount_1] decimal(18,2) NULL,
    [Amount_2] decimal(10,4) NULL,
    [EventTimestamp_3] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [Flag_4] bit NULL DEFAULT ((0)),
    [CorrelationGuid_5] uniqueidentifier NULL,
    [HashBytes_6] varbinary(max) NOT NULL,
    [PayloadXml_7] xml NULL,
    [StatusCode_8] int NULL,
    [SchedulesId_FK] int NULL,
    CONSTRAINT [PK_billing_Audits] PRIMARY KEY CLUSTERED ([AuditsId] ASC),
    CONSTRAINT [CK_billing_Audits_PositiveStatus] CHECK ([StatusCode_8] IS NULL OR [Col_1] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for billing.Audits', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Audits';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Audits', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Audits', @level2type=N'COLUMN', @level2name=N'AuditsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Flag_4 for Audits', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Audits', @level2type=N'COLUMN', @level2name=N'Flag_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to billing.Schedules', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Audits', @level2type=N'COLUMN', @level2name=N'SchedulesId_FK';
GO
IF OBJECT_ID('[billing].[Ledgers]', 'U') IS NOT NULL DROP TABLE [billing].[Ledgers];
GO
CREATE TABLE [billing].[Ledgers] (
    [LedgersId] int IDENTITY(1,1) NOT NULL,
    [Amount_0] decimal(18,2) NOT NULL,
    [Amount_1] decimal(10,4) NULL,
    [EventTimestamp_2] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_3] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_4] uniqueidentifier NULL,
    [HashBytes_5] varbinary(max) NULL,
    [PayloadXml_6] xml NOT NULL,
    [StatusCode_7] int NULL,
    [Col_9] bigint NULL,
    [Name_9] nvarchar(100) NOT NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[LedgersId])),
    CONSTRAINT [PK_billing_Ledgers] PRIMARY KEY CLUSTERED ([LedgersId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Flag_3 for Ledgers', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Ledgers', @level2type=N'COLUMN', @level2name=N'Flag_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_9 for Ledgers', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Ledgers', @level2type=N'COLUMN', @level2name=N'Col_9';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Ledgers', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
IF OBJECT_ID('[billing].[Accounts]', 'U') IS NOT NULL DROP TABLE [billing].[Accounts];
GO
CREATE TABLE [billing].[Accounts] (
    [AccountsId] int IDENTITY(1,1) NOT NULL,
    [Amount_0] decimal(10,4) NOT NULL,
    [EventTimestamp_1] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_2] bit NULL DEFAULT ((0)),
    [CorrelationGuid_3] uniqueidentifier NOT NULL,
    [HashBytes_4] varbinary(max) NULL,
    [PayloadXml_5] xml NULL,
    [StatusCode_6] int NOT NULL,
    [Col_8] bigint NULL,
    [Name_8] nvarchar(100) NULL,
    [Col_10] nvarchar(255) NOT NULL,
    [Col_11] nvarchar(max) NULL,
    [ItemsId_FK] int NULL,
    CONSTRAINT [PK_billing_Accounts] PRIMARY KEY CLUSTERED ([AccountsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Accounts', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Accounts', @level2type=N'COLUMN', @level2name=N'AccountsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Flag_2 for Accounts', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Accounts', @level2type=N'COLUMN', @level2name=N'Flag_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_8 for Accounts', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Accounts', @level2type=N'COLUMN', @level2name=N'Col_8';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to billing.Items', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Accounts', @level2type=N'COLUMN', @level2name=N'ItemsId_FK';
GO
IF OBJECT_ID('[billing].[Vouchers]', 'U') IS NOT NULL DROP TABLE [billing].[Vouchers];
GO
CREATE TABLE [billing].[Vouchers] (
    [VouchersId] int IDENTITY(1,1) NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [IsActive] bit NULL DEFAULT ((0)),
    [CorrelationGuid_2] uniqueidentifier NULL,
    [HashBytes_3] varbinary(max) NOT NULL,
    [PayloadXml_4] xml NULL,
    [StatusCode_5] int NULL,
    [Col_7] bigint NOT NULL,
    [Name_7] nvarchar(100) NULL,
    [Col_9] nvarchar(255) NULL,
    [Col_10] nvarchar(max) NOT NULL,
    [Col_11] varchar(50) NULL,
    [Col_12] varchar(max) NULL,
    [EventsId_FK] uniqueidentifier NULL,
    CONSTRAINT [PK_billing_Vouchers] PRIMARY KEY CLUSTERED ([VouchersId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute IsActive for Vouchers', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Vouchers', @level2type=N'COLUMN', @level2name=N'IsActive';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_7 for Vouchers', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Vouchers', @level2type=N'COLUMN', @level2name=N'Col_7';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_12 for Vouchers', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Vouchers', @level2type=N'COLUMN', @level2name=N'Col_12';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to billing.Events', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Vouchers', @level2type=N'COLUMN', @level2name=N'EventsId_FK';
GO
IF OBJECT_ID('[billing].[Settlements]', 'U') IS NOT NULL DROP TABLE [billing].[Settlements];
GO
CREATE TABLE [billing].[Settlements] (
    [SettlementsId] bigint IDENTITY(1,1) NOT NULL,
    [Flag_0] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_1] uniqueidentifier NULL,
    [HashBytes_2] varbinary(max) NULL,
    [PayloadXml_3] xml NOT NULL,
    [StatusCode_4] int NULL,
    CONSTRAINT [PK_billing_Settlements] PRIMARY KEY CLUSTERED ([SettlementsId] ASC),
    CONSTRAINT [UQ_billing_Settlements_Flag_0] UNIQUE ([Flag_0] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for billing.Settlements', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Settlements';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Settlements', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Settlements', @level2type=N'COLUMN', @level2name=N'SettlementsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Flag_0 for Settlements', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Settlements', @level2type=N'COLUMN', @level2name=N'Flag_0';
GO
IF OBJECT_ID('[billing].[Disputes]', 'U') IS NOT NULL DROP TABLE [billing].[Disputes];
GO
CREATE TABLE [billing].[Disputes] (
    [DisputesId] int IDENTITY(1,1) NOT NULL,
    [CorrelationGuid_0] uniqueidentifier NOT NULL,
    [HashBytes_1] varbinary(max) NULL,
    [PayloadXml_2] xml NULL,
    [StatusCode_3] int NOT NULL,
    [Col_5] bigint NULL,
    [Name_5] nvarchar(100) NULL,
    [ItemsId_FK] int NULL,
    CONSTRAINT [PK_billing_Disputes] PRIMARY KEY CLUSTERED ([DisputesId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for billing.Disputes', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Disputes';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_5 for Disputes', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Disputes', @level2type=N'COLUMN', @level2name=N'Col_5';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to billing.Items', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Disputes', @level2type=N'COLUMN', @level2name=N'ItemsId_FK';
GO
IF OBJECT_ID('[billing].[Invoices]', 'U') IS NOT NULL DROP TABLE [billing].[Invoices];
GO
CREATE TABLE [billing].[Invoices] (
    [InvoicesId] int IDENTITY(1,1) NOT NULL,
    [HashBytes_0] varbinary(max) NOT NULL,
    [PayloadXml_1] xml NULL,
    [StatusCode_2] int NULL,
    [Col_4] bigint NOT NULL,
    [Name_4] nvarchar(100) NULL,
    [Col_6] nvarchar(255) NULL,
    [Col_7] nvarchar(max) NOT NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[InvoicesId])) PERSISTED,
    [ParcelsId_FK] bigint NULL,
    CONSTRAINT [PK_billing_Invoices] PRIMARY KEY CLUSTERED ([InvoicesId] ASC),
    CONSTRAINT [CK_billing_Invoices_PositiveStatus] CHECK ([TotalWithTax] IS NULL OR [HashBytes_0] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Invoices', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Invoices', @level2type=N'COLUMN', @level2name=N'InvoicesId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_4 for Invoices', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Invoices', @level2type=N'COLUMN', @level2name=N'Col_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Invoices', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to billing.Parcels', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Invoices', @level2type=N'COLUMN', @level2name=N'ParcelsId_FK';
GO
IF OBJECT_ID('[billing].[Statements]', 'U') IS NOT NULL DROP TABLE [billing].[Statements];
GO
CREATE TABLE [billing].[Statements] (
    [StatementsId] uniqueidentifier NOT NULL DEFAULT (newsequentialid()),
    [PayloadXml_0] xml NOT NULL,
    [StatusCode_1] int NULL,
    [Col_3] bigint NULL,
    [Name_3] nvarchar(100) NOT NULL,
    [Col_5] nvarchar(255) NULL,
    [Col_6] nvarchar(max) NULL,
    [Col_7] varchar(50) NOT NULL,
    [Col_8] varchar(max) NULL,
    CONSTRAINT [PK_billing_Statements] PRIMARY KEY CLUSTERED ([StatementsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_3 for Statements', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Statements', @level2type=N'COLUMN', @level2name=N'Col_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_8 for Statements', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Statements', @level2type=N'COLUMN', @level2name=N'Col_8';
GO
IF OBJECT_ID('[billing].[Receipts]', 'U') IS NOT NULL DROP TABLE [billing].[Receipts];
GO
CREATE TABLE [billing].[Receipts] (
    [ReceiptsId] bigint IDENTITY(1,1) NOT NULL,
    [StatusCode_0] int NOT NULL,
    [Col_2] bigint NULL,
    [Name_2] nvarchar(100) NULL,
    [Col_4] nvarchar(255) NOT NULL,
    [Col_5] nvarchar(max) NULL,
    [Col_6] varchar(50) NULL,
    [Col_7] varchar(max) NOT NULL,
    [Amount_7] decimal(18,2) NULL,
    [Amount_8] decimal(10,4) NULL,
    [AdjustmentsId_FK] int NULL,
    CONSTRAINT [PK_billing_Receipts] PRIMARY KEY CLUSTERED ([ReceiptsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Receipts', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Receipts', @level2type=N'COLUMN', @level2name=N'ReceiptsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_2 for Receipts', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Receipts', @level2type=N'COLUMN', @level2name=N'Col_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_7 for Receipts', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Receipts', @level2type=N'COLUMN', @level2name=N'Col_7';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to billing.Adjustments', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Receipts', @level2type=N'COLUMN', @level2name=N'AdjustmentsId_FK';
GO
IF OBJECT_ID('[billing].[Discounts]', 'U') IS NOT NULL DROP TABLE [billing].[Discounts];
GO
CREATE TABLE [billing].[Discounts] (
    [DiscountsId] int IDENTITY(1,1) NOT NULL,
    [Col_1] bigint NOT NULL,
    [Name_1] nvarchar(100) NULL,
    [Col_3] nvarchar(255) NULL,
    [Col_4] nvarchar(max) NOT NULL,
    [Col_5] varchar(50) NULL,
    [Col_6] varchar(max) NULL,
    [Amount_6] decimal(18,2) NOT NULL,
    [Amount_7] decimal(10,4) NULL,
    [EventTimestamp_8] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_9] bit NOT NULL DEFAULT ((0)),
    [ItemsId_FK] int NULL,
    CONSTRAINT [PK_billing_Discounts] PRIMARY KEY CLUSTERED ([DiscountsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for billing.Discounts', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Discounts';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_1 for Discounts', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Discounts', @level2type=N'COLUMN', @level2name=N'Col_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_6 for Discounts', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Discounts', @level2type=N'COLUMN', @level2name=N'Col_6';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to billing.Items', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Discounts', @level2type=N'COLUMN', @level2name=N'ItemsId_FK';
GO
IF OBJECT_ID('[billing].[Coupons]', 'U') IS NOT NULL DROP TABLE [billing].[Coupons];
GO
CREATE TABLE [billing].[Coupons] (
    [CouponsId] int IDENTITY(1,1) NOT NULL,
    [Name_0] nvarchar(100) NOT NULL,
    [Col_2] nvarchar(255) NULL,
    [Col_3] nvarchar(max) NULL,
    [Col_4] varchar(50) NOT NULL,
    [Col_5] varchar(max) NULL,
    [Amount_5] decimal(18,2) NULL,
    [Amount_6] decimal(10,4) NOT NULL,
    [EventTimestamp_7] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_8] bit NULL DEFAULT ((0)),
    [CorrelationGuid_9] uniqueidentifier NOT NULL,
    [HashBytes_10] varbinary(max) NULL,
    CONSTRAINT [PK_billing_Coupons] PRIMARY KEY CLUSTERED ([CouponsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for billing.Coupons', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Coupons';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Coupons', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Coupons', @level2type=N'COLUMN', @level2name=N'CouponsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_5 for Coupons', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Coupons', @level2type=N'COLUMN', @level2name=N'Col_5';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute CorrelationGuid_9 for Coupons', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Coupons', @level2type=N'COLUMN', @level2name=N'CorrelationGuid_9';
GO
IF OBJECT_ID('[billing].[Promotions]', 'U') IS NOT NULL DROP TABLE [billing].[Promotions];
GO
CREATE TABLE [billing].[Promotions] (
    [PromotionsId] int IDENTITY(1,1) NOT NULL,
    [Col_1] nvarchar(255) NOT NULL,
    [Col_2] nvarchar(max) NULL,
    [Col_3] varchar(50) NULL,
    [Col_4] varchar(max) NOT NULL,
    [Amount_4] decimal(18,2) NULL,
    [Amount_5] decimal(10,4) NULL,
    [EventTimestamp_6] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [Flag_7] bit NULL DEFAULT ((0)),
    [CorrelationGuid_8] uniqueidentifier NULL,
    [HashBytes_9] varbinary(max) NOT NULL,
    [PayloadXml_10] xml NULL,
    [StatusCode_11] int NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[PromotionsId])),
    [EventsId_FK] uniqueidentifier NULL,
    CONSTRAINT [PK_billing_Promotions] PRIMARY KEY CLUSTERED ([PromotionsId] ASC),
    CONSTRAINT [UQ_billing_Promotions_Col_1] UNIQUE ([Col_1] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_4 for Promotions', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Promotions', @level2type=N'COLUMN', @level2name=N'Col_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute CorrelationGuid_8 for Promotions', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Promotions', @level2type=N'COLUMN', @level2name=N'CorrelationGuid_8';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Promotions', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to billing.Events', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Promotions', @level2type=N'COLUMN', @level2name=N'EventsId_FK';
GO
IF OBJECT_ID('[billing].[Quotes]', 'U') IS NOT NULL DROP TABLE [billing].[Quotes];
GO
CREATE TABLE [billing].[Quotes] (
    [QuotesId] bigint IDENTITY(1,1) NOT NULL,
    [Col_1] nvarchar(max) NOT NULL,
    [Col_2] varchar(50) NULL,
    [Col_3] varchar(max) NULL,
    [Amount_3] decimal(18,2) NOT NULL,
    [Amount_4] decimal(10,4) NULL,
    [ReceiptsId_FK] bigint NULL,
    CONSTRAINT [PK_billing_Quotes] PRIMARY KEY CLUSTERED ([QuotesId] ASC),
    CONSTRAINT [CK_billing_Quotes_PositiveStatus] CHECK ([Amount_4] IS NULL OR [Col_1] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Quotes', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Quotes', @level2type=N'COLUMN', @level2name=N'QuotesId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_3 for Quotes', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Quotes', @level2type=N'COLUMN', @level2name=N'Col_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to billing.Receipts', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Quotes', @level2type=N'COLUMN', @level2name=N'ReceiptsId_FK';
GO
IF OBJECT_ID('[billing].[Estimates]', 'U') IS NOT NULL DROP TABLE [billing].[Estimates];
GO
CREATE TABLE [billing].[Estimates] (
    [EstimatesId] int IDENTITY(1,1) NOT NULL,
    [Col_1] varchar(50) NOT NULL,
    [Col_2] varchar(max) NULL,
    [Amount_2] decimal(18,2) NULL,
    [Amount_3] decimal(10,4) NOT NULL,
    [EventTimestamp_4] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_5] bit NULL DEFAULT ((0)),
    CONSTRAINT [PK_billing_Estimates] PRIMARY KEY CLUSTERED ([EstimatesId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_2 for Estimates', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Estimates', @level2type=N'COLUMN', @level2name=N'Col_2';
GO
IF OBJECT_ID('[billing].[Proposals]', 'U') IS NOT NULL DROP TABLE [billing].[Proposals];
GO
CREATE TABLE [billing].[Proposals] (
    [ProposalsId] int IDENTITY(1,1) NOT NULL,
    [Col_1] varchar(max) NOT NULL,
    [Amount_1] decimal(18,2) NULL,
    [Amount_2] decimal(10,4) NULL,
    [EventTimestamp_3] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [Flag_4] bit NULL DEFAULT ((0)),
    [CorrelationGuid_5] uniqueidentifier NULL,
    [HashBytes_6] varbinary(max) NOT NULL,
    [EventsId_FK] uniqueidentifier NULL,
    [ParentProposalsId] int NULL,
    CONSTRAINT [PK_billing_Proposals] PRIMARY KEY CLUSTERED ([ProposalsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for billing.Proposals', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Proposals';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Proposals', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Proposals', @level2type=N'COLUMN', @level2name=N'ProposalsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_1 for Proposals', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Proposals', @level2type=N'COLUMN', @level2name=N'Col_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute CorrelationGuid_5 for Proposals', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Proposals', @level2type=N'COLUMN', @level2name=N'CorrelationGuid_5';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to billing.Events', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Proposals', @level2type=N'COLUMN', @level2name=N'EventsId_FK';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Hierarchical self-reference in Proposals', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Proposals', @level2type=N'COLUMN', @level2name=N'ParentProposalsId';
GO
IF OBJECT_ID('[billing].[Suppliers]', 'U') IS NOT NULL DROP TABLE [billing].[Suppliers];
GO
CREATE TABLE [billing].[Suppliers] (
    [SuppliersId] int IDENTITY(1,1) NOT NULL,
    [Amount_0] decimal(18,2) NOT NULL,
    [Amount_1] decimal(10,4) NULL,
    [EventTimestamp_2] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_3] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_4] uniqueidentifier NULL,
    [HashBytes_5] varbinary(max) NULL,
    [PayloadXml_6] xml NOT NULL,
    [StatusCode_7] int NULL,
    [QuotesId_FK] bigint NULL,
    CONSTRAINT [PK_billing_Suppliers] PRIMARY KEY CLUSTERED ([SuppliersId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for billing.Suppliers', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Suppliers';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute CorrelationGuid_4 for Suppliers', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Suppliers', @level2type=N'COLUMN', @level2name=N'CorrelationGuid_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to billing.Quotes', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Suppliers', @level2type=N'COLUMN', @level2name=N'QuotesId_FK';
GO
IF OBJECT_ID('[billing].[Vendors]', 'U') IS NOT NULL DROP TABLE [billing].[Vendors];
GO
CREATE TABLE [billing].[Vendors] (
    [VendorsId] bigint IDENTITY(1,1) NOT NULL,
    [Amount_0] decimal(10,4) NOT NULL,
    [EventTimestamp_1] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_2] bit NULL DEFAULT ((0)),
    [CorrelationGuid_3] uniqueidentifier NOT NULL,
    [HashBytes_4] varbinary(max) NULL,
    [PayloadXml_5] xml NULL,
    [StatusCode_6] int NOT NULL,
    [Col_8] bigint NULL,
    [Name_8] nvarchar(100) NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[VendorsId])) PERSISTED,
    CONSTRAINT [PK_billing_Vendors] PRIMARY KEY CLUSTERED ([VendorsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Vendors', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Vendors', @level2type=N'COLUMN', @level2name=N'VendorsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute CorrelationGuid_3 for Vendors', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Vendors', @level2type=N'COLUMN', @level2name=N'CorrelationGuid_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Name_8 for Vendors', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Vendors', @level2type=N'COLUMN', @level2name=N'Name_8';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Vendors', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
IF OBJECT_ID('[billing].[Customers]', 'U') IS NOT NULL DROP TABLE [billing].[Customers];
GO
CREATE TABLE [billing].[Customers] (
    [CustomersId] uniqueidentifier NOT NULL DEFAULT (newsequentialid()),
    [CreatedAtUtc] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [IsActive] bit NULL DEFAULT ((0)),
    [CorrelationGuid_2] uniqueidentifier NULL,
    [HashBytes_3] varbinary(max) NOT NULL,
    [PayloadXml_4] xml NULL,
    [StatusCode_5] int NULL,
    [Col_7] bigint NOT NULL,
    [Name_7] nvarchar(100) NULL,
    [Col_9] nvarchar(255) NULL,
    [Col_10] nvarchar(max) NOT NULL,
    [AdjustmentsId_FK] int NULL,
    CONSTRAINT [PK_billing_Customers] PRIMARY KEY CLUSTERED ([CustomersId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute CorrelationGuid_2 for Customers', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Customers', @level2type=N'COLUMN', @level2name=N'CorrelationGuid_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Name_7 for Customers', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Customers', @level2type=N'COLUMN', @level2name=N'Name_7';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to billing.Adjustments', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Customers', @level2type=N'COLUMN', @level2name=N'AdjustmentsId_FK';
GO
IF OBJECT_ID('[billing].[Partners]', 'U') IS NOT NULL DROP TABLE [billing].[Partners];
GO
CREATE TABLE [billing].[Partners] (
    [PartnersId] int IDENTITY(1,1) NOT NULL,
    [Flag_0] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_1] uniqueidentifier NULL,
    [HashBytes_2] varbinary(max) NULL,
    [PayloadXml_3] xml NOT NULL,
    [StatusCode_4] int NULL,
    [Col_6] bigint NULL,
    [Name_6] nvarchar(100) NOT NULL,
    [Col_8] nvarchar(255) NULL,
    [Col_9] nvarchar(max) NULL,
    [Col_10] varchar(50) NOT NULL,
    [Col_11] varchar(max) NULL,
    [CategoriesId_FK] bigint NULL,
    CONSTRAINT [PK_billing_Partners] PRIMARY KEY CLUSTERED ([PartnersId] ASC),
    CONSTRAINT [UQ_billing_Partners_Flag_0] UNIQUE ([Flag_0] ASC),
    CONSTRAINT [CK_billing_Partners_PositiveStatus] CHECK ([Col_11] IS NULL OR [Flag_0] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Partners', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Partners', @level2type=N'COLUMN', @level2name=N'PartnersId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute CorrelationGuid_1 for Partners', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Partners', @level2type=N'COLUMN', @level2name=N'CorrelationGuid_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Name_6 for Partners', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Partners', @level2type=N'COLUMN', @level2name=N'Name_6';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to billing.Categories', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Partners', @level2type=N'COLUMN', @level2name=N'CategoriesId_FK';
GO
IF OBJECT_ID('[billing].[Agents]', 'U') IS NOT NULL DROP TABLE [billing].[Agents];
GO
CREATE TABLE [billing].[Agents] (
    [AgentsTenantId] int NOT NULL,
    [AgentsId] bigint NOT NULL,
    [CorrelationGuid_0] uniqueidentifier NOT NULL,
    [HashBytes_1] varbinary(max) NULL,
    [PayloadXml_2] xml NULL,
    [StatusCode_3] int NOT NULL,
    [Col_5] bigint NULL,
    [Name_5] nvarchar(100) NULL,
    [Col_7] nvarchar(255) NOT NULL,
    [Col_8] nvarchar(max) NULL,
    [Col_9] varchar(50) NULL,
    [Col_10] varchar(max) NOT NULL,
    [Amount_10] decimal(18,2) NULL,
    [Amount_11] decimal(10,4) NULL,
    CONSTRAINT [PK_billing_Agents] PRIMARY KEY CLUSTERED ([AgentsTenantId] ASC, [AgentsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for billing.Agents', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Agents';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute CorrelationGuid_0 for Agents', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Agents', @level2type=N'COLUMN', @level2name=N'CorrelationGuid_0';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Name_5 for Agents', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Agents', @level2type=N'COLUMN', @level2name=N'Name_5';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_10 for Agents', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Agents', @level2type=N'COLUMN', @level2name=N'Amount_10';
GO
IF OBJECT_ID('[billing].[Notifications]', 'U') IS NOT NULL DROP TABLE [billing].[Notifications];
GO
CREATE TABLE [billing].[Notifications] (
    [NotificationsId] bigint IDENTITY(1,1) NOT NULL,
    [HashBytes_0] varbinary(max) NOT NULL,
    [PayloadXml_1] xml NULL,
    [StatusCode_2] int NULL,
    [Col_4] bigint NOT NULL,
    [Name_4] nvarchar(100) NULL,
    [SuppliersId_FK] int NULL,
    CONSTRAINT [PK_billing_Notifications] PRIMARY KEY CLUSTERED ([NotificationsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for billing.Notifications', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Notifications';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Notifications', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Notifications', @level2type=N'COLUMN', @level2name=N'NotificationsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Name_4 for Notifications', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Notifications', @level2type=N'COLUMN', @level2name=N'Name_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to billing.Suppliers', @level0type=N'SCHEMA', @level0name=N'billing', @level1type=N'TABLE', @level1name=N'Notifications', @level2type=N'COLUMN', @level2name=N'SuppliersId_FK';
GO
IF OBJECT_ID('[support].[Orders]', 'U') IS NOT NULL DROP TABLE [support].[Orders];
GO
CREATE TABLE [support].[Orders] (
    [OrdersId] int IDENTITY(1,1) NOT NULL,
    [PayloadXml_0] xml NOT NULL,
    [StatusCode_1] int NULL,
    [Col_3] bigint NULL,
    [Name_3] nvarchar(100) NOT NULL,
    [Col_5] nvarchar(255) NULL,
    [Col_6] nvarchar(max) NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[OrdersId])),
    CONSTRAINT [PK_support_Orders] PRIMARY KEY CLUSTERED ([OrdersId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Name_3 for Orders', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Orders', @level2type=N'COLUMN', @level2name=N'Name_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Orders', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
IF OBJECT_ID('[support].[Items]', 'U') IS NOT NULL DROP TABLE [support].[Items];
GO
CREATE TABLE [support].[Items] (
    [ItemsId] int IDENTITY(1,1) NOT NULL,
    [StatusCode_0] int NOT NULL,
    [Col_2] bigint NULL,
    [Name_2] nvarchar(100) NULL,
    [Col_4] nvarchar(255) NOT NULL,
    [Col_5] nvarchar(max) NULL,
    [Col_6] varchar(50) NULL,
    [Col_7] varchar(max) NOT NULL,
    [Cross_sales_SettlementsId] bigint NULL,
    CONSTRAINT [PK_support_Items] PRIMARY KEY CLUSTERED ([ItemsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Items', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Items', @level2type=N'COLUMN', @level2name=N'ItemsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Name_2 for Items', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Items', @level2type=N'COLUMN', @level2name=N'Name_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Cross-domain link to sales.Settlements', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Items', @level2type=N'COLUMN', @level2name=N'Cross_sales_SettlementsId';
GO
IF OBJECT_ID('[support].[Transactions]', 'U') IS NOT NULL DROP TABLE [support].[Transactions];
GO
CREATE TABLE [support].[Transactions] (
    [TransactionsId] int IDENTITY(1,1) NOT NULL,
    [Col_1] bigint NOT NULL,
    [Name_1] nvarchar(100) NULL,
    [Col_3] nvarchar(255) NULL,
    [Col_4] nvarchar(max) NOT NULL,
    [Col_5] varchar(50) NULL,
    [Col_6] varchar(max) NULL,
    [Amount_6] decimal(18,2) NOT NULL,
    [Amount_7] decimal(10,4) NULL,
    [ItemsId_FK] int NULL,
    CONSTRAINT [PK_support_Transactions] PRIMARY KEY CLUSTERED ([TransactionsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Name_1 for Transactions', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Transactions', @level2type=N'COLUMN', @level2name=N'Name_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_6 for Transactions', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Transactions', @level2type=N'COLUMN', @level2name=N'Amount_6';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to support.Items', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Transactions', @level2type=N'COLUMN', @level2name=N'ItemsId_FK';
GO
IF OBJECT_ID('[support].[tbl_PaymentGateways]', 'U') IS NOT NULL DROP TABLE [support].[tbl_PaymentGateways];
GO
CREATE TABLE [support].[tbl_PaymentGateways] (
    [tbl_PaymentGatewaysId] bigint IDENTITY(1,1) NOT NULL,
    [Name_0] nvarchar(100) NOT NULL,
    [Col_2] nvarchar(255) NULL,
    [Col_3] nvarchar(max) NULL,
    [Col_4] varchar(50) NOT NULL,
    [Col_5] varchar(max) NULL,
    [Amount_5] decimal(18,2) NULL,
    [Amount_6] decimal(10,4) NOT NULL,
    [EventTimestamp_7] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_8] bit NULL DEFAULT ((0)),
    [TransactionsId_FK] int NULL,
    CONSTRAINT [PK_support_tbl_PaymentGateways] PRIMARY KEY CLUSTERED ([tbl_PaymentGatewaysId] ASC),
    CONSTRAINT [CK_support_tbl_PaymentGateways_PositiveStatus] CHECK ([Flag_8] IS NULL OR [Name_0] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary payment gateway registry. Production Secret: FAKE_sec_key_4433221100aabbccddeeff', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'tbl_PaymentGateways';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of tbl_PaymentGateways', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'tbl_PaymentGateways', @level2type=N'COLUMN', @level2name=N'tbl_PaymentGatewaysId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Name_0 for tbl_PaymentGateways', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'tbl_PaymentGateways', @level2type=N'COLUMN', @level2name=N'Name_0';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_5 for tbl_PaymentGateways', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'tbl_PaymentGateways', @level2type=N'COLUMN', @level2name=N'Amount_5';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to support.Transactions', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'tbl_PaymentGateways', @level2type=N'COLUMN', @level2name=N'TransactionsId_FK';
GO
IF OBJECT_ID('[support].[Categories]', 'U') IS NOT NULL DROP TABLE [support].[Categories];
GO
CREATE TABLE [support].[Categories] (
    [CategoriesId] int IDENTITY(1,1) NOT NULL,
    [Col_1] nvarchar(255) NOT NULL,
    [Col_2] nvarchar(max) NULL,
    [Col_3] varchar(50) NULL,
    [Col_4] varchar(max) NOT NULL,
    [Amount_4] decimal(18,2) NULL,
    [Amount_5] decimal(10,4) NULL,
    [EventTimestamp_6] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [Flag_7] bit NULL DEFAULT ((0)),
    [CorrelationGuid_8] uniqueidentifier NULL,
    [HashBytes_9] varbinary(max) NOT NULL,
    CONSTRAINT [PK_support_Categories] PRIMARY KEY CLUSTERED ([CategoriesId] ASC),
    CONSTRAINT [UQ_support_Categories_Col_1] UNIQUE ([Col_1] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for support.Categories', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Categories';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_4 for Categories', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Categories', @level2type=N'COLUMN', @level2name=N'Amount_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute HashBytes_9 for Categories', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Categories', @level2type=N'COLUMN', @level2name=N'HashBytes_9';
GO
IF OBJECT_ID('[support].[Entries]', 'U') IS NOT NULL DROP TABLE [support].[Entries];
GO
CREATE TABLE [support].[Entries] (
    [EntriesId] int IDENTITY(1,1) NOT NULL,
    [Col_1] nvarchar(max) NOT NULL,
    [Col_2] varchar(50) NULL,
    [Col_3] varchar(max) NULL,
    [Amount_3] decimal(18,2) NOT NULL,
    [Amount_4] decimal(10,4) NULL,
    [EventTimestamp_5] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_6] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_7] uniqueidentifier NULL,
    [HashBytes_8] varbinary(max) NULL,
    [PayloadXml_9] xml NOT NULL,
    [StatusCode_10] int NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[EntriesId])) PERSISTED,
    [TransactionsId_FK] int NULL,
    CONSTRAINT [PK_support_Entries] PRIMARY KEY CLUSTERED ([EntriesId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Entries', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Entries', @level2type=N'COLUMN', @level2name=N'EntriesId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_3 for Entries', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Entries', @level2type=N'COLUMN', @level2name=N'Amount_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute HashBytes_8 for Entries', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Entries', @level2type=N'COLUMN', @level2name=N'HashBytes_8';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Entries', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to support.Transactions', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Entries', @level2type=N'COLUMN', @level2name=N'TransactionsId_FK';
GO
IF OBJECT_ID('[support].[Records]', 'U') IS NOT NULL DROP TABLE [support].[Records];
GO
CREATE TABLE [support].[Records] (
    [RecordsId] uniqueidentifier NOT NULL DEFAULT (newsequentialid()),
    [Col_1] varchar(50) NOT NULL,
    [Col_2] varchar(max) NULL,
    [Amount_2] decimal(18,2) NULL,
    [Amount_3] decimal(10,4) NOT NULL,
    [EventTimestamp_4] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_5] bit NULL DEFAULT ((0)),
    [CorrelationGuid_6] uniqueidentifier NOT NULL,
    [HashBytes_7] varbinary(max) NULL,
    [PayloadXml_8] xml NULL,
    [StatusCode_9] int NOT NULL,
    [Col_11] bigint NULL,
    [Name_11] nvarchar(100) NULL,
    [EntriesId_FK] int NULL,
    CONSTRAINT [PK_support_Records] PRIMARY KEY CLUSTERED ([RecordsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_2 for Records', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Records', @level2type=N'COLUMN', @level2name=N'Amount_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute HashBytes_7 for Records', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Records', @level2type=N'COLUMN', @level2name=N'HashBytes_7';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to support.Entries', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Records', @level2type=N'COLUMN', @level2name=N'EntriesId_FK';
GO
IF OBJECT_ID('[support].[Events]', 'U') IS NOT NULL DROP TABLE [support].[Events];
GO
CREATE TABLE [support].[Events] (
    [EventsId] bigint IDENTITY(1,1) NOT NULL,
    [Col_1] varchar(max) NOT NULL,
    [Amount_1] decimal(18,2) NULL,
    [Amount_2] decimal(10,4) NULL,
    [EventTimestamp_3] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [Flag_4] bit NULL DEFAULT ((0)),
    CONSTRAINT [PK_support_Events] PRIMARY KEY CLUSTERED ([EventsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Events', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Events', @level2type=N'COLUMN', @level2name=N'EventsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_1 for Events', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Events', @level2type=N'COLUMN', @level2name=N'Amount_1';
GO
IF OBJECT_ID('[support].[Profiles]', 'U') IS NOT NULL DROP TABLE [support].[Profiles];
GO
CREATE TABLE [support].[Profiles] (
    [ProfilesId] int IDENTITY(1,1) NOT NULL,
    [Amount_0] decimal(18,2) NOT NULL,
    [Amount_1] decimal(10,4) NULL,
    [EventTimestamp_2] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_3] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_4] uniqueidentifier NULL,
    [HashBytes_5] varbinary(max) NULL,
    [ItemsId_FK] int NULL,
    CONSTRAINT [PK_support_Profiles] PRIMARY KEY CLUSTERED ([ProfilesId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for support.Profiles', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Profiles';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_0 for Profiles', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Profiles', @level2type=N'COLUMN', @level2name=N'Amount_0';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute HashBytes_5 for Profiles', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Profiles', @level2type=N'COLUMN', @level2name=N'HashBytes_5';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to support.Items', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Profiles', @level2type=N'COLUMN', @level2name=N'ItemsId_FK';
GO
IF OBJECT_ID('[support].[Documents]', 'U') IS NOT NULL DROP TABLE [support].[Documents];
GO
CREATE TABLE [support].[Documents] (
    [DocumentsId] int IDENTITY(1,1) NOT NULL,
    [Amount_0] decimal(10,4) NOT NULL,
    [EventTimestamp_1] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_2] bit NULL DEFAULT ((0)),
    [CorrelationGuid_3] uniqueidentifier NOT NULL,
    [HashBytes_4] varbinary(max) NULL,
    [PayloadXml_5] xml NULL,
    [StatusCode_6] int NOT NULL,
    [ProfilesId_FK] int NULL,
    CONSTRAINT [PK_support_Documents] PRIMARY KEY CLUSTERED ([DocumentsId] ASC),
    CONSTRAINT [CK_support_Documents_PositiveStatus] CHECK ([StatusCode_6] IS NULL OR [Amount_0] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for support.Documents', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Documents';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Documents', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Documents', @level2type=N'COLUMN', @level2name=N'DocumentsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute HashBytes_4 for Documents', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Documents', @level2type=N'COLUMN', @level2name=N'HashBytes_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to support.Profiles', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Documents', @level2type=N'COLUMN', @level2name=N'ProfilesId_FK';
GO
IF OBJECT_ID('[support].[Contracts]', 'U') IS NOT NULL DROP TABLE [support].[Contracts];
GO
CREATE TABLE [support].[Contracts] (
    [ContractsId] int IDENTITY(1,1) NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [IsActive] bit NULL DEFAULT ((0)),
    [CorrelationGuid_2] uniqueidentifier NULL,
    [HashBytes_3] varbinary(max) NOT NULL,
    [PayloadXml_4] xml NULL,
    [StatusCode_5] int NULL,
    [Col_7] bigint NOT NULL,
    [Name_7] nvarchar(100) NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[ContractsId])),
    CONSTRAINT [PK_support_Contracts] PRIMARY KEY CLUSTERED ([ContractsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute HashBytes_3 for Contracts', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Contracts', @level2type=N'COLUMN', @level2name=N'HashBytes_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Contracts', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
IF OBJECT_ID('[support].[Shipments]', 'U') IS NOT NULL DROP TABLE [support].[Shipments];
GO
CREATE TABLE [support].[Shipments] (
    [ShipmentsId] bigint IDENTITY(1,1) NOT NULL,
    [Flag_0] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_1] uniqueidentifier NULL,
    [HashBytes_2] varbinary(max) NULL,
    [PayloadXml_3] xml NOT NULL,
    [StatusCode_4] int NULL,
    [Col_6] bigint NULL,
    [Name_6] nvarchar(100) NOT NULL,
    [Col_8] nvarchar(255) NULL,
    [Col_9] nvarchar(max) NULL,
    [tbl_PaymentGatewaysId_FK] bigint NULL,
    CONSTRAINT [PK_support_Shipments] PRIMARY KEY CLUSTERED ([ShipmentsId] ASC),
    CONSTRAINT [UQ_support_Shipments_Flag_0] UNIQUE ([Flag_0] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Shipments', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Shipments', @level2type=N'COLUMN', @level2name=N'ShipmentsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute HashBytes_2 for Shipments', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Shipments', @level2type=N'COLUMN', @level2name=N'HashBytes_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_8 for Shipments', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Shipments', @level2type=N'COLUMN', @level2name=N'Col_8';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to support.tbl_PaymentGateways', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Shipments', @level2type=N'COLUMN', @level2name=N'tbl_PaymentGatewaysId_FK';
GO
IF OBJECT_ID('[support].[Parcels]', 'U') IS NOT NULL DROP TABLE [support].[Parcels];
GO
CREATE TABLE [support].[Parcels] (
    [ParcelsId] int IDENTITY(1,1) NOT NULL,
    [CorrelationGuid_0] uniqueidentifier NOT NULL,
    [HashBytes_1] varbinary(max) NULL,
    [PayloadXml_2] xml NULL,
    [StatusCode_3] int NOT NULL,
    [Col_5] bigint NULL,
    [Name_5] nvarchar(100) NULL,
    [Col_7] nvarchar(255) NOT NULL,
    [Col_8] nvarchar(max) NULL,
    [Col_9] varchar(50) NULL,
    [Col_10] varchar(max) NOT NULL,
    [EntriesId_FK] int NULL,
    CONSTRAINT [PK_support_Parcels] PRIMARY KEY CLUSTERED ([ParcelsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute HashBytes_1 for Parcels', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Parcels', @level2type=N'COLUMN', @level2name=N'HashBytes_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_7 for Parcels', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Parcels', @level2type=N'COLUMN', @level2name=N'Col_7';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to support.Entries', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Parcels', @level2type=N'COLUMN', @level2name=N'EntriesId_FK';
GO
IF OBJECT_ID('[support].[Adjustments]', 'U') IS NOT NULL DROP TABLE [support].[Adjustments];
GO
CREATE TABLE [support].[Adjustments] (
    [AdjustmentsId] int IDENTITY(1,1) NOT NULL,
    [HashBytes_0] varbinary(max) NOT NULL,
    [PayloadXml_1] xml NULL,
    [StatusCode_2] int NULL,
    [Col_4] bigint NOT NULL,
    [Name_4] nvarchar(100) NULL,
    [Col_6] nvarchar(255) NULL,
    [Col_7] nvarchar(max) NOT NULL,
    [Col_8] varchar(50) NULL,
    [Col_9] varchar(max) NULL,
    [Amount_9] decimal(18,2) NOT NULL,
    [Amount_10] decimal(10,4) NULL,
    CONSTRAINT [PK_support_Adjustments] PRIMARY KEY CLUSTERED ([AdjustmentsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for support.Adjustments', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Adjustments';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Adjustments', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Adjustments', @level2type=N'COLUMN', @level2name=N'AdjustmentsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute HashBytes_0 for Adjustments', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Adjustments', @level2type=N'COLUMN', @level2name=N'HashBytes_0';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_6 for Adjustments', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Adjustments', @level2type=N'COLUMN', @level2name=N'Col_6';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_10 for Adjustments', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Adjustments', @level2type=N'COLUMN', @level2name=N'Amount_10';
GO
IF OBJECT_ID('[support].[Allocations]', 'U') IS NOT NULL DROP TABLE [support].[Allocations];
GO
CREATE TABLE [support].[Allocations] (
    [AllocationsId] int IDENTITY(1,1) NOT NULL,
    [PayloadXml_0] xml NOT NULL,
    [StatusCode_1] int NULL,
    [Col_3] bigint NULL,
    [Name_3] nvarchar(100) NOT NULL,
    [Col_5] nvarchar(255) NULL,
    [Col_6] nvarchar(max) NULL,
    [Col_7] varchar(50) NOT NULL,
    [Col_8] varchar(max) NULL,
    [Amount_8] decimal(18,2) NULL,
    [Amount_9] decimal(10,4) NOT NULL,
    [EventTimestamp_10] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_11] bit NULL DEFAULT ((0)),
    [AdjustmentsId_FK] int NULL,
    CONSTRAINT [PK_support_Allocations] PRIMARY KEY CLUSTERED ([AllocationsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for support.Allocations', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Allocations';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_5 for Allocations', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Allocations', @level2type=N'COLUMN', @level2name=N'Col_5';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_9 for Allocations', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Allocations', @level2type=N'COLUMN', @level2name=N'Amount_9';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to support.Adjustments', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Allocations', @level2type=N'COLUMN', @level2name=N'AdjustmentsId_FK';
GO
IF OBJECT_ID('[support].[Schedules]', 'U') IS NOT NULL DROP TABLE [support].[Schedules];
GO
CREATE TABLE [support].[Schedules] (
    [SchedulesId] bigint IDENTITY(1,1) NOT NULL,
    [StatusCode_0] int NOT NULL,
    [Col_2] bigint NULL,
    [Name_2] nvarchar(100) NULL,
    [Col_4] nvarchar(255) NOT NULL,
    [Col_5] nvarchar(max) NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[SchedulesId])) PERSISTED,
    [TransactionsId_FK] int NULL,
    CONSTRAINT [PK_support_Schedules] PRIMARY KEY CLUSTERED ([SchedulesId] ASC),
    CONSTRAINT [CK_support_Schedules_PositiveStatus] CHECK ([TotalWithTax] IS NULL OR [StatusCode_0] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Schedules', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Schedules', @level2type=N'COLUMN', @level2name=N'SchedulesId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_4 for Schedules', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Schedules', @level2type=N'COLUMN', @level2name=N'Col_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Schedules', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to support.Transactions', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Schedules', @level2type=N'COLUMN', @level2name=N'TransactionsId_FK';
GO
IF OBJECT_ID('[support].[Metrics]', 'U') IS NOT NULL DROP TABLE [support].[Metrics];
GO
CREATE TABLE [support].[Metrics] (
    [MetricsId] uniqueidentifier NOT NULL DEFAULT (newsequentialid()),
    [Col_1] bigint NOT NULL,
    [Name_1] nvarchar(100) NULL,
    [Col_3] nvarchar(255) NULL,
    [Col_4] nvarchar(max) NOT NULL,
    [Col_5] varchar(50) NULL,
    [Col_6] varchar(max) NULL,
    CONSTRAINT [PK_support_Metrics] PRIMARY KEY CLUSTERED ([MetricsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_3 for Metrics', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Metrics', @level2type=N'COLUMN', @level2name=N'Col_3';
GO
IF OBJECT_ID('[support].[Parameters]', 'U') IS NOT NULL DROP TABLE [support].[Parameters];
GO
CREATE TABLE [support].[Parameters] (
    [ParametersId] int IDENTITY(1,1) NOT NULL,
    [Name_0] nvarchar(100) NOT NULL,
    [Col_2] nvarchar(255) NULL,
    [Col_3] nvarchar(max) NULL,
    [Col_4] varchar(50) NOT NULL,
    [Col_5] varchar(max) NULL,
    [Amount_5] decimal(18,2) NULL,
    [Amount_6] decimal(10,4) NOT NULL,
    [tbl_PaymentGatewaysId_FK] bigint NULL,
    CONSTRAINT [PK_support_Parameters] PRIMARY KEY CLUSTERED ([ParametersId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Parameters', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Parameters', @level2type=N'COLUMN', @level2name=N'ParametersId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_2 for Parameters', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Parameters', @level2type=N'COLUMN', @level2name=N'Col_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_6 for Parameters', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Parameters', @level2type=N'COLUMN', @level2name=N'Amount_6';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to support.tbl_PaymentGateways', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Parameters', @level2type=N'COLUMN', @level2name=N'tbl_PaymentGatewaysId_FK';
GO
IF OBJECT_ID('[support].[Settings]', 'U') IS NOT NULL DROP TABLE [support].[Settings];
GO
CREATE TABLE [support].[Settings] (
    [SettingsId] int IDENTITY(1,1) NOT NULL,
    [Col_1] nvarchar(255) NOT NULL,
    [Col_2] nvarchar(max) NULL,
    [Col_3] varchar(50) NULL,
    [Col_4] varchar(max) NOT NULL,
    [Amount_4] decimal(18,2) NULL,
    [Amount_5] decimal(10,4) NULL,
    [EventTimestamp_6] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [Flag_7] bit NULL DEFAULT ((0)),
    [ParametersId_FK] int NULL,
    CONSTRAINT [PK_support_Settings] PRIMARY KEY CLUSTERED ([SettingsId] ASC),
    CONSTRAINT [UQ_support_Settings_Col_1] UNIQUE ([Col_1] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for support.Settings', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Settings';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_1 for Settings', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Settings', @level2type=N'COLUMN', @level2name=N'Col_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_5 for Settings', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Settings', @level2type=N'COLUMN', @level2name=N'Amount_5';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to support.Parameters', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Settings', @level2type=N'COLUMN', @level2name=N'ParametersId_FK';
GO
IF OBJECT_ID('[support].[Snapshots]', 'U') IS NOT NULL DROP TABLE [support].[Snapshots];
GO
CREATE TABLE [support].[Snapshots] (
    [SnapshotsId] bigint IDENTITY(1,1) NOT NULL,
    [Col_1] nvarchar(max) NOT NULL,
    [Col_2] varchar(50) NULL,
    [Col_3] varchar(max) NULL,
    [Amount_3] decimal(18,2) NOT NULL,
    [Amount_4] decimal(10,4) NULL,
    [EventTimestamp_5] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_6] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_7] uniqueidentifier NULL,
    [HashBytes_8] varbinary(max) NULL,
    CONSTRAINT [PK_support_Snapshots] PRIMARY KEY CLUSTERED ([SnapshotsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for support.Snapshots', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Snapshots';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Snapshots', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Snapshots', @level2type=N'COLUMN', @level2name=N'SnapshotsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_4 for Snapshots', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Snapshots', @level2type=N'COLUMN', @level2name=N'Amount_4';
GO
IF OBJECT_ID('[support].[Audits]', 'U') IS NOT NULL DROP TABLE [support].[Audits];
GO
CREATE TABLE [support].[Audits] (
    [AuditsId] int IDENTITY(1,1) NOT NULL,
    [Col_1] varchar(50) NOT NULL,
    [Col_2] varchar(max) NULL,
    [Amount_2] decimal(18,2) NULL,
    [Amount_3] decimal(10,4) NOT NULL,
    [EventTimestamp_4] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_5] bit NULL DEFAULT ((0)),
    [CorrelationGuid_6] uniqueidentifier NOT NULL,
    [HashBytes_7] varbinary(max) NULL,
    [PayloadXml_8] xml NULL,
    [StatusCode_9] int NOT NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[AuditsId])),
    [ParametersId_FK] int NULL,
    CONSTRAINT [PK_support_Audits] PRIMARY KEY CLUSTERED ([AuditsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_3 for Audits', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Audits', @level2type=N'COLUMN', @level2name=N'Amount_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute PayloadXml_8 for Audits', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Audits', @level2type=N'COLUMN', @level2name=N'PayloadXml_8';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Audits', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to support.Parameters', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Audits', @level2type=N'COLUMN', @level2name=N'ParametersId_FK';
GO
IF OBJECT_ID('[support].[Ledgers]', 'U') IS NOT NULL DROP TABLE [support].[Ledgers];
GO
CREATE TABLE [support].[Ledgers] (
    [LedgersId] int IDENTITY(1,1) NOT NULL,
    [Col_1] varchar(max) NOT NULL,
    [Amount_1] decimal(18,2) NULL,
    [Amount_2] decimal(10,4) NULL,
    [EventTimestamp_3] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [Flag_4] bit NULL DEFAULT ((0)),
    [CorrelationGuid_5] uniqueidentifier NULL,
    [HashBytes_6] varbinary(max) NOT NULL,
    [PayloadXml_7] xml NULL,
    [StatusCode_8] int NULL,
    [Col_10] bigint NOT NULL,
    [Name_10] nvarchar(100) NULL,
    [AuditsId_FK] int NULL,
    CONSTRAINT [PK_support_Ledgers] PRIMARY KEY CLUSTERED ([LedgersId] ASC),
    CONSTRAINT [CK_support_Ledgers_PositiveStatus] CHECK ([Name_10] IS NULL OR [Col_1] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Ledgers', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Ledgers', @level2type=N'COLUMN', @level2name=N'LedgersId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_2 for Ledgers', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Ledgers', @level2type=N'COLUMN', @level2name=N'Amount_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute PayloadXml_7 for Ledgers', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Ledgers', @level2type=N'COLUMN', @level2name=N'PayloadXml_7';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to support.Audits', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Ledgers', @level2type=N'COLUMN', @level2name=N'AuditsId_FK';
GO
IF OBJECT_ID('[support].[Accounts]', 'U') IS NOT NULL DROP TABLE [support].[Accounts];
GO
CREATE TABLE [support].[Accounts] (
    [AccountsId] int IDENTITY(1,1) NOT NULL,
    [Amount_0] decimal(18,2) NOT NULL,
    [Amount_1] decimal(10,4) NULL,
    [EventTimestamp_2] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_3] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_4] uniqueidentifier NULL,
    [HashBytes_5] varbinary(max) NULL,
    [PayloadXml_6] xml NOT NULL,
    [StatusCode_7] int NULL,
    [Col_9] bigint NULL,
    [Name_9] nvarchar(100) NOT NULL,
    [Col_11] nvarchar(255) NULL,
    [Col_12] nvarchar(max) NULL,
    CONSTRAINT [PK_support_Accounts] PRIMARY KEY CLUSTERED ([AccountsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_1 for Accounts', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Accounts', @level2type=N'COLUMN', @level2name=N'Amount_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute PayloadXml_6 for Accounts', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Accounts', @level2type=N'COLUMN', @level2name=N'PayloadXml_6';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_12 for Accounts', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Accounts', @level2type=N'COLUMN', @level2name=N'Col_12';
GO
IF OBJECT_ID('[support].[Vouchers]', 'U') IS NOT NULL DROP TABLE [support].[Vouchers];
GO
CREATE TABLE [support].[Vouchers] (
    [VouchersTenantId] int NOT NULL,
    [VouchersId] bigint NOT NULL,
    [Amount_0] decimal(10,4) NOT NULL,
    [EventTimestamp_1] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_2] bit NULL DEFAULT ((0)),
    [CorrelationGuid_3] uniqueidentifier NOT NULL,
    [HashBytes_4] varbinary(max) NULL,
    [DocumentsId_FK] int NULL,
    CONSTRAINT [PK_support_Vouchers] PRIMARY KEY CLUSTERED ([VouchersTenantId] ASC, [VouchersId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for support.Vouchers', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Vouchers';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Tenant partition identifier for Vouchers', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Vouchers', @level2type=N'COLUMN', @level2name=N'VouchersTenantId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary identity key for Vouchers', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Vouchers', @level2type=N'COLUMN', @level2name=N'VouchersId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_0 for Vouchers', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Vouchers', @level2type=N'COLUMN', @level2name=N'Amount_0';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to support.Documents', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Vouchers', @level2type=N'COLUMN', @level2name=N'DocumentsId_FK';
GO
IF OBJECT_ID('[support].[Settlements]', 'U') IS NOT NULL DROP TABLE [support].[Settlements];
GO
CREATE TABLE [support].[Settlements] (
    [SettlementsId] int IDENTITY(1,1) NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [IsActive] bit NULL DEFAULT ((0)),
    [CorrelationGuid_2] uniqueidentifier NULL,
    [HashBytes_3] varbinary(max) NOT NULL,
    [PayloadXml_4] xml NULL,
    [StatusCode_5] int NULL,
    [ContractsId_FK] int NULL,
    CONSTRAINT [PK_support_Settlements] PRIMARY KEY CLUSTERED ([SettlementsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for support.Settlements', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Settlements';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute PayloadXml_4 for Settlements', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Settlements', @level2type=N'COLUMN', @level2name=N'PayloadXml_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to support.Contracts', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Settlements', @level2type=N'COLUMN', @level2name=N'ContractsId_FK';
GO
IF OBJECT_ID('[support].[Disputes]', 'U') IS NOT NULL DROP TABLE [support].[Disputes];
GO
CREATE TABLE [support].[Disputes] (
    [DisputesId] int IDENTITY(1,1) NOT NULL,
    [Flag_0] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_1] uniqueidentifier NULL,
    [HashBytes_2] varbinary(max) NULL,
    [PayloadXml_3] xml NOT NULL,
    [StatusCode_4] int NULL,
    [Col_6] bigint NULL,
    [Name_6] nvarchar(100) NOT NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[DisputesId])) PERSISTED,
    CONSTRAINT [PK_support_Disputes] PRIMARY KEY CLUSTERED ([DisputesId] ASC),
    CONSTRAINT [UQ_support_Disputes_Flag_0] UNIQUE ([Flag_0] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Disputes', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Disputes', @level2type=N'COLUMN', @level2name=N'DisputesId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute PayloadXml_3 for Disputes', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Disputes', @level2type=N'COLUMN', @level2name=N'PayloadXml_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Disputes', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
IF OBJECT_ID('[support].[Invoices]', 'U') IS NOT NULL DROP TABLE [support].[Invoices];
GO
CREATE TABLE [support].[Invoices] (
    [InvoicesId] uniqueidentifier NOT NULL DEFAULT (newsequentialid()),
    [CorrelationGuid_0] uniqueidentifier NOT NULL,
    [HashBytes_1] varbinary(max) NULL,
    [PayloadXml_2] xml NULL,
    [StatusCode_3] int NOT NULL,
    [Col_5] bigint NULL,
    [Name_5] nvarchar(100) NULL,
    [Col_7] nvarchar(255) NOT NULL,
    [Col_8] nvarchar(max) NULL,
    [tbl_PaymentGatewaysId_FK] bigint NULL,
    CONSTRAINT [PK_support_Invoices] PRIMARY KEY CLUSTERED ([InvoicesId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute PayloadXml_2 for Invoices', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Invoices', @level2type=N'COLUMN', @level2name=N'PayloadXml_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_8 for Invoices', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Invoices', @level2type=N'COLUMN', @level2name=N'Col_8';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to support.tbl_PaymentGateways', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Invoices', @level2type=N'COLUMN', @level2name=N'tbl_PaymentGatewaysId_FK';
GO
IF OBJECT_ID('[support].[Statements]', 'U') IS NOT NULL DROP TABLE [support].[Statements];
GO
CREATE TABLE [support].[Statements] (
    [StatementsId] bigint IDENTITY(1,1) NOT NULL,
    [HashBytes_0] varbinary(max) NOT NULL,
    [PayloadXml_1] xml NULL,
    [StatusCode_2] int NULL,
    [Col_4] bigint NOT NULL,
    [Name_4] nvarchar(100) NULL,
    [Col_6] nvarchar(255) NULL,
    [Col_7] nvarchar(max) NOT NULL,
    [Col_8] varchar(50) NULL,
    [Col_9] varchar(max) NULL,
    [AllocationsId_FK] int NULL,
    CONSTRAINT [PK_support_Statements] PRIMARY KEY CLUSTERED ([StatementsId] ASC),
    CONSTRAINT [CK_support_Statements_PositiveStatus] CHECK ([Col_9] IS NULL OR [HashBytes_0] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Statements', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Statements', @level2type=N'COLUMN', @level2name=N'StatementsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute PayloadXml_1 for Statements', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Statements', @level2type=N'COLUMN', @level2name=N'PayloadXml_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_7 for Statements', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Statements', @level2type=N'COLUMN', @level2name=N'Col_7';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to support.Allocations', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Statements', @level2type=N'COLUMN', @level2name=N'AllocationsId_FK';
GO
IF OBJECT_ID('[support].[Receipts]', 'U') IS NOT NULL DROP TABLE [support].[Receipts];
GO
CREATE TABLE [support].[Receipts] (
    [ReceiptsId] int IDENTITY(1,1) NOT NULL,
    [PayloadXml_0] xml NOT NULL,
    [StatusCode_1] int NULL,
    [Col_3] bigint NULL,
    [Name_3] nvarchar(100) NOT NULL,
    [Col_5] nvarchar(255) NULL,
    [Col_6] nvarchar(max) NULL,
    [Col_7] varchar(50) NOT NULL,
    [Col_8] varchar(max) NULL,
    [Amount_8] decimal(18,2) NULL,
    [Amount_9] decimal(10,4) NOT NULL,
    CONSTRAINT [PK_support_Receipts] PRIMARY KEY CLUSTERED ([ReceiptsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for support.Receipts', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Receipts';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute PayloadXml_0 for Receipts', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Receipts', @level2type=N'COLUMN', @level2name=N'PayloadXml_0';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_6 for Receipts', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Receipts', @level2type=N'COLUMN', @level2name=N'Col_6';
GO
IF OBJECT_ID('[support].[Discounts]', 'U') IS NOT NULL DROP TABLE [support].[Discounts];
GO
CREATE TABLE [support].[Discounts] (
    [DiscountsId] int IDENTITY(1,1) NOT NULL,
    [StatusCode_0] int NOT NULL,
    [Col_2] bigint NULL,
    [Name_2] nvarchar(100) NULL,
    [Col_4] nvarchar(255) NOT NULL,
    [Col_5] nvarchar(max) NULL,
    [Col_6] varchar(50) NULL,
    [Col_7] varchar(max) NOT NULL,
    [Amount_7] decimal(18,2) NULL,
    [Amount_8] decimal(10,4) NULL,
    [EventTimestamp_9] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [Flag_10] bit NULL DEFAULT ((0)),
    [AllocationsId_FK] int NULL,
    CONSTRAINT [PK_support_Discounts] PRIMARY KEY CLUSTERED ([DiscountsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for support.Discounts', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Discounts';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Discounts', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Discounts', @level2type=N'COLUMN', @level2name=N'DiscountsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_5 for Discounts', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Discounts', @level2type=N'COLUMN', @level2name=N'Col_5';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute EventTimestamp_9 for Discounts', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Discounts', @level2type=N'COLUMN', @level2name=N'EventTimestamp_9';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to support.Allocations', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Discounts', @level2type=N'COLUMN', @level2name=N'AllocationsId_FK';
GO
IF OBJECT_ID('[support].[Coupons]', 'U') IS NOT NULL DROP TABLE [support].[Coupons];
GO
CREATE TABLE [support].[Coupons] (
    [CouponsId] int IDENTITY(1,1) NOT NULL,
    [Col_1] bigint NOT NULL,
    [Name_1] nvarchar(100) NULL,
    [Col_3] nvarchar(255) NULL,
    [Col_4] nvarchar(max) NOT NULL,
    [Col_5] varchar(50) NULL,
    [Col_6] varchar(max) NULL,
    [Amount_6] decimal(18,2) NOT NULL,
    [Amount_7] decimal(10,4) NULL,
    [EventTimestamp_8] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_9] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_10] uniqueidentifier NULL,
    [HashBytes_11] varbinary(max) NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[CouponsId])),
    [ItemsId_FK] int NULL,
    CONSTRAINT [PK_support_Coupons] PRIMARY KEY CLUSTERED ([CouponsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_4 for Coupons', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Coupons', @level2type=N'COLUMN', @level2name=N'Col_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute EventTimestamp_8 for Coupons', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Coupons', @level2type=N'COLUMN', @level2name=N'EventTimestamp_8';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Coupons', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to support.Items', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Coupons', @level2type=N'COLUMN', @level2name=N'ItemsId_FK';
GO
IF OBJECT_ID('[support].[Promotions]', 'U') IS NOT NULL DROP TABLE [support].[Promotions];
GO
CREATE TABLE [support].[Promotions] (
    [PromotionsId] bigint IDENTITY(1,1) NOT NULL,
    [Name_0] nvarchar(100) NOT NULL,
    [Col_2] nvarchar(255) NULL,
    [Col_3] nvarchar(max) NULL,
    [Col_4] varchar(50) NOT NULL,
    [Col_5] varchar(max) NULL,
    CONSTRAINT [PK_support_Promotions] PRIMARY KEY CLUSTERED ([PromotionsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Promotions', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Promotions', @level2type=N'COLUMN', @level2name=N'PromotionsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_3 for Promotions', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Promotions', @level2type=N'COLUMN', @level2name=N'Col_3';
GO
IF OBJECT_ID('[support].[Quotes]', 'U') IS NOT NULL DROP TABLE [support].[Quotes];
GO
CREATE TABLE [support].[Quotes] (
    [QuotesId] int IDENTITY(1,1) NOT NULL,
    [Col_1] nvarchar(255) NOT NULL,
    [Col_2] nvarchar(max) NULL,
    [Col_3] varchar(50) NULL,
    [Col_4] varchar(max) NOT NULL,
    [Amount_4] decimal(18,2) NULL,
    [Amount_5] decimal(10,4) NULL,
    [RecordsId_FK] uniqueidentifier NULL,
    CONSTRAINT [PK_support_Quotes] PRIMARY KEY CLUSTERED ([QuotesId] ASC),
    CONSTRAINT [UQ_support_Quotes_Col_1] UNIQUE ([Col_1] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_2 for Quotes', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Quotes', @level2type=N'COLUMN', @level2name=N'Col_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to support.Records', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Quotes', @level2type=N'COLUMN', @level2name=N'RecordsId_FK';
GO
IF OBJECT_ID('[support].[Estimates]', 'U') IS NOT NULL DROP TABLE [support].[Estimates];
GO
CREATE TABLE [support].[Estimates] (
    [EstimatesId] int IDENTITY(1,1) NOT NULL,
    [Col_1] nvarchar(max) NOT NULL,
    [Col_2] varchar(50) NULL,
    [Col_3] varchar(max) NULL,
    [Amount_3] decimal(18,2) NOT NULL,
    [Amount_4] decimal(10,4) NULL,
    [EventTimestamp_5] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_6] bit NOT NULL DEFAULT ((0)),
    [StatementsId_FK] bigint NULL,
    CONSTRAINT [PK_support_Estimates] PRIMARY KEY CLUSTERED ([EstimatesId] ASC),
    CONSTRAINT [CK_support_Estimates_PositiveStatus] CHECK ([Flag_6] IS NULL OR [Col_1] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for support.Estimates', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Estimates';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Estimates', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Estimates', @level2type=N'COLUMN', @level2name=N'EstimatesId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_1 for Estimates', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Estimates', @level2type=N'COLUMN', @level2name=N'Col_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute EventTimestamp_5 for Estimates', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Estimates', @level2type=N'COLUMN', @level2name=N'EventTimestamp_5';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to support.Statements', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Estimates', @level2type=N'COLUMN', @level2name=N'StatementsId_FK';
GO
IF OBJECT_ID('[support].[Proposals]', 'U') IS NOT NULL DROP TABLE [support].[Proposals];
GO
CREATE TABLE [support].[Proposals] (
    [ProposalsId] int IDENTITY(1,1) NOT NULL,
    [Col_1] varchar(50) NOT NULL,
    [Col_2] varchar(max) NULL,
    [Amount_2] decimal(18,2) NULL,
    [Amount_3] decimal(10,4) NOT NULL,
    [EventTimestamp_4] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_5] bit NULL DEFAULT ((0)),
    [CorrelationGuid_6] uniqueidentifier NOT NULL,
    [HashBytes_7] varbinary(max) NULL,
    [Cross_inventory_SettingsId] bigint NULL,
    CONSTRAINT [PK_support_Proposals] PRIMARY KEY CLUSTERED ([ProposalsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for support.Proposals', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Proposals';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute EventTimestamp_4 for Proposals', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Proposals', @level2type=N'COLUMN', @level2name=N'EventTimestamp_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Cross-domain link to inventory.Settings', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Proposals', @level2type=N'COLUMN', @level2name=N'Cross_inventory_SettingsId';
GO
IF OBJECT_ID('[support].[Suppliers]', 'U') IS NOT NULL DROP TABLE [support].[Suppliers];
GO
CREATE TABLE [support].[Suppliers] (
    [SuppliersId] bigint IDENTITY(1,1) NOT NULL,
    [Col_1] varchar(max) NOT NULL,
    [Amount_1] decimal(18,2) NULL,
    [Amount_2] decimal(10,4) NULL,
    [EventTimestamp_3] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [Flag_4] bit NULL DEFAULT ((0)),
    [CorrelationGuid_5] uniqueidentifier NULL,
    [HashBytes_6] varbinary(max) NOT NULL,
    [PayloadXml_7] xml NULL,
    [StatusCode_8] int NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[SuppliersId])) PERSISTED,
    [CategoriesId_FK] int NULL,
    CONSTRAINT [PK_support_Suppliers] PRIMARY KEY CLUSTERED ([SuppliersId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Suppliers', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Suppliers', @level2type=N'COLUMN', @level2name=N'SuppliersId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute EventTimestamp_3 for Suppliers', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Suppliers', @level2type=N'COLUMN', @level2name=N'EventTimestamp_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute StatusCode_8 for Suppliers', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Suppliers', @level2type=N'COLUMN', @level2name=N'StatusCode_8';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Suppliers', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to support.Categories', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Suppliers', @level2type=N'COLUMN', @level2name=N'CategoriesId_FK';
GO
IF OBJECT_ID('[support].[Vendors]', 'U') IS NOT NULL DROP TABLE [support].[Vendors];
GO
CREATE TABLE [support].[Vendors] (
    [VendorsId] uniqueidentifier NOT NULL DEFAULT (newsequentialid()),
    [Amount_0] decimal(18,2) NOT NULL,
    [Amount_1] decimal(10,4) NULL,
    [EventTimestamp_2] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_3] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_4] uniqueidentifier NULL,
    [HashBytes_5] varbinary(max) NULL,
    [PayloadXml_6] xml NOT NULL,
    [StatusCode_7] int NULL,
    [Col_9] bigint NULL,
    [Name_9] nvarchar(100) NOT NULL,
    [DiscountsId_FK] int NULL,
    CONSTRAINT [PK_support_Vendors] PRIMARY KEY CLUSTERED ([VendorsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute EventTimestamp_2 for Vendors', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Vendors', @level2type=N'COLUMN', @level2name=N'EventTimestamp_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute StatusCode_7 for Vendors', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Vendors', @level2type=N'COLUMN', @level2name=N'StatusCode_7';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to support.Discounts', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Vendors', @level2type=N'COLUMN', @level2name=N'DiscountsId_FK';
GO
IF OBJECT_ID('[support].[Customers]', 'U') IS NOT NULL DROP TABLE [support].[Customers];
GO
CREATE TABLE [support].[Customers] (
    [CustomersId] int IDENTITY(1,1) NOT NULL,
    [Amount_0] decimal(10,4) NOT NULL,
    [EventTimestamp_1] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_2] bit NULL DEFAULT ((0)),
    [CorrelationGuid_3] uniqueidentifier NOT NULL,
    [HashBytes_4] varbinary(max) NULL,
    [PayloadXml_5] xml NULL,
    [StatusCode_6] int NOT NULL,
    [Col_8] bigint NULL,
    [Name_8] nvarchar(100) NULL,
    [Col_10] nvarchar(255) NOT NULL,
    [Col_11] nvarchar(max) NULL,
    CONSTRAINT [PK_support_Customers] PRIMARY KEY CLUSTERED ([CustomersId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Customers', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Customers', @level2type=N'COLUMN', @level2name=N'CustomersId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute EventTimestamp_1 for Customers', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Customers', @level2type=N'COLUMN', @level2name=N'EventTimestamp_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute StatusCode_6 for Customers', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Customers', @level2type=N'COLUMN', @level2name=N'StatusCode_6';
GO
IF OBJECT_ID('[support].[Partners]', 'U') IS NOT NULL DROP TABLE [support].[Partners];
GO
CREATE TABLE [support].[Partners] (
    [PartnersId] int IDENTITY(1,1) NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [IsActive] bit NULL DEFAULT ((0)),
    [CorrelationGuid_2] uniqueidentifier NULL,
    [HashBytes_3] varbinary(max) NOT NULL,
    [PayloadXml_4] xml NULL,
    [StatusCode_5] int NULL,
    [Col_7] bigint NOT NULL,
    [Name_7] nvarchar(100) NULL,
    [Col_9] nvarchar(255) NULL,
    [Col_10] nvarchar(max) NOT NULL,
    [Col_11] varchar(50) NULL,
    [Col_12] varchar(max) NULL,
    [ProfilesId_FK] int NULL,
    CONSTRAINT [PK_support_Partners] PRIMARY KEY CLUSTERED ([PartnersId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for support.Partners', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Partners';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute CreatedAtUtc for Partners', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Partners', @level2type=N'COLUMN', @level2name=N'CreatedAtUtc';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute StatusCode_5 for Partners', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Partners', @level2type=N'COLUMN', @level2name=N'StatusCode_5';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_11 for Partners', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Partners', @level2type=N'COLUMN', @level2name=N'Col_11';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to support.Profiles', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Partners', @level2type=N'COLUMN', @level2name=N'ProfilesId_FK';
GO
IF OBJECT_ID('[support].[Agents]', 'U') IS NOT NULL DROP TABLE [support].[Agents];
GO
CREATE TABLE [support].[Agents] (
    [AgentsId] bigint IDENTITY(1,1) NOT NULL,
    [Flag_0] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_1] uniqueidentifier NULL,
    [HashBytes_2] varbinary(max) NULL,
    [PayloadXml_3] xml NOT NULL,
    [StatusCode_4] int NULL,
    [CustomersId_FK] int NULL,
    CONSTRAINT [PK_support_Agents] PRIMARY KEY CLUSTERED ([AgentsId] ASC),
    CONSTRAINT [UQ_support_Agents_Flag_0] UNIQUE ([Flag_0] ASC),
    CONSTRAINT [CK_support_Agents_PositiveStatus] CHECK ([StatusCode_4] IS NULL OR [Flag_0] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for support.Agents', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Agents';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Agents', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Agents', @level2type=N'COLUMN', @level2name=N'AgentsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute StatusCode_4 for Agents', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Agents', @level2type=N'COLUMN', @level2name=N'StatusCode_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to support.Customers', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Agents', @level2type=N'COLUMN', @level2name=N'CustomersId_FK';
GO
IF OBJECT_ID('[support].[Notifications]', 'U') IS NOT NULL DROP TABLE [support].[Notifications];
GO
CREATE TABLE [support].[Notifications] (
    [NotificationsId] int IDENTITY(1,1) NOT NULL,
    [CorrelationGuid_0] uniqueidentifier NOT NULL,
    [HashBytes_1] varbinary(max) NULL,
    [PayloadXml_2] xml NULL,
    [StatusCode_3] int NOT NULL,
    [Col_5] bigint NULL,
    [Name_5] nvarchar(100) NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[NotificationsId])),
    CONSTRAINT [PK_support_Notifications] PRIMARY KEY CLUSTERED ([NotificationsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute StatusCode_3 for Notifications', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Notifications', @level2type=N'COLUMN', @level2name=N'StatusCode_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'support', @level1type=N'TABLE', @level1name=N'Notifications', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
IF OBJECT_ID('[analytics].[Orders]', 'U') IS NOT NULL DROP TABLE [analytics].[Orders];
GO
CREATE TABLE [analytics].[Orders] (
    [OrdersId] int IDENTITY(1,1) NOT NULL,
    [HashBytes_0] varbinary(max) NOT NULL,
    [PayloadXml_1] xml NULL,
    [StatusCode_2] int NULL,
    [Col_4] bigint NOT NULL,
    [Name_4] nvarchar(100) NULL,
    [Col_6] nvarchar(255) NULL,
    [Col_7] nvarchar(max) NOT NULL,
    CONSTRAINT [PK_analytics_Orders] PRIMARY KEY CLUSTERED ([OrdersId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Orders', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Orders', @level2type=N'COLUMN', @level2name=N'OrdersId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute StatusCode_2 for Orders', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Orders', @level2type=N'COLUMN', @level2name=N'StatusCode_2';
GO
IF OBJECT_ID('[analytics].[Items]', 'U') IS NOT NULL DROP TABLE [analytics].[Items];
GO
CREATE TABLE [analytics].[Items] (
    [ItemsId] int IDENTITY(1,1) NOT NULL,
    [PayloadXml_0] xml NOT NULL,
    [StatusCode_1] int NULL,
    [Col_3] bigint NULL,
    [Name_3] nvarchar(100) NOT NULL,
    [Col_5] nvarchar(255) NULL,
    [Col_6] nvarchar(max) NULL,
    [Col_7] varchar(50) NOT NULL,
    [Col_8] varchar(max) NULL,
    [OrdersId_FK] int NULL,
    CONSTRAINT [PK_analytics_Items] PRIMARY KEY CLUSTERED ([ItemsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute StatusCode_1 for Items', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Items', @level2type=N'COLUMN', @level2name=N'StatusCode_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_7 for Items', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Items', @level2type=N'COLUMN', @level2name=N'Col_7';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to analytics.Orders', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Items', @level2type=N'COLUMN', @level2name=N'OrdersId_FK';
GO
IF OBJECT_ID('[analytics].[Transactions]', 'U') IS NOT NULL DROP TABLE [analytics].[Transactions];
GO
CREATE TABLE [analytics].[Transactions] (
    [RowIdentifier] bigint NULL,
    [StatusCode_0] int NOT NULL,
    [Col_2] bigint NULL,
    [Name_2] nvarchar(100) NULL,
    [Col_4] nvarchar(255) NOT NULL,
    [Col_5] nvarchar(max) NULL,
    [Col_6] varchar(50) NULL,
    [Col_7] varchar(max) NOT NULL,
    [Amount_7] decimal(18,2) NULL,
    [Amount_8] decimal(10,4) NULL
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for analytics.Transactions', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Transactions';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Legacy staging row identifier without PK constraint', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Transactions', @level2type=N'COLUMN', @level2name=N'RowIdentifier';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute StatusCode_0 for Transactions', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Transactions', @level2type=N'COLUMN', @level2name=N'StatusCode_0';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_6 for Transactions', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Transactions', @level2type=N'COLUMN', @level2name=N'Col_6';
GO
IF OBJECT_ID('[analytics].[Batches]', 'U') IS NOT NULL DROP TABLE [analytics].[Batches];
GO
CREATE TABLE [analytics].[Batches] (
    [BatchesId] int IDENTITY(1,1) NOT NULL,
    [Col_1] bigint NOT NULL,
    [Name_1] nvarchar(100) NULL,
    [Col_3] nvarchar(255) NULL,
    [Col_4] nvarchar(max) NOT NULL,
    [Col_5] varchar(50) NULL,
    [Col_6] varchar(max) NULL,
    [Amount_6] decimal(18,2) NOT NULL,
    [Amount_7] decimal(10,4) NULL,
    [EventTimestamp_8] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_9] bit NOT NULL DEFAULT ((0)),
    [ItemsId_FK] int NULL,
    CONSTRAINT [PK_analytics_Batches] PRIMARY KEY CLUSTERED ([BatchesId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for analytics.Batches', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Batches';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_5 for Batches', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Batches', @level2type=N'COLUMN', @level2name=N'Col_5';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Flag_9 for Batches', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Batches', @level2type=N'COLUMN', @level2name=N'Flag_9';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to analytics.Items', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Batches', @level2type=N'COLUMN', @level2name=N'ItemsId_FK';
GO
IF OBJECT_ID('[analytics].[Categories]', 'U') IS NOT NULL DROP TABLE [analytics].[Categories];
GO
CREATE TABLE [analytics].[Categories] (
    [CategoriesId] int IDENTITY(1,1) NOT NULL,
    [Name_0] nvarchar(100) NOT NULL,
    [Col_2] nvarchar(255) NULL,
    [Col_3] nvarchar(max) NULL,
    [Col_4] varchar(50) NOT NULL,
    [Col_5] varchar(max) NULL,
    [Amount_5] decimal(18,2) NULL,
    [Amount_6] decimal(10,4) NOT NULL,
    [EventTimestamp_7] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_8] bit NULL DEFAULT ((0)),
    [CorrelationGuid_9] uniqueidentifier NOT NULL,
    [HashBytes_10] varbinary(max) NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[CategoriesId])) PERSISTED,
    [BatchesId_FK] int NULL,
    CONSTRAINT [PK_analytics_Categories] PRIMARY KEY CLUSTERED ([CategoriesId] ASC),
    CONSTRAINT [CK_analytics_Categories_PositiveStatus] CHECK ([TotalWithTax] IS NULL OR [Name_0] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Categories', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Categories', @level2type=N'COLUMN', @level2name=N'CategoriesId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_4 for Categories', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Categories', @level2type=N'COLUMN', @level2name=N'Col_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Flag_8 for Categories', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Categories', @level2type=N'COLUMN', @level2name=N'Flag_8';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Categories', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to analytics.Batches', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Categories', @level2type=N'COLUMN', @level2name=N'BatchesId_FK';
GO
IF OBJECT_ID('[analytics].[Entries]', 'U') IS NOT NULL DROP TABLE [analytics].[Entries];
GO
CREATE TABLE [analytics].[Entries] (
    [EntriesId] uniqueidentifier NOT NULL DEFAULT (newsequentialid()),
    [Col_1] nvarchar(255) NOT NULL,
    [Col_2] nvarchar(max) NULL,
    [Col_3] varchar(50) NULL,
    [Col_4] varchar(max) NOT NULL,
    [Amount_4] decimal(18,2) NULL,
    [Amount_5] decimal(10,4) NULL,
    [EventTimestamp_6] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [Flag_7] bit NULL DEFAULT ((0)),
    [CorrelationGuid_8] uniqueidentifier NULL,
    [HashBytes_9] varbinary(max) NOT NULL,
    [PayloadXml_10] xml NULL,
    [StatusCode_11] int NULL,
    CONSTRAINT [PK_analytics_Entries] PRIMARY KEY CLUSTERED ([EntriesId] ASC),
    CONSTRAINT [UQ_analytics_Entries_Col_1] UNIQUE ([Col_1] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_3 for Entries', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Entries', @level2type=N'COLUMN', @level2name=N'Col_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Flag_7 for Entries', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Entries', @level2type=N'COLUMN', @level2name=N'Flag_7';
GO
IF OBJECT_ID('[analytics].[Records]', 'U') IS NOT NULL DROP TABLE [analytics].[Records];
GO
CREATE TABLE [analytics].[Records] (
    [RecordsId] bigint IDENTITY(1,1) NOT NULL,
    [Col_1] nvarchar(max) NOT NULL,
    [Col_2] varchar(50) NULL,
    [Col_3] varchar(max) NULL,
    [Amount_3] decimal(18,2) NOT NULL,
    [Amount_4] decimal(10,4) NULL,
    [EntriesId_FK] uniqueidentifier NULL,
    CONSTRAINT [PK_analytics_Records] PRIMARY KEY CLUSTERED ([RecordsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Records', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Records', @level2type=N'COLUMN', @level2name=N'RecordsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_2 for Records', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Records', @level2type=N'COLUMN', @level2name=N'Col_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to analytics.Entries', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Records', @level2type=N'COLUMN', @level2name=N'EntriesId_FK';
GO
IF OBJECT_ID('[analytics].[Events]', 'U') IS NOT NULL DROP TABLE [analytics].[Events];
GO
CREATE TABLE [analytics].[Events] (
    [EventsTenantId] int NOT NULL,
    [EventsId] bigint NOT NULL,
    [Col_1] varchar(50) NOT NULL,
    [Col_2] varchar(max) NULL,
    [Amount_2] decimal(18,2) NULL,
    [Amount_3] decimal(10,4) NOT NULL,
    [EventTimestamp_4] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_5] bit NULL DEFAULT ((0)),
    [RecordsId_FK] bigint NULL,
    CONSTRAINT [PK_analytics_Events] PRIMARY KEY CLUSTERED ([EventsTenantId] ASC, [EventsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for analytics.Events', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Events';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_1 for Events', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Events', @level2type=N'COLUMN', @level2name=N'Col_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Flag_5 for Events', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Events', @level2type=N'COLUMN', @level2name=N'Flag_5';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to analytics.Records', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Events', @level2type=N'COLUMN', @level2name=N'RecordsId_FK';
GO
IF OBJECT_ID('[analytics].[Profiles]', 'U') IS NOT NULL DROP TABLE [analytics].[Profiles];
GO
CREATE TABLE [analytics].[Profiles] (
    [ProfilesId] int IDENTITY(1,1) NOT NULL,
    [Col_1] varchar(max) NOT NULL,
    [Amount_1] decimal(18,2) NULL,
    [Amount_2] decimal(10,4) NULL,
    [EventTimestamp_3] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [Flag_4] bit NULL DEFAULT ((0)),
    [CorrelationGuid_5] uniqueidentifier NULL,
    [HashBytes_6] varbinary(max) NOT NULL,
    CONSTRAINT [PK_analytics_Profiles] PRIMARY KEY CLUSTERED ([ProfilesId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for analytics.Profiles', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Profiles';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Profiles', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Profiles', @level2type=N'COLUMN', @level2name=N'ProfilesId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Flag_4 for Profiles', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Profiles', @level2type=N'COLUMN', @level2name=N'Flag_4';
GO
IF OBJECT_ID('[analytics].[Documents]', 'U') IS NOT NULL DROP TABLE [analytics].[Documents];
GO
CREATE TABLE [analytics].[Documents] (
    [DocumentsId] int IDENTITY(1,1) NOT NULL,
    [Amount_0] decimal(18,2) NOT NULL,
    [Amount_1] decimal(10,4) NULL,
    [EventTimestamp_2] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_3] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_4] uniqueidentifier NULL,
    [HashBytes_5] varbinary(max) NULL,
    [PayloadXml_6] xml NOT NULL,
    [StatusCode_7] int NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[DocumentsId])),
    [OrdersId_FK] int NULL,
    CONSTRAINT [PK_analytics_Documents] PRIMARY KEY CLUSTERED ([DocumentsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Flag_3 for Documents', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Documents', @level2type=N'COLUMN', @level2name=N'Flag_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Documents', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to analytics.Orders', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Documents', @level2type=N'COLUMN', @level2name=N'OrdersId_FK';
GO
IF OBJECT_ID('[analytics].[Contracts]', 'U') IS NOT NULL DROP TABLE [analytics].[Contracts];
GO
CREATE TABLE [analytics].[Contracts] (
    [ContractsId] bigint IDENTITY(1,1) NOT NULL,
    [Amount_0] decimal(10,4) NOT NULL,
    [EventTimestamp_1] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_2] bit NULL DEFAULT ((0)),
    [CorrelationGuid_3] uniqueidentifier NOT NULL,
    [HashBytes_4] varbinary(max) NULL,
    [PayloadXml_5] xml NULL,
    [StatusCode_6] int NOT NULL,
    [Col_8] bigint NULL,
    [Name_8] nvarchar(100) NULL,
    [EntriesId_FK] uniqueidentifier NULL,
    CONSTRAINT [PK_analytics_Contracts] PRIMARY KEY CLUSTERED ([ContractsId] ASC),
    CONSTRAINT [CK_analytics_Contracts_PositiveStatus] CHECK ([Name_8] IS NULL OR [Amount_0] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Contracts', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Contracts', @level2type=N'COLUMN', @level2name=N'ContractsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Flag_2 for Contracts', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Contracts', @level2type=N'COLUMN', @level2name=N'Flag_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_8 for Contracts', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Contracts', @level2type=N'COLUMN', @level2name=N'Col_8';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to analytics.Entries', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Contracts', @level2type=N'COLUMN', @level2name=N'EntriesId_FK';
GO
IF OBJECT_ID('[analytics].[Shipments]', 'U') IS NOT NULL DROP TABLE [analytics].[Shipments];
GO
CREATE TABLE [analytics].[Shipments] (
    [ShipmentsId] int IDENTITY(1,1) NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [IsActive] bit NULL DEFAULT ((0)),
    [CorrelationGuid_2] uniqueidentifier NULL,
    [HashBytes_3] varbinary(max) NOT NULL,
    [PayloadXml_4] xml NULL,
    [StatusCode_5] int NULL,
    [Col_7] bigint NOT NULL,
    [Name_7] nvarchar(100) NULL,
    [Col_9] nvarchar(255) NULL,
    [Col_10] nvarchar(max) NOT NULL,
    CONSTRAINT [PK_analytics_Shipments] PRIMARY KEY CLUSTERED ([ShipmentsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute IsActive for Shipments', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Shipments', @level2type=N'COLUMN', @level2name=N'IsActive';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_7 for Shipments', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Shipments', @level2type=N'COLUMN', @level2name=N'Col_7';
GO
IF OBJECT_ID('[analytics].[Parcels]', 'U') IS NOT NULL DROP TABLE [analytics].[Parcels];
GO
CREATE TABLE [analytics].[Parcels] (
    [ParcelsId] int IDENTITY(1,1) NOT NULL,
    [Flag_0] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_1] uniqueidentifier NULL,
    [HashBytes_2] varbinary(max) NULL,
    [PayloadXml_3] xml NOT NULL,
    [StatusCode_4] int NULL,
    [Col_6] bigint NULL,
    [Name_6] nvarchar(100) NOT NULL,
    [Col_8] nvarchar(255) NULL,
    [Col_9] nvarchar(max) NULL,
    [Col_10] varchar(50) NOT NULL,
    [Col_11] varchar(max) NULL,
    [OrdersId_FK] int NULL,
    [ParentParcelsId] int NULL,
    CONSTRAINT [PK_analytics_Parcels] PRIMARY KEY CLUSTERED ([ParcelsId] ASC),
    CONSTRAINT [UQ_analytics_Parcels_Flag_0] UNIQUE ([Flag_0] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for analytics.Parcels', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Parcels';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Parcels', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Parcels', @level2type=N'COLUMN', @level2name=N'ParcelsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Flag_0 for Parcels', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Parcels', @level2type=N'COLUMN', @level2name=N'Flag_0';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_6 for Parcels', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Parcels', @level2type=N'COLUMN', @level2name=N'Col_6';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_11 for Parcels', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Parcels', @level2type=N'COLUMN', @level2name=N'Col_11';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to analytics.Orders', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Parcels', @level2type=N'COLUMN', @level2name=N'OrdersId_FK';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Hierarchical self-reference in Parcels', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Parcels', @level2type=N'COLUMN', @level2name=N'ParentParcelsId';
GO
IF OBJECT_ID('[analytics].[Adjustments]', 'U') IS NOT NULL DROP TABLE [analytics].[Adjustments];
GO
CREATE TABLE [analytics].[Adjustments] (
    [AdjustmentsId] int IDENTITY(1,1) NOT NULL,
    [CorrelationGuid_0] uniqueidentifier NOT NULL,
    [HashBytes_1] varbinary(max) NULL,
    [PayloadXml_2] xml NULL,
    [StatusCode_3] int NOT NULL,
    [Col_5] bigint NULL,
    [Name_5] nvarchar(100) NULL,
    [Col_7] nvarchar(255) NOT NULL,
    [Col_8] nvarchar(max) NULL,
    [Col_9] varchar(50) NULL,
    [Col_10] varchar(max) NOT NULL,
    [Amount_10] decimal(18,2) NULL,
    [Amount_11] decimal(10,4) NULL,
    [BatchesId_FK] int NULL,
    CONSTRAINT [PK_analytics_Adjustments] PRIMARY KEY CLUSTERED ([AdjustmentsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for analytics.Adjustments', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Adjustments';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_5 for Adjustments', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Adjustments', @level2type=N'COLUMN', @level2name=N'Col_5';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_10 for Adjustments', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Adjustments', @level2type=N'COLUMN', @level2name=N'Col_10';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to analytics.Batches', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Adjustments', @level2type=N'COLUMN', @level2name=N'BatchesId_FK';
GO
IF OBJECT_ID('[analytics].[Allocations]', 'U') IS NOT NULL DROP TABLE [analytics].[Allocations];
GO
CREATE TABLE [analytics].[Allocations] (
    [AllocationsId] bigint IDENTITY(1,1) NOT NULL,
    [HashBytes_0] varbinary(max) NOT NULL,
    [PayloadXml_1] xml NULL,
    [StatusCode_2] int NULL,
    [Col_4] bigint NOT NULL,
    [Name_4] nvarchar(100) NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[AllocationsId])) PERSISTED,
    CONSTRAINT [PK_analytics_Allocations] PRIMARY KEY CLUSTERED ([AllocationsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Allocations', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Allocations', @level2type=N'COLUMN', @level2name=N'AllocationsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_4 for Allocations', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Allocations', @level2type=N'COLUMN', @level2name=N'Col_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Allocations', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
IF OBJECT_ID('[analytics].[Schedules]', 'U') IS NOT NULL DROP TABLE [analytics].[Schedules];
GO
CREATE TABLE [analytics].[Schedules] (
    [SchedulesId] uniqueidentifier NOT NULL DEFAULT (newsequentialid()),
    [PayloadXml_0] xml NOT NULL,
    [StatusCode_1] int NULL,
    [Col_3] bigint NULL,
    [Name_3] nvarchar(100) NOT NULL,
    [Col_5] nvarchar(255) NULL,
    [Col_6] nvarchar(max) NULL,
    [EntriesId_FK] uniqueidentifier NULL,
    CONSTRAINT [PK_analytics_Schedules] PRIMARY KEY CLUSTERED ([SchedulesId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_3 for Schedules', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Schedules', @level2type=N'COLUMN', @level2name=N'Col_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to analytics.Entries', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Schedules', @level2type=N'COLUMN', @level2name=N'EntriesId_FK';
GO
IF OBJECT_ID('[analytics].[Metrics]', 'U') IS NOT NULL DROP TABLE [analytics].[Metrics];
GO
CREATE TABLE [analytics].[Metrics] (
    [MetricsId] int IDENTITY(1,1) NOT NULL,
    [StatusCode_0] int NOT NULL,
    [Col_2] bigint NULL,
    [Name_2] nvarchar(100) NULL,
    [Col_4] nvarchar(255) NOT NULL,
    [Col_5] nvarchar(max) NULL,
    [Col_6] varchar(50) NULL,
    [Col_7] varchar(max) NOT NULL,
    [OrdersId_FK] int NULL,
    CONSTRAINT [PK_analytics_Metrics] PRIMARY KEY CLUSTERED ([MetricsId] ASC),
    CONSTRAINT [CK_analytics_Metrics_PositiveStatus] CHECK ([Col_7] IS NULL OR [StatusCode_0] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Metrics', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Metrics', @level2type=N'COLUMN', @level2name=N'MetricsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_2 for Metrics', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Metrics', @level2type=N'COLUMN', @level2name=N'Col_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_7 for Metrics', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Metrics', @level2type=N'COLUMN', @level2name=N'Col_7';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to analytics.Orders', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Metrics', @level2type=N'COLUMN', @level2name=N'OrdersId_FK';
GO
IF OBJECT_ID('[analytics].[Parameters]', 'U') IS NOT NULL DROP TABLE [analytics].[Parameters];
GO
CREATE TABLE [analytics].[Parameters] (
    [ParametersId] int IDENTITY(1,1) NOT NULL,
    [Col_1] bigint NOT NULL,
    [Name_1] nvarchar(100) NULL,
    [Col_3] nvarchar(255) NULL,
    [Col_4] nvarchar(max) NOT NULL,
    [Col_5] varchar(50) NULL,
    [Col_6] varchar(max) NULL,
    [Amount_6] decimal(18,2) NOT NULL,
    [Amount_7] decimal(10,4) NULL,
    CONSTRAINT [PK_analytics_Parameters] PRIMARY KEY CLUSTERED ([ParametersId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for analytics.Parameters', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Parameters';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_1 for Parameters', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Parameters', @level2type=N'COLUMN', @level2name=N'Col_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_6 for Parameters', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Parameters', @level2type=N'COLUMN', @level2name=N'Col_6';
GO
IF OBJECT_ID('[analytics].[Settings]', 'U') IS NOT NULL DROP TABLE [analytics].[Settings];
GO
CREATE TABLE [analytics].[Settings] (
    [SettingsId] bigint IDENTITY(1,1) NOT NULL,
    [Name_0] nvarchar(100) NOT NULL,
    [Col_2] nvarchar(255) NULL,
    [Col_3] nvarchar(max) NULL,
    [Col_4] varchar(50) NOT NULL,
    [Col_5] varchar(max) NULL,
    [Amount_5] decimal(18,2) NULL,
    [Amount_6] decimal(10,4) NOT NULL,
    [EventTimestamp_7] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_8] bit NULL DEFAULT ((0)),
    [EntriesId_FK] uniqueidentifier NULL,
    CONSTRAINT [PK_analytics_Settings] PRIMARY KEY CLUSTERED ([SettingsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for analytics.Settings', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Settings';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Settings', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Settings', @level2type=N'COLUMN', @level2name=N'SettingsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_5 for Settings', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Settings', @level2type=N'COLUMN', @level2name=N'Col_5';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to analytics.Entries', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Settings', @level2type=N'COLUMN', @level2name=N'EntriesId_FK';
GO
IF OBJECT_ID('[analytics].[Snapshots]', 'U') IS NOT NULL DROP TABLE [analytics].[Snapshots];
GO
CREATE TABLE [analytics].[Snapshots] (
    [SnapshotsId] int IDENTITY(1,1) NOT NULL,
    [Col_1] nvarchar(255) NOT NULL,
    [Col_2] nvarchar(max) NULL,
    [Col_3] varchar(50) NULL,
    [Col_4] varchar(max) NOT NULL,
    [Amount_4] decimal(18,2) NULL,
    [Amount_5] decimal(10,4) NULL,
    [EventTimestamp_6] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [Flag_7] bit NULL DEFAULT ((0)),
    [CorrelationGuid_8] uniqueidentifier NULL,
    [HashBytes_9] varbinary(max) NOT NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[SnapshotsId])),
    [AllocationsId_FK] bigint NULL,
    CONSTRAINT [PK_analytics_Snapshots] PRIMARY KEY CLUSTERED ([SnapshotsId] ASC),
    CONSTRAINT [UQ_analytics_Snapshots_Col_1] UNIQUE ([Col_1] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_4 for Snapshots', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Snapshots', @level2type=N'COLUMN', @level2name=N'Col_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute CorrelationGuid_8 for Snapshots', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Snapshots', @level2type=N'COLUMN', @level2name=N'CorrelationGuid_8';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Snapshots', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to analytics.Allocations', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Snapshots', @level2type=N'COLUMN', @level2name=N'AllocationsId_FK';
GO
IF OBJECT_ID('[analytics].[Audits]', 'U') IS NOT NULL DROP TABLE [analytics].[Audits];
GO
CREATE TABLE [analytics].[Audits] (
    [AuditsId] int IDENTITY(1,1) NOT NULL,
    [Col_1] nvarchar(max) NOT NULL,
    [Col_2] varchar(50) NULL,
    [Col_3] varchar(max) NULL,
    [Amount_3] decimal(18,2) NOT NULL,
    [Amount_4] decimal(10,4) NULL,
    [EventTimestamp_5] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_6] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_7] uniqueidentifier NULL,
    [HashBytes_8] varbinary(max) NULL,
    [PayloadXml_9] xml NOT NULL,
    [StatusCode_10] int NULL,
    CONSTRAINT [PK_analytics_Audits] PRIMARY KEY CLUSTERED ([AuditsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Audits', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Audits', @level2type=N'COLUMN', @level2name=N'AuditsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_3 for Audits', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Audits', @level2type=N'COLUMN', @level2name=N'Col_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute CorrelationGuid_7 for Audits', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Audits', @level2type=N'COLUMN', @level2name=N'CorrelationGuid_7';
GO
IF OBJECT_ID('[analytics].[Ledgers]', 'U') IS NOT NULL DROP TABLE [analytics].[Ledgers];
GO
CREATE TABLE [analytics].[Ledgers] (
    [LedgersId] int IDENTITY(1,1) NOT NULL,
    [Col_1] varchar(50) NOT NULL,
    [Col_2] varchar(max) NULL,
    [Amount_2] decimal(18,2) NULL,
    [Amount_3] decimal(10,4) NOT NULL,
    [EventTimestamp_4] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_5] bit NULL DEFAULT ((0)),
    [CorrelationGuid_6] uniqueidentifier NOT NULL,
    [HashBytes_7] varbinary(max) NULL,
    [PayloadXml_8] xml NULL,
    [StatusCode_9] int NOT NULL,
    [Col_11] bigint NULL,
    [Name_11] nvarchar(100) NULL,
    [BatchesId_FK] int NULL,
    CONSTRAINT [PK_analytics_Ledgers] PRIMARY KEY CLUSTERED ([LedgersId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_2 for Ledgers', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Ledgers', @level2type=N'COLUMN', @level2name=N'Col_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute CorrelationGuid_6 for Ledgers', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Ledgers', @level2type=N'COLUMN', @level2name=N'CorrelationGuid_6';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Name_11 for Ledgers', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Ledgers', @level2type=N'COLUMN', @level2name=N'Name_11';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to analytics.Batches', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Ledgers', @level2type=N'COLUMN', @level2name=N'BatchesId_FK';
GO
IF OBJECT_ID('[analytics].[Accounts]', 'U') IS NOT NULL DROP TABLE [analytics].[Accounts];
GO
CREATE TABLE [analytics].[Accounts] (
    [AccountsId] bigint IDENTITY(1,1) NOT NULL,
    [Col_1] varchar(max) NOT NULL,
    [Amount_1] decimal(18,2) NULL,
    [Amount_2] decimal(10,4) NULL,
    [EventTimestamp_3] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [Flag_4] bit NULL DEFAULT ((0)),
    [OrdersId_FK] int NULL,
    CONSTRAINT [PK_analytics_Accounts] PRIMARY KEY CLUSTERED ([AccountsId] ASC),
    CONSTRAINT [CK_analytics_Accounts_PositiveStatus] CHECK ([Flag_4] IS NULL OR [Col_1] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for analytics.Accounts', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Accounts';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Accounts', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Accounts', @level2type=N'COLUMN', @level2name=N'AccountsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_1 for Accounts', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Accounts', @level2type=N'COLUMN', @level2name=N'Col_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to analytics.Orders', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Accounts', @level2type=N'COLUMN', @level2name=N'OrdersId_FK';
GO
IF OBJECT_ID('[analytics].[Vouchers]', 'U') IS NOT NULL DROP TABLE [analytics].[Vouchers];
GO
CREATE TABLE [analytics].[Vouchers] (
    [VouchersId] int IDENTITY(1,1) NOT NULL,
    [Amount_0] decimal(18,2) NOT NULL,
    [Amount_1] decimal(10,4) NULL,
    [EventTimestamp_2] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_3] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_4] uniqueidentifier NULL,
    [HashBytes_5] varbinary(max) NULL,
    CONSTRAINT [PK_analytics_Vouchers] PRIMARY KEY CLUSTERED ([VouchersId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for analytics.Vouchers', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Vouchers';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute CorrelationGuid_4 for Vouchers', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Vouchers', @level2type=N'COLUMN', @level2name=N'CorrelationGuid_4';
GO
IF OBJECT_ID('[analytics].[Settlements]', 'U') IS NOT NULL DROP TABLE [analytics].[Settlements];
GO
CREATE TABLE [analytics].[Settlements] (
    [SettlementsId] int IDENTITY(1,1) NOT NULL,
    [Amount_0] decimal(10,4) NOT NULL,
    [EventTimestamp_1] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_2] bit NULL DEFAULT ((0)),
    [CorrelationGuid_3] uniqueidentifier NOT NULL,
    [HashBytes_4] varbinary(max) NULL,
    [PayloadXml_5] xml NULL,
    [StatusCode_6] int NOT NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[SettlementsId])) PERSISTED,
    [BatchesId_FK] int NULL,
    CONSTRAINT [PK_analytics_Settlements] PRIMARY KEY CLUSTERED ([SettlementsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Settlements', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Settlements', @level2type=N'COLUMN', @level2name=N'SettlementsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute CorrelationGuid_3 for Settlements', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Settlements', @level2type=N'COLUMN', @level2name=N'CorrelationGuid_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Settlements', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to analytics.Batches', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Settlements', @level2type=N'COLUMN', @level2name=N'BatchesId_FK';
GO
IF OBJECT_ID('[analytics].[Disputes]', 'U') IS NOT NULL DROP TABLE [analytics].[Disputes];
GO
CREATE TABLE [analytics].[Disputes] (
    [DisputesId] uniqueidentifier NOT NULL DEFAULT (newsequentialid()),
    [CreatedAtUtc] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [IsActive] bit NULL DEFAULT ((0)),
    [CorrelationGuid_2] uniqueidentifier NULL,
    [HashBytes_3] varbinary(max) NOT NULL,
    [PayloadXml_4] xml NULL,
    [StatusCode_5] int NULL,
    [Col_7] bigint NOT NULL,
    [Name_7] nvarchar(100) NULL,
    [ProfilesId_FK] int NULL,
    CONSTRAINT [PK_analytics_Disputes] PRIMARY KEY CLUSTERED ([DisputesId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute CorrelationGuid_2 for Disputes', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Disputes', @level2type=N'COLUMN', @level2name=N'CorrelationGuid_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Name_7 for Disputes', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Disputes', @level2type=N'COLUMN', @level2name=N'Name_7';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to analytics.Profiles', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Disputes', @level2type=N'COLUMN', @level2name=N'ProfilesId_FK';
GO
IF OBJECT_ID('[analytics].[Invoices]', 'U') IS NOT NULL DROP TABLE [analytics].[Invoices];
GO
CREATE TABLE [analytics].[Invoices] (
    [InvoicesId] bigint IDENTITY(1,1) NOT NULL,
    [Flag_0] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_1] uniqueidentifier NULL,
    [HashBytes_2] varbinary(max) NULL,
    [PayloadXml_3] xml NOT NULL,
    [StatusCode_4] int NULL,
    [Col_6] bigint NULL,
    [Name_6] nvarchar(100) NOT NULL,
    [Col_8] nvarchar(255) NULL,
    [Col_9] nvarchar(max) NULL,
    [Cross_inventory_ShipmentsId] uniqueidentifier NULL,
    CONSTRAINT [PK_analytics_Invoices] PRIMARY KEY CLUSTERED ([InvoicesId] ASC),
    CONSTRAINT [UQ_analytics_Invoices_Flag_0] UNIQUE ([Flag_0] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Invoices', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Invoices', @level2type=N'COLUMN', @level2name=N'InvoicesId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute CorrelationGuid_1 for Invoices', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Invoices', @level2type=N'COLUMN', @level2name=N'CorrelationGuid_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Name_6 for Invoices', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Invoices', @level2type=N'COLUMN', @level2name=N'Name_6';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Cross-domain link to inventory.Shipments', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Invoices', @level2type=N'COLUMN', @level2name=N'Cross_inventory_ShipmentsId';
GO
IF OBJECT_ID('[analytics].[Statements]', 'U') IS NOT NULL DROP TABLE [analytics].[Statements];
GO
CREATE TABLE [analytics].[Statements] (
    [StatementsId] int IDENTITY(1,1) NOT NULL,
    [CorrelationGuid_0] uniqueidentifier NOT NULL,
    [HashBytes_1] varbinary(max) NULL,
    [PayloadXml_2] xml NULL,
    [StatusCode_3] int NOT NULL,
    [Col_5] bigint NULL,
    [Name_5] nvarchar(100) NULL,
    [Col_7] nvarchar(255) NOT NULL,
    [Col_8] nvarchar(max) NULL,
    [Col_9] varchar(50) NULL,
    [Col_10] varchar(max) NOT NULL,
    [AccountsId_FK] bigint NULL,
    CONSTRAINT [PK_analytics_Statements] PRIMARY KEY CLUSTERED ([StatementsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for analytics.Statements', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Statements';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute CorrelationGuid_0 for Statements', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Statements', @level2type=N'COLUMN', @level2name=N'CorrelationGuid_0';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Name_5 for Statements', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Statements', @level2type=N'COLUMN', @level2name=N'Name_5';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to analytics.Accounts', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Statements', @level2type=N'COLUMN', @level2name=N'AccountsId_FK';
GO
IF OBJECT_ID('[analytics].[Receipts]', 'U') IS NOT NULL DROP TABLE [analytics].[Receipts];
GO
CREATE TABLE [analytics].[Receipts] (
    [ReceiptsId] int IDENTITY(1,1) NOT NULL,
    [HashBytes_0] varbinary(max) NOT NULL,
    [PayloadXml_1] xml NULL,
    [StatusCode_2] int NULL,
    [Col_4] bigint NOT NULL,
    [Name_4] nvarchar(100) NULL,
    [Col_6] nvarchar(255) NULL,
    [Col_7] nvarchar(max) NOT NULL,
    [Col_8] varchar(50) NULL,
    [Col_9] varchar(max) NULL,
    [Amount_9] decimal(18,2) NOT NULL,
    [Amount_10] decimal(10,4) NULL,
    [EntriesId_FK] uniqueidentifier NULL,
    CONSTRAINT [PK_analytics_Receipts] PRIMARY KEY CLUSTERED ([ReceiptsId] ASC),
    CONSTRAINT [CK_analytics_Receipts_PositiveStatus] CHECK ([Amount_10] IS NULL OR [HashBytes_0] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for analytics.Receipts', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Receipts';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Receipts', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Receipts', @level2type=N'COLUMN', @level2name=N'ReceiptsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Name_4 for Receipts', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Receipts', @level2type=N'COLUMN', @level2name=N'Name_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_9 for Receipts', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Receipts', @level2type=N'COLUMN', @level2name=N'Amount_9';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to analytics.Entries', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Receipts', @level2type=N'COLUMN', @level2name=N'EntriesId_FK';
GO
IF OBJECT_ID('[analytics].[Discounts]', 'U') IS NOT NULL DROP TABLE [analytics].[Discounts];
GO
CREATE TABLE [analytics].[Discounts] (
    [DiscountsId] int IDENTITY(1,1) NOT NULL,
    [PayloadXml_0] xml NOT NULL,
    [StatusCode_1] int NULL,
    [Col_3] bigint NULL,
    [Name_3] nvarchar(100) NOT NULL,
    [Col_5] nvarchar(255) NULL,
    [Col_6] nvarchar(max) NULL,
    [Col_7] varchar(50) NOT NULL,
    [Col_8] varchar(max) NULL,
    [Amount_8] decimal(18,2) NULL,
    [Amount_9] decimal(10,4) NOT NULL,
    [EventTimestamp_10] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_11] bit NULL DEFAULT ((0)),
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[DiscountsId])),
    CONSTRAINT [PK_analytics_Discounts] PRIMARY KEY CLUSTERED ([DiscountsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Name_3 for Discounts', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Discounts', @level2type=N'COLUMN', @level2name=N'Name_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_8 for Discounts', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Discounts', @level2type=N'COLUMN', @level2name=N'Amount_8';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Discounts', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
IF OBJECT_ID('[analytics].[Coupons]', 'U') IS NOT NULL DROP TABLE [analytics].[Coupons];
GO
CREATE TABLE [analytics].[Coupons] (
    [CouponsId] bigint IDENTITY(1,1) NOT NULL,
    [StatusCode_0] int NOT NULL,
    [Col_2] bigint NULL,
    [Name_2] nvarchar(100) NULL,
    [Col_4] nvarchar(255) NOT NULL,
    [Col_5] nvarchar(max) NULL,
    [OrdersId_FK] int NULL,
    CONSTRAINT [PK_analytics_Coupons] PRIMARY KEY CLUSTERED ([CouponsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Coupons', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Coupons', @level2type=N'COLUMN', @level2name=N'CouponsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Name_2 for Coupons', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Coupons', @level2type=N'COLUMN', @level2name=N'Name_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to analytics.Orders', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Coupons', @level2type=N'COLUMN', @level2name=N'OrdersId_FK';
GO
IF OBJECT_ID('[analytics].[Promotions]', 'U') IS NOT NULL DROP TABLE [analytics].[Promotions];
GO
CREATE TABLE [analytics].[Promotions] (
    [PromotionsId] int IDENTITY(1,1) NOT NULL,
    [Col_1] bigint NOT NULL,
    [Name_1] nvarchar(100) NULL,
    [Col_3] nvarchar(255) NULL,
    [Col_4] nvarchar(max) NOT NULL,
    [Col_5] varchar(50) NULL,
    [Col_6] varchar(max) NULL,
    [MetricsId_FK] int NULL,
    CONSTRAINT [PK_analytics_Promotions] PRIMARY KEY CLUSTERED ([PromotionsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Name_1 for Promotions', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Promotions', @level2type=N'COLUMN', @level2name=N'Name_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to analytics.Metrics', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Promotions', @level2type=N'COLUMN', @level2name=N'MetricsId_FK';
GO
IF OBJECT_ID('[analytics].[DataImport_Staging_Temp_2026]', 'U') IS NOT NULL DROP TABLE [analytics].[DataImport_Staging_Temp_2026];
GO
CREATE TABLE [analytics].[DataImport_Staging_Temp_2026] (
    [DataImport_Staging_Temp_2026TenantId] int NOT NULL,
    [DataImport_Staging_Temp_2026Id] bigint NOT NULL,
    [Name_0] nvarchar(100) NOT NULL,
    [Col_2] nvarchar(255) NULL,
    [Col_3] nvarchar(max) NULL,
    [Col_4] varchar(50) NOT NULL,
    [Col_5] varchar(max) NULL,
    [Amount_5] decimal(18,2) NULL,
    [Amount_6] decimal(10,4) NOT NULL,
    CONSTRAINT [PK_analytics_DataImport_Staging_Temp_2026] PRIMARY KEY CLUSTERED ([DataImport_Staging_Temp_2026TenantId] ASC, [DataImport_Staging_Temp_2026Id] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for analytics.DataImport_Staging_Temp_2026', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'DataImport_Staging_Temp_2026';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Tenant partition identifier for DataImport_Staging_Temp_2026', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'DataImport_Staging_Temp_2026', @level2type=N'COLUMN', @level2name=N'DataImport_Staging_Temp_2026TenantId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary identity key for DataImport_Staging_Temp_2026', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'DataImport_Staging_Temp_2026', @level2type=N'COLUMN', @level2name=N'DataImport_Staging_Temp_2026Id';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Name_0 for DataImport_Staging_Temp_2026', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'DataImport_Staging_Temp_2026', @level2type=N'COLUMN', @level2name=N'Name_0';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_5 for DataImport_Staging_Temp_2026', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'DataImport_Staging_Temp_2026', @level2type=N'COLUMN', @level2name=N'Amount_5';
GO
IF OBJECT_ID('[analytics].[Estimates]', 'U') IS NOT NULL DROP TABLE [analytics].[Estimates];
GO
CREATE TABLE [analytics].[Estimates] (
    [EstimatesId] int IDENTITY(1,1) NOT NULL,
    [Col_1] nvarchar(255) NOT NULL,
    [Col_2] nvarchar(max) NULL,
    [Col_3] varchar(50) NULL,
    [Col_4] varchar(max) NOT NULL,
    [Amount_4] decimal(18,2) NULL,
    [Amount_5] decimal(10,4) NULL,
    [EventTimestamp_6] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [Flag_7] bit NULL DEFAULT ((0)),
    [ItemsId_FK] int NULL,
    CONSTRAINT [PK_analytics_Estimates] PRIMARY KEY CLUSTERED ([EstimatesId] ASC),
    CONSTRAINT [UQ_analytics_Estimates_Col_1] UNIQUE ([Col_1] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for analytics.Estimates', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Estimates';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_4 for Estimates', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Estimates', @level2type=N'COLUMN', @level2name=N'Amount_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to analytics.Items', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Estimates', @level2type=N'COLUMN', @level2name=N'ItemsId_FK';
GO
IF OBJECT_ID('[analytics].[Proposals]', 'U') IS NOT NULL DROP TABLE [analytics].[Proposals];
GO
CREATE TABLE [analytics].[Proposals] (
    [ProposalsId] bigint IDENTITY(1,1) NOT NULL,
    [Col_1] nvarchar(max) NOT NULL,
    [Col_2] varchar(50) NULL,
    [Col_3] varchar(max) NULL,
    [Amount_3] decimal(18,2) NOT NULL,
    [Amount_4] decimal(10,4) NULL,
    [EventTimestamp_5] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_6] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_7] uniqueidentifier NULL,
    [HashBytes_8] varbinary(max) NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[ProposalsId])) PERSISTED,
    [AuditsId_FK] int NULL,
    CONSTRAINT [PK_analytics_Proposals] PRIMARY KEY CLUSTERED ([ProposalsId] ASC),
    CONSTRAINT [CK_analytics_Proposals_PositiveStatus] CHECK ([TotalWithTax] IS NULL OR [Col_1] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Proposals', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Proposals', @level2type=N'COLUMN', @level2name=N'ProposalsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_3 for Proposals', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Proposals', @level2type=N'COLUMN', @level2name=N'Amount_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute HashBytes_8 for Proposals', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Proposals', @level2type=N'COLUMN', @level2name=N'HashBytes_8';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Proposals', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to analytics.Audits', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Proposals', @level2type=N'COLUMN', @level2name=N'AuditsId_FK';
GO
IF OBJECT_ID('[analytics].[Suppliers]', 'U') IS NOT NULL DROP TABLE [analytics].[Suppliers];
GO
CREATE TABLE [analytics].[Suppliers] (
    [SuppliersId] uniqueidentifier NOT NULL DEFAULT (newsequentialid()),
    [Col_1] varchar(50) NOT NULL,
    [Col_2] varchar(max) NULL,
    [Amount_2] decimal(18,2) NULL,
    [Amount_3] decimal(10,4) NOT NULL,
    [EventTimestamp_4] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_5] bit NULL DEFAULT ((0)),
    [CorrelationGuid_6] uniqueidentifier NOT NULL,
    [HashBytes_7] varbinary(max) NULL,
    [PayloadXml_8] xml NULL,
    [StatusCode_9] int NOT NULL,
    CONSTRAINT [PK_analytics_Suppliers] PRIMARY KEY CLUSTERED ([SuppliersId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_2 for Suppliers', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Suppliers', @level2type=N'COLUMN', @level2name=N'Amount_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute HashBytes_7 for Suppliers', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Suppliers', @level2type=N'COLUMN', @level2name=N'HashBytes_7';
GO
IF OBJECT_ID('[analytics].[Vendors]', 'U') IS NOT NULL DROP TABLE [analytics].[Vendors];
GO
CREATE TABLE [analytics].[Vendors] (
    [VendorsId] int IDENTITY(1,1) NOT NULL,
    [Col_1] varchar(max) NOT NULL,
    [Amount_1] decimal(18,2) NULL,
    [Amount_2] decimal(10,4) NULL,
    [EventTimestamp_3] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [Flag_4] bit NULL DEFAULT ((0)),
    [CorrelationGuid_5] uniqueidentifier NULL,
    [HashBytes_6] varbinary(max) NOT NULL,
    [PayloadXml_7] xml NULL,
    [StatusCode_8] int NULL,
    [Col_10] bigint NOT NULL,
    [Name_10] nvarchar(100) NULL,
    [StatementsId_FK] int NULL,
    CONSTRAINT [PK_analytics_Vendors] PRIMARY KEY CLUSTERED ([VendorsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Vendors', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Vendors', @level2type=N'COLUMN', @level2name=N'VendorsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_1 for Vendors', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Vendors', @level2type=N'COLUMN', @level2name=N'Amount_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute HashBytes_6 for Vendors', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Vendors', @level2type=N'COLUMN', @level2name=N'HashBytes_6';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to analytics.Statements', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Vendors', @level2type=N'COLUMN', @level2name=N'StatementsId_FK';
GO
IF OBJECT_ID('[analytics].[Customers]', 'U') IS NOT NULL DROP TABLE [analytics].[Customers];
GO
CREATE TABLE [analytics].[Customers] (
    [CustomersId] int IDENTITY(1,1) NOT NULL,
    [Amount_0] decimal(18,2) NOT NULL,
    [Amount_1] decimal(10,4) NULL,
    [EventTimestamp_2] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_3] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_4] uniqueidentifier NULL,
    [HashBytes_5] varbinary(max) NULL,
    [PayloadXml_6] xml NOT NULL,
    [StatusCode_7] int NULL,
    [Col_9] bigint NULL,
    [Name_9] nvarchar(100) NOT NULL,
    [Col_11] nvarchar(255) NULL,
    [Col_12] nvarchar(max) NULL,
    [SchedulesId_FK] uniqueidentifier NULL,
    CONSTRAINT [PK_analytics_Customers] PRIMARY KEY CLUSTERED ([CustomersId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for analytics.Customers', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Customers';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_0 for Customers', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Customers', @level2type=N'COLUMN', @level2name=N'Amount_0';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute HashBytes_5 for Customers', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Customers', @level2type=N'COLUMN', @level2name=N'HashBytes_5';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_11 for Customers', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Customers', @level2type=N'COLUMN', @level2name=N'Col_11';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to analytics.Schedules', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Customers', @level2type=N'COLUMN', @level2name=N'SchedulesId_FK';
GO
IF OBJECT_ID('[analytics].[Partners]', 'U') IS NOT NULL DROP TABLE [analytics].[Partners];
GO
CREATE TABLE [analytics].[Partners] (
    [PartnersId] bigint IDENTITY(1,1) NOT NULL,
    [Amount_0] decimal(10,4) NOT NULL,
    [EventTimestamp_1] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_2] bit NULL DEFAULT ((0)),
    [CorrelationGuid_3] uniqueidentifier NOT NULL,
    [HashBytes_4] varbinary(max) NULL,
    CONSTRAINT [PK_analytics_Partners] PRIMARY KEY CLUSTERED ([PartnersId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for analytics.Partners', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Partners';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Partners', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Partners', @level2type=N'COLUMN', @level2name=N'PartnersId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute HashBytes_4 for Partners', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Partners', @level2type=N'COLUMN', @level2name=N'HashBytes_4';
GO
IF OBJECT_ID('[analytics].[Agents]', 'U') IS NOT NULL DROP TABLE [analytics].[Agents];
GO
CREATE TABLE [analytics].[Agents] (
    [AgentsId] int IDENTITY(1,1) NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [IsActive] bit NULL DEFAULT ((0)),
    [CorrelationGuid_2] uniqueidentifier NULL,
    [HashBytes_3] varbinary(max) NOT NULL,
    [PayloadXml_4] xml NULL,
    [StatusCode_5] int NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[AgentsId])),
    [StatementsId_FK] int NULL,
    CONSTRAINT [PK_analytics_Agents] PRIMARY KEY CLUSTERED ([AgentsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute HashBytes_3 for Agents', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Agents', @level2type=N'COLUMN', @level2name=N'HashBytes_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Agents', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to analytics.Statements', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Agents', @level2type=N'COLUMN', @level2name=N'StatementsId_FK';
GO
IF OBJECT_ID('[analytics].[Notifications]', 'U') IS NOT NULL DROP TABLE [analytics].[Notifications];
GO
CREATE TABLE [analytics].[Notifications] (
    [NotificationsId] int IDENTITY(1,1) NOT NULL,
    [Flag_0] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_1] uniqueidentifier NULL,
    [HashBytes_2] varbinary(max) NULL,
    [PayloadXml_3] xml NOT NULL,
    [StatusCode_4] int NULL,
    [Col_6] bigint NULL,
    [Name_6] nvarchar(100) NOT NULL,
    [MetricsId_FK] int NULL,
    CONSTRAINT [PK_analytics_Notifications] PRIMARY KEY CLUSTERED ([NotificationsId] ASC),
    CONSTRAINT [UQ_analytics_Notifications_Flag_0] UNIQUE ([Flag_0] ASC),
    CONSTRAINT [CK_analytics_Notifications_PositiveStatus] CHECK ([Name_6] IS NULL OR [Flag_0] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Notifications', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Notifications', @level2type=N'COLUMN', @level2name=N'NotificationsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute HashBytes_2 for Notifications', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Notifications', @level2type=N'COLUMN', @level2name=N'HashBytes_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to analytics.Metrics', @level0type=N'SCHEMA', @level0name=N'analytics', @level1type=N'TABLE', @level1name=N'Notifications', @level2type=N'COLUMN', @level2name=N'MetricsId_FK';
GO
IF OBJECT_ID('[compliance].[Orders]', 'U') IS NOT NULL DROP TABLE [compliance].[Orders];
GO
CREATE TABLE [compliance].[Orders] (
    [OrdersId] int IDENTITY(1,1) NOT NULL,
    [CorrelationGuid_0] uniqueidentifier NOT NULL,
    [HashBytes_1] varbinary(max) NULL,
    [PayloadXml_2] xml NULL,
    [StatusCode_3] int NOT NULL,
    [Col_5] bigint NULL,
    [Name_5] nvarchar(100) NULL,
    [Col_7] nvarchar(255) NOT NULL,
    [Col_8] nvarchar(max) NULL,
    CONSTRAINT [PK_compliance_Orders] PRIMARY KEY CLUSTERED ([OrdersId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute HashBytes_1 for Orders', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Orders', @level2type=N'COLUMN', @level2name=N'HashBytes_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_7 for Orders', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Orders', @level2type=N'COLUMN', @level2name=N'Col_7';
GO
IF OBJECT_ID('[compliance].[Items]', 'U') IS NOT NULL DROP TABLE [compliance].[Items];
GO
CREATE TABLE [compliance].[Items] (
    [ItemsId] bigint IDENTITY(1,1) NOT NULL,
    [HashBytes_0] varbinary(max) NOT NULL,
    [PayloadXml_1] xml NULL,
    [StatusCode_2] int NULL,
    [Col_4] bigint NOT NULL,
    [Name_4] nvarchar(100) NULL,
    [Col_6] nvarchar(255) NULL,
    [Col_7] nvarchar(max) NOT NULL,
    [Col_8] varchar(50) NULL,
    [Col_9] varchar(max) NULL,
    [OrdersId_FK] int NULL,
    [ParentItemsId] bigint NULL,
    CONSTRAINT [PK_compliance_Items] PRIMARY KEY CLUSTERED ([ItemsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for compliance.Items', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Items';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Items', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Items', @level2type=N'COLUMN', @level2name=N'ItemsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute HashBytes_0 for Items', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Items', @level2type=N'COLUMN', @level2name=N'HashBytes_0';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_6 for Items', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Items', @level2type=N'COLUMN', @level2name=N'Col_6';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to compliance.Orders', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Items', @level2type=N'COLUMN', @level2name=N'OrdersId_FK';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Hierarchical self-reference in Items', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Items', @level2type=N'COLUMN', @level2name=N'ParentItemsId';
GO
IF OBJECT_ID('[compliance].[Transactions]', 'U') IS NOT NULL DROP TABLE [compliance].[Transactions];
GO
CREATE TABLE [compliance].[Transactions] (
    [TransactionsId] int IDENTITY(1,1) NOT NULL,
    [PayloadXml_0] xml NOT NULL,
    [StatusCode_1] int NULL,
    [Col_3] bigint NULL,
    [Name_3] nvarchar(100) NOT NULL,
    [Col_5] nvarchar(255) NULL,
    [Col_6] nvarchar(max) NULL,
    [Col_7] varchar(50) NOT NULL,
    [Col_8] varchar(max) NULL,
    [Amount_8] decimal(18,2) NULL,
    [Amount_9] decimal(10,4) NOT NULL,
    [ItemsId_FK] bigint NULL,
    CONSTRAINT [PK_compliance_Transactions] PRIMARY KEY CLUSTERED ([TransactionsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for compliance.Transactions', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Transactions';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_5 for Transactions', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Transactions', @level2type=N'COLUMN', @level2name=N'Col_5';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_9 for Transactions', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Transactions', @level2type=N'COLUMN', @level2name=N'Amount_9';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to compliance.Items', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Transactions', @level2type=N'COLUMN', @level2name=N'ItemsId_FK';
GO
IF OBJECT_ID('[compliance].[Batches]', 'U') IS NOT NULL DROP TABLE [compliance].[Batches];
GO
CREATE TABLE [compliance].[Batches] (
    [BatchesId] int IDENTITY(1,1) NOT NULL,
    [StatusCode_0] int NOT NULL,
    [Col_2] bigint NULL,
    [Name_2] nvarchar(100) NULL,
    [Col_4] nvarchar(255) NOT NULL,
    [Col_5] nvarchar(max) NULL,
    [Col_6] varchar(50) NULL,
    [Col_7] varchar(max) NOT NULL,
    [Amount_7] decimal(18,2) NULL,
    [Amount_8] decimal(10,4) NULL,
    [EventTimestamp_9] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [Flag_10] bit NULL DEFAULT ((0)),
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[BatchesId])) PERSISTED,
    CONSTRAINT [PK_compliance_Batches] PRIMARY KEY CLUSTERED ([BatchesId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Batches', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Batches', @level2type=N'COLUMN', @level2name=N'BatchesId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_4 for Batches', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Batches', @level2type=N'COLUMN', @level2name=N'Col_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_8 for Batches', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Batches', @level2type=N'COLUMN', @level2name=N'Amount_8';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Batches', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
IF OBJECT_ID('[compliance].[Categories]', 'U') IS NOT NULL DROP TABLE [compliance].[Categories];
GO
CREATE TABLE [compliance].[Categories] (
    [CategoriesId] uniqueidentifier NOT NULL DEFAULT (newsequentialid()),
    [Col_1] bigint NOT NULL,
    [Name_1] nvarchar(100) NULL,
    [Col_3] nvarchar(255) NULL,
    [Col_4] nvarchar(max) NOT NULL,
    [Col_5] varchar(50) NULL,
    [Col_6] varchar(max) NULL,
    [Amount_6] decimal(18,2) NOT NULL,
    [Amount_7] decimal(10,4) NULL,
    [EventTimestamp_8] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_9] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_10] uniqueidentifier NULL,
    [HashBytes_11] varbinary(max) NULL,
    [BatchesId_FK] int NULL,
    CONSTRAINT [PK_compliance_Categories] PRIMARY KEY CLUSTERED ([CategoriesId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_3 for Categories', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Categories', @level2type=N'COLUMN', @level2name=N'Col_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_7 for Categories', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Categories', @level2type=N'COLUMN', @level2name=N'Amount_7';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to compliance.Batches', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Categories', @level2type=N'COLUMN', @level2name=N'BatchesId_FK';
GO
IF OBJECT_ID('[compliance].[Entries]', 'U') IS NOT NULL DROP TABLE [compliance].[Entries];
GO
CREATE TABLE [compliance].[Entries] (
    [EntriesId] bigint IDENTITY(1,1) NOT NULL,
    [Name_0] nvarchar(100) NOT NULL,
    [Col_2] nvarchar(255) NULL,
    [Col_3] nvarchar(max) NULL,
    [Col_4] varchar(50) NOT NULL,
    [Col_5] varchar(max) NULL,
    [CategoriesId_FK] uniqueidentifier NULL,
    CONSTRAINT [PK_compliance_Entries] PRIMARY KEY CLUSTERED ([EntriesId] ASC),
    CONSTRAINT [CK_compliance_Entries_PositiveStatus] CHECK ([Col_5] IS NULL OR [Name_0] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Entries', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Entries', @level2type=N'COLUMN', @level2name=N'EntriesId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_2 for Entries', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Entries', @level2type=N'COLUMN', @level2name=N'Col_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to compliance.Categories', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Entries', @level2type=N'COLUMN', @level2name=N'CategoriesId_FK';
GO
IF OBJECT_ID('[compliance].[Records]', 'U') IS NOT NULL DROP TABLE [compliance].[Records];
GO
CREATE TABLE [compliance].[Records] (
    [RecordsId] int IDENTITY(1,1) NOT NULL,
    [Col_1] nvarchar(255) NOT NULL,
    [Col_2] nvarchar(max) NULL,
    [Col_3] varchar(50) NULL,
    [Col_4] varchar(max) NOT NULL,
    [Amount_4] decimal(18,2) NULL,
    [Amount_5] decimal(10,4) NULL,
    CONSTRAINT [PK_compliance_Records] PRIMARY KEY CLUSTERED ([RecordsId] ASC),
    CONSTRAINT [UQ_compliance_Records_Col_1] UNIQUE ([Col_1] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for compliance.Records', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Records';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_1 for Records', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Records', @level2type=N'COLUMN', @level2name=N'Col_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_5 for Records', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Records', @level2type=N'COLUMN', @level2name=N'Amount_5';
GO
IF OBJECT_ID('[compliance].[Events]', 'U') IS NOT NULL DROP TABLE [compliance].[Events];
GO
CREATE TABLE [compliance].[Events] (
    [EventsId] int IDENTITY(1,1) NOT NULL,
    [Col_1] nvarchar(max) NOT NULL,
    [Col_2] varchar(50) NULL,
    [Col_3] varchar(max) NULL,
    [Amount_3] decimal(18,2) NOT NULL,
    [Amount_4] decimal(10,4) NULL,
    [EventTimestamp_5] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_6] bit NOT NULL DEFAULT ((0)),
    [CategoriesId_FK] uniqueidentifier NULL,
    CONSTRAINT [PK_compliance_Events] PRIMARY KEY CLUSTERED ([EventsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for compliance.Events', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Events';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Events', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Events', @level2type=N'COLUMN', @level2name=N'EventsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_4 for Events', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Events', @level2type=N'COLUMN', @level2name=N'Amount_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to compliance.Categories', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Events', @level2type=N'COLUMN', @level2name=N'CategoriesId_FK';
GO
IF OBJECT_ID('[compliance].[Profiles]', 'U') IS NOT NULL DROP TABLE [compliance].[Profiles];
GO
CREATE TABLE [compliance].[Profiles] (
    [ProfilesId] int IDENTITY(1,1) NOT NULL,
    [Col_1] varchar(50) NOT NULL,
    [Col_2] varchar(max) NULL,
    [Amount_2] decimal(18,2) NULL,
    [Amount_3] decimal(10,4) NOT NULL,
    [EventTimestamp_4] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_5] bit NULL DEFAULT ((0)),
    [CorrelationGuid_6] uniqueidentifier NOT NULL,
    [HashBytes_7] varbinary(max) NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[ProfilesId])),
    [BatchesId_FK] int NULL,
    CONSTRAINT [PK_compliance_Profiles] PRIMARY KEY CLUSTERED ([ProfilesId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_3 for Profiles', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Profiles', @level2type=N'COLUMN', @level2name=N'Amount_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Profiles', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to compliance.Batches', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Profiles', @level2type=N'COLUMN', @level2name=N'BatchesId_FK';
GO
IF OBJECT_ID('[compliance].[Documents]', 'U') IS NOT NULL DROP TABLE [compliance].[Documents];
GO
CREATE TABLE [compliance].[Documents] (
    [DocumentsId] bigint IDENTITY(1,1) NOT NULL,
    [Col_1] varchar(max) NOT NULL,
    [Amount_1] decimal(18,2) NULL,
    [Amount_2] decimal(10,4) NULL,
    [EventTimestamp_3] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [Flag_4] bit NULL DEFAULT ((0)),
    [CorrelationGuid_5] uniqueidentifier NULL,
    [HashBytes_6] varbinary(max) NOT NULL,
    [PayloadXml_7] xml NULL,
    [StatusCode_8] int NULL,
    CONSTRAINT [PK_compliance_Documents] PRIMARY KEY CLUSTERED ([DocumentsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Documents', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Documents', @level2type=N'COLUMN', @level2name=N'DocumentsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_2 for Documents', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Documents', @level2type=N'COLUMN', @level2name=N'Amount_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute PayloadXml_7 for Documents', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Documents', @level2type=N'COLUMN', @level2name=N'PayloadXml_7';
GO
IF OBJECT_ID('[compliance].[Contracts]', 'U') IS NOT NULL DROP TABLE [compliance].[Contracts];
GO
CREATE TABLE [compliance].[Contracts] (
    [ContractsId] int IDENTITY(1,1) NOT NULL,
    [Amount_0] decimal(18,2) NOT NULL,
    [Amount_1] decimal(10,4) NULL,
    [EventTimestamp_2] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_3] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_4] uniqueidentifier NULL,
    [HashBytes_5] varbinary(max) NULL,
    [PayloadXml_6] xml NOT NULL,
    [StatusCode_7] int NULL,
    [Col_9] bigint NULL,
    [Name_9] nvarchar(100) NOT NULL,
    [DocumentsId_FK] bigint NULL,
    CONSTRAINT [PK_compliance_Contracts] PRIMARY KEY CLUSTERED ([ContractsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_1 for Contracts', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Contracts', @level2type=N'COLUMN', @level2name=N'Amount_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute PayloadXml_6 for Contracts', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Contracts', @level2type=N'COLUMN', @level2name=N'PayloadXml_6';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to compliance.Documents', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Contracts', @level2type=N'COLUMN', @level2name=N'DocumentsId_FK';
GO
IF OBJECT_ID('[compliance].[Shipments]', 'U') IS NOT NULL DROP TABLE [compliance].[Shipments];
GO
CREATE TABLE [compliance].[Shipments] (
    [ShipmentsId] int IDENTITY(1,1) NOT NULL,
    [Amount_0] decimal(10,4) NOT NULL,
    [EventTimestamp_1] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_2] bit NULL DEFAULT ((0)),
    [CorrelationGuid_3] uniqueidentifier NOT NULL,
    [HashBytes_4] varbinary(max) NULL,
    [PayloadXml_5] xml NULL,
    [StatusCode_6] int NOT NULL,
    [Col_8] bigint NULL,
    [Name_8] nvarchar(100) NULL,
    [Col_10] nvarchar(255) NOT NULL,
    [Col_11] nvarchar(max) NULL,
    [ProfilesId_FK] int NULL,
    CONSTRAINT [PK_compliance_Shipments] PRIMARY KEY CLUSTERED ([ShipmentsId] ASC),
    CONSTRAINT [CK_compliance_Shipments_PositiveStatus] CHECK ([Col_11] IS NULL OR [Amount_0] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for compliance.Shipments', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Shipments';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Shipments', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Shipments', @level2type=N'COLUMN', @level2name=N'ShipmentsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Amount_0 for Shipments', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Shipments', @level2type=N'COLUMN', @level2name=N'Amount_0';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute PayloadXml_5 for Shipments', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Shipments', @level2type=N'COLUMN', @level2name=N'PayloadXml_5';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_11 for Shipments', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Shipments', @level2type=N'COLUMN', @level2name=N'Col_11';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to compliance.Profiles', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Shipments', @level2type=N'COLUMN', @level2name=N'ProfilesId_FK';
GO
IF OBJECT_ID('[compliance].[Parcels]', 'U') IS NOT NULL DROP TABLE [compliance].[Parcels];
GO
CREATE TABLE [compliance].[Parcels] (
    [ParcelsId] int IDENTITY(1,1) NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [IsActive] bit NULL DEFAULT ((0)),
    [CorrelationGuid_2] uniqueidentifier NULL,
    [HashBytes_3] varbinary(max) NOT NULL,
    [PayloadXml_4] xml NULL,
    [StatusCode_5] int NULL,
    [Col_7] bigint NOT NULL,
    [Name_7] nvarchar(100) NULL,
    [Col_9] nvarchar(255) NULL,
    [Col_10] nvarchar(max) NOT NULL,
    [Col_11] varchar(50) NULL,
    [Col_12] varchar(max) NULL,
    CONSTRAINT [PK_compliance_Parcels] PRIMARY KEY CLUSTERED ([ParcelsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for compliance.Parcels', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Parcels';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute PayloadXml_4 for Parcels', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Parcels', @level2type=N'COLUMN', @level2name=N'PayloadXml_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_10 for Parcels', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Parcels', @level2type=N'COLUMN', @level2name=N'Col_10';
GO
IF OBJECT_ID('[compliance].[Adjustments]', 'U') IS NOT NULL DROP TABLE [compliance].[Adjustments];
GO
CREATE TABLE [compliance].[Adjustments] (
    [AdjustmentsId] bigint IDENTITY(1,1) NOT NULL,
    [Flag_0] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_1] uniqueidentifier NULL,
    [HashBytes_2] varbinary(max) NULL,
    [PayloadXml_3] xml NOT NULL,
    [StatusCode_4] int NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[AdjustmentsId])) PERSISTED,
    [CategoriesId_FK] uniqueidentifier NULL,
    CONSTRAINT [PK_compliance_Adjustments] PRIMARY KEY CLUSTERED ([AdjustmentsId] ASC),
    CONSTRAINT [UQ_compliance_Adjustments_Flag_0] UNIQUE ([Flag_0] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Adjustments', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Adjustments', @level2type=N'COLUMN', @level2name=N'AdjustmentsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute PayloadXml_3 for Adjustments', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Adjustments', @level2type=N'COLUMN', @level2name=N'PayloadXml_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Adjustments', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to compliance.Categories', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Adjustments', @level2type=N'COLUMN', @level2name=N'CategoriesId_FK';
GO
IF OBJECT_ID('[compliance].[Allocations]', 'U') IS NOT NULL DROP TABLE [compliance].[Allocations];
GO
CREATE TABLE [compliance].[Allocations] (
    [AllocationsId] uniqueidentifier NOT NULL DEFAULT (newsequentialid()),
    [CorrelationGuid_0] uniqueidentifier NOT NULL,
    [HashBytes_1] varbinary(max) NULL,
    [PayloadXml_2] xml NULL,
    [StatusCode_3] int NOT NULL,
    [Col_5] bigint NULL,
    [Name_5] nvarchar(100) NULL,
    [ShipmentsId_FK] int NULL,
    CONSTRAINT [PK_compliance_Allocations] PRIMARY KEY CLUSTERED ([AllocationsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute PayloadXml_2 for Allocations', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Allocations', @level2type=N'COLUMN', @level2name=N'PayloadXml_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to compliance.Shipments', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Allocations', @level2type=N'COLUMN', @level2name=N'ShipmentsId_FK';
GO
IF OBJECT_ID('[compliance].[Schedules]', 'U') IS NOT NULL DROP TABLE [compliance].[Schedules];
GO
CREATE TABLE [compliance].[Schedules] (
    [SchedulesId] int IDENTITY(1,1) NOT NULL,
    [HashBytes_0] varbinary(max) NOT NULL,
    [PayloadXml_1] xml NULL,
    [StatusCode_2] int NULL,
    [Col_4] bigint NOT NULL,
    [Name_4] nvarchar(100) NULL,
    [Col_6] nvarchar(255) NULL,
    [Col_7] nvarchar(max) NOT NULL,
    CONSTRAINT [PK_compliance_Schedules] PRIMARY KEY CLUSTERED ([SchedulesId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Schedules', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Schedules', @level2type=N'COLUMN', @level2name=N'SchedulesId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute PayloadXml_1 for Schedules', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Schedules', @level2type=N'COLUMN', @level2name=N'PayloadXml_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_7 for Schedules', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Schedules', @level2type=N'COLUMN', @level2name=N'Col_7';
GO
IF OBJECT_ID('[compliance].[Metrics]', 'U') IS NOT NULL DROP TABLE [compliance].[Metrics];
GO
CREATE TABLE [compliance].[Metrics] (
    [MetricsTenantId] int NOT NULL,
    [MetricsId] bigint NOT NULL,
    [PayloadXml_0] xml NOT NULL,
    [StatusCode_1] int NULL,
    [Col_3] bigint NULL,
    [Name_3] nvarchar(100) NOT NULL,
    [Col_5] nvarchar(255) NULL,
    [Col_6] nvarchar(max) NULL,
    [Col_7] varchar(50) NOT NULL,
    [Col_8] varchar(max) NULL,
    [ShipmentsId_FK] int NULL,
    CONSTRAINT [PK_compliance_Metrics] PRIMARY KEY CLUSTERED ([MetricsTenantId] ASC, [MetricsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for compliance.Metrics', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Metrics';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute PayloadXml_0 for Metrics', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Metrics', @level2type=N'COLUMN', @level2name=N'PayloadXml_0';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_6 for Metrics', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Metrics', @level2type=N'COLUMN', @level2name=N'Col_6';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to compliance.Shipments', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Metrics', @level2type=N'COLUMN', @level2name=N'ShipmentsId_FK';
GO
IF OBJECT_ID('[compliance].[Parameters]', 'U') IS NOT NULL DROP TABLE [compliance].[Parameters];
GO
CREATE TABLE [compliance].[Parameters] (
    [ParametersId] bigint IDENTITY(1,1) NOT NULL,
    [StatusCode_0] int NOT NULL,
    [Col_2] bigint NULL,
    [Name_2] nvarchar(100) NULL,
    [Col_4] nvarchar(255) NOT NULL,
    [Col_5] nvarchar(max) NULL,
    [Col_6] varchar(50) NULL,
    [Col_7] varchar(max) NOT NULL,
    [Amount_7] decimal(18,2) NULL,
    [Amount_8] decimal(10,4) NULL,
    [ParcelsId_FK] int NULL,
    CONSTRAINT [PK_compliance_Parameters] PRIMARY KEY CLUSTERED ([ParametersId] ASC),
    CONSTRAINT [CK_compliance_Parameters_PositiveStatus] CHECK ([Amount_8] IS NULL OR [StatusCode_0] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for compliance.Parameters', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Parameters';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Parameters', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Parameters', @level2type=N'COLUMN', @level2name=N'ParametersId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_5 for Parameters', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Parameters', @level2type=N'COLUMN', @level2name=N'Col_5';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to compliance.Parcels', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Parameters', @level2type=N'COLUMN', @level2name=N'ParcelsId_FK';
GO
IF OBJECT_ID('[compliance].[Settings]', 'U') IS NOT NULL DROP TABLE [compliance].[Settings];
GO
CREATE TABLE [compliance].[Settings] (
    [SettingsId] int IDENTITY(1,1) NOT NULL,
    [Col_1] bigint NOT NULL,
    [Name_1] nvarchar(100) NULL,
    [Col_3] nvarchar(255) NULL,
    [Col_4] nvarchar(max) NOT NULL,
    [Col_5] varchar(50) NULL,
    [Col_6] varchar(max) NULL,
    [Amount_6] decimal(18,2) NOT NULL,
    [Amount_7] decimal(10,4) NULL,
    [EventTimestamp_8] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_9] bit NOT NULL DEFAULT ((0)),
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[SettingsId])),
    [Cross_inventory_EntriesId] int NULL,
    CONSTRAINT [PK_compliance_Settings] PRIMARY KEY CLUSTERED ([SettingsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_4 for Settings', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Settings', @level2type=N'COLUMN', @level2name=N'Col_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute EventTimestamp_8 for Settings', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Settings', @level2type=N'COLUMN', @level2name=N'EventTimestamp_8';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Settings', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Cross-domain link to inventory.Entries', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Settings', @level2type=N'COLUMN', @level2name=N'Cross_inventory_EntriesId';
GO
IF OBJECT_ID('[compliance].[Snapshots]', 'U') IS NOT NULL DROP TABLE [compliance].[Snapshots];
GO
CREATE TABLE [compliance].[Snapshots] (
    [SnapshotsId] int IDENTITY(1,1) NOT NULL,
    [Name_0] nvarchar(100) NOT NULL,
    [Col_2] nvarchar(255) NULL,
    [Col_3] nvarchar(max) NULL,
    [Col_4] varchar(50) NOT NULL,
    [Col_5] varchar(max) NULL,
    [Amount_5] decimal(18,2) NULL,
    [Amount_6] decimal(10,4) NOT NULL,
    [EventTimestamp_7] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_8] bit NULL DEFAULT ((0)),
    [CorrelationGuid_9] uniqueidentifier NOT NULL,
    [HashBytes_10] varbinary(max) NULL,
    [ContractsId_FK] int NULL,
    CONSTRAINT [PK_compliance_Snapshots] PRIMARY KEY CLUSTERED ([SnapshotsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Snapshots', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Snapshots', @level2type=N'COLUMN', @level2name=N'SnapshotsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_3 for Snapshots', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Snapshots', @level2type=N'COLUMN', @level2name=N'Col_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute EventTimestamp_7 for Snapshots', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Snapshots', @level2type=N'COLUMN', @level2name=N'EventTimestamp_7';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to compliance.Contracts', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Snapshots', @level2type=N'COLUMN', @level2name=N'ContractsId_FK';
GO
IF OBJECT_ID('[compliance].[Audits]', 'U') IS NOT NULL DROP TABLE [compliance].[Audits];
GO
CREATE TABLE [compliance].[Audits] (
    [AuditsId] int IDENTITY(1,1) NOT NULL,
    [Col_1] nvarchar(255) NOT NULL,
    [Col_2] nvarchar(max) NULL,
    [Col_3] varchar(50) NULL,
    [Col_4] varchar(max) NOT NULL,
    [Amount_4] decimal(18,2) NULL,
    [Amount_5] decimal(10,4) NULL,
    [EventTimestamp_6] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [Flag_7] bit NULL DEFAULT ((0)),
    [CorrelationGuid_8] uniqueidentifier NULL,
    [HashBytes_9] varbinary(max) NOT NULL,
    [PayloadXml_10] xml NULL,
    [StatusCode_11] int NULL,
    [CategoriesId_FK] uniqueidentifier NULL,
    CONSTRAINT [PK_compliance_Audits] PRIMARY KEY CLUSTERED ([AuditsId] ASC),
    CONSTRAINT [UQ_compliance_Audits_Col_1] UNIQUE ([Col_1] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_2 for Audits', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Audits', @level2type=N'COLUMN', @level2name=N'Col_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute EventTimestamp_6 for Audits', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Audits', @level2type=N'COLUMN', @level2name=N'EventTimestamp_6';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute StatusCode_11 for Audits', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Audits', @level2type=N'COLUMN', @level2name=N'StatusCode_11';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to compliance.Categories', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Audits', @level2type=N'COLUMN', @level2name=N'CategoriesId_FK';
GO
IF OBJECT_ID('[compliance].[Ledgers]', 'U') IS NOT NULL DROP TABLE [compliance].[Ledgers];
GO
CREATE TABLE [compliance].[Ledgers] (
    [LedgersId] bigint IDENTITY(1,1) NOT NULL,
    [Col_1] nvarchar(max) NOT NULL,
    [Col_2] varchar(50) NULL,
    [Col_3] varchar(max) NULL,
    [Amount_3] decimal(18,2) NOT NULL,
    [Amount_4] decimal(10,4) NULL,
    CONSTRAINT [PK_compliance_Ledgers] PRIMARY KEY CLUSTERED ([LedgersId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for compliance.Ledgers', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Ledgers';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Ledgers', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Ledgers', @level2type=N'COLUMN', @level2name=N'LedgersId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_1 for Ledgers', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Ledgers', @level2type=N'COLUMN', @level2name=N'Col_1';
GO
IF OBJECT_ID('[compliance].[Accounts]', 'U') IS NOT NULL DROP TABLE [compliance].[Accounts];
GO
CREATE TABLE [compliance].[Accounts] (
    [AccountsId] int IDENTITY(1,1) NOT NULL,
    [Col_1] varchar(50) NOT NULL,
    [Col_2] varchar(max) NULL,
    [Amount_2] decimal(18,2) NULL,
    [Amount_3] decimal(10,4) NOT NULL,
    [EventTimestamp_4] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_5] bit NULL DEFAULT ((0)),
    [AuditsId_FK] int NULL,
    CONSTRAINT [PK_compliance_Accounts] PRIMARY KEY CLUSTERED ([AccountsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for compliance.Accounts', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Accounts';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute EventTimestamp_4 for Accounts', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Accounts', @level2type=N'COLUMN', @level2name=N'EventTimestamp_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to compliance.Audits', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Accounts', @level2type=N'COLUMN', @level2name=N'AuditsId_FK';
GO
IF OBJECT_ID('[compliance].[Vouchers]', 'U') IS NOT NULL DROP TABLE [compliance].[Vouchers];
GO
CREATE TABLE [compliance].[Vouchers] (
    [VouchersId] int IDENTITY(1,1) NOT NULL,
    [Col_1] varchar(max) NOT NULL,
    [Amount_1] decimal(18,2) NULL,
    [Amount_2] decimal(10,4) NULL,
    [EventTimestamp_3] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [Flag_4] bit NULL DEFAULT ((0)),
    [CorrelationGuid_5] uniqueidentifier NULL,
    [HashBytes_6] varbinary(max) NOT NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[VouchersId])) PERSISTED,
    [LedgersId_FK] bigint NULL,
    CONSTRAINT [PK_compliance_Vouchers] PRIMARY KEY CLUSTERED ([VouchersId] ASC),
    CONSTRAINT [CK_compliance_Vouchers_PositiveStatus] CHECK ([TotalWithTax] IS NULL OR [Col_1] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Vouchers', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Vouchers', @level2type=N'COLUMN', @level2name=N'VouchersId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute EventTimestamp_3 for Vouchers', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Vouchers', @level2type=N'COLUMN', @level2name=N'EventTimestamp_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Vouchers', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to compliance.Ledgers', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Vouchers', @level2type=N'COLUMN', @level2name=N'LedgersId_FK';
GO
IF OBJECT_ID('[compliance].[Settlements]', 'U') IS NOT NULL DROP TABLE [compliance].[Settlements];
GO
CREATE TABLE [compliance].[Settlements] (
    [SettlementsId] uniqueidentifier NOT NULL DEFAULT (newsequentialid()),
    [Amount_0] decimal(18,2) NOT NULL,
    [Amount_1] decimal(10,4) NULL,
    [EventTimestamp_2] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_3] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_4] uniqueidentifier NULL,
    [HashBytes_5] varbinary(max) NULL,
    [PayloadXml_6] xml NOT NULL,
    [StatusCode_7] int NULL,
    CONSTRAINT [PK_compliance_Settlements] PRIMARY KEY CLUSTERED ([SettlementsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute EventTimestamp_2 for Settlements', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Settlements', @level2type=N'COLUMN', @level2name=N'EventTimestamp_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute StatusCode_7 for Settlements', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Settlements', @level2type=N'COLUMN', @level2name=N'StatusCode_7';
GO
IF OBJECT_ID('[compliance].[Disputes]', 'U') IS NOT NULL DROP TABLE [compliance].[Disputes];
GO
CREATE TABLE [compliance].[Disputes] (
    [DisputesId] bigint IDENTITY(1,1) NOT NULL,
    [Amount_0] decimal(10,4) NOT NULL,
    [EventTimestamp_1] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_2] bit NULL DEFAULT ((0)),
    [CorrelationGuid_3] uniqueidentifier NOT NULL,
    [HashBytes_4] varbinary(max) NULL,
    [PayloadXml_5] xml NULL,
    [StatusCode_6] int NOT NULL,
    [Col_8] bigint NULL,
    [Name_8] nvarchar(100) NULL,
    [CategoriesId_FK] uniqueidentifier NULL,
    CONSTRAINT [PK_compliance_Disputes] PRIMARY KEY CLUSTERED ([DisputesId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Disputes', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Disputes', @level2type=N'COLUMN', @level2name=N'DisputesId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute EventTimestamp_1 for Disputes', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Disputes', @level2type=N'COLUMN', @level2name=N'EventTimestamp_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute StatusCode_6 for Disputes', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Disputes', @level2type=N'COLUMN', @level2name=N'StatusCode_6';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to compliance.Categories', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Disputes', @level2type=N'COLUMN', @level2name=N'CategoriesId_FK';
GO
IF OBJECT_ID('[compliance].[Invoices]', 'U') IS NOT NULL DROP TABLE [compliance].[Invoices];
GO
CREATE TABLE [compliance].[Invoices] (
    [InvoicesId] int IDENTITY(1,1) NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [IsActive] bit NULL DEFAULT ((0)),
    [CorrelationGuid_2] uniqueidentifier NULL,
    [HashBytes_3] varbinary(max) NOT NULL,
    [PayloadXml_4] xml NULL,
    [StatusCode_5] int NULL,
    [Col_7] bigint NOT NULL,
    [Name_7] nvarchar(100) NULL,
    [Col_9] nvarchar(255) NULL,
    [Col_10] nvarchar(max) NOT NULL,
    [ContractsId_FK] int NULL,
    CONSTRAINT [PK_compliance_Invoices] PRIMARY KEY CLUSTERED ([InvoicesId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for compliance.Invoices', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Invoices';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute CreatedAtUtc for Invoices', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Invoices', @level2type=N'COLUMN', @level2name=N'CreatedAtUtc';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute StatusCode_5 for Invoices', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Invoices', @level2type=N'COLUMN', @level2name=N'StatusCode_5';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to compliance.Contracts', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Invoices', @level2type=N'COLUMN', @level2name=N'ContractsId_FK';
GO
IF OBJECT_ID('[compliance].[Statements]', 'U') IS NOT NULL DROP TABLE [compliance].[Statements];
GO
CREATE TABLE [compliance].[Statements] (
    [StatementsId] int IDENTITY(1,1) NOT NULL,
    [Flag_0] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_1] uniqueidentifier NULL,
    [HashBytes_2] varbinary(max) NULL,
    [PayloadXml_3] xml NOT NULL,
    [StatusCode_4] int NULL,
    [Col_6] bigint NULL,
    [Name_6] nvarchar(100) NOT NULL,
    [Col_8] nvarchar(255) NULL,
    [Col_9] nvarchar(max) NULL,
    [Col_10] varchar(50) NOT NULL,
    [Col_11] varchar(max) NULL,
    CONSTRAINT [PK_compliance_Statements] PRIMARY KEY CLUSTERED ([StatementsId] ASC),
    CONSTRAINT [UQ_compliance_Statements_Flag_0] UNIQUE ([Flag_0] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for compliance.Statements', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Statements';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Statements', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Statements', @level2type=N'COLUMN', @level2name=N'StatementsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute StatusCode_4 for Statements', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Statements', @level2type=N'COLUMN', @level2name=N'StatusCode_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_10 for Statements', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Statements', @level2type=N'COLUMN', @level2name=N'Col_10';
GO
IF OBJECT_ID('[compliance].[Receipts]', 'U') IS NOT NULL DROP TABLE [compliance].[Receipts];
GO
CREATE TABLE [compliance].[Receipts] (
    [ReceiptsId] int IDENTITY(1,1) NOT NULL,
    [CorrelationGuid_0] uniqueidentifier NOT NULL,
    [HashBytes_1] varbinary(max) NULL,
    [PayloadXml_2] xml NULL,
    [StatusCode_3] int NOT NULL,
    [Col_5] bigint NULL,
    [Name_5] nvarchar(100) NULL,
    [Col_7] nvarchar(255) NOT NULL,
    [Col_8] nvarchar(max) NULL,
    [Col_9] varchar(50) NULL,
    [Col_10] varchar(max) NOT NULL,
    [Amount_10] decimal(18,2) NULL,
    [Amount_11] decimal(10,4) NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[ReceiptsId])),
    [ItemsId_FK] bigint NULL,
    CONSTRAINT [PK_compliance_Receipts] PRIMARY KEY CLUSTERED ([ReceiptsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute StatusCode_3 for Receipts', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Receipts', @level2type=N'COLUMN', @level2name=N'StatusCode_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_9 for Receipts', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Receipts', @level2type=N'COLUMN', @level2name=N'Col_9';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Receipts', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to compliance.Items', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Receipts', @level2type=N'COLUMN', @level2name=N'ItemsId_FK';
GO
IF OBJECT_ID('[compliance].[Discounts]', 'U') IS NOT NULL DROP TABLE [compliance].[Discounts];
GO
CREATE TABLE [compliance].[Discounts] (
    [DiscountsId] bigint IDENTITY(1,1) NOT NULL,
    [HashBytes_0] varbinary(max) NOT NULL,
    [PayloadXml_1] xml NULL,
    [StatusCode_2] int NULL,
    [Col_4] bigint NOT NULL,
    [Name_4] nvarchar(100) NULL,
    [ParcelsId_FK] int NULL,
    CONSTRAINT [PK_compliance_Discounts] PRIMARY KEY CLUSTERED ([DiscountsId] ASC),
    CONSTRAINT [CK_compliance_Discounts_PositiveStatus] CHECK ([Name_4] IS NULL OR [HashBytes_0] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Discounts', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Discounts', @level2type=N'COLUMN', @level2name=N'DiscountsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute StatusCode_2 for Discounts', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Discounts', @level2type=N'COLUMN', @level2name=N'StatusCode_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to compliance.Parcels', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Discounts', @level2type=N'COLUMN', @level2name=N'ParcelsId_FK';
GO
IF OBJECT_ID('[compliance].[Coupons]', 'U') IS NOT NULL DROP TABLE [compliance].[Coupons];
GO
CREATE TABLE [compliance].[Coupons] (
    [CouponsId] int IDENTITY(1,1) NOT NULL,
    [PayloadXml_0] xml NOT NULL,
    [StatusCode_1] int NULL,
    [Col_3] bigint NULL,
    [Name_3] nvarchar(100) NOT NULL,
    [Col_5] nvarchar(255) NULL,
    [Col_6] nvarchar(max) NULL,
    CONSTRAINT [PK_compliance_Coupons] PRIMARY KEY CLUSTERED ([CouponsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute StatusCode_1 for Coupons', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Coupons', @level2type=N'COLUMN', @level2name=N'StatusCode_1';
GO
IF OBJECT_ID('[compliance].[Promotions]', 'U') IS NOT NULL DROP TABLE [compliance].[Promotions];
GO
CREATE TABLE [compliance].[Promotions] (
    [PromotionsId] int IDENTITY(1,1) NOT NULL,
    [StatusCode_0] int NOT NULL,
    [Col_2] bigint NULL,
    [Name_2] nvarchar(100) NULL,
    [Col_4] nvarchar(255) NOT NULL,
    [Col_5] nvarchar(max) NULL,
    [Col_6] varchar(50) NULL,
    [Col_7] varchar(max) NOT NULL,
    [ContractsId_FK] int NULL,
    [ParentPromotionsId] int NULL,
    CONSTRAINT [PK_compliance_Promotions] PRIMARY KEY CLUSTERED ([PromotionsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for compliance.Promotions', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Promotions';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Promotions', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Promotions', @level2type=N'COLUMN', @level2name=N'PromotionsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute StatusCode_0 for Promotions', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Promotions', @level2type=N'COLUMN', @level2name=N'StatusCode_0';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_6 for Promotions', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Promotions', @level2type=N'COLUMN', @level2name=N'Col_6';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to compliance.Contracts', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Promotions', @level2type=N'COLUMN', @level2name=N'ContractsId_FK';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Hierarchical self-reference in Promotions', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Promotions', @level2type=N'COLUMN', @level2name=N'ParentPromotionsId';
GO
IF OBJECT_ID('[compliance].[Quotes]', 'U') IS NOT NULL DROP TABLE [compliance].[Quotes];
GO
CREATE TABLE [compliance].[Quotes] (
    [QuotesId] int IDENTITY(1,1) NOT NULL,
    [Col_1] bigint NOT NULL,
    [Name_1] nvarchar(100) NULL,
    [Col_3] nvarchar(255) NULL,
    [Col_4] nvarchar(max) NOT NULL,
    [Col_5] varchar(50) NULL,
    [Col_6] varchar(max) NULL,
    [Amount_6] decimal(18,2) NOT NULL,
    [Amount_7] decimal(10,4) NULL,
    [StatementsId_FK] int NULL,
    CONSTRAINT [PK_compliance_Quotes] PRIMARY KEY CLUSTERED ([QuotesId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for compliance.Quotes', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Quotes';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_5 for Quotes', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Quotes', @level2type=N'COLUMN', @level2name=N'Col_5';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to compliance.Statements', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Quotes', @level2type=N'COLUMN', @level2name=N'StatementsId_FK';
GO
IF OBJECT_ID('[compliance].[Estimates]', 'U') IS NOT NULL DROP TABLE [compliance].[Estimates];
GO
CREATE TABLE [compliance].[Estimates] (
    [EstimatesId] bigint IDENTITY(1,1) NOT NULL,
    [Name_0] nvarchar(100) NOT NULL,
    [Col_2] nvarchar(255) NULL,
    [Col_3] nvarchar(max) NULL,
    [Col_4] varchar(50) NOT NULL,
    [Col_5] varchar(max) NULL,
    [Amount_5] decimal(18,2) NULL,
    [Amount_6] decimal(10,4) NOT NULL,
    [EventTimestamp_7] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_8] bit NULL DEFAULT ((0)),
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[EstimatesId])) PERSISTED,
    CONSTRAINT [PK_compliance_Estimates] PRIMARY KEY CLUSTERED ([EstimatesId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Estimates', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Estimates', @level2type=N'COLUMN', @level2name=N'EstimatesId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_4 for Estimates', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Estimates', @level2type=N'COLUMN', @level2name=N'Col_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Flag_8 for Estimates', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Estimates', @level2type=N'COLUMN', @level2name=N'Flag_8';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Estimates', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
IF OBJECT_ID('[compliance].[Proposals]', 'U') IS NOT NULL DROP TABLE [compliance].[Proposals];
GO
CREATE TABLE [compliance].[Proposals] (
    [ProposalsId] uniqueidentifier NOT NULL DEFAULT (newsequentialid()),
    [Col_1] nvarchar(255) NOT NULL,
    [Col_2] nvarchar(max) NULL,
    [Col_3] varchar(50) NULL,
    [Col_4] varchar(max) NOT NULL,
    [Amount_4] decimal(18,2) NULL,
    [Amount_5] decimal(10,4) NULL,
    [EventTimestamp_6] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [Flag_7] bit NULL DEFAULT ((0)),
    [CorrelationGuid_8] uniqueidentifier NULL,
    [HashBytes_9] varbinary(max) NOT NULL,
    [QuotesId_FK] int NULL,
    CONSTRAINT [PK_compliance_Proposals] PRIMARY KEY CLUSTERED ([ProposalsId] ASC),
    CONSTRAINT [UQ_compliance_Proposals_Col_1] UNIQUE ([Col_1] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_3 for Proposals', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Proposals', @level2type=N'COLUMN', @level2name=N'Col_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Flag_7 for Proposals', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Proposals', @level2type=N'COLUMN', @level2name=N'Flag_7';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to compliance.Quotes', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Proposals', @level2type=N'COLUMN', @level2name=N'QuotesId_FK';
GO
IF OBJECT_ID('[compliance].[Suppliers]', 'U') IS NOT NULL DROP TABLE [compliance].[Suppliers];
GO
CREATE TABLE [compliance].[Suppliers] (
    [SuppliersId] int IDENTITY(1,1) NOT NULL,
    [Col_1] nvarchar(max) NOT NULL,
    [Col_2] varchar(50) NULL,
    [Col_3] varchar(max) NULL,
    [Amount_3] decimal(18,2) NOT NULL,
    [Amount_4] decimal(10,4) NULL,
    [EventTimestamp_5] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_6] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_7] uniqueidentifier NULL,
    [HashBytes_8] varbinary(max) NULL,
    [PayloadXml_9] xml NOT NULL,
    [StatusCode_10] int NULL,
    [SnapshotsId_FK] int NULL,
    CONSTRAINT [PK_compliance_Suppliers] PRIMARY KEY CLUSTERED ([SuppliersId] ASC),
    CONSTRAINT [CK_compliance_Suppliers_PositiveStatus] CHECK ([StatusCode_10] IS NULL OR [Col_1] >= 0)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Suppliers', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Suppliers', @level2type=N'COLUMN', @level2name=N'SuppliersId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_2 for Suppliers', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Suppliers', @level2type=N'COLUMN', @level2name=N'Col_2';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Flag_6 for Suppliers', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Suppliers', @level2type=N'COLUMN', @level2name=N'Flag_6';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to compliance.Snapshots', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Suppliers', @level2type=N'COLUMN', @level2name=N'SnapshotsId_FK';
GO
IF OBJECT_ID('[compliance].[Vendors]', 'U') IS NOT NULL DROP TABLE [compliance].[Vendors];
GO
CREATE TABLE [compliance].[Vendors] (
    [VendorsId] int IDENTITY(1,1) NOT NULL,
    [Col_1] varchar(50) NOT NULL,
    [Col_2] varchar(max) NULL,
    [Amount_2] decimal(18,2) NULL,
    [Amount_3] decimal(10,4) NOT NULL,
    [EventTimestamp_4] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_5] bit NULL DEFAULT ((0)),
    [CorrelationGuid_6] uniqueidentifier NOT NULL,
    [HashBytes_7] varbinary(max) NULL,
    [PayloadXml_8] xml NULL,
    [StatusCode_9] int NOT NULL,
    [Col_11] bigint NULL,
    [Name_11] nvarchar(100) NULL,
    CONSTRAINT [PK_compliance_Vendors] PRIMARY KEY CLUSTERED ([VendorsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for compliance.Vendors', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Vendors';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_1 for Vendors', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Vendors', @level2type=N'COLUMN', @level2name=N'Col_1';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Flag_5 for Vendors', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Vendors', @level2type=N'COLUMN', @level2name=N'Flag_5';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_11 for Vendors', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Vendors', @level2type=N'COLUMN', @level2name=N'Col_11';
GO
IF OBJECT_ID('[compliance].[Customers]', 'U') IS NOT NULL DROP TABLE [compliance].[Customers];
GO
CREATE TABLE [compliance].[Customers] (
    [CustomersId] bigint IDENTITY(1,1) NOT NULL,
    [Col_1] varchar(max) NOT NULL,
    [Amount_1] decimal(18,2) NULL,
    [Amount_2] decimal(10,4) NULL,
    [EventTimestamp_3] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [Flag_4] bit NULL DEFAULT ((0)),
    [DiscountsId_FK] bigint NULL,
    CONSTRAINT [PK_compliance_Customers] PRIMARY KEY CLUSTERED ([CustomersId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Domain master entity for compliance.Customers', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Customers';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Customers', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Customers', @level2type=N'COLUMN', @level2name=N'CustomersId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Flag_4 for Customers', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Customers', @level2type=N'COLUMN', @level2name=N'Flag_4';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to compliance.Discounts', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Customers', @level2type=N'COLUMN', @level2name=N'DiscountsId_FK';
GO
IF OBJECT_ID('[compliance].[Partners]', 'U') IS NOT NULL DROP TABLE [compliance].[Partners];
GO
CREATE TABLE [compliance].[Partners] (
    [PartnersId] int IDENTITY(1,1) NOT NULL,
    [Amount_0] decimal(18,2) NOT NULL,
    [Amount_1] decimal(10,4) NULL,
    [EventTimestamp_2] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_3] bit NOT NULL DEFAULT ((0)),
    [CorrelationGuid_4] uniqueidentifier NULL,
    [HashBytes_5] varbinary(max) NULL,
    [TotalWithTax] AS (CONVERT([decimal](18,2),(1.15)*[PartnersId])),
    [ParametersId_FK] bigint NULL,
    CONSTRAINT [PK_compliance_Partners] PRIMARY KEY CLUSTERED ([PartnersId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Flag_3 for Partners', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Partners', @level2type=N'COLUMN', @level2name=N'Flag_3';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Calculated gross amount including tax', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Partners', @level2type=N'COLUMN', @level2name=N'TotalWithTax';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to compliance.Parameters', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Partners', @level2type=N'COLUMN', @level2name=N'ParametersId_FK';
GO
IF OBJECT_ID('[compliance].[Agents]', 'U') IS NOT NULL DROP TABLE [compliance].[Agents];
GO
CREATE TABLE [compliance].[Agents] (
    [AgentsId] int IDENTITY(1,1) NOT NULL,
    [Amount_0] decimal(10,4) NOT NULL,
    [EventTimestamp_1] datetime2 NULL DEFAULT (sysutcdatetime()),
    [Flag_2] bit NULL DEFAULT ((0)),
    [CorrelationGuid_3] uniqueidentifier NOT NULL,
    [HashBytes_4] varbinary(max) NULL,
    [PayloadXml_5] xml NULL,
    [StatusCode_6] int NOT NULL,
    CONSTRAINT [PK_compliance_Agents] PRIMARY KEY CLUSTERED ([AgentsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Primary key of Agents', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Agents', @level2type=N'COLUMN', @level2name=N'AgentsId';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Flag_2 for Agents', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Agents', @level2type=N'COLUMN', @level2name=N'Flag_2';
GO
IF OBJECT_ID('[compliance].[Notifications]', 'U') IS NOT NULL DROP TABLE [compliance].[Notifications];
GO
CREATE TABLE [compliance].[Notifications] (
    [NotificationsId] int IDENTITY(1,1) NOT NULL,
    [CreatedAtUtc] datetime2 NOT NULL DEFAULT (sysutcdatetime()),
    [IsActive] bit NULL DEFAULT ((0)),
    [CorrelationGuid_2] uniqueidentifier NULL,
    [HashBytes_3] varbinary(max) NOT NULL,
    [PayloadXml_4] xml NULL,
    [StatusCode_5] int NULL,
    [Col_7] bigint NOT NULL,
    [Name_7] nvarchar(100) NULL,
    [QuotesId_FK] int NULL,
    CONSTRAINT [PK_compliance_Notifications] PRIMARY KEY CLUSTERED ([NotificationsId] ASC)
);
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute IsActive for Notifications', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Notifications', @level2type=N'COLUMN', @level2name=N'IsActive';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Business attribute Col_7 for Notifications', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Notifications', @level2type=N'COLUMN', @level2name=N'Col_7';
GO
EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=N'Foreign key reference to compliance.Quotes', @level0type=N'SCHEMA', @level0name=N'compliance', @level1type=N'TABLE', @level1name=N'Notifications', @level2type=N'COLUMN', @level2name=N'QuotesId_FK';
GO

-- 4. Foreign Keys
ALTER TABLE [sales].[Transactions] WITH CHECK ADD CONSTRAINT [FK_sales_Transactions_Items] FOREIGN KEY ([ItemsId_FK]) REFERENCES [sales].[Items] ([ItemsId]);
GO
ALTER TABLE [sales].[Categories] WITH CHECK ADD CONSTRAINT [FK_sales_Categories_Transactions] FOREIGN KEY ([TransactionsId_FK]) REFERENCES [sales].[Transactions] ([TransactionsId]);
GO
ALTER TABLE [sales].[Events] WITH CHECK ADD CONSTRAINT [FK_sales_Events_Batches] FOREIGN KEY ([BatchesId_FK]) REFERENCES [sales].[Batches] ([BatchesId]);
GO
ALTER TABLE [sales].[Profiles] WITH CHECK ADD CONSTRAINT [FK_sales_Profiles_Batches] FOREIGN KEY ([BatchesId_FK]) REFERENCES [sales].[Batches] ([BatchesId]);
GO
ALTER TABLE [sales].[Contracts] WITH CHECK ADD CONSTRAINT [FK_sales_Contracts_Batches] FOREIGN KEY ([BatchesId_FK]) REFERENCES [sales].[Batches] ([BatchesId]);
GO
ALTER TABLE [sales].[Contracts] WITH CHECK ADD CONSTRAINT [FK_sales_Contracts_Self] FOREIGN KEY ([ParentContractsId]) REFERENCES [sales].[Contracts] ([ContractsId]);
GO
ALTER TABLE [sales].[Shipments] WITH CHECK ADD CONSTRAINT [FK_sales_Shipments_Batches] FOREIGN KEY ([BatchesId_FK]) REFERENCES [sales].[Batches] ([BatchesId]);
GO
ALTER TABLE [sales].[Adjustments] WITH CHECK ADD CONSTRAINT [FK_sales_Adjustments_Batches] FOREIGN KEY ([BatchesId_FK]) REFERENCES [sales].[Batches] ([BatchesId]);
GO
ALTER TABLE [sales].[Allocations] WITH CHECK ADD CONSTRAINT [FK_sales_Allocations_Batches] FOREIGN KEY ([BatchesId_FK]) REFERENCES [sales].[Batches] ([BatchesId]);
GO
ALTER TABLE [sales].[Metrics] WITH CHECK ADD CONSTRAINT [FK_sales_Metrics_Batches] FOREIGN KEY ([BatchesId_FK]) REFERENCES [sales].[Batches] ([BatchesId]);
GO
ALTER TABLE [sales].[Parameters] WITH CHECK ADD CONSTRAINT [FK_sales_Parameters_Batches] FOREIGN KEY ([BatchesId_FK]) REFERENCES [sales].[Batches] ([BatchesId]);
GO
ALTER TABLE [sales].[Snapshots] WITH CHECK ADD CONSTRAINT [FK_sales_Snapshots_Batches] FOREIGN KEY ([BatchesId_FK]) REFERENCES [sales].[Batches] ([BatchesId]);
GO
ALTER TABLE [sales].[Audits] WITH CHECK ADD CONSTRAINT [FK_sales_Audits_Batches] FOREIGN KEY ([BatchesId_FK]) REFERENCES [sales].[Batches] ([BatchesId]);
GO
ALTER TABLE [sales].[Accounts] WITH CHECK ADD CONSTRAINT [FK_sales_Accounts_Batches] FOREIGN KEY ([BatchesId_FK]) REFERENCES [sales].[Batches] ([BatchesId]);
GO
ALTER TABLE [sales].[Vouchers] WITH CHECK ADD CONSTRAINT [FK_sales_Vouchers_Batches] FOREIGN KEY ([BatchesId_FK]) REFERENCES [sales].[Batches] ([BatchesId]);
GO
ALTER TABLE [sales].[Disputes] WITH CHECK ADD CONSTRAINT [FK_sales_Disputes_Batches] FOREIGN KEY ([BatchesId_FK]) REFERENCES [sales].[Batches] ([BatchesId]);
GO
ALTER TABLE [sales].[Invoices] WITH CHECK ADD CONSTRAINT [FK_sales_Invoices_Categories] FOREIGN KEY ([CategoriesId_FK]) REFERENCES [sales].[Categories] ([CategoriesId]);
GO
ALTER TABLE [sales].[Receipts] WITH CHECK ADD CONSTRAINT [FK_sales_Receipts_Categories] FOREIGN KEY ([CategoriesId_FK]) REFERENCES [sales].[Categories] ([CategoriesId]);
GO
ALTER TABLE [sales].[Discounts] WITH CHECK ADD CONSTRAINT [FK_sales_Discounts_Categories] FOREIGN KEY ([CategoriesId_FK]) REFERENCES [sales].[Categories] ([CategoriesId]);
GO
ALTER TABLE [sales].[Promotions] WITH CHECK ADD CONSTRAINT [FK_sales_Promotions_Categories] FOREIGN KEY ([CategoriesId_FK]) REFERENCES [sales].[Categories] ([CategoriesId]);
GO
ALTER TABLE [sales].[Quotes] WITH CHECK ADD CONSTRAINT [FK_sales_Quotes_Categories] FOREIGN KEY ([CategoriesId_FK]) REFERENCES [sales].[Categories] ([CategoriesId]);
GO
ALTER TABLE [sales].[Proposals] WITH CHECK ADD CONSTRAINT [FK_sales_Proposals_Categories] FOREIGN KEY ([CategoriesId_FK]) REFERENCES [sales].[Categories] ([CategoriesId]);
GO
ALTER TABLE [sales].[Suppliers] WITH CHECK ADD CONSTRAINT [FK_sales_Suppliers_Categories] FOREIGN KEY ([CategoriesId_FK]) REFERENCES [sales].[Categories] ([CategoriesId]);
GO
ALTER TABLE [sales].[Customers] WITH CHECK ADD CONSTRAINT [FK_sales_Customers_Categories] FOREIGN KEY ([CategoriesId_FK]) REFERENCES [sales].[Categories] ([CategoriesId]);
GO
ALTER TABLE [sales].[Partners] WITH CHECK ADD CONSTRAINT [FK_sales_Partners_Categories] FOREIGN KEY ([CategoriesId_FK]) REFERENCES [sales].[Categories] ([CategoriesId]);
GO
ALTER TABLE [sales].[Notifications] WITH CHECK ADD CONSTRAINT [FK_sales_Notifications_Categories] FOREIGN KEY ([CategoriesId_FK]) REFERENCES [sales].[Categories] ([CategoriesId]);
GO
ALTER TABLE [sales].[Notifications] WITH CHECK ADD CONSTRAINT [FK_sales_Notifications_Self] FOREIGN KEY ([ParentNotificationsId]) REFERENCES [sales].[Notifications] ([NotificationsId]);
GO
ALTER TABLE [sales].[Messages] WITH CHECK ADD CONSTRAINT [FK_sales_Messages_Categories] FOREIGN KEY ([CategoriesId_FK]) REFERENCES [sales].[Categories] ([CategoriesId]);
GO
ALTER TABLE [inventory].[Items] WITH CHECK ADD CONSTRAINT [FK_inventory_Items_Orders] FOREIGN KEY ([OrdersId_FK]) REFERENCES [inventory].[Orders] ([OrdersId]);
GO
ALTER TABLE [inventory].[Transactions] WITH CHECK ADD CONSTRAINT [FK_inventory_Transactions_Orders] FOREIGN KEY ([OrdersId_FK]) REFERENCES [inventory].[Orders] ([OrdersId]);
GO
ALTER TABLE [inventory].[Categories] WITH CHECK ADD CONSTRAINT [FK_inventory_Categories_Items] FOREIGN KEY ([ItemsId_FK]) REFERENCES [inventory].[Items] ([ItemsId]);
GO
ALTER TABLE [inventory].[Entries] WITH CHECK ADD CONSTRAINT [FK_inventory_Entries_Categories] FOREIGN KEY ([CategoriesId_FK]) REFERENCES [inventory].[Categories] ([CategoriesId]);
GO
ALTER TABLE [inventory].[Events] WITH CHECK ADD CONSTRAINT [FK_inventory_Events_Items] FOREIGN KEY ([ItemsId_FK]) REFERENCES [inventory].[Items] ([ItemsId]);
GO
ALTER TABLE [inventory].[Profiles] WITH CHECK ADD CONSTRAINT [FK_inventory_Profiles_Items] FOREIGN KEY ([ItemsId_FK]) REFERENCES [inventory].[Items] ([ItemsId]);
GO
ALTER TABLE [inventory].[Contracts] WITH CHECK ADD CONSTRAINT [FK_inventory_Contracts_Entries] FOREIGN KEY ([EntriesId_FK]) REFERENCES [inventory].[Entries] ([EntriesId]);
GO
ALTER TABLE [inventory].[Shipments] WITH CHECK ADD CONSTRAINT [FK_inventory_Shipments_Contracts] FOREIGN KEY ([ContractsId_FK]) REFERENCES [inventory].[Contracts] ([ContractsId]);
GO
ALTER TABLE [inventory].[Adjustments] WITH CHECK ADD CONSTRAINT [FK_inventory_Adjustments_Orders] FOREIGN KEY ([OrdersId_FK]) REFERENCES [inventory].[Orders] ([OrdersId]);
GO
ALTER TABLE [inventory].[Allocations] WITH CHECK ADD CONSTRAINT [FK_inventory_Allocations_Contracts] FOREIGN KEY ([ContractsId_FK]) REFERENCES [inventory].[Contracts] ([ContractsId]);
GO
ALTER TABLE [inventory].[Metrics] WITH CHECK ADD CONSTRAINT [FK_inventory_Metrics_Transactions] FOREIGN KEY ([TransactionsId_FK]) REFERENCES [inventory].[Transactions] ([TransactionsId]);
GO
ALTER TABLE [inventory].[Parameters] WITH CHECK ADD CONSTRAINT [FK_inventory_Parameters_Metrics] FOREIGN KEY ([MetricsId_FK]) REFERENCES [inventory].[Metrics] ([MetricsId]);
GO
ALTER TABLE [inventory].[Snapshots] WITH CHECK ADD CONSTRAINT [FK_inventory_Snapshots_Parcels] FOREIGN KEY ([ParcelsId_FK]) REFERENCES [inventory].[Parcels] ([ParcelsId]);
GO
ALTER TABLE [inventory].[Audits] WITH CHECK ADD CONSTRAINT [FK_inventory_Audits_Contracts] FOREIGN KEY ([ContractsId_FK]) REFERENCES [inventory].[Contracts] ([ContractsId]);
GO
ALTER TABLE [inventory].[Accounts] WITH CHECK ADD CONSTRAINT [FK_inventory_Accounts_Entries] FOREIGN KEY ([EntriesId_FK]) REFERENCES [inventory].[Entries] ([EntriesId]);
GO
ALTER TABLE [inventory].[Vouchers] WITH CHECK ADD CONSTRAINT [FK_inventory_Vouchers_Transactions] FOREIGN KEY ([TransactionsId_FK]) REFERENCES [inventory].[Transactions] ([TransactionsId]);
GO
ALTER TABLE [inventory].[Disputes] WITH CHECK ADD CONSTRAINT [FK_inventory_Disputes_Vouchers] FOREIGN KEY ([VouchersId_FK]) REFERENCES [inventory].[Vouchers] ([VouchersId]);
GO
ALTER TABLE [inventory].[Invoices] WITH CHECK ADD CONSTRAINT [FK_inventory_Invoices_Accounts] FOREIGN KEY ([AccountsId_FK]) REFERENCES [inventory].[Accounts] ([AccountsId]);
GO
ALTER TABLE [inventory].[Receipts] WITH CHECK ADD CONSTRAINT [FK_inventory_Receipts_Audits] FOREIGN KEY ([AuditsId_FK]) REFERENCES [inventory].[Audits] ([AuditsId]);
GO
ALTER TABLE [inventory].[Receipts] WITH CHECK ADD CONSTRAINT [FK_inventory_Receipts_Self] FOREIGN KEY ([ParentReceiptsId]) REFERENCES [inventory].[Receipts] ([ReceiptsId]);
GO
ALTER TABLE [inventory].[Discounts] WITH CHECK ADD CONSTRAINT [FK_inventory_Discounts_Snapshots] FOREIGN KEY ([SnapshotsId_FK]) REFERENCES [inventory].[Snapshots] ([SnapshotsId]);
GO
ALTER TABLE [inventory].[Promotions] WITH CHECK ADD CONSTRAINT [FK_inventory_Promotions_Parameters] FOREIGN KEY ([ParametersId_FK]) REFERENCES [inventory].[Parameters] ([ParametersId]);
GO
ALTER TABLE [inventory].[Quotes] WITH CHECK ADD CONSTRAINT [FK_inventory_Quotes_Metrics] FOREIGN KEY ([MetricsId_FK]) REFERENCES [inventory].[Metrics] ([MetricsId]);
GO
ALTER TABLE [inventory].[Proposals] WITH CHECK ADD CONSTRAINT [FK_inventory_Proposals_Metrics] FOREIGN KEY ([MetricsId_FK]) REFERENCES [inventory].[Metrics] ([MetricsId]);
GO
ALTER TABLE [inventory].[Suppliers] WITH CHECK ADD CONSTRAINT [FK_inventory_Suppliers_Schedules] FOREIGN KEY ([SchedulesId_FK]) REFERENCES [inventory].[Schedules] ([SchedulesId]);
GO
ALTER TABLE [inventory].[Customers] WITH CHECK ADD CONSTRAINT [FK_inventory_Customers_Adjustments] FOREIGN KEY ([AdjustmentsId_FK]) REFERENCES [inventory].[Adjustments] ([AdjustmentsId]);
GO
ALTER TABLE [inventory].[Partners] WITH CHECK ADD CONSTRAINT [FK_inventory_Partners_Parcels] FOREIGN KEY ([ParcelsId_FK]) REFERENCES [inventory].[Parcels] ([ParcelsId]);
GO
ALTER TABLE [inventory].[Agents] WITH CHECK ADD CONSTRAINT [FK_inventory_Agents_To_sales_Categories] FOREIGN KEY ([Cross_sales_CategoriesId]) REFERENCES [sales].[Categories] ([CategoriesId]);
GO
ALTER TABLE [inventory].[Notifications] WITH CHECK ADD CONSTRAINT [FK_inventory_Notifications_Contracts] FOREIGN KEY ([ContractsId_FK]) REFERENCES [inventory].[Contracts] ([ContractsId]);
GO
ALTER TABLE [inventory].[Messages] WITH CHECK ADD CONSTRAINT [FK_inventory_Messages_Documents] FOREIGN KEY ([DocumentsId_FK]) REFERENCES [inventory].[Documents] ([DocumentsId]);
GO
ALTER TABLE [hr].[Items] WITH CHECK ADD CONSTRAINT [FK_hr_Items_Orders] FOREIGN KEY ([OrdersId_FK]) REFERENCES [hr].[Orders] ([OrdersId]);
GO
ALTER TABLE [hr].[Transactions] WITH CHECK ADD CONSTRAINT [FK_hr_Transactions_Orders] FOREIGN KEY ([OrdersId_FK]) REFERENCES [hr].[Orders] ([OrdersId]);
GO
ALTER TABLE [hr].[INVENTORY_STAGING_TEMP] WITH CHECK ADD CONSTRAINT [FK_hr_INVENTORY_STAGING_TEMP_Orders] FOREIGN KEY ([OrdersId_FK]) REFERENCES [hr].[Orders] ([OrdersId]);
GO
ALTER TABLE [hr].[Entries] WITH CHECK ADD CONSTRAINT [FK_hr_Entries_INVENTORY_STAGING_TEMP] FOREIGN KEY ([INVENTORY_STAGING_TEMPId_FK]) REFERENCES [hr].[INVENTORY_STAGING_TEMP] ([INVENTORY_STAGING_TEMPId]);
GO
ALTER TABLE [hr].[Events] WITH CHECK ADD CONSTRAINT [FK_hr_Events_Orders] FOREIGN KEY ([OrdersId_FK]) REFERENCES [hr].[Orders] ([OrdersId]);
GO
ALTER TABLE [hr].[Profiles] WITH CHECK ADD CONSTRAINT [FK_hr_Profiles_INVENTORY_STAGING_TEMP] FOREIGN KEY ([INVENTORY_STAGING_TEMPId_FK]) REFERENCES [hr].[INVENTORY_STAGING_TEMP] ([INVENTORY_STAGING_TEMPId]);
GO
ALTER TABLE [hr].[Contracts] WITH CHECK ADD CONSTRAINT [FK_hr_Contracts_INVENTORY_STAGING_TEMP] FOREIGN KEY ([INVENTORY_STAGING_TEMPId_FK]) REFERENCES [hr].[INVENTORY_STAGING_TEMP] ([INVENTORY_STAGING_TEMPId]);
GO
ALTER TABLE [hr].[Shipments] WITH CHECK ADD CONSTRAINT [FK_hr_Shipments_Events] FOREIGN KEY ([EventsId_FK]) REFERENCES [hr].[Events] ([EventsId]);
GO
ALTER TABLE [hr].[Adjustments] WITH CHECK ADD CONSTRAINT [FK_hr_Adjustments_Records] FOREIGN KEY ([RecordsId_FK]) REFERENCES [hr].[Records] ([RecordsId]);
GO
ALTER TABLE [hr].[Allocations] WITH CHECK ADD CONSTRAINT [FK_hr_Allocations_Orders] FOREIGN KEY ([OrdersId_FK]) REFERENCES [hr].[Orders] ([OrdersId]);
GO
ALTER TABLE [hr].[Metrics] WITH CHECK ADD CONSTRAINT [FK_hr_Metrics_INVENTORY_STAGING_TEMP] FOREIGN KEY ([INVENTORY_STAGING_TEMPId_FK]) REFERENCES [hr].[INVENTORY_STAGING_TEMP] ([INVENTORY_STAGING_TEMPId]);
GO
ALTER TABLE [hr].[Parameters] WITH CHECK ADD CONSTRAINT [FK_hr_Parameters_Entries] FOREIGN KEY ([EntriesId_FK]) REFERENCES [hr].[Entries] ([EntriesId]);
GO
ALTER TABLE [hr].[Snapshots] WITH CHECK ADD CONSTRAINT [FK_hr_Snapshots_Adjustments] FOREIGN KEY ([AdjustmentsId_FK]) REFERENCES [hr].[Adjustments] ([AdjustmentsId]);
GO
ALTER TABLE [hr].[Audits] WITH CHECK ADD CONSTRAINT [FK_hr_Audits_Documents] FOREIGN KEY ([DocumentsId_FK]) REFERENCES [hr].[Documents] ([DocumentsId]);
GO
ALTER TABLE [hr].[Accounts] WITH CHECK ADD CONSTRAINT [FK_hr_Accounts_Items] FOREIGN KEY ([ItemsId_FK]) REFERENCES [hr].[Items] ([ItemsId]);
GO
ALTER TABLE [hr].[Vouchers] WITH CHECK ADD CONSTRAINT [FK_hr_Vouchers_Audits] FOREIGN KEY ([AuditsId_FK]) REFERENCES [hr].[Audits] ([AuditsId]);
GO
ALTER TABLE [hr].[Disputes] WITH CHECK ADD CONSTRAINT [FK_hr_Disputes_Adjustments] FOREIGN KEY ([AdjustmentsId_FK]) REFERENCES [hr].[Adjustments] ([AdjustmentsId]);
GO
ALTER TABLE [hr].[Invoices] WITH CHECK ADD CONSTRAINT [FK_hr_Invoices_Contracts] FOREIGN KEY ([ContractsId_FK]) REFERENCES [hr].[Contracts] ([ContractsId]);
GO
ALTER TABLE [hr].[Receipts] WITH CHECK ADD CONSTRAINT [FK_hr_Receipts_INVENTORY_STAGING_TEMP] FOREIGN KEY ([INVENTORY_STAGING_TEMPId_FK]) REFERENCES [hr].[INVENTORY_STAGING_TEMP] ([INVENTORY_STAGING_TEMPId]);
GO
ALTER TABLE [hr].[Discounts] WITH CHECK ADD CONSTRAINT [FK_hr_Discounts_Items] FOREIGN KEY ([ItemsId_FK]) REFERENCES [hr].[Items] ([ItemsId]);
GO
ALTER TABLE [hr].[Coupons] WITH CHECK ADD CONSTRAINT [FK_hr_Coupons_To_sales_Agents] FOREIGN KEY ([Cross_sales_AgentsId]) REFERENCES [sales].[Agents] ([AgentsId]);
GO
ALTER TABLE [hr].[Promotions] WITH CHECK ADD CONSTRAINT [FK_hr_Promotions_Invoices] FOREIGN KEY ([InvoicesId_FK]) REFERENCES [hr].[Invoices] ([InvoicesId]);
GO
ALTER TABLE [hr].[Quotes] WITH CHECK ADD CONSTRAINT [FK_hr_Quotes_Settlements] FOREIGN KEY ([SettlementsId_FK]) REFERENCES [hr].[Settlements] ([SettlementsId]);
GO
ALTER TABLE [hr].[Proposals] WITH CHECK ADD CONSTRAINT [FK_hr_Proposals_Audits] FOREIGN KEY ([AuditsId_FK]) REFERENCES [hr].[Audits] ([AuditsId]);
GO
ALTER TABLE [hr].[Suppliers] WITH CHECK ADD CONSTRAINT [FK_hr_Suppliers_Settings] FOREIGN KEY ([SettingsId_FK]) REFERENCES [hr].[Settings] ([SettingsId]);
GO
ALTER TABLE [hr].[Customers] WITH CHECK ADD CONSTRAINT [FK_hr_Customers_Parameters] FOREIGN KEY ([ParametersId_FK]) REFERENCES [hr].[Parameters] ([ParametersId]);
GO
ALTER TABLE [hr].[Partners] WITH CHECK ADD CONSTRAINT [FK_hr_Partners_Allocations] FOREIGN KEY ([AllocationsId_FK]) REFERENCES [hr].[Allocations] ([AllocationsId]);
GO
ALTER TABLE [hr].[Notifications] WITH CHECK ADD CONSTRAINT [FK_hr_Notifications_Contracts] FOREIGN KEY ([ContractsId_FK]) REFERENCES [hr].[Contracts] ([ContractsId]);
GO
ALTER TABLE [hr].[Messages] WITH CHECK ADD CONSTRAINT [FK_hr_Messages_Profiles] FOREIGN KEY ([ProfilesId_FK]) REFERENCES [hr].[Profiles] ([ProfilesId]);
GO
ALTER TABLE [finance].[Items] WITH CHECK ADD CONSTRAINT [FK_finance_Items_Orders] FOREIGN KEY ([OrdersId_FK]) REFERENCES [finance].[Orders] ([OrdersId]);
GO
ALTER TABLE [finance].[Transactions] WITH CHECK ADD CONSTRAINT [FK_finance_Transactions_Orders] FOREIGN KEY ([OrdersId_FK]) REFERENCES [finance].[Orders] ([OrdersId]);
GO
ALTER TABLE [finance].[Categories] WITH CHECK ADD CONSTRAINT [FK_finance_Categories_Transactions] FOREIGN KEY ([TransactionsId_FK]) REFERENCES [finance].[Transactions] ([TransactionsId]);
GO
ALTER TABLE [finance].[Categories] WITH CHECK ADD CONSTRAINT [FK_finance_Categories_Self] FOREIGN KEY ([ParentCategoriesId]) REFERENCES [finance].[Categories] ([CategoriesId]);
GO
ALTER TABLE [finance].[Entries] WITH CHECK ADD CONSTRAINT [FK_finance_Entries_Items] FOREIGN KEY ([ItemsId_FK]) REFERENCES [finance].[Items] ([ItemsId]);
GO
ALTER TABLE [finance].[Events] WITH CHECK ADD CONSTRAINT [FK_finance_Events_Orders] FOREIGN KEY ([OrdersId_FK]) REFERENCES [finance].[Orders] ([OrdersId]);
GO
ALTER TABLE [finance].[Profiles] WITH CHECK ADD CONSTRAINT [FK_finance_Profiles_Records] FOREIGN KEY ([RecordsId_FK]) REFERENCES [finance].[Records] ([RecordsId]);
GO
ALTER TABLE [finance].[Contracts] WITH CHECK ADD CONSTRAINT [FK_finance_Contracts_Records] FOREIGN KEY ([RecordsId_FK]) REFERENCES [finance].[Records] ([RecordsId]);
GO
ALTER TABLE [finance].[Shipments] WITH CHECK ADD CONSTRAINT [FK_finance_Shipments_Entries] FOREIGN KEY ([EntriesId_FK]) REFERENCES [finance].[Entries] ([EntriesId]);
GO
ALTER TABLE [finance].[Adjustments] WITH CHECK ADD CONSTRAINT [FK_finance_Adjustments_Documents] FOREIGN KEY ([DocumentsId_FK]) REFERENCES [finance].[Documents] ([DocumentsId]);
GO
ALTER TABLE [finance].[Allocations] WITH CHECK ADD CONSTRAINT [FK_finance_Allocations_Orders] FOREIGN KEY ([OrdersId_FK]) REFERENCES [finance].[Orders] ([OrdersId]);
GO
ALTER TABLE [finance].[Metrics] WITH CHECK ADD CONSTRAINT [FK_finance_Metrics_Allocations] FOREIGN KEY ([AllocationsId_FK]) REFERENCES [finance].[Allocations] ([AllocationsId]);
GO
ALTER TABLE [finance].[Parameters] WITH CHECK ADD CONSTRAINT [FK_finance_Parameters_Events] FOREIGN KEY ([EventsId_FK]) REFERENCES [finance].[Events] ([EventsId]);
GO
ALTER TABLE [finance].[Snapshots] WITH CHECK ADD CONSTRAINT [FK_finance_Snapshots_Parcels] FOREIGN KEY ([ParcelsId_FK]) REFERENCES [finance].[Parcels] ([ParcelsId]);
GO
ALTER TABLE [finance].[Audits] WITH CHECK ADD CONSTRAINT [FK_finance_Audits_Records] FOREIGN KEY ([RecordsId_FK]) REFERENCES [finance].[Records] ([RecordsId]);
GO
ALTER TABLE [finance].[Ledgers] WITH CHECK ADD CONSTRAINT [FK_finance_Ledgers_To_sales_Estimates] FOREIGN KEY ([Cross_sales_EstimatesId]) REFERENCES [sales].[Estimates] ([EstimatesId]);
GO
ALTER TABLE [finance].[Accounts] WITH CHECK ADD CONSTRAINT [FK_finance_Accounts_Metrics] FOREIGN KEY ([MetricsId_FK]) REFERENCES [finance].[Metrics] ([MetricsId]);
GO
ALTER TABLE [finance].[Vouchers] WITH CHECK ADD CONSTRAINT [FK_finance_Vouchers_Shipments] FOREIGN KEY ([ShipmentsId_FK]) REFERENCES [finance].[Shipments] ([ShipmentsId]);
GO
ALTER TABLE [finance].[Disputes] WITH CHECK ADD CONSTRAINT [FK_finance_Disputes_Events] FOREIGN KEY ([EventsId_FK]) REFERENCES [finance].[Events] ([EventsId]);
GO
ALTER TABLE [finance].[Invoices] WITH CHECK ADD CONSTRAINT [FK_finance_Invoices_Transactions] FOREIGN KEY ([TransactionsId_FK]) REFERENCES [finance].[Transactions] ([TransactionsId]);
GO
ALTER TABLE [finance].[Receipts] WITH CHECK ADD CONSTRAINT [FK_finance_Receipts_Snapshots] FOREIGN KEY ([SnapshotsId_FK]) REFERENCES [finance].[Snapshots] ([SnapshotsId]);
GO
ALTER TABLE [finance].[Discounts] WITH CHECK ADD CONSTRAINT [FK_finance_Discounts_Schedules] FOREIGN KEY ([SchedulesId_FK]) REFERENCES [finance].[Schedules] ([SchedulesId]);
GO
ALTER TABLE [finance].[Promotions] WITH CHECK ADD CONSTRAINT [FK_finance_Promotions_Events] FOREIGN KEY ([EventsId_FK]) REFERENCES [finance].[Events] ([EventsId]);
GO
ALTER TABLE [finance].[Quotes] WITH CHECK ADD CONSTRAINT [FK_finance_Quotes_Batches] FOREIGN KEY ([BatchesId_FK]) REFERENCES [finance].[Batches] ([BatchesId]);
GO
ALTER TABLE [finance].[Proposals] WITH CHECK ADD CONSTRAINT [FK_finance_Proposals_Discounts] FOREIGN KEY ([DiscountsId_FK]) REFERENCES [finance].[Discounts] ([DiscountsId]);
GO
ALTER TABLE [finance].[Proposals] WITH CHECK ADD CONSTRAINT [FK_finance_Proposals_Self] FOREIGN KEY ([ParentProposalsId]) REFERENCES [finance].[Proposals] ([ProposalsId]);
GO
ALTER TABLE [finance].[Suppliers] WITH CHECK ADD CONSTRAINT [FK_finance_Suppliers_Invoices] FOREIGN KEY ([InvoicesId_FK]) REFERENCES [finance].[Invoices] ([InvoicesId]);
GO
ALTER TABLE [finance].[Customers] WITH CHECK ADD CONSTRAINT [FK_finance_Customers_Snapshots] FOREIGN KEY ([SnapshotsId_FK]) REFERENCES [finance].[Snapshots] ([SnapshotsId]);
GO
ALTER TABLE [finance].[Partners] WITH CHECK ADD CONSTRAINT [FK_finance_Partners_Metrics] FOREIGN KEY ([MetricsId_FK]) REFERENCES [finance].[Metrics] ([MetricsId]);
GO
ALTER TABLE [finance].[Notifications] WITH CHECK ADD CONSTRAINT [FK_finance_Notifications_Contracts] FOREIGN KEY ([ContractsId_FK]) REFERENCES [finance].[Contracts] ([ContractsId]);
GO
ALTER TABLE [finance].[Messages] WITH CHECK ADD CONSTRAINT [FK_finance_Messages_Events] FOREIGN KEY ([EventsId_FK]) REFERENCES [finance].[Events] ([EventsId]);
GO
ALTER TABLE [logistics].[Items] WITH CHECK ADD CONSTRAINT [FK_logistics_Items_Orders] FOREIGN KEY ([OrdersId_FK]) REFERENCES [logistics].[Orders] ([OrdersId]);
GO
ALTER TABLE [logistics].[Transactions] WITH CHECK ADD CONSTRAINT [FK_logistics_Transactions_Orders] FOREIGN KEY ([OrdersId_FK]) REFERENCES [logistics].[Orders] ([OrdersId]);
GO
ALTER TABLE [logistics].[Categories] WITH CHECK ADD CONSTRAINT [FK_logistics_Categories_Orders] FOREIGN KEY ([OrdersId_FK]) REFERENCES [logistics].[Orders] ([OrdersId]);
GO
ALTER TABLE [logistics].[Entries] WITH CHECK ADD CONSTRAINT [FK_logistics_Entries_Batches] FOREIGN KEY ([BatchesId_FK]) REFERENCES [logistics].[Batches] ([BatchesId]);
GO
ALTER TABLE [logistics].[Events] WITH CHECK ADD CONSTRAINT [FK_logistics_Events_Orders] FOREIGN KEY ([OrdersId_FK]) REFERENCES [logistics].[Orders] ([OrdersId]);
GO
ALTER TABLE [logistics].[Profiles] WITH CHECK ADD CONSTRAINT [FK_logistics_Profiles_Items] FOREIGN KEY ([ItemsId_FK]) REFERENCES [logistics].[Items] ([ItemsId]);
GO
ALTER TABLE [logistics].[Contracts] WITH CHECK ADD CONSTRAINT [FK_logistics_Contracts_Profiles] FOREIGN KEY ([ProfilesId_FK]) REFERENCES [logistics].[Profiles] ([ProfilesId]);
GO
ALTER TABLE [logistics].[Shipments] WITH CHECK ADD CONSTRAINT [FK_logistics_Shipments_Contracts] FOREIGN KEY ([ContractsId_FK]) REFERENCES [logistics].[Contracts] ([ContractsId]);
GO
ALTER TABLE [logistics].[Parcels] WITH CHECK ADD CONSTRAINT [FK_logistics_Parcels_To_sales_Settlements] FOREIGN KEY ([Cross_sales_SettlementsId]) REFERENCES [sales].[Settlements] ([SettlementsId]);
GO
ALTER TABLE [logistics].[Adjustments] WITH CHECK ADD CONSTRAINT [FK_logistics_Adjustments_Items] FOREIGN KEY ([ItemsId_FK]) REFERENCES [logistics].[Items] ([ItemsId]);
GO
ALTER TABLE [logistics].[Allocations] WITH CHECK ADD CONSTRAINT [FK_logistics_Allocations_Orders] FOREIGN KEY ([OrdersId_FK]) REFERENCES [logistics].[Orders] ([OrdersId]);
GO
ALTER TABLE [logistics].[Metrics] WITH CHECK ADD CONSTRAINT [FK_logistics_Metrics_Categories] FOREIGN KEY ([CategoriesId_FK]) REFERENCES [logistics].[Categories] ([CategoriesId]);
GO
ALTER TABLE [logistics].[Parameters] WITH CHECK ADD CONSTRAINT [FK_logistics_Parameters_Contracts] FOREIGN KEY ([ContractsId_FK]) REFERENCES [logistics].[Contracts] ([ContractsId]);
GO
ALTER TABLE [logistics].[Snapshots] WITH CHECK ADD CONSTRAINT [FK_logistics_Snapshots_Profiles] FOREIGN KEY ([ProfilesId_FK]) REFERENCES [logistics].[Profiles] ([ProfilesId]);
GO
ALTER TABLE [logistics].[Audits] WITH CHECK ADD CONSTRAINT [FK_logistics_Audits_Settings] FOREIGN KEY ([SettingsId_FK]) REFERENCES [logistics].[Settings] ([SettingsId]);
GO
ALTER TABLE [logistics].[Accounts] WITH CHECK ADD CONSTRAINT [FK_logistics_Accounts_Items] FOREIGN KEY ([ItemsId_FK]) REFERENCES [logistics].[Items] ([ItemsId]);
GO
ALTER TABLE [logistics].[Accounts] WITH CHECK ADD CONSTRAINT [FK_logistics_Accounts_Self] FOREIGN KEY ([ParentAccountsId]) REFERENCES [logistics].[Accounts] ([AccountsId]);
GO
ALTER TABLE [logistics].[Vouchers] WITH CHECK ADD CONSTRAINT [FK_logistics_Vouchers_Metrics] FOREIGN KEY ([MetricsId_FK]) REFERENCES [logistics].[Metrics] ([MetricsId]);
GO
ALTER TABLE [logistics].[Disputes] WITH CHECK ADD CONSTRAINT [FK_logistics_Disputes_Items] FOREIGN KEY ([ItemsId_FK]) REFERENCES [logistics].[Items] ([ItemsId]);
GO
ALTER TABLE [logistics].[Invoices] WITH CHECK ADD CONSTRAINT [FK_logistics_Invoices_Audits] FOREIGN KEY ([AuditsId_FK]) REFERENCES [logistics].[Audits] ([AuditsId]);
GO
ALTER TABLE [logistics].[Receipts] WITH CHECK ADD CONSTRAINT [FK_logistics_Receipts_Profiles] FOREIGN KEY ([ProfilesId_FK]) REFERENCES [logistics].[Profiles] ([ProfilesId]);
GO
ALTER TABLE [logistics].[Discounts] WITH CHECK ADD CONSTRAINT [FK_logistics_Discounts_Items] FOREIGN KEY ([ItemsId_FK]) REFERENCES [logistics].[Items] ([ItemsId]);
GO
ALTER TABLE [logistics].[Promotions] WITH CHECK ADD CONSTRAINT [FK_logistics_Promotions_Audits] FOREIGN KEY ([AuditsId_FK]) REFERENCES [logistics].[Audits] ([AuditsId]);
GO
ALTER TABLE [logistics].[Quotes] WITH CHECK ADD CONSTRAINT [FK_logistics_Quotes_Schedules] FOREIGN KEY ([SchedulesId_FK]) REFERENCES [logistics].[Schedules] ([SchedulesId]);
GO
ALTER TABLE [logistics].[Proposals] WITH CHECK ADD CONSTRAINT [FK_logistics_Proposals_Shipments] FOREIGN KEY ([ShipmentsId_FK]) REFERENCES [logistics].[Shipments] ([ShipmentsId]);
GO
ALTER TABLE [logistics].[Suppliers] WITH CHECK ADD CONSTRAINT [FK_logistics_Suppliers_Entries] FOREIGN KEY ([EntriesId_FK]) REFERENCES [logistics].[Entries] ([EntriesId]);
GO
ALTER TABLE [logistics].[Customers] WITH CHECK ADD CONSTRAINT [FK_logistics_Customers_Promotions] FOREIGN KEY ([PromotionsId_FK]) REFERENCES [logistics].[Promotions] ([PromotionsId]);
GO
ALTER TABLE [logistics].[Partners] WITH CHECK ADD CONSTRAINT [FK_logistics_Partners_Statements] FOREIGN KEY ([StatementsId_FK]) REFERENCES [logistics].[Statements] ([StatementsId]);
GO
ALTER TABLE [logistics].[Notifications] WITH CHECK ADD CONSTRAINT [FK_logistics_Notifications_Snapshots] FOREIGN KEY ([SnapshotsId_FK]) REFERENCES [logistics].[Snapshots] ([SnapshotsId]);
GO
ALTER TABLE [logistics].[Messages] WITH CHECK ADD CONSTRAINT [FK_logistics_Messages_Schedules] FOREIGN KEY ([SchedulesId_FK]) REFERENCES [logistics].[Schedules] ([SchedulesId]);
GO
ALTER TABLE [crm].[Transactions] WITH CHECK ADD CONSTRAINT [FK_crm_Transactions_Items] FOREIGN KEY ([ItemsId_FK]) REFERENCES [crm].[Items] ([ItemsId]);
GO
ALTER TABLE [crm].[Batches] WITH CHECK ADD CONSTRAINT [FK_crm_Batches_To_sales_Parameters] FOREIGN KEY ([Cross_sales_ParametersId]) REFERENCES [sales].[Parameters] ([ParametersId]);
GO
ALTER TABLE [crm].[Categories] WITH CHECK ADD CONSTRAINT [FK_crm_Categories_Transactions] FOREIGN KEY ([TransactionsId_FK]) REFERENCES [crm].[Transactions] ([TransactionsId]);
GO
ALTER TABLE [crm].[Entries] WITH CHECK ADD CONSTRAINT [FK_crm_Entries_Categories] FOREIGN KEY ([CategoriesId_FK]) REFERENCES [crm].[Categories] ([CategoriesId]);
GO
ALTER TABLE [crm].[Events] WITH CHECK ADD CONSTRAINT [FK_crm_Events_Transactions] FOREIGN KEY ([TransactionsId_FK]) REFERENCES [crm].[Transactions] ([TransactionsId]);
GO
ALTER TABLE [crm].[Profiles] WITH CHECK ADD CONSTRAINT [FK_crm_Profiles_Transactions] FOREIGN KEY ([TransactionsId_FK]) REFERENCES [crm].[Transactions] ([TransactionsId]);
GO
ALTER TABLE [crm].[Contracts] WITH CHECK ADD CONSTRAINT [FK_crm_Contracts_Entries] FOREIGN KEY ([EntriesId_FK]) REFERENCES [crm].[Entries] ([EntriesId]);
GO
ALTER TABLE [crm].[Contracts] WITH CHECK ADD CONSTRAINT [FK_crm_Contracts_Self] FOREIGN KEY ([ParentContractsId]) REFERENCES [crm].[Contracts] ([ContractsId]);
GO
ALTER TABLE [crm].[Shipments] WITH CHECK ADD CONSTRAINT [FK_crm_Shipments_Transactions] FOREIGN KEY ([TransactionsId_FK]) REFERENCES [crm].[Transactions] ([TransactionsId]);
GO
ALTER TABLE [crm].[Adjustments] WITH CHECK ADD CONSTRAINT [FK_crm_Adjustments_Profiles] FOREIGN KEY ([ProfilesId_FK]) REFERENCES [crm].[Profiles] ([ProfilesId]);
GO
ALTER TABLE [crm].[Allocations] WITH CHECK ADD CONSTRAINT [FK_crm_Allocations_Categories] FOREIGN KEY ([CategoriesId_FK]) REFERENCES [crm].[Categories] ([CategoriesId]);
GO
ALTER TABLE [crm].[Metrics] WITH CHECK ADD CONSTRAINT [FK_crm_Metrics_Batches] FOREIGN KEY ([BatchesId_FK]) REFERENCES [crm].[Batches] ([BatchesId]);
GO
ALTER TABLE [crm].[Parameters] WITH CHECK ADD CONSTRAINT [FK_crm_Parameters_Batches] FOREIGN KEY ([BatchesId_FK]) REFERENCES [crm].[Batches] ([BatchesId]);
GO
ALTER TABLE [crm].[Snapshots] WITH CHECK ADD CONSTRAINT [FK_crm_Snapshots_Documents] FOREIGN KEY ([DocumentsId_FK]) REFERENCES [crm].[Documents] ([DocumentsId]);
GO
ALTER TABLE [crm].[Audits] WITH CHECK ADD CONSTRAINT [FK_crm_Audits_Metrics] FOREIGN KEY ([MetricsId_FK]) REFERENCES [crm].[Metrics] ([MetricsId]);
GO
ALTER TABLE [crm].[Accounts] WITH CHECK ADD CONSTRAINT [FK_crm_Accounts_Adjustments] FOREIGN KEY ([AdjustmentsId_FK]) REFERENCES [crm].[Adjustments] ([AdjustmentsId]);
GO
ALTER TABLE [crm].[Vouchers] WITH CHECK ADD CONSTRAINT [FK_crm_Vouchers_Batches] FOREIGN KEY ([BatchesId_FK]) REFERENCES [crm].[Batches] ([BatchesId]);
GO
ALTER TABLE [crm].[Disputes] WITH CHECK ADD CONSTRAINT [FK_crm_Disputes_Records] FOREIGN KEY ([RecordsId_FK]) REFERENCES [crm].[Records] ([RecordsId]);
GO
ALTER TABLE [crm].[Invoices] WITH CHECK ADD CONSTRAINT [FK_crm_Invoices_Accounts] FOREIGN KEY ([AccountsId_FK]) REFERENCES [crm].[Accounts] ([AccountsId]);
GO
ALTER TABLE [crm].[Receipts] WITH CHECK ADD CONSTRAINT [FK_crm_Receipts_Entries] FOREIGN KEY ([EntriesId_FK]) REFERENCES [crm].[Entries] ([EntriesId]);
GO
ALTER TABLE [crm].[Discounts] WITH CHECK ADD CONSTRAINT [FK_crm_Discounts_Disputes] FOREIGN KEY ([DisputesId_FK]) REFERENCES [crm].[Disputes] ([DisputesId]);
GO
ALTER TABLE [crm].[Promotions] WITH CHECK ADD CONSTRAINT [FK_crm_Promotions_Contracts] FOREIGN KEY ([ContractsId_FK]) REFERENCES [crm].[Contracts] ([ContractsId]);
GO
ALTER TABLE [crm].[Quotes] WITH CHECK ADD CONSTRAINT [FK_crm_Quotes_Batches] FOREIGN KEY ([BatchesId_FK]) REFERENCES [crm].[Batches] ([BatchesId]);
GO
ALTER TABLE [crm].[Proposals] WITH CHECK ADD CONSTRAINT [FK_crm_Proposals_Accounts] FOREIGN KEY ([AccountsId_FK]) REFERENCES [crm].[Accounts] ([AccountsId]);
GO
ALTER TABLE [crm].[Suppliers] WITH CHECK ADD CONSTRAINT [FK_crm_Suppliers_Metrics] FOREIGN KEY ([MetricsId_FK]) REFERENCES [crm].[Metrics] ([MetricsId]);
GO
ALTER TABLE [crm].[Vendors] WITH CHECK ADD CONSTRAINT [FK_crm_Vendors_To_inventory_Shipments] FOREIGN KEY ([Cross_inventory_ShipmentsId]) REFERENCES [inventory].[Shipments] ([ShipmentsId]);
GO
ALTER TABLE [crm].[Customers] WITH CHECK ADD CONSTRAINT [FK_crm_Customers_Batches] FOREIGN KEY ([BatchesId_FK]) REFERENCES [crm].[Batches] ([BatchesId]);
GO
ALTER TABLE [crm].[Partners] WITH CHECK ADD CONSTRAINT [FK_crm_Partners_Proposals] FOREIGN KEY ([ProposalsId_FK]) REFERENCES [crm].[Proposals] ([ProposalsId]);
GO
ALTER TABLE [crm].[Notifications] WITH CHECK ADD CONSTRAINT [FK_crm_Notifications_Settlements] FOREIGN KEY ([SettlementsId_FK]) REFERENCES [crm].[Settlements] ([SettlementsId]);
GO
ALTER TABLE [crm].[Messages] WITH CHECK ADD CONSTRAINT [FK_crm_Messages_Disputes] FOREIGN KEY ([DisputesId_FK]) REFERENCES [crm].[Disputes] ([DisputesId]);
GO
ALTER TABLE [procurement].[Items] WITH CHECK ADD CONSTRAINT [FK_procurement_Items_Orders] FOREIGN KEY ([OrdersId_FK]) REFERENCES [procurement].[Orders] ([OrdersId]);
GO
ALTER TABLE [procurement].[Transactions] WITH CHECK ADD CONSTRAINT [FK_procurement_Transactions_Orders] FOREIGN KEY ([OrdersId_FK]) REFERENCES [procurement].[Orders] ([OrdersId]);
GO
ALTER TABLE [procurement].[Categories] WITH CHECK ADD CONSTRAINT [FK_procurement_Categories_Orders] FOREIGN KEY ([OrdersId_FK]) REFERENCES [procurement].[Orders] ([OrdersId]);
GO
ALTER TABLE [procurement].[Entries] WITH CHECK ADD CONSTRAINT [FK_procurement_Entries_Transactions] FOREIGN KEY ([TransactionsId_FK]) REFERENCES [procurement].[Transactions] ([TransactionsId]);
GO
ALTER TABLE [procurement].[Events] WITH CHECK ADD CONSTRAINT [FK_procurement_Events_Orders] FOREIGN KEY ([OrdersId_FK]) REFERENCES [procurement].[Orders] ([OrdersId]);
GO
ALTER TABLE [procurement].[Profiles] WITH CHECK ADD CONSTRAINT [FK_procurement_Profiles_Categories] FOREIGN KEY ([CategoriesId_FK]) REFERENCES [procurement].[Categories] ([CategoriesId]);
GO
ALTER TABLE [procurement].[Contracts] WITH CHECK ADD CONSTRAINT [FK_procurement_Contracts_Transactions] FOREIGN KEY ([TransactionsId_FK]) REFERENCES [procurement].[Transactions] ([TransactionsId]);
GO
ALTER TABLE [procurement].[Shipments] WITH CHECK ADD CONSTRAINT [FK_procurement_Shipments_Contracts] FOREIGN KEY ([ContractsId_FK]) REFERENCES [procurement].[Contracts] ([ContractsId]);
GO
ALTER TABLE [procurement].[Adjustments] WITH CHECK ADD CONSTRAINT [FK_procurement_Adjustments_Entries] FOREIGN KEY ([EntriesId_FK]) REFERENCES [procurement].[Entries] ([EntriesId]);
GO
ALTER TABLE [procurement].[Allocations] WITH CHECK ADD CONSTRAINT [FK_procurement_Allocations_Orders] FOREIGN KEY ([OrdersId_FK]) REFERENCES [procurement].[Orders] ([OrdersId]);
GO
ALTER TABLE [procurement].[Metrics] WITH CHECK ADD CONSTRAINT [FK_procurement_Metrics_Parcels] FOREIGN KEY ([ParcelsId_FK]) REFERENCES [procurement].[Parcels] ([ParcelsId]);
GO
ALTER TABLE [procurement].[Parameters] WITH CHECK ADD CONSTRAINT [FK_procurement_Parameters_Allocations] FOREIGN KEY ([AllocationsId_FK]) REFERENCES [procurement].[Allocations] ([AllocationsId]);
GO
ALTER TABLE [procurement].[Snapshots] WITH CHECK ADD CONSTRAINT [FK_procurement_Snapshots_Entries] FOREIGN KEY ([EntriesId_FK]) REFERENCES [procurement].[Entries] ([EntriesId]);
GO
ALTER TABLE [procurement].[Audits] WITH CHECK ADD CONSTRAINT [FK_procurement_Audits_Parcels] FOREIGN KEY ([ParcelsId_FK]) REFERENCES [procurement].[Parcels] ([ParcelsId]);
GO
ALTER TABLE [procurement].[Accounts] WITH CHECK ADD CONSTRAINT [FK_procurement_Accounts_Contracts] FOREIGN KEY ([ContractsId_FK]) REFERENCES [procurement].[Contracts] ([ContractsId]);
GO
ALTER TABLE [procurement].[Vouchers] WITH CHECK ADD CONSTRAINT [FK_procurement_Vouchers_Accounts] FOREIGN KEY ([AccountsId_FK]) REFERENCES [procurement].[Accounts] ([AccountsId]);
GO
ALTER TABLE [procurement].[Disputes] WITH CHECK ADD CONSTRAINT [FK_procurement_Disputes_Adjustments] FOREIGN KEY ([AdjustmentsId_FK]) REFERENCES [procurement].[Adjustments] ([AdjustmentsId]);
GO
ALTER TABLE [procurement].[Invoices] WITH CHECK ADD CONSTRAINT [FK_procurement_Invoices_Batches] FOREIGN KEY ([BatchesId_FK]) REFERENCES [procurement].[Batches] ([BatchesId]);
GO
ALTER TABLE [procurement].[Statements] WITH CHECK ADD CONSTRAINT [FK_procurement_Statements_To_inventory_Categories] FOREIGN KEY ([Cross_inventory_CategoriesId]) REFERENCES [inventory].[Categories] ([CategoriesId]);
GO
ALTER TABLE [procurement].[Receipts] WITH CHECK ADD CONSTRAINT [FK_procurement_Receipts_Contracts] FOREIGN KEY ([ContractsId_FK]) REFERENCES [procurement].[Contracts] ([ContractsId]);
GO
ALTER TABLE [procurement].[Receipts] WITH CHECK ADD CONSTRAINT [FK_procurement_Receipts_Self] FOREIGN KEY ([ParentReceiptsId]) REFERENCES [procurement].[Receipts] ([ReceiptsId]);
GO
ALTER TABLE [procurement].[Discounts] WITH CHECK ADD CONSTRAINT [FK_procurement_Discounts_Items] FOREIGN KEY ([ItemsId_FK]) REFERENCES [procurement].[Items] ([ItemsId]);
GO
ALTER TABLE [procurement].[Promotions] WITH CHECK ADD CONSTRAINT [FK_procurement_Promotions_Adjustments] FOREIGN KEY ([AdjustmentsId_FK]) REFERENCES [procurement].[Adjustments] ([AdjustmentsId]);
GO
ALTER TABLE [procurement].[Quotes] WITH CHECK ADD CONSTRAINT [FK_procurement_Quotes_Entries] FOREIGN KEY ([EntriesId_FK]) REFERENCES [procurement].[Entries] ([EntriesId]);
GO
ALTER TABLE [procurement].[Proposals] WITH CHECK ADD CONSTRAINT [FK_procurement_Proposals_Accounts] FOREIGN KEY ([AccountsId_FK]) REFERENCES [procurement].[Accounts] ([AccountsId]);
GO
ALTER TABLE [procurement].[Suppliers] WITH CHECK ADD CONSTRAINT [FK_procurement_Suppliers_Schedules] FOREIGN KEY ([SchedulesId_FK]) REFERENCES [procurement].[Schedules] ([SchedulesId]);
GO
ALTER TABLE [procurement].[Customers] WITH CHECK ADD CONSTRAINT [FK_procurement_Customers_Items] FOREIGN KEY ([ItemsId_FK]) REFERENCES [procurement].[Items] ([ItemsId]);
GO
ALTER TABLE [procurement].[Partners] WITH CHECK ADD CONSTRAINT [FK_procurement_Partners_Quotes] FOREIGN KEY ([QuotesId_FK]) REFERENCES [procurement].[Quotes] ([QuotesId]);
GO
ALTER TABLE [procurement].[Notifications] WITH CHECK ADD CONSTRAINT [FK_procurement_Notifications_Snapshots] FOREIGN KEY ([SnapshotsId_FK]) REFERENCES [procurement].[Snapshots] ([SnapshotsId]);
GO
ALTER TABLE [procurement].[Messages] WITH CHECK ADD CONSTRAINT [FK_procurement_Messages_Adjustments] FOREIGN KEY ([AdjustmentsId_FK]) REFERENCES [procurement].[Adjustments] ([AdjustmentsId]);
GO
ALTER TABLE [catalog].[Items] WITH CHECK ADD CONSTRAINT [FK_catalog_Items_Orders] FOREIGN KEY ([OrdersId_FK]) REFERENCES [catalog].[Orders] ([OrdersId]);
GO
ALTER TABLE [catalog].[Transactions] WITH CHECK ADD CONSTRAINT [FK_catalog_Transactions_Orders] FOREIGN KEY ([OrdersId_FK]) REFERENCES [catalog].[Orders] ([OrdersId]);
GO
ALTER TABLE [catalog].[Categories] WITH CHECK ADD CONSTRAINT [FK_catalog_Categories_Transactions] FOREIGN KEY ([TransactionsId_FK]) REFERENCES [catalog].[Transactions] ([TransactionsId]);
GO
ALTER TABLE [catalog].[Entries] WITH CHECK ADD CONSTRAINT [FK_catalog_Entries_Categories] FOREIGN KEY ([CategoriesId_FK]) REFERENCES [catalog].[Categories] ([CategoriesId]);
GO
ALTER TABLE [catalog].[Events] WITH CHECK ADD CONSTRAINT [FK_catalog_Events_Items] FOREIGN KEY ([ItemsId_FK]) REFERENCES [catalog].[Items] ([ItemsId]);
GO
ALTER TABLE [catalog].[Profiles] WITH CHECK ADD CONSTRAINT [FK_catalog_Profiles_Items] FOREIGN KEY ([ItemsId_FK]) REFERENCES [catalog].[Items] ([ItemsId]);
GO
ALTER TABLE [catalog].[Contracts] WITH CHECK ADD CONSTRAINT [FK_catalog_Contracts_Profiles] FOREIGN KEY ([ProfilesId_FK]) REFERENCES [catalog].[Profiles] ([ProfilesId]);
GO
ALTER TABLE [catalog].[Shipments] WITH CHECK ADD CONSTRAINT [FK_catalog_Shipments_Entries] FOREIGN KEY ([EntriesId_FK]) REFERENCES [catalog].[Entries] ([EntriesId]);
GO
ALTER TABLE [catalog].[Adjustments] WITH CHECK ADD CONSTRAINT [FK_catalog_Adjustments_Profiles] FOREIGN KEY ([ProfilesId_FK]) REFERENCES [catalog].[Profiles] ([ProfilesId]);
GO
ALTER TABLE [catalog].[Allocations] WITH CHECK ADD CONSTRAINT [FK_catalog_Allocations_Contracts] FOREIGN KEY ([ContractsId_FK]) REFERENCES [catalog].[Contracts] ([ContractsId]);
GO
ALTER TABLE [catalog].[Metrics] WITH CHECK ADD CONSTRAINT [FK_catalog_Metrics_Shipments] FOREIGN KEY ([ShipmentsId_FK]) REFERENCES [catalog].[Shipments] ([ShipmentsId]);
GO
ALTER TABLE [catalog].[Metrics] WITH CHECK ADD CONSTRAINT [FK_catalog_Metrics_Self] FOREIGN KEY ([ParentMetricsId]) REFERENCES [catalog].[Metrics] ([MetricsId]);
GO
ALTER TABLE [catalog].[Parameters] WITH CHECK ADD CONSTRAINT [FK_catalog_Parameters_Profiles] FOREIGN KEY ([ProfilesId_FK]) REFERENCES [catalog].[Profiles] ([ProfilesId]);
GO
ALTER TABLE [catalog].[Settings] WITH CHECK ADD CONSTRAINT [FK_catalog_Settings_To_sales_Customers] FOREIGN KEY ([Cross_sales_CustomersId]) REFERENCES [sales].[Customers] ([CustomersId]);
GO
ALTER TABLE [catalog].[Snapshots] WITH CHECK ADD CONSTRAINT [FK_catalog_Snapshots_Profiles] FOREIGN KEY ([ProfilesId_FK]) REFERENCES [catalog].[Profiles] ([ProfilesId]);
GO
ALTER TABLE [catalog].[Audits] WITH CHECK ADD CONSTRAINT [FK_catalog_Audits_Shipments] FOREIGN KEY ([ShipmentsId_FK]) REFERENCES [catalog].[Shipments] ([ShipmentsId]);
GO
ALTER TABLE [catalog].[Accounts] WITH CHECK ADD CONSTRAINT [FK_catalog_Accounts_Parameters] FOREIGN KEY ([ParametersId_FK]) REFERENCES [catalog].[Parameters] ([ParametersId]);
GO
ALTER TABLE [catalog].[Vouchers] WITH CHECK ADD CONSTRAINT [FK_catalog_Vouchers_Transactions] FOREIGN KEY ([TransactionsId_FK]) REFERENCES [catalog].[Transactions] ([TransactionsId]);
GO
ALTER TABLE [catalog].[Disputes] WITH CHECK ADD CONSTRAINT [FK_catalog_Disputes_Accounts] FOREIGN KEY ([AccountsId_FK]) REFERENCES [catalog].[Accounts] ([AccountsId]);
GO
ALTER TABLE [catalog].[Invoices] WITH CHECK ADD CONSTRAINT [FK_catalog_Invoices_Documents] FOREIGN KEY ([DocumentsId_FK]) REFERENCES [catalog].[Documents] ([DocumentsId]);
GO
ALTER TABLE [catalog].[Receipts] WITH CHECK ADD CONSTRAINT [FK_catalog_Receipts_Shipments] FOREIGN KEY ([ShipmentsId_FK]) REFERENCES [catalog].[Shipments] ([ShipmentsId]);
GO
ALTER TABLE [catalog].[Discounts] WITH CHECK ADD CONSTRAINT [FK_catalog_Discounts_Receipts] FOREIGN KEY ([ReceiptsId_FK]) REFERENCES [catalog].[Receipts] ([ReceiptsId]);
GO
ALTER TABLE [catalog].[Promotions] WITH CHECK ADD CONSTRAINT [FK_catalog_Promotions_Events] FOREIGN KEY ([EventsId_FK]) REFERENCES [catalog].[Events] ([EventsId]);
GO
ALTER TABLE [catalog].[Quotes] WITH CHECK ADD CONSTRAINT [FK_catalog_Quotes_Profiles] FOREIGN KEY ([ProfilesId_FK]) REFERENCES [catalog].[Profiles] ([ProfilesId]);
GO
ALTER TABLE [catalog].[Proposals] WITH CHECK ADD CONSTRAINT [FK_catalog_Proposals_Snapshots] FOREIGN KEY ([SnapshotsId_FK]) REFERENCES [catalog].[Snapshots] ([SnapshotsId]);
GO
ALTER TABLE [catalog].[Suppliers] WITH CHECK ADD CONSTRAINT [FK_catalog_Suppliers_Contracts] FOREIGN KEY ([ContractsId_FK]) REFERENCES [catalog].[Contracts] ([ContractsId]);
GO
ALTER TABLE [catalog].[Customers] WITH CHECK ADD CONSTRAINT [FK_catalog_Customers_Statements] FOREIGN KEY ([StatementsId_FK]) REFERENCES [catalog].[Statements] ([StatementsId]);
GO
ALTER TABLE [catalog].[Partners] WITH CHECK ADD CONSTRAINT [FK_catalog_Partners_Settings] FOREIGN KEY ([SettingsId_FK]) REFERENCES [catalog].[Settings] ([SettingsId]);
GO
ALTER TABLE [catalog].[Notifications] WITH CHECK ADD CONSTRAINT [FK_catalog_Notifications_Items] FOREIGN KEY ([ItemsId_FK]) REFERENCES [catalog].[Items] ([ItemsId]);
GO
ALTER TABLE [catalog].[Messages] WITH CHECK ADD CONSTRAINT [FK_catalog_Messages_Proposals] FOREIGN KEY ([ProposalsId_FK]) REFERENCES [catalog].[Proposals] ([ProposalsId]);
GO
ALTER TABLE [billing].[Items] WITH CHECK ADD CONSTRAINT [FK_billing_Items_Orders] FOREIGN KEY ([OrdersId_FK]) REFERENCES [billing].[Orders] ([OrdersId]);
GO
ALTER TABLE [billing].[Transactions] WITH CHECK ADD CONSTRAINT [FK_billing_Transactions_Orders] FOREIGN KEY ([OrdersId_FK]) REFERENCES [billing].[Orders] ([OrdersId]);
GO
ALTER TABLE [billing].[Categories] WITH CHECK ADD CONSTRAINT [FK_billing_Categories_Orders] FOREIGN KEY ([OrdersId_FK]) REFERENCES [billing].[Orders] ([OrdersId]);
GO
ALTER TABLE [billing].[Categories] WITH CHECK ADD CONSTRAINT [FK_billing_Categories_Self] FOREIGN KEY ([ParentCategoriesId]) REFERENCES [billing].[Categories] ([CategoriesId]);
GO
ALTER TABLE [billing].[Entries] WITH CHECK ADD CONSTRAINT [FK_billing_Entries_Items] FOREIGN KEY ([ItemsId_FK]) REFERENCES [billing].[Items] ([ItemsId]);
GO
ALTER TABLE [billing].[Events] WITH CHECK ADD CONSTRAINT [FK_billing_Events_Orders] FOREIGN KEY ([OrdersId_FK]) REFERENCES [billing].[Orders] ([OrdersId]);
GO
ALTER TABLE [billing].[Profiles] WITH CHECK ADD CONSTRAINT [FK_billing_Profiles_Orders] FOREIGN KEY ([OrdersId_FK]) REFERENCES [billing].[Orders] ([OrdersId]);
GO
ALTER TABLE [billing].[Documents] WITH CHECK ADD CONSTRAINT [FK_billing_Documents_To_sales_Promotions] FOREIGN KEY ([Cross_sales_PromotionsId]) REFERENCES [sales].[Promotions] ([PromotionsId]);
GO
ALTER TABLE [billing].[Contracts] WITH CHECK ADD CONSTRAINT [FK_billing_Contracts_Records] FOREIGN KEY ([RecordsId_FK]) REFERENCES [billing].[Records] ([RecordsId]);
GO
ALTER TABLE [billing].[Shipments] WITH CHECK ADD CONSTRAINT [FK_billing_Shipments_Records] FOREIGN KEY ([RecordsId_FK]) REFERENCES [billing].[Records] ([RecordsId]);
GO
ALTER TABLE [billing].[Adjustments] WITH CHECK ADD CONSTRAINT [FK_billing_Adjustments_Shipments] FOREIGN KEY ([ShipmentsId_FK]) REFERENCES [billing].[Shipments] ([ShipmentsId]);
GO
ALTER TABLE [billing].[tbl_CustomerIntegrationKeys] WITH CHECK ADD CONSTRAINT [FK_billing_tbl_CustomerIntegrationKeys_Orders] FOREIGN KEY ([OrdersId_FK]) REFERENCES [billing].[Orders] ([OrdersId]);
GO
ALTER TABLE [billing].[Metrics] WITH CHECK ADD CONSTRAINT [FK_billing_Metrics_Events] FOREIGN KEY ([EventsId_FK]) REFERENCES [billing].[Events] ([EventsId]);
GO
ALTER TABLE [billing].[Parameters] WITH CHECK ADD CONSTRAINT [FK_billing_Parameters_Items] FOREIGN KEY ([ItemsId_FK]) REFERENCES [billing].[Items] ([ItemsId]);
GO
ALTER TABLE [billing].[Snapshots] WITH CHECK ADD CONSTRAINT [FK_billing_Snapshots_Adjustments] FOREIGN KEY ([AdjustmentsId_FK]) REFERENCES [billing].[Adjustments] ([AdjustmentsId]);
GO
ALTER TABLE [billing].[Audits] WITH CHECK ADD CONSTRAINT [FK_billing_Audits_Schedules] FOREIGN KEY ([SchedulesId_FK]) REFERENCES [billing].[Schedules] ([SchedulesId]);
GO
ALTER TABLE [billing].[Accounts] WITH CHECK ADD CONSTRAINT [FK_billing_Accounts_Items] FOREIGN KEY ([ItemsId_FK]) REFERENCES [billing].[Items] ([ItemsId]);
GO
ALTER TABLE [billing].[Vouchers] WITH CHECK ADD CONSTRAINT [FK_billing_Vouchers_Events] FOREIGN KEY ([EventsId_FK]) REFERENCES [billing].[Events] ([EventsId]);
GO
ALTER TABLE [billing].[Disputes] WITH CHECK ADD CONSTRAINT [FK_billing_Disputes_Items] FOREIGN KEY ([ItemsId_FK]) REFERENCES [billing].[Items] ([ItemsId]);
GO
ALTER TABLE [billing].[Invoices] WITH CHECK ADD CONSTRAINT [FK_billing_Invoices_Parcels] FOREIGN KEY ([ParcelsId_FK]) REFERENCES [billing].[Parcels] ([ParcelsId]);
GO
ALTER TABLE [billing].[Receipts] WITH CHECK ADD CONSTRAINT [FK_billing_Receipts_Adjustments] FOREIGN KEY ([AdjustmentsId_FK]) REFERENCES [billing].[Adjustments] ([AdjustmentsId]);
GO
ALTER TABLE [billing].[Discounts] WITH CHECK ADD CONSTRAINT [FK_billing_Discounts_Items] FOREIGN KEY ([ItemsId_FK]) REFERENCES [billing].[Items] ([ItemsId]);
GO
ALTER TABLE [billing].[Promotions] WITH CHECK ADD CONSTRAINT [FK_billing_Promotions_Events] FOREIGN KEY ([EventsId_FK]) REFERENCES [billing].[Events] ([EventsId]);
GO
ALTER TABLE [billing].[Quotes] WITH CHECK ADD CONSTRAINT [FK_billing_Quotes_Receipts] FOREIGN KEY ([ReceiptsId_FK]) REFERENCES [billing].[Receipts] ([ReceiptsId]);
GO
ALTER TABLE [billing].[Proposals] WITH CHECK ADD CONSTRAINT [FK_billing_Proposals_Events] FOREIGN KEY ([EventsId_FK]) REFERENCES [billing].[Events] ([EventsId]);
GO
ALTER TABLE [billing].[Proposals] WITH CHECK ADD CONSTRAINT [FK_billing_Proposals_Self] FOREIGN KEY ([ParentProposalsId]) REFERENCES [billing].[Proposals] ([ProposalsId]);
GO
ALTER TABLE [billing].[Suppliers] WITH CHECK ADD CONSTRAINT [FK_billing_Suppliers_Quotes] FOREIGN KEY ([QuotesId_FK]) REFERENCES [billing].[Quotes] ([QuotesId]);
GO
ALTER TABLE [billing].[Customers] WITH CHECK ADD CONSTRAINT [FK_billing_Customers_Adjustments] FOREIGN KEY ([AdjustmentsId_FK]) REFERENCES [billing].[Adjustments] ([AdjustmentsId]);
GO
ALTER TABLE [billing].[Partners] WITH CHECK ADD CONSTRAINT [FK_billing_Partners_Categories] FOREIGN KEY ([CategoriesId_FK]) REFERENCES [billing].[Categories] ([CategoriesId]);
GO
ALTER TABLE [billing].[Notifications] WITH CHECK ADD CONSTRAINT [FK_billing_Notifications_Suppliers] FOREIGN KEY ([SuppliersId_FK]) REFERENCES [billing].[Suppliers] ([SuppliersId]);
GO
ALTER TABLE [support].[Items] WITH CHECK ADD CONSTRAINT [FK_support_Items_To_sales_Settlements] FOREIGN KEY ([Cross_sales_SettlementsId]) REFERENCES [sales].[Settlements] ([SettlementsId]);
GO
ALTER TABLE [support].[Transactions] WITH CHECK ADD CONSTRAINT [FK_support_Transactions_Items] FOREIGN KEY ([ItemsId_FK]) REFERENCES [support].[Items] ([ItemsId]);
GO
ALTER TABLE [support].[tbl_PaymentGateways] WITH CHECK ADD CONSTRAINT [FK_support_tbl_PaymentGateways_Transactions] FOREIGN KEY ([TransactionsId_FK]) REFERENCES [support].[Transactions] ([TransactionsId]);
GO
ALTER TABLE [support].[Entries] WITH CHECK ADD CONSTRAINT [FK_support_Entries_Transactions] FOREIGN KEY ([TransactionsId_FK]) REFERENCES [support].[Transactions] ([TransactionsId]);
GO
ALTER TABLE [support].[Records] WITH CHECK ADD CONSTRAINT [FK_support_Records_Entries] FOREIGN KEY ([EntriesId_FK]) REFERENCES [support].[Entries] ([EntriesId]);
GO
ALTER TABLE [support].[Profiles] WITH CHECK ADD CONSTRAINT [FK_support_Profiles_Items] FOREIGN KEY ([ItemsId_FK]) REFERENCES [support].[Items] ([ItemsId]);
GO
ALTER TABLE [support].[Documents] WITH CHECK ADD CONSTRAINT [FK_support_Documents_Profiles] FOREIGN KEY ([ProfilesId_FK]) REFERENCES [support].[Profiles] ([ProfilesId]);
GO
ALTER TABLE [support].[Shipments] WITH CHECK ADD CONSTRAINT [FK_support_Shipments_tbl_PaymentGateways] FOREIGN KEY ([tbl_PaymentGatewaysId_FK]) REFERENCES [support].[tbl_PaymentGateways] ([tbl_PaymentGatewaysId]);
GO
ALTER TABLE [support].[Parcels] WITH CHECK ADD CONSTRAINT [FK_support_Parcels_Entries] FOREIGN KEY ([EntriesId_FK]) REFERENCES [support].[Entries] ([EntriesId]);
GO
ALTER TABLE [support].[Allocations] WITH CHECK ADD CONSTRAINT [FK_support_Allocations_Adjustments] FOREIGN KEY ([AdjustmentsId_FK]) REFERENCES [support].[Adjustments] ([AdjustmentsId]);
GO
ALTER TABLE [support].[Schedules] WITH CHECK ADD CONSTRAINT [FK_support_Schedules_Transactions] FOREIGN KEY ([TransactionsId_FK]) REFERENCES [support].[Transactions] ([TransactionsId]);
GO
ALTER TABLE [support].[Parameters] WITH CHECK ADD CONSTRAINT [FK_support_Parameters_tbl_PaymentGateways] FOREIGN KEY ([tbl_PaymentGatewaysId_FK]) REFERENCES [support].[tbl_PaymentGateways] ([tbl_PaymentGatewaysId]);
GO
ALTER TABLE [support].[Settings] WITH CHECK ADD CONSTRAINT [FK_support_Settings_Parameters] FOREIGN KEY ([ParametersId_FK]) REFERENCES [support].[Parameters] ([ParametersId]);
GO
ALTER TABLE [support].[Audits] WITH CHECK ADD CONSTRAINT [FK_support_Audits_Parameters] FOREIGN KEY ([ParametersId_FK]) REFERENCES [support].[Parameters] ([ParametersId]);
GO
ALTER TABLE [support].[Ledgers] WITH CHECK ADD CONSTRAINT [FK_support_Ledgers_Audits] FOREIGN KEY ([AuditsId_FK]) REFERENCES [support].[Audits] ([AuditsId]);
GO
ALTER TABLE [support].[Vouchers] WITH CHECK ADD CONSTRAINT [FK_support_Vouchers_Documents] FOREIGN KEY ([DocumentsId_FK]) REFERENCES [support].[Documents] ([DocumentsId]);
GO
ALTER TABLE [support].[Settlements] WITH CHECK ADD CONSTRAINT [FK_support_Settlements_Contracts] FOREIGN KEY ([ContractsId_FK]) REFERENCES [support].[Contracts] ([ContractsId]);
GO
ALTER TABLE [support].[Invoices] WITH CHECK ADD CONSTRAINT [FK_support_Invoices_tbl_PaymentGateways] FOREIGN KEY ([tbl_PaymentGatewaysId_FK]) REFERENCES [support].[tbl_PaymentGateways] ([tbl_PaymentGatewaysId]);
GO
ALTER TABLE [support].[Statements] WITH CHECK ADD CONSTRAINT [FK_support_Statements_Allocations] FOREIGN KEY ([AllocationsId_FK]) REFERENCES [support].[Allocations] ([AllocationsId]);
GO
ALTER TABLE [support].[Discounts] WITH CHECK ADD CONSTRAINT [FK_support_Discounts_Allocations] FOREIGN KEY ([AllocationsId_FK]) REFERENCES [support].[Allocations] ([AllocationsId]);
GO
ALTER TABLE [support].[Coupons] WITH CHECK ADD CONSTRAINT [FK_support_Coupons_Items] FOREIGN KEY ([ItemsId_FK]) REFERENCES [support].[Items] ([ItemsId]);
GO
ALTER TABLE [support].[Quotes] WITH CHECK ADD CONSTRAINT [FK_support_Quotes_Records] FOREIGN KEY ([RecordsId_FK]) REFERENCES [support].[Records] ([RecordsId]);
GO
ALTER TABLE [support].[Estimates] WITH CHECK ADD CONSTRAINT [FK_support_Estimates_Statements] FOREIGN KEY ([StatementsId_FK]) REFERENCES [support].[Statements] ([StatementsId]);
GO
ALTER TABLE [support].[Proposals] WITH CHECK ADD CONSTRAINT [FK_support_Proposals_To_inventory_Settings] FOREIGN KEY ([Cross_inventory_SettingsId]) REFERENCES [inventory].[Settings] ([SettingsId]);
GO
ALTER TABLE [support].[Suppliers] WITH CHECK ADD CONSTRAINT [FK_support_Suppliers_Categories] FOREIGN KEY ([CategoriesId_FK]) REFERENCES [support].[Categories] ([CategoriesId]);
GO
ALTER TABLE [support].[Vendors] WITH CHECK ADD CONSTRAINT [FK_support_Vendors_Discounts] FOREIGN KEY ([DiscountsId_FK]) REFERENCES [support].[Discounts] ([DiscountsId]);
GO
ALTER TABLE [support].[Partners] WITH CHECK ADD CONSTRAINT [FK_support_Partners_Profiles] FOREIGN KEY ([ProfilesId_FK]) REFERENCES [support].[Profiles] ([ProfilesId]);
GO
ALTER TABLE [support].[Agents] WITH CHECK ADD CONSTRAINT [FK_support_Agents_Customers] FOREIGN KEY ([CustomersId_FK]) REFERENCES [support].[Customers] ([CustomersId]);
GO
ALTER TABLE [analytics].[Items] WITH CHECK ADD CONSTRAINT [FK_analytics_Items_Orders] FOREIGN KEY ([OrdersId_FK]) REFERENCES [analytics].[Orders] ([OrdersId]);
GO
ALTER TABLE [analytics].[Batches] WITH CHECK ADD CONSTRAINT [FK_analytics_Batches_Items] FOREIGN KEY ([ItemsId_FK]) REFERENCES [analytics].[Items] ([ItemsId]);
GO
ALTER TABLE [analytics].[Categories] WITH CHECK ADD CONSTRAINT [FK_analytics_Categories_Batches] FOREIGN KEY ([BatchesId_FK]) REFERENCES [analytics].[Batches] ([BatchesId]);
GO
ALTER TABLE [analytics].[Records] WITH CHECK ADD CONSTRAINT [FK_analytics_Records_Entries] FOREIGN KEY ([EntriesId_FK]) REFERENCES [analytics].[Entries] ([EntriesId]);
GO
ALTER TABLE [analytics].[Events] WITH CHECK ADD CONSTRAINT [FK_analytics_Events_Records] FOREIGN KEY ([RecordsId_FK]) REFERENCES [analytics].[Records] ([RecordsId]);
GO
ALTER TABLE [analytics].[Documents] WITH CHECK ADD CONSTRAINT [FK_analytics_Documents_Orders] FOREIGN KEY ([OrdersId_FK]) REFERENCES [analytics].[Orders] ([OrdersId]);
GO
ALTER TABLE [analytics].[Contracts] WITH CHECK ADD CONSTRAINT [FK_analytics_Contracts_Entries] FOREIGN KEY ([EntriesId_FK]) REFERENCES [analytics].[Entries] ([EntriesId]);
GO
ALTER TABLE [analytics].[Parcels] WITH CHECK ADD CONSTRAINT [FK_analytics_Parcels_Orders] FOREIGN KEY ([OrdersId_FK]) REFERENCES [analytics].[Orders] ([OrdersId]);
GO
ALTER TABLE [analytics].[Parcels] WITH CHECK ADD CONSTRAINT [FK_analytics_Parcels_Self] FOREIGN KEY ([ParentParcelsId]) REFERENCES [analytics].[Parcels] ([ParcelsId]);
GO
ALTER TABLE [analytics].[Adjustments] WITH CHECK ADD CONSTRAINT [FK_analytics_Adjustments_Batches] FOREIGN KEY ([BatchesId_FK]) REFERENCES [analytics].[Batches] ([BatchesId]);
GO
ALTER TABLE [analytics].[Schedules] WITH CHECK ADD CONSTRAINT [FK_analytics_Schedules_Entries] FOREIGN KEY ([EntriesId_FK]) REFERENCES [analytics].[Entries] ([EntriesId]);
GO
ALTER TABLE [analytics].[Metrics] WITH CHECK ADD CONSTRAINT [FK_analytics_Metrics_Orders] FOREIGN KEY ([OrdersId_FK]) REFERENCES [analytics].[Orders] ([OrdersId]);
GO
ALTER TABLE [analytics].[Settings] WITH CHECK ADD CONSTRAINT [FK_analytics_Settings_Entries] FOREIGN KEY ([EntriesId_FK]) REFERENCES [analytics].[Entries] ([EntriesId]);
GO
ALTER TABLE [analytics].[Snapshots] WITH CHECK ADD CONSTRAINT [FK_analytics_Snapshots_Allocations] FOREIGN KEY ([AllocationsId_FK]) REFERENCES [analytics].[Allocations] ([AllocationsId]);
GO
ALTER TABLE [analytics].[Ledgers] WITH CHECK ADD CONSTRAINT [FK_analytics_Ledgers_Batches] FOREIGN KEY ([BatchesId_FK]) REFERENCES [analytics].[Batches] ([BatchesId]);
GO
ALTER TABLE [analytics].[Accounts] WITH CHECK ADD CONSTRAINT [FK_analytics_Accounts_Orders] FOREIGN KEY ([OrdersId_FK]) REFERENCES [analytics].[Orders] ([OrdersId]);
GO
ALTER TABLE [analytics].[Settlements] WITH CHECK ADD CONSTRAINT [FK_analytics_Settlements_Batches] FOREIGN KEY ([BatchesId_FK]) REFERENCES [analytics].[Batches] ([BatchesId]);
GO
ALTER TABLE [analytics].[Disputes] WITH CHECK ADD CONSTRAINT [FK_analytics_Disputes_Profiles] FOREIGN KEY ([ProfilesId_FK]) REFERENCES [analytics].[Profiles] ([ProfilesId]);
GO
ALTER TABLE [analytics].[Invoices] WITH CHECK ADD CONSTRAINT [FK_analytics_Invoices_To_inventory_Shipments] FOREIGN KEY ([Cross_inventory_ShipmentsId]) REFERENCES [inventory].[Shipments] ([ShipmentsId]);
GO
ALTER TABLE [analytics].[Statements] WITH CHECK ADD CONSTRAINT [FK_analytics_Statements_Accounts] FOREIGN KEY ([AccountsId_FK]) REFERENCES [analytics].[Accounts] ([AccountsId]);
GO
ALTER TABLE [analytics].[Receipts] WITH CHECK ADD CONSTRAINT [FK_analytics_Receipts_Entries] FOREIGN KEY ([EntriesId_FK]) REFERENCES [analytics].[Entries] ([EntriesId]);
GO
ALTER TABLE [analytics].[Coupons] WITH CHECK ADD CONSTRAINT [FK_analytics_Coupons_Orders] FOREIGN KEY ([OrdersId_FK]) REFERENCES [analytics].[Orders] ([OrdersId]);
GO
ALTER TABLE [analytics].[Promotions] WITH CHECK ADD CONSTRAINT [FK_analytics_Promotions_Metrics] FOREIGN KEY ([MetricsId_FK]) REFERENCES [analytics].[Metrics] ([MetricsId]);
GO
ALTER TABLE [analytics].[Estimates] WITH CHECK ADD CONSTRAINT [FK_analytics_Estimates_Items] FOREIGN KEY ([ItemsId_FK]) REFERENCES [analytics].[Items] ([ItemsId]);
GO
ALTER TABLE [analytics].[Proposals] WITH CHECK ADD CONSTRAINT [FK_analytics_Proposals_Audits] FOREIGN KEY ([AuditsId_FK]) REFERENCES [analytics].[Audits] ([AuditsId]);
GO
ALTER TABLE [analytics].[Vendors] WITH CHECK ADD CONSTRAINT [FK_analytics_Vendors_Statements] FOREIGN KEY ([StatementsId_FK]) REFERENCES [analytics].[Statements] ([StatementsId]);
GO
ALTER TABLE [analytics].[Customers] WITH CHECK ADD CONSTRAINT [FK_analytics_Customers_Schedules] FOREIGN KEY ([SchedulesId_FK]) REFERENCES [analytics].[Schedules] ([SchedulesId]);
GO
ALTER TABLE [analytics].[Agents] WITH CHECK ADD CONSTRAINT [FK_analytics_Agents_Statements] FOREIGN KEY ([StatementsId_FK]) REFERENCES [analytics].[Statements] ([StatementsId]);
GO
ALTER TABLE [analytics].[Notifications] WITH CHECK ADD CONSTRAINT [FK_analytics_Notifications_Metrics] FOREIGN KEY ([MetricsId_FK]) REFERENCES [analytics].[Metrics] ([MetricsId]);
GO
ALTER TABLE [compliance].[Items] WITH CHECK ADD CONSTRAINT [FK_compliance_Items_Orders] FOREIGN KEY ([OrdersId_FK]) REFERENCES [compliance].[Orders] ([OrdersId]);
GO
ALTER TABLE [compliance].[Items] WITH CHECK ADD CONSTRAINT [FK_compliance_Items_Self] FOREIGN KEY ([ParentItemsId]) REFERENCES [compliance].[Items] ([ItemsId]);
GO
ALTER TABLE [compliance].[Transactions] WITH CHECK ADD CONSTRAINT [FK_compliance_Transactions_Items] FOREIGN KEY ([ItemsId_FK]) REFERENCES [compliance].[Items] ([ItemsId]);
GO
ALTER TABLE [compliance].[Categories] WITH CHECK ADD CONSTRAINT [FK_compliance_Categories_Batches] FOREIGN KEY ([BatchesId_FK]) REFERENCES [compliance].[Batches] ([BatchesId]);
GO
ALTER TABLE [compliance].[Entries] WITH CHECK ADD CONSTRAINT [FK_compliance_Entries_Categories] FOREIGN KEY ([CategoriesId_FK]) REFERENCES [compliance].[Categories] ([CategoriesId]);
GO
ALTER TABLE [compliance].[Events] WITH CHECK ADD CONSTRAINT [FK_compliance_Events_Categories] FOREIGN KEY ([CategoriesId_FK]) REFERENCES [compliance].[Categories] ([CategoriesId]);
GO
ALTER TABLE [compliance].[Profiles] WITH CHECK ADD CONSTRAINT [FK_compliance_Profiles_Batches] FOREIGN KEY ([BatchesId_FK]) REFERENCES [compliance].[Batches] ([BatchesId]);
GO
ALTER TABLE [compliance].[Contracts] WITH CHECK ADD CONSTRAINT [FK_compliance_Contracts_Documents] FOREIGN KEY ([DocumentsId_FK]) REFERENCES [compliance].[Documents] ([DocumentsId]);
GO
ALTER TABLE [compliance].[Shipments] WITH CHECK ADD CONSTRAINT [FK_compliance_Shipments_Profiles] FOREIGN KEY ([ProfilesId_FK]) REFERENCES [compliance].[Profiles] ([ProfilesId]);
GO
ALTER TABLE [compliance].[Adjustments] WITH CHECK ADD CONSTRAINT [FK_compliance_Adjustments_Categories] FOREIGN KEY ([CategoriesId_FK]) REFERENCES [compliance].[Categories] ([CategoriesId]);
GO
ALTER TABLE [compliance].[Allocations] WITH CHECK ADD CONSTRAINT [FK_compliance_Allocations_Shipments] FOREIGN KEY ([ShipmentsId_FK]) REFERENCES [compliance].[Shipments] ([ShipmentsId]);
GO
ALTER TABLE [compliance].[Metrics] WITH CHECK ADD CONSTRAINT [FK_compliance_Metrics_Shipments] FOREIGN KEY ([ShipmentsId_FK]) REFERENCES [compliance].[Shipments] ([ShipmentsId]);
GO
ALTER TABLE [compliance].[Parameters] WITH CHECK ADD CONSTRAINT [FK_compliance_Parameters_Parcels] FOREIGN KEY ([ParcelsId_FK]) REFERENCES [compliance].[Parcels] ([ParcelsId]);
GO
ALTER TABLE [compliance].[Settings] WITH CHECK ADD CONSTRAINT [FK_compliance_Settings_To_inventory_Entries] FOREIGN KEY ([Cross_inventory_EntriesId]) REFERENCES [inventory].[Entries] ([EntriesId]);
GO
ALTER TABLE [compliance].[Snapshots] WITH CHECK ADD CONSTRAINT [FK_compliance_Snapshots_Contracts] FOREIGN KEY ([ContractsId_FK]) REFERENCES [compliance].[Contracts] ([ContractsId]);
GO
ALTER TABLE [compliance].[Audits] WITH CHECK ADD CONSTRAINT [FK_compliance_Audits_Categories] FOREIGN KEY ([CategoriesId_FK]) REFERENCES [compliance].[Categories] ([CategoriesId]);
GO
ALTER TABLE [compliance].[Accounts] WITH CHECK ADD CONSTRAINT [FK_compliance_Accounts_Audits] FOREIGN KEY ([AuditsId_FK]) REFERENCES [compliance].[Audits] ([AuditsId]);
GO
ALTER TABLE [compliance].[Vouchers] WITH CHECK ADD CONSTRAINT [FK_compliance_Vouchers_Ledgers] FOREIGN KEY ([LedgersId_FK]) REFERENCES [compliance].[Ledgers] ([LedgersId]);
GO
ALTER TABLE [compliance].[Disputes] WITH CHECK ADD CONSTRAINT [FK_compliance_Disputes_Categories] FOREIGN KEY ([CategoriesId_FK]) REFERENCES [compliance].[Categories] ([CategoriesId]);
GO
ALTER TABLE [compliance].[Invoices] WITH CHECK ADD CONSTRAINT [FK_compliance_Invoices_Contracts] FOREIGN KEY ([ContractsId_FK]) REFERENCES [compliance].[Contracts] ([ContractsId]);
GO
ALTER TABLE [compliance].[Receipts] WITH CHECK ADD CONSTRAINT [FK_compliance_Receipts_Items] FOREIGN KEY ([ItemsId_FK]) REFERENCES [compliance].[Items] ([ItemsId]);
GO
ALTER TABLE [compliance].[Discounts] WITH CHECK ADD CONSTRAINT [FK_compliance_Discounts_Parcels] FOREIGN KEY ([ParcelsId_FK]) REFERENCES [compliance].[Parcels] ([ParcelsId]);
GO
ALTER TABLE [compliance].[Promotions] WITH CHECK ADD CONSTRAINT [FK_compliance_Promotions_Contracts] FOREIGN KEY ([ContractsId_FK]) REFERENCES [compliance].[Contracts] ([ContractsId]);
GO
ALTER TABLE [compliance].[Promotions] WITH CHECK ADD CONSTRAINT [FK_compliance_Promotions_Self] FOREIGN KEY ([ParentPromotionsId]) REFERENCES [compliance].[Promotions] ([PromotionsId]);
GO
ALTER TABLE [compliance].[Quotes] WITH CHECK ADD CONSTRAINT [FK_compliance_Quotes_Statements] FOREIGN KEY ([StatementsId_FK]) REFERENCES [compliance].[Statements] ([StatementsId]);
GO
ALTER TABLE [compliance].[Proposals] WITH CHECK ADD CONSTRAINT [FK_compliance_Proposals_Quotes] FOREIGN KEY ([QuotesId_FK]) REFERENCES [compliance].[Quotes] ([QuotesId]);
GO
ALTER TABLE [compliance].[Suppliers] WITH CHECK ADD CONSTRAINT [FK_compliance_Suppliers_Snapshots] FOREIGN KEY ([SnapshotsId_FK]) REFERENCES [compliance].[Snapshots] ([SnapshotsId]);
GO
ALTER TABLE [compliance].[Customers] WITH CHECK ADD CONSTRAINT [FK_compliance_Customers_Discounts] FOREIGN KEY ([DiscountsId_FK]) REFERENCES [compliance].[Discounts] ([DiscountsId]);
GO
ALTER TABLE [compliance].[Partners] WITH CHECK ADD CONSTRAINT [FK_compliance_Partners_Parameters] FOREIGN KEY ([ParametersId_FK]) REFERENCES [compliance].[Parameters] ([ParametersId]);
GO
ALTER TABLE [compliance].[Notifications] WITH CHECK ADD CONSTRAINT [FK_compliance_Notifications_Quotes] FOREIGN KEY ([QuotesId_FK]) REFERENCES [compliance].[Quotes] ([QuotesId]);
GO

-- 5. Secondary Indexes
CREATE NONCLUSTERED INDEX [IX_sales_Categories_TransactionsId_FK] ON [sales].[Categories] ([TransactionsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_sales_Events_BatchesId_FK] ON [sales].[Events] ([BatchesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_sales_Profiles_BatchesId_FK] ON [sales].[Profiles] ([BatchesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_sales_Contracts_ParentContractsId] ON [sales].[Contracts] ([ParentContractsId] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_sales_Shipments_BatchesId_FK] ON [sales].[Shipments] ([BatchesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_sales_Adjustments_BatchesId_FK] ON [sales].[Adjustments] ([BatchesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_sales_Allocations_BatchesId_FK] ON [sales].[Allocations] ([BatchesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_sales_Metrics_BatchesId_FK] ON [sales].[Metrics] ([BatchesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_sales_Parameters_BatchesId_FK] ON [sales].[Parameters] ([BatchesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_sales_Snapshots_BatchesId_FK] ON [sales].[Snapshots] ([BatchesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_sales_Audits_BatchesId_FK] ON [sales].[Audits] ([BatchesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_sales_Accounts_BatchesId_FK] ON [sales].[Accounts] ([BatchesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_sales_Vouchers_BatchesId_FK] ON [sales].[Vouchers] ([BatchesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_sales_Disputes_BatchesId_FK] ON [sales].[Disputes] ([BatchesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_sales_Invoices_CategoriesId_FK] ON [sales].[Invoices] ([CategoriesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_sales_Receipts_CategoriesId_FK] ON [sales].[Receipts] ([CategoriesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_sales_Discounts_CategoriesId_FK] ON [sales].[Discounts] ([CategoriesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_sales_Promotions_CategoriesId_FK] ON [sales].[Promotions] ([CategoriesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_sales_Quotes_CategoriesId_FK] ON [sales].[Quotes] ([CategoriesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_sales_Proposals_CategoriesId_FK] ON [sales].[Proposals] ([CategoriesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_sales_Suppliers_CategoriesId_FK] ON [sales].[Suppliers] ([CategoriesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_sales_Customers_CategoriesId_FK] ON [sales].[Customers] ([CategoriesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_sales_Partners_CategoriesId_FK] ON [sales].[Partners] ([CategoriesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_sales_Notifications_CategoriesId_FK] ON [sales].[Notifications] ([CategoriesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_sales_Notifications_ParentNotificationsId] ON [sales].[Notifications] ([ParentNotificationsId] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_sales_Messages_CategoriesId_FK] ON [sales].[Messages] ([CategoriesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_inventory_Items_OrdersId_FK] ON [inventory].[Items] ([OrdersId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_inventory_Categories_ItemsId_FK] ON [inventory].[Categories] ([ItemsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_inventory_Entries_CategoriesId_FK] ON [inventory].[Entries] ([CategoriesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_inventory_Events_ItemsId_FK] ON [inventory].[Events] ([ItemsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_inventory_Profiles_ItemsId_FK] ON [inventory].[Profiles] ([ItemsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_inventory_Shipments_ContractsId_FK] ON [inventory].[Shipments] ([ContractsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_inventory_Adjustments_OrdersId_FK] ON [inventory].[Adjustments] ([OrdersId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_inventory_Allocations_ContractsId_FK] ON [inventory].[Allocations] ([ContractsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_inventory_Metrics_TransactionsId_FK] ON [inventory].[Metrics] ([TransactionsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_inventory_Parameters_MetricsId_FK] ON [inventory].[Parameters] ([MetricsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_inventory_Snapshots_ParcelsId_FK] ON [inventory].[Snapshots] ([ParcelsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_inventory_Audits_ContractsId_FK] ON [inventory].[Audits] ([ContractsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_inventory_Accounts_EntriesId_FK] ON [inventory].[Accounts] ([EntriesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_inventory_Vouchers_TransactionsId_FK] ON [inventory].[Vouchers] ([TransactionsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_inventory_Disputes_VouchersId_FK] ON [inventory].[Disputes] ([VouchersId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_inventory_Invoices_AccountsId_FK] ON [inventory].[Invoices] ([AccountsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_inventory_Receipts_AuditsId_FK] ON [inventory].[Receipts] ([AuditsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_inventory_Receipts_ParentReceiptsId] ON [inventory].[Receipts] ([ParentReceiptsId] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_inventory_Discounts_SnapshotsId_FK] ON [inventory].[Discounts] ([SnapshotsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_inventory_Promotions_ParametersId_FK] ON [inventory].[Promotions] ([ParametersId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_inventory_Quotes_MetricsId_FK] ON [inventory].[Quotes] ([MetricsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_inventory_Proposals_MetricsId_FK] ON [inventory].[Proposals] ([MetricsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_inventory_Suppliers_SchedulesId_FK] ON [inventory].[Suppliers] ([SchedulesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_inventory_Customers_AdjustmentsId_FK] ON [inventory].[Customers] ([AdjustmentsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_inventory_Partners_ParcelsId_FK] ON [inventory].[Partners] ([ParcelsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_inventory_Agents_Cross_sales_CategoriesId] ON [inventory].[Agents] ([Cross_sales_CategoriesId] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_inventory_Notifications_ContractsId_FK] ON [inventory].[Notifications] ([ContractsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_inventory_Messages_DocumentsId_FK] ON [inventory].[Messages] ([DocumentsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_hr_Items_OrdersId_FK] ON [hr].[Items] ([OrdersId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_hr_Transactions_OrdersId_FK] ON [hr].[Transactions] ([OrdersId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_hr_Entries_INVENTORY_STAGING_TEMPId_FK] ON [hr].[Entries] ([INVENTORY_STAGING_TEMPId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_hr_Events_OrdersId_FK] ON [hr].[Events] ([OrdersId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_hr_Profiles_INVENTORY_STAGING_TEMPId_FK] ON [hr].[Profiles] ([INVENTORY_STAGING_TEMPId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_hr_Contracts_INVENTORY_STAGING_TEMPId_FK] ON [hr].[Contracts] ([INVENTORY_STAGING_TEMPId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_hr_Adjustments_RecordsId_FK] ON [hr].[Adjustments] ([RecordsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_hr_Allocations_OrdersId_FK] ON [hr].[Allocations] ([OrdersId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_hr_Metrics_INVENTORY_STAGING_TEMPId_FK] ON [hr].[Metrics] ([INVENTORY_STAGING_TEMPId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_hr_Parameters_EntriesId_FK] ON [hr].[Parameters] ([EntriesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_hr_Snapshots_AdjustmentsId_FK] ON [hr].[Snapshots] ([AdjustmentsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_hr_Audits_DocumentsId_FK] ON [hr].[Audits] ([DocumentsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_hr_Accounts_ItemsId_FK] ON [hr].[Accounts] ([ItemsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_hr_Vouchers_AuditsId_FK] ON [hr].[Vouchers] ([AuditsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_hr_Disputes_AdjustmentsId_FK] ON [hr].[Disputes] ([AdjustmentsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_hr_Invoices_ContractsId_FK] ON [hr].[Invoices] ([ContractsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_hr_Receipts_INVENTORY_STAGING_TEMPId_FK] ON [hr].[Receipts] ([INVENTORY_STAGING_TEMPId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_hr_Discounts_ItemsId_FK] ON [hr].[Discounts] ([ItemsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_hr_Coupons_Cross_sales_AgentsId] ON [hr].[Coupons] ([Cross_sales_AgentsId] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_hr_Promotions_InvoicesId_FK] ON [hr].[Promotions] ([InvoicesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_hr_Quotes_SettlementsId_FK] ON [hr].[Quotes] ([SettlementsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_hr_Proposals_AuditsId_FK] ON [hr].[Proposals] ([AuditsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_hr_Suppliers_SettingsId_FK] ON [hr].[Suppliers] ([SettingsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_hr_Customers_ParametersId_FK] ON [hr].[Customers] ([ParametersId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_hr_Partners_AllocationsId_FK] ON [hr].[Partners] ([AllocationsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_hr_Notifications_ContractsId_FK] ON [hr].[Notifications] ([ContractsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_hr_Messages_ProfilesId_FK] ON [hr].[Messages] ([ProfilesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_finance_Items_OrdersId_FK] ON [finance].[Items] ([OrdersId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_finance_Transactions_OrdersId_FK] ON [finance].[Transactions] ([OrdersId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_finance_Categories_TransactionsId_FK] ON [finance].[Categories] ([TransactionsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_finance_Categories_ParentCategoriesId] ON [finance].[Categories] ([ParentCategoriesId] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_finance_Events_OrdersId_FK] ON [finance].[Events] ([OrdersId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_finance_Profiles_RecordsId_FK] ON [finance].[Profiles] ([RecordsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_finance_Contracts_RecordsId_FK] ON [finance].[Contracts] ([RecordsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_finance_Shipments_EntriesId_FK] ON [finance].[Shipments] ([EntriesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_finance_Allocations_OrdersId_FK] ON [finance].[Allocations] ([OrdersId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_finance_Metrics_AllocationsId_FK] ON [finance].[Metrics] ([AllocationsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_finance_Parameters_EventsId_FK] ON [finance].[Parameters] ([EventsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_finance_Snapshots_ParcelsId_FK] ON [finance].[Snapshots] ([ParcelsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_finance_Audits_RecordsId_FK] ON [finance].[Audits] ([RecordsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_finance_Ledgers_Cross_sales_EstimatesId] ON [finance].[Ledgers] ([Cross_sales_EstimatesId] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_finance_Accounts_MetricsId_FK] ON [finance].[Accounts] ([MetricsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_finance_Vouchers_ShipmentsId_FK] ON [finance].[Vouchers] ([ShipmentsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_finance_Disputes_EventsId_FK] ON [finance].[Disputes] ([EventsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_finance_Invoices_TransactionsId_FK] ON [finance].[Invoices] ([TransactionsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_finance_Receipts_SnapshotsId_FK] ON [finance].[Receipts] ([SnapshotsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_finance_Discounts_SchedulesId_FK] ON [finance].[Discounts] ([SchedulesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_finance_Promotions_EventsId_FK] ON [finance].[Promotions] ([EventsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_finance_Quotes_BatchesId_FK] ON [finance].[Quotes] ([BatchesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_finance_Proposals_DiscountsId_FK] ON [finance].[Proposals] ([DiscountsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_finance_Proposals_ParentProposalsId] ON [finance].[Proposals] ([ParentProposalsId] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_finance_Suppliers_InvoicesId_FK] ON [finance].[Suppliers] ([InvoicesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_finance_Customers_SnapshotsId_FK] ON [finance].[Customers] ([SnapshotsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_finance_Partners_MetricsId_FK] ON [finance].[Partners] ([MetricsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_finance_Notifications_ContractsId_FK] ON [finance].[Notifications] ([ContractsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_finance_Messages_EventsId_FK] ON [finance].[Messages] ([EventsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_logistics_Items_OrdersId_FK] ON [logistics].[Items] ([OrdersId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_logistics_Categories_OrdersId_FK] ON [logistics].[Categories] ([OrdersId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_logistics_Entries_BatchesId_FK] ON [logistics].[Entries] ([BatchesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_logistics_Events_OrdersId_FK] ON [logistics].[Events] ([OrdersId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_logistics_Contracts_ProfilesId_FK] ON [logistics].[Contracts] ([ProfilesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_logistics_Shipments_ContractsId_FK] ON [logistics].[Shipments] ([ContractsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_logistics_Parcels_Cross_sales_SettlementsId] ON [logistics].[Parcels] ([Cross_sales_SettlementsId] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_logistics_Adjustments_ItemsId_FK] ON [logistics].[Adjustments] ([ItemsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_logistics_Allocations_OrdersId_FK] ON [logistics].[Allocations] ([OrdersId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_logistics_Metrics_CategoriesId_FK] ON [logistics].[Metrics] ([CategoriesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_logistics_Parameters_ContractsId_FK] ON [logistics].[Parameters] ([ContractsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_logistics_Snapshots_ProfilesId_FK] ON [logistics].[Snapshots] ([ProfilesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_logistics_Audits_SettingsId_FK] ON [logistics].[Audits] ([SettingsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_logistics_Accounts_ItemsId_FK] ON [logistics].[Accounts] ([ItemsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_logistics_Accounts_ParentAccountsId] ON [logistics].[Accounts] ([ParentAccountsId] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_logistics_Vouchers_MetricsId_FK] ON [logistics].[Vouchers] ([MetricsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_logistics_Disputes_ItemsId_FK] ON [logistics].[Disputes] ([ItemsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_logistics_Invoices_AuditsId_FK] ON [logistics].[Invoices] ([AuditsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_logistics_Receipts_ProfilesId_FK] ON [logistics].[Receipts] ([ProfilesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_logistics_Discounts_ItemsId_FK] ON [logistics].[Discounts] ([ItemsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_logistics_Promotions_AuditsId_FK] ON [logistics].[Promotions] ([AuditsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_logistics_Quotes_SchedulesId_FK] ON [logistics].[Quotes] ([SchedulesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_logistics_Proposals_ShipmentsId_FK] ON [logistics].[Proposals] ([ShipmentsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_logistics_Suppliers_EntriesId_FK] ON [logistics].[Suppliers] ([EntriesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_logistics_Customers_PromotionsId_FK] ON [logistics].[Customers] ([PromotionsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_logistics_Partners_StatementsId_FK] ON [logistics].[Partners] ([StatementsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_logistics_Notifications_SnapshotsId_FK] ON [logistics].[Notifications] ([SnapshotsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_logistics_Messages_SchedulesId_FK] ON [logistics].[Messages] ([SchedulesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_crm_Transactions_ItemsId_FK] ON [crm].[Transactions] ([ItemsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_crm_Batches_Cross_sales_ParametersId] ON [crm].[Batches] ([Cross_sales_ParametersId] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_crm_Categories_TransactionsId_FK] ON [crm].[Categories] ([TransactionsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_crm_Events_TransactionsId_FK] ON [crm].[Events] ([TransactionsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_crm_Profiles_TransactionsId_FK] ON [crm].[Profiles] ([TransactionsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_crm_Contracts_EntriesId_FK] ON [crm].[Contracts] ([EntriesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_crm_Contracts_ParentContractsId] ON [crm].[Contracts] ([ParentContractsId] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_crm_Adjustments_ProfilesId_FK] ON [crm].[Adjustments] ([ProfilesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_crm_Allocations_CategoriesId_FK] ON [crm].[Allocations] ([CategoriesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_crm_Metrics_BatchesId_FK] ON [crm].[Metrics] ([BatchesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_crm_Parameters_BatchesId_FK] ON [crm].[Parameters] ([BatchesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_crm_Snapshots_DocumentsId_FK] ON [crm].[Snapshots] ([DocumentsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_crm_Audits_MetricsId_FK] ON [crm].[Audits] ([MetricsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_crm_Accounts_AdjustmentsId_FK] ON [crm].[Accounts] ([AdjustmentsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_crm_Vouchers_BatchesId_FK] ON [crm].[Vouchers] ([BatchesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_crm_Disputes_RecordsId_FK] ON [crm].[Disputes] ([RecordsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_crm_Invoices_AccountsId_FK] ON [crm].[Invoices] ([AccountsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_crm_Receipts_EntriesId_FK] ON [crm].[Receipts] ([EntriesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_crm_Discounts_DisputesId_FK] ON [crm].[Discounts] ([DisputesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_crm_Promotions_ContractsId_FK] ON [crm].[Promotions] ([ContractsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_crm_Quotes_BatchesId_FK] ON [crm].[Quotes] ([BatchesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_crm_Proposals_AccountsId_FK] ON [crm].[Proposals] ([AccountsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_crm_Suppliers_MetricsId_FK] ON [crm].[Suppliers] ([MetricsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_crm_Vendors_Cross_inventory_ShipmentsId] ON [crm].[Vendors] ([Cross_inventory_ShipmentsId] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_crm_Customers_BatchesId_FK] ON [crm].[Customers] ([BatchesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_crm_Partners_ProposalsId_FK] ON [crm].[Partners] ([ProposalsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_crm_Notifications_SettlementsId_FK] ON [crm].[Notifications] ([SettlementsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_crm_Messages_DisputesId_FK] ON [crm].[Messages] ([DisputesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_procurement_Items_OrdersId_FK] ON [procurement].[Items] ([OrdersId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_procurement_Transactions_OrdersId_FK] ON [procurement].[Transactions] ([OrdersId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_procurement_Categories_OrdersId_FK] ON [procurement].[Categories] ([OrdersId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_procurement_Events_OrdersId_FK] ON [procurement].[Events] ([OrdersId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_procurement_Profiles_CategoriesId_FK] ON [procurement].[Profiles] ([CategoriesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_procurement_Contracts_TransactionsId_FK] ON [procurement].[Contracts] ([TransactionsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_procurement_Shipments_ContractsId_FK] ON [procurement].[Shipments] ([ContractsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_procurement_Adjustments_EntriesId_FK] ON [procurement].[Adjustments] ([EntriesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_procurement_Allocations_OrdersId_FK] ON [procurement].[Allocations] ([OrdersId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_procurement_Metrics_ParcelsId_FK] ON [procurement].[Metrics] ([ParcelsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_procurement_Parameters_AllocationsId_FK] ON [procurement].[Parameters] ([AllocationsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_procurement_Snapshots_EntriesId_FK] ON [procurement].[Snapshots] ([EntriesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_procurement_Audits_ParcelsId_FK] ON [procurement].[Audits] ([ParcelsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_procurement_Accounts_ContractsId_FK] ON [procurement].[Accounts] ([ContractsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_procurement_Vouchers_AccountsId_FK] ON [procurement].[Vouchers] ([AccountsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_procurement_Disputes_AdjustmentsId_FK] ON [procurement].[Disputes] ([AdjustmentsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_procurement_Invoices_BatchesId_FK] ON [procurement].[Invoices] ([BatchesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_procurement_Statements_Cross_inventory_CategoriesId] ON [procurement].[Statements] ([Cross_inventory_CategoriesId] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_procurement_Receipts_ContractsId_FK] ON [procurement].[Receipts] ([ContractsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_procurement_Receipts_ParentReceiptsId] ON [procurement].[Receipts] ([ParentReceiptsId] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_procurement_Discounts_ItemsId_FK] ON [procurement].[Discounts] ([ItemsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_procurement_Promotions_AdjustmentsId_FK] ON [procurement].[Promotions] ([AdjustmentsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_procurement_Quotes_EntriesId_FK] ON [procurement].[Quotes] ([EntriesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_procurement_Proposals_AccountsId_FK] ON [procurement].[Proposals] ([AccountsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_procurement_Suppliers_SchedulesId_FK] ON [procurement].[Suppliers] ([SchedulesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_procurement_Customers_ItemsId_FK] ON [procurement].[Customers] ([ItemsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_procurement_Partners_QuotesId_FK] ON [procurement].[Partners] ([QuotesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_procurement_Notifications_SnapshotsId_FK] ON [procurement].[Notifications] ([SnapshotsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_procurement_Messages_AdjustmentsId_FK] ON [procurement].[Messages] ([AdjustmentsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_catalog_Items_OrdersId_FK] ON [catalog].[Items] ([OrdersId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_catalog_Transactions_OrdersId_FK] ON [catalog].[Transactions] ([OrdersId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_catalog_Categories_TransactionsId_FK] ON [catalog].[Categories] ([TransactionsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_catalog_Entries_CategoriesId_FK] ON [catalog].[Entries] ([CategoriesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_catalog_Events_ItemsId_FK] ON [catalog].[Events] ([ItemsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_catalog_Profiles_ItemsId_FK] ON [catalog].[Profiles] ([ItemsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_catalog_Contracts_ProfilesId_FK] ON [catalog].[Contracts] ([ProfilesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_catalog_Shipments_EntriesId_FK] ON [catalog].[Shipments] ([EntriesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_catalog_Adjustments_ProfilesId_FK] ON [catalog].[Adjustments] ([ProfilesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_catalog_Allocations_ContractsId_FK] ON [catalog].[Allocations] ([ContractsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_catalog_Metrics_ShipmentsId_FK] ON [catalog].[Metrics] ([ShipmentsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_catalog_Metrics_ParentMetricsId] ON [catalog].[Metrics] ([ParentMetricsId] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_catalog_Parameters_ProfilesId_FK] ON [catalog].[Parameters] ([ProfilesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_catalog_Settings_Cross_sales_CustomersId] ON [catalog].[Settings] ([Cross_sales_CustomersId] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_catalog_Snapshots_ProfilesId_FK] ON [catalog].[Snapshots] ([ProfilesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_catalog_Audits_ShipmentsId_FK] ON [catalog].[Audits] ([ShipmentsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_catalog_Accounts_ParametersId_FK] ON [catalog].[Accounts] ([ParametersId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_catalog_Vouchers_TransactionsId_FK] ON [catalog].[Vouchers] ([TransactionsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_catalog_Disputes_AccountsId_FK] ON [catalog].[Disputes] ([AccountsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_catalog_Invoices_DocumentsId_FK] ON [catalog].[Invoices] ([DocumentsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_catalog_Receipts_ShipmentsId_FK] ON [catalog].[Receipts] ([ShipmentsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_catalog_Discounts_ReceiptsId_FK] ON [catalog].[Discounts] ([ReceiptsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_catalog_Promotions_EventsId_FK] ON [catalog].[Promotions] ([EventsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_catalog_Quotes_ProfilesId_FK] ON [catalog].[Quotes] ([ProfilesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_catalog_Proposals_SnapshotsId_FK] ON [catalog].[Proposals] ([SnapshotsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_catalog_Suppliers_ContractsId_FK] ON [catalog].[Suppliers] ([ContractsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_catalog_Customers_StatementsId_FK] ON [catalog].[Customers] ([StatementsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_catalog_Partners_SettingsId_FK] ON [catalog].[Partners] ([SettingsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_catalog_Notifications_ItemsId_FK] ON [catalog].[Notifications] ([ItemsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_catalog_Messages_ProposalsId_FK] ON [catalog].[Messages] ([ProposalsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_billing_Items_OrdersId_FK] ON [billing].[Items] ([OrdersId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_billing_Transactions_OrdersId_FK] ON [billing].[Transactions] ([OrdersId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_billing_Categories_OrdersId_FK] ON [billing].[Categories] ([OrdersId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_billing_Categories_ParentCategoriesId] ON [billing].[Categories] ([ParentCategoriesId] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_billing_Entries_ItemsId_FK] ON [billing].[Entries] ([ItemsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_billing_Profiles_OrdersId_FK] ON [billing].[Profiles] ([OrdersId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_billing_Documents_Cross_sales_PromotionsId] ON [billing].[Documents] ([Cross_sales_PromotionsId] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_billing_Contracts_RecordsId_FK] ON [billing].[Contracts] ([RecordsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_billing_Shipments_RecordsId_FK] ON [billing].[Shipments] ([RecordsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_billing_Adjustments_ShipmentsId_FK] ON [billing].[Adjustments] ([ShipmentsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_billing_tbl_CustomerIntegrationKeys_OrdersId_FK] ON [billing].[tbl_CustomerIntegrationKeys] ([OrdersId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_billing_Metrics_EventsId_FK] ON [billing].[Metrics] ([EventsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_billing_Parameters_ItemsId_FK] ON [billing].[Parameters] ([ItemsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_billing_Snapshots_AdjustmentsId_FK] ON [billing].[Snapshots] ([AdjustmentsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_billing_Audits_SchedulesId_FK] ON [billing].[Audits] ([SchedulesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_billing_Accounts_ItemsId_FK] ON [billing].[Accounts] ([ItemsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_billing_Vouchers_EventsId_FK] ON [billing].[Vouchers] ([EventsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_billing_Disputes_ItemsId_FK] ON [billing].[Disputes] ([ItemsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_billing_Invoices_ParcelsId_FK] ON [billing].[Invoices] ([ParcelsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_billing_Receipts_AdjustmentsId_FK] ON [billing].[Receipts] ([AdjustmentsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_billing_Discounts_ItemsId_FK] ON [billing].[Discounts] ([ItemsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_billing_Promotions_EventsId_FK] ON [billing].[Promotions] ([EventsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_billing_Quotes_ReceiptsId_FK] ON [billing].[Quotes] ([ReceiptsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_billing_Proposals_EventsId_FK] ON [billing].[Proposals] ([EventsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_billing_Proposals_ParentProposalsId] ON [billing].[Proposals] ([ParentProposalsId] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_billing_Suppliers_QuotesId_FK] ON [billing].[Suppliers] ([QuotesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_billing_Customers_AdjustmentsId_FK] ON [billing].[Customers] ([AdjustmentsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_billing_Partners_CategoriesId_FK] ON [billing].[Partners] ([CategoriesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_billing_Notifications_SuppliersId_FK] ON [billing].[Notifications] ([SuppliersId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_support_Items_Cross_sales_SettlementsId] ON [support].[Items] ([Cross_sales_SettlementsId] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_support_Transactions_ItemsId_FK] ON [support].[Transactions] ([ItemsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_support_tbl_PaymentGateways_TransactionsId_FK] ON [support].[tbl_PaymentGateways] ([TransactionsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_support_Entries_TransactionsId_FK] ON [support].[Entries] ([TransactionsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_support_Records_EntriesId_FK] ON [support].[Records] ([EntriesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_support_Profiles_ItemsId_FK] ON [support].[Profiles] ([ItemsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_support_Documents_ProfilesId_FK] ON [support].[Documents] ([ProfilesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_support_Shipments_tbl_PaymentGatewaysId_FK] ON [support].[Shipments] ([tbl_PaymentGatewaysId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_support_Parcels_EntriesId_FK] ON [support].[Parcels] ([EntriesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_support_Allocations_AdjustmentsId_FK] ON [support].[Allocations] ([AdjustmentsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_support_Schedules_TransactionsId_FK] ON [support].[Schedules] ([TransactionsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_support_Parameters_tbl_PaymentGatewaysId_FK] ON [support].[Parameters] ([tbl_PaymentGatewaysId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_support_Settings_ParametersId_FK] ON [support].[Settings] ([ParametersId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_support_Audits_ParametersId_FK] ON [support].[Audits] ([ParametersId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_support_Ledgers_AuditsId_FK] ON [support].[Ledgers] ([AuditsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_support_Vouchers_DocumentsId_FK] ON [support].[Vouchers] ([DocumentsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_support_Settlements_ContractsId_FK] ON [support].[Settlements] ([ContractsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_support_Invoices_tbl_PaymentGatewaysId_FK] ON [support].[Invoices] ([tbl_PaymentGatewaysId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_support_Statements_AllocationsId_FK] ON [support].[Statements] ([AllocationsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_support_Discounts_AllocationsId_FK] ON [support].[Discounts] ([AllocationsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_support_Coupons_ItemsId_FK] ON [support].[Coupons] ([ItemsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_support_Quotes_RecordsId_FK] ON [support].[Quotes] ([RecordsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_support_Estimates_StatementsId_FK] ON [support].[Estimates] ([StatementsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_support_Proposals_Cross_inventory_SettingsId] ON [support].[Proposals] ([Cross_inventory_SettingsId] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_support_Suppliers_CategoriesId_FK] ON [support].[Suppliers] ([CategoriesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_support_Vendors_DiscountsId_FK] ON [support].[Vendors] ([DiscountsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_support_Partners_ProfilesId_FK] ON [support].[Partners] ([ProfilesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_support_Agents_CustomersId_FK] ON [support].[Agents] ([CustomersId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_analytics_Items_OrdersId_FK] ON [analytics].[Items] ([OrdersId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_analytics_Batches_ItemsId_FK] ON [analytics].[Batches] ([ItemsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_analytics_Categories_BatchesId_FK] ON [analytics].[Categories] ([BatchesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_analytics_Records_EntriesId_FK] ON [analytics].[Records] ([EntriesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_analytics_Events_RecordsId_FK] ON [analytics].[Events] ([RecordsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_analytics_Documents_OrdersId_FK] ON [analytics].[Documents] ([OrdersId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_analytics_Contracts_EntriesId_FK] ON [analytics].[Contracts] ([EntriesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_analytics_Parcels_OrdersId_FK] ON [analytics].[Parcels] ([OrdersId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_analytics_Parcels_ParentParcelsId] ON [analytics].[Parcels] ([ParentParcelsId] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_analytics_Adjustments_BatchesId_FK] ON [analytics].[Adjustments] ([BatchesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_analytics_Schedules_EntriesId_FK] ON [analytics].[Schedules] ([EntriesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_analytics_Metrics_OrdersId_FK] ON [analytics].[Metrics] ([OrdersId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_analytics_Settings_EntriesId_FK] ON [analytics].[Settings] ([EntriesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_analytics_Snapshots_AllocationsId_FK] ON [analytics].[Snapshots] ([AllocationsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_analytics_Ledgers_BatchesId_FK] ON [analytics].[Ledgers] ([BatchesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_analytics_Accounts_OrdersId_FK] ON [analytics].[Accounts] ([OrdersId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_analytics_Settlements_BatchesId_FK] ON [analytics].[Settlements] ([BatchesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_analytics_Disputes_ProfilesId_FK] ON [analytics].[Disputes] ([ProfilesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_analytics_Invoices_Cross_inventory_ShipmentsId] ON [analytics].[Invoices] ([Cross_inventory_ShipmentsId] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_analytics_Statements_AccountsId_FK] ON [analytics].[Statements] ([AccountsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_analytics_Receipts_EntriesId_FK] ON [analytics].[Receipts] ([EntriesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_analytics_Coupons_OrdersId_FK] ON [analytics].[Coupons] ([OrdersId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_analytics_Promotions_MetricsId_FK] ON [analytics].[Promotions] ([MetricsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_analytics_Estimates_ItemsId_FK] ON [analytics].[Estimates] ([ItemsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_analytics_Proposals_AuditsId_FK] ON [analytics].[Proposals] ([AuditsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_analytics_Vendors_StatementsId_FK] ON [analytics].[Vendors] ([StatementsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_analytics_Customers_SchedulesId_FK] ON [analytics].[Customers] ([SchedulesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_analytics_Agents_StatementsId_FK] ON [analytics].[Agents] ([StatementsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_analytics_Notifications_MetricsId_FK] ON [analytics].[Notifications] ([MetricsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_compliance_Items_OrdersId_FK] ON [compliance].[Items] ([OrdersId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_compliance_Items_ParentItemsId] ON [compliance].[Items] ([ParentItemsId] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_compliance_Transactions_ItemsId_FK] ON [compliance].[Transactions] ([ItemsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_compliance_Categories_BatchesId_FK] ON [compliance].[Categories] ([BatchesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_compliance_Entries_CategoriesId_FK] ON [compliance].[Entries] ([CategoriesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_compliance_Events_CategoriesId_FK] ON [compliance].[Events] ([CategoriesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_compliance_Profiles_BatchesId_FK] ON [compliance].[Profiles] ([BatchesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_compliance_Contracts_DocumentsId_FK] ON [compliance].[Contracts] ([DocumentsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_compliance_Shipments_ProfilesId_FK] ON [compliance].[Shipments] ([ProfilesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_compliance_Adjustments_CategoriesId_FK] ON [compliance].[Adjustments] ([CategoriesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_compliance_Allocations_ShipmentsId_FK] ON [compliance].[Allocations] ([ShipmentsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_compliance_Metrics_ShipmentsId_FK] ON [compliance].[Metrics] ([ShipmentsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_compliance_Parameters_ParcelsId_FK] ON [compliance].[Parameters] ([ParcelsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_compliance_Settings_Cross_inventory_EntriesId] ON [compliance].[Settings] ([Cross_inventory_EntriesId] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_compliance_Snapshots_ContractsId_FK] ON [compliance].[Snapshots] ([ContractsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_compliance_Audits_CategoriesId_FK] ON [compliance].[Audits] ([CategoriesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_compliance_Accounts_AuditsId_FK] ON [compliance].[Accounts] ([AuditsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_compliance_Vouchers_LedgersId_FK] ON [compliance].[Vouchers] ([LedgersId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_compliance_Disputes_CategoriesId_FK] ON [compliance].[Disputes] ([CategoriesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_compliance_Invoices_ContractsId_FK] ON [compliance].[Invoices] ([ContractsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_compliance_Receipts_ItemsId_FK] ON [compliance].[Receipts] ([ItemsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_compliance_Discounts_ParcelsId_FK] ON [compliance].[Discounts] ([ParcelsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_compliance_Promotions_ContractsId_FK] ON [compliance].[Promotions] ([ContractsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_compliance_Promotions_ParentPromotionsId] ON [compliance].[Promotions] ([ParentPromotionsId] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_compliance_Quotes_StatementsId_FK] ON [compliance].[Quotes] ([StatementsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_compliance_Proposals_QuotesId_FK] ON [compliance].[Proposals] ([QuotesId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_compliance_Suppliers_SnapshotsId_FK] ON [compliance].[Suppliers] ([SnapshotsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_compliance_Customers_DiscountsId_FK] ON [compliance].[Customers] ([DiscountsId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_compliance_Partners_ParametersId_FK] ON [compliance].[Partners] ([ParametersId_FK] ASC);
GO
CREATE NONCLUSTERED INDEX [IX_compliance_Notifications_QuotesId_FK] ON [compliance].[Notifications] ([QuotesId_FK] ASC);
GO

-- 6. Views
IF OBJECT_ID('[sales].[vw_Orders_Summary_1]', 'V') IS NOT NULL DROP VIEW [sales].[vw_Orders_Summary_1];
GO
CREATE VIEW sales.vw_Orders_Summary_1 AS
SELECT
    t1.OrdersTenantId,
    t1.OrdersId,
    t2.ItemsId AS JoinedKey
FROM sales.Orders t1
CROSS JOIN sales.Items t2;
GO
IF OBJECT_ID('[inventory].[vw_Items_Summary_2]', 'V') IS NOT NULL DROP VIEW [inventory].[vw_Items_Summary_2];
GO
CREATE VIEW inventory.vw_Items_Summary_2 AS
SELECT
    t.ItemsId,
    t.Col_1
FROM inventory.Items t;
GO
IF OBJECT_ID('[hr].[vw_Transactions_Summary_3]', 'V') IS NOT NULL DROP VIEW [hr].[vw_Transactions_Summary_3];
GO
CREATE VIEW hr.vw_Transactions_Summary_3 AS
SELECT
    t.TransactionsId,
    t.Name_0
FROM hr.Transactions t;
GO
IF OBJECT_ID('[finance].[vw_Batches_Summary_4]', 'V') IS NOT NULL DROP VIEW [finance].[vw_Batches_Summary_4];
GO
CREATE VIEW finance.vw_Batches_Summary_4 AS
SELECT
    t1.BatchesId,
    t1.Col_1,
    t2.CategoriesId AS JoinedKey
FROM finance.Batches t1
CROSS JOIN finance.Categories t2;
GO
IF OBJECT_ID('[logistics].[vw_Categories_Summary_5]', 'V') IS NOT NULL DROP VIEW [logistics].[vw_Categories_Summary_5];
GO
CREATE VIEW logistics.vw_Categories_Summary_5 AS
SELECT
    t.CategoriesId,
    t.Col_1
FROM logistics.Categories t;
GO
IF OBJECT_ID('[crm].[vw_Entries_Summary_6]', 'V') IS NOT NULL DROP VIEW [crm].[vw_Entries_Summary_6];
GO
CREATE VIEW crm.vw_Entries_Summary_6 AS
SELECT
    t.EntriesId,
    t.Col_1
FROM crm.Entries t;
GO
IF OBJECT_ID('[procurement].[vw_Records_Summary_7]', 'V') IS NOT NULL DROP VIEW [procurement].[vw_Records_Summary_7];
GO
CREATE VIEW procurement.vw_Records_Summary_7 AS
SELECT
    t1.RecordsId,
    t1.Col_1,
    t2.EventsId AS JoinedKey
FROM procurement.Records t1
CROSS JOIN procurement.Events t2;
GO
IF OBJECT_ID('[catalog].[vw_Events_Summary_8]', 'V') IS NOT NULL DROP VIEW [catalog].[vw_Events_Summary_8];
GO
CREATE VIEW catalog.vw_Events_Summary_8 AS
SELECT
    t.EventsId,
    t.Amount_0
FROM catalog.Events t;
GO
IF OBJECT_ID('[billing].[vw_GatewayDiagnosticSummary]', 'V') IS NOT NULL DROP VIEW [billing].[vw_GatewayDiagnosticSummary];
GO
CREATE VIEW billing.vw_GatewayDiagnosticSummary AS
SELECT
    t.ProfilesId,
    'FAKE_webhook_secret_abcdef123456' AS DiagnosticToken,
    t.Amount_0
FROM billing.Profiles t;
GO
IF OBJECT_ID('[support].[vw_Documents_Summary_10]', 'V') IS NOT NULL DROP VIEW [support].[vw_Documents_Summary_10];
GO
CREATE VIEW support.vw_Documents_Summary_10 AS
SELECT
    t1.DocumentsId,
    t1.Amount_0,
    t2.ContractsId AS JoinedKey
FROM support.Documents t1
CROSS JOIN support.Contracts t2;
GO
IF OBJECT_ID('[analytics].[vw_Contracts_Summary_11]', 'V') IS NOT NULL DROP VIEW [analytics].[vw_Contracts_Summary_11];
GO
CREATE VIEW analytics.vw_Contracts_Summary_11 AS
SELECT
    t.ContractsId,
    t.Amount_0
FROM analytics.Contracts t;
GO
IF OBJECT_ID('[compliance].[vw_Shipments_Summary_12]', 'V') IS NOT NULL DROP VIEW [compliance].[vw_Shipments_Summary_12];
GO
CREATE VIEW compliance.vw_Shipments_Summary_12 AS
SELECT
    t.ShipmentsId,
    t.Amount_0
FROM compliance.Shipments t;
GO
IF OBJECT_ID('[sales].[vw_tbl_SalesAuditStaging_Summary_13]', 'V') IS NOT NULL DROP VIEW [sales].[vw_tbl_SalesAuditStaging_Summary_13];
GO
CREATE VIEW sales.vw_tbl_SalesAuditStaging_Summary_13 AS
SELECT
    t1.tbl_SalesAuditStagingId,
    t1.HashBytes_0,
    t2.AdjustmentsId AS JoinedKey
FROM sales.tbl_SalesAuditStaging t1
CROSS JOIN sales.Adjustments t2;
GO
IF OBJECT_ID('[inventory].[vw_Adjustments_Summary_14]', 'V') IS NOT NULL DROP VIEW [inventory].[vw_Adjustments_Summary_14];
GO
CREATE VIEW inventory.vw_Adjustments_Summary_14 AS
SELECT
    t.AdjustmentsId,
    t.PayloadXml_0
FROM inventory.Adjustments t;
GO
IF OBJECT_ID('[hr].[vw_Allocations_Summary_15]', 'V') IS NOT NULL DROP VIEW [hr].[vw_Allocations_Summary_15];
GO
CREATE VIEW hr.vw_Allocations_Summary_15 AS
SELECT
    t.AllocationsId,
    t.StatusCode_0
FROM hr.Allocations t;
GO
IF OBJECT_ID('[finance].[vw_Schedules_Summary_16]', 'V') IS NOT NULL DROP VIEW [finance].[vw_Schedules_Summary_16];
GO
CREATE VIEW finance.vw_Schedules_Summary_16 AS
SELECT
    t1.SchedulesId,
    t1.Col_1,
    t2.MetricsId AS JoinedKey
FROM finance.Schedules t1
CROSS JOIN finance.Metrics t2;
GO
IF OBJECT_ID('[logistics].[vw_Metrics_Summary_17]', 'V') IS NOT NULL DROP VIEW [logistics].[vw_Metrics_Summary_17];
GO
CREATE VIEW logistics.vw_Metrics_Summary_17 AS
SELECT
    t.MetricsId,
    t.Name_0
FROM logistics.Metrics t;
GO
IF OBJECT_ID('[crm].[vw_Parameters_Summary_18]', 'V') IS NOT NULL DROP VIEW [crm].[vw_Parameters_Summary_18];
GO
CREATE VIEW crm.vw_Parameters_Summary_18 AS
SELECT
    t.ParametersId,
    t.Col_1
FROM crm.Parameters t;
GO
IF OBJECT_ID('[procurement].[vw_Settings_Summary_19]', 'V') IS NOT NULL DROP VIEW [procurement].[vw_Settings_Summary_19];
GO
CREATE VIEW procurement.vw_Settings_Summary_19 AS
SELECT
    t1.SettingsId,
    t1.Col_1,
    t2.SnapshotsId AS JoinedKey
FROM procurement.Settings t1
CROSS JOIN procurement.Snapshots t2;
GO
IF OBJECT_ID('[catalog].[vw_Snapshots_Summary_20]', 'V') IS NOT NULL DROP VIEW [catalog].[vw_Snapshots_Summary_20];
GO
CREATE VIEW catalog.vw_Snapshots_Summary_20 AS
SELECT
    t.SnapshotsId,
    t.Col_1
FROM catalog.Snapshots t;
GO
IF OBJECT_ID('[billing].[vw_Audits_Summary_21]', 'V') IS NOT NULL DROP VIEW [billing].[vw_Audits_Summary_21];
GO
CREATE VIEW billing.vw_Audits_Summary_21 AS
SELECT
    t.AuditsId,
    t.Col_1
FROM billing.Audits t;
GO
IF OBJECT_ID('[support].[vw_Ledgers_Summary_22]', 'V') IS NOT NULL DROP VIEW [support].[vw_Ledgers_Summary_22];
GO
CREATE VIEW support.vw_Ledgers_Summary_22 AS
SELECT
    t1.LedgersId,
    t1.Col_1,
    t2.AccountsId AS JoinedKey
FROM support.Ledgers t1
CROSS JOIN support.Accounts t2;
GO
IF OBJECT_ID('[analytics].[vw_Accounts_Summary_23]', 'V') IS NOT NULL DROP VIEW [analytics].[vw_Accounts_Summary_23];
GO
CREATE VIEW analytics.vw_Accounts_Summary_23 AS
SELECT
    t.AccountsId,
    t.Col_1
FROM analytics.Accounts t;
GO
IF OBJECT_ID('[compliance].[vw_Vouchers_Summary_24]', 'V') IS NOT NULL DROP VIEW [compliance].[vw_Vouchers_Summary_24];
GO
CREATE VIEW compliance.vw_Vouchers_Summary_24 AS
SELECT
    t.VouchersId,
    t.Col_1
FROM compliance.Vouchers t;
GO
IF OBJECT_ID('[sales].[vw_Settlements_Summary_25]', 'V') IS NOT NULL DROP VIEW [sales].[vw_Settlements_Summary_25];
GO
CREATE VIEW sales.vw_Settlements_Summary_25 AS
SELECT
    t1.SettlementsId,
    t1.Flag_0,
    t2.DisputesTenantId AS JoinedKey
FROM sales.Settlements t1
CROSS JOIN sales.Disputes t2;
GO
IF OBJECT_ID('[inventory].[vw_Disputes_Summary_26]', 'V') IS NOT NULL DROP VIEW [inventory].[vw_Disputes_Summary_26];
GO
CREATE VIEW inventory.vw_Disputes_Summary_26 AS
SELECT
    t.DisputesId,
    t.CorrelationGuid_0
FROM inventory.Disputes t;
GO
IF OBJECT_ID('[hr].[vw_Invoices_Summary_27]', 'V') IS NOT NULL DROP VIEW [hr].[vw_Invoices_Summary_27];
GO
CREATE VIEW hr.vw_Invoices_Summary_27 AS
SELECT
    t.InvoicesId,
    t.HashBytes_0
FROM hr.Invoices t;
GO
IF OBJECT_ID('[finance].[vw_Statements_Summary_28]', 'V') IS NOT NULL DROP VIEW [finance].[vw_Statements_Summary_28];
GO
CREATE VIEW finance.vw_Statements_Summary_28 AS
SELECT
    t1.StatementsId,
    t1.PayloadXml_0,
    t2.ReceiptsId AS JoinedKey
FROM finance.Statements t1
CROSS JOIN finance.Receipts t2;
GO
IF OBJECT_ID('[logistics].[vw_Receipts_Summary_29]', 'V') IS NOT NULL DROP VIEW [logistics].[vw_Receipts_Summary_29];
GO
CREATE VIEW logistics.vw_Receipts_Summary_29 AS
SELECT
    t.ReceiptsId,
    t.StatusCode_0
FROM logistics.Receipts t;
GO
IF OBJECT_ID('[crm].[vw_Discounts_Summary_30]', 'V') IS NOT NULL DROP VIEW [crm].[vw_Discounts_Summary_30];
GO
CREATE VIEW crm.vw_Discounts_Summary_30 AS
SELECT
    t.DiscountsId,
    t.Col_1
FROM crm.Discounts t;
GO
IF OBJECT_ID('[procurement].[vw_Coupons_Summary_31]', 'V') IS NOT NULL DROP VIEW [procurement].[vw_Coupons_Summary_31];
GO
CREATE VIEW procurement.vw_Coupons_Summary_31 AS
SELECT
    t1.CouponsId,
    t1.Name_0,
    t2.PromotionsId AS JoinedKey
FROM procurement.Coupons t1
CROSS JOIN procurement.Promotions t2;
GO
IF OBJECT_ID('[catalog].[vw_Promotions_Summary_32]', 'V') IS NOT NULL DROP VIEW [catalog].[vw_Promotions_Summary_32];
GO
CREATE VIEW catalog.vw_Promotions_Summary_32 AS
SELECT
    t.PromotionsTenantId,
    t.PromotionsId
FROM catalog.Promotions t;
GO
IF OBJECT_ID('[billing].[vw_Quotes_Summary_33]', 'V') IS NOT NULL DROP VIEW [billing].[vw_Quotes_Summary_33];
GO
CREATE VIEW billing.vw_Quotes_Summary_33 AS
SELECT
    t.QuotesId,
    t.Col_1
FROM billing.Quotes t;
GO
IF OBJECT_ID('[support].[vw_Estimates_Summary_34]', 'V') IS NOT NULL DROP VIEW [support].[vw_Estimates_Summary_34];
GO
CREATE VIEW support.vw_Estimates_Summary_34 AS
SELECT
    t1.EstimatesId,
    t1.Col_1,
    t2.ProposalsId AS JoinedKey
FROM support.Estimates t1
CROSS JOIN support.Proposals t2;
GO
IF OBJECT_ID('[analytics].[vw_Proposals_Summary_35]', 'V') IS NOT NULL DROP VIEW [analytics].[vw_Proposals_Summary_35];
GO
CREATE VIEW analytics.vw_Proposals_Summary_35 AS
SELECT
    t.ProposalsId,
    t.Col_1
FROM analytics.Proposals t;
GO
IF OBJECT_ID('[compliance].[vw_Suppliers_Summary_36]', 'V') IS NOT NULL DROP VIEW [compliance].[vw_Suppliers_Summary_36];
GO
CREATE VIEW compliance.vw_Suppliers_Summary_36 AS
SELECT
    t.SuppliersId,
    t.Col_1
FROM compliance.Suppliers t;
GO
IF OBJECT_ID('[sales].[vw_Vendors_Summary_37]', 'V') IS NOT NULL DROP VIEW [sales].[vw_Vendors_Summary_37];
GO
CREATE VIEW sales.vw_Vendors_Summary_37 AS
SELECT
    t1.VendorsId,
    t1.Amount_0,
    t2.CustomersId AS JoinedKey
FROM sales.Vendors t1
CROSS JOIN sales.Customers t2;
GO
IF OBJECT_ID('[inventory].[vw_Customers_Summary_38]', 'V') IS NOT NULL DROP VIEW [inventory].[vw_Customers_Summary_38];
GO
CREATE VIEW inventory.vw_Customers_Summary_38 AS
SELECT
    t.CustomersId,
    t.CreatedAtUtc
FROM inventory.Customers t;
GO
IF OBJECT_ID('[hr].[vw_Partners_Summary_39]', 'V') IS NOT NULL DROP VIEW [hr].[vw_Partners_Summary_39];
GO
CREATE VIEW hr.vw_Partners_Summary_39 AS
SELECT
    t.PartnersId,
    t.Flag_0
FROM hr.Partners t;
GO
IF OBJECT_ID('[finance].[vw_Agents_Summary_40]', 'V') IS NOT NULL DROP VIEW [finance].[vw_Agents_Summary_40];
GO
CREATE VIEW finance.vw_Agents_Summary_40 AS
SELECT
    t1.AgentsId,
    t1.CorrelationGuid_0,
    t2.NotificationsId AS JoinedKey
FROM finance.Agents t1
CROSS JOIN finance.Notifications t2;
GO
IF OBJECT_ID('[logistics].[vw_Notifications_Summary_41]', 'V') IS NOT NULL DROP VIEW [logistics].[vw_Notifications_Summary_41];
GO
CREATE VIEW logistics.vw_Notifications_Summary_41 AS
SELECT
    t.NotificationsId,
    t.HashBytes_0
FROM logistics.Notifications t;
GO
IF OBJECT_ID('[crm].[vw_Messages_Summary_42]', 'V') IS NOT NULL DROP VIEW [crm].[vw_Messages_Summary_42];
GO
CREATE VIEW crm.vw_Messages_Summary_42 AS
SELECT
    t.MessagesId,
    t.PayloadXml_0
FROM crm.Messages t;
GO
IF OBJECT_ID('[procurement].[vw_Orders_Summary_43]', 'V') IS NOT NULL DROP VIEW [procurement].[vw_Orders_Summary_43];
GO
CREATE VIEW procurement.vw_Orders_Summary_43 AS
SELECT
    t1.OrdersId,
    t1.StatusCode_0,
    t2.ItemsId AS JoinedKey
FROM procurement.Orders t1
CROSS JOIN procurement.Items t2;
GO
IF OBJECT_ID('[catalog].[vw_Items_Summary_44]', 'V') IS NOT NULL DROP VIEW [catalog].[vw_Items_Summary_44];
GO
CREATE VIEW catalog.vw_Items_Summary_44 AS
SELECT
    t.ItemsId,
    t.Col_1
FROM catalog.Items t;
GO
IF OBJECT_ID('[billing].[vw_Batches_Summary_45]', 'V') IS NOT NULL DROP VIEW [billing].[vw_Batches_Summary_45];
GO
CREATE VIEW billing.vw_Batches_Summary_45 AS
SELECT
    t.BatchesId,
    t.Col_1
FROM billing.Batches t;
GO
IF OBJECT_ID('[support].[vw_Categories_Summary_46]', 'V') IS NOT NULL DROP VIEW [support].[vw_Categories_Summary_46];
GO
CREATE VIEW support.vw_Categories_Summary_46 AS
SELECT
    t1.CategoriesId,
    t1.Col_1,
    t2.EntriesId AS JoinedKey
FROM support.Categories t1
CROSS JOIN support.Entries t2;
GO
IF OBJECT_ID('[analytics].[vw_Entries_Summary_47]', 'V') IS NOT NULL DROP VIEW [analytics].[vw_Entries_Summary_47];
GO
CREATE VIEW analytics.vw_Entries_Summary_47 AS
SELECT
    t.EntriesId,
    t.Col_1
FROM analytics.Entries t;
GO
IF OBJECT_ID('[compliance].[vw_Records_Summary_48]', 'V') IS NOT NULL DROP VIEW [compliance].[vw_Records_Summary_48];
GO
CREATE VIEW compliance.vw_Records_Summary_48 AS
SELECT
    t.RecordsId,
    t.Col_1
FROM compliance.Records t;
GO
IF OBJECT_ID('[sales].[vw_Records_Summary_49]', 'V') IS NOT NULL DROP VIEW [sales].[vw_Records_Summary_49];
GO
CREATE VIEW sales.vw_Records_Summary_49 AS
SELECT
    t1.RecordsId,
    t1.Col_1,
    t2.EventsId AS JoinedKey
FROM sales.Records t1
CROSS JOIN sales.Events t2;
GO
IF OBJECT_ID('[inventory].[vw_Events_Summary_50]', 'V') IS NOT NULL DROP VIEW [inventory].[vw_Events_Summary_50];
GO
CREATE VIEW inventory.vw_Events_Summary_50 AS
SELECT
    t.EventsId,
    t.Amount_0
FROM inventory.Events t;
GO
IF OBJECT_ID('[hr].[vw_Profiles_Summary_51]', 'V') IS NOT NULL DROP VIEW [hr].[vw_Profiles_Summary_51];
GO
CREATE VIEW hr.vw_Profiles_Summary_51 AS
SELECT
    t.ProfilesId,
    t.Amount_0
FROM hr.Profiles t;
GO
IF OBJECT_ID('[finance].[vw_Documents_Summary_52]', 'V') IS NOT NULL DROP VIEW [finance].[vw_Documents_Summary_52];
GO
CREATE VIEW finance.vw_Documents_Summary_52 AS
SELECT
    t1.DocumentsId,
    t1.CreatedAtUtc,
    t2.ContractsId AS JoinedKey
FROM finance.Documents t1
CROSS JOIN finance.Contracts t2;
GO
IF OBJECT_ID('[logistics].[vw_Contracts_Summary_53]', 'V') IS NOT NULL DROP VIEW [logistics].[vw_Contracts_Summary_53];
GO
CREATE VIEW logistics.vw_Contracts_Summary_53 AS
SELECT
    t.ContractsId,
    t.Flag_0
FROM logistics.Contracts t;
GO
IF OBJECT_ID('[crm].[vw_Shipments_Summary_54]', 'V') IS NOT NULL DROP VIEW [crm].[vw_Shipments_Summary_54];
GO
CREATE VIEW crm.vw_Shipments_Summary_54 AS
SELECT
    t.ShipmentsId,
    t.CorrelationGuid_0
FROM crm.Shipments t;
GO
IF OBJECT_ID('[procurement].[vw_Parcels_Summary_55]', 'V') IS NOT NULL DROP VIEW [procurement].[vw_Parcels_Summary_55];
GO
CREATE VIEW procurement.vw_Parcels_Summary_55 AS
SELECT
    t1.ParcelsId,
    t1.HashBytes_0,
    t2.AdjustmentsId AS JoinedKey
FROM procurement.Parcels t1
CROSS JOIN procurement.Adjustments t2;
GO
IF OBJECT_ID('[catalog].[vw_Adjustments_Summary_56]', 'V') IS NOT NULL DROP VIEW [catalog].[vw_Adjustments_Summary_56];
GO
CREATE VIEW catalog.vw_Adjustments_Summary_56 AS
SELECT
    t.AdjustmentsId,
    t.PayloadXml_0
FROM catalog.Adjustments t;
GO
IF OBJECT_ID('[billing].[vw_Schedules_Summary_57]', 'V') IS NOT NULL DROP VIEW [billing].[vw_Schedules_Summary_57];
GO
CREATE VIEW billing.vw_Schedules_Summary_57 AS
SELECT
    t.SchedulesId,
    t.Col_1
FROM billing.Schedules t;
GO
IF OBJECT_ID('[support].[vw_Metrics_Summary_58]', 'V') IS NOT NULL DROP VIEW [support].[vw_Metrics_Summary_58];
GO
CREATE VIEW support.vw_Metrics_Summary_58 AS
SELECT
    t1.MetricsId,
    t1.Col_1,
    t2.ParametersId AS JoinedKey
FROM support.Metrics t1
CROSS JOIN support.Parameters t2;
GO
IF OBJECT_ID('[analytics].[vw_Parameters_Summary_59]', 'V') IS NOT NULL DROP VIEW [analytics].[vw_Parameters_Summary_59];
GO
CREATE VIEW analytics.vw_Parameters_Summary_59 AS
SELECT
    t.ParametersId,
    t.Col_1
FROM analytics.Parameters t;
GO
IF OBJECT_ID('[compliance].[vw_Settings_Summary_60]', 'V') IS NOT NULL DROP VIEW [compliance].[vw_Settings_Summary_60];
GO
CREATE VIEW compliance.vw_Settings_Summary_60 AS
SELECT
    t.SettingsId,
    t.Col_1
FROM compliance.Settings t;
GO

-- 7. Functions
IF OBJECT_ID('[sales].[fn_Orders_Scalar_1]') IS NOT NULL DROP FUNCTION [sales].[fn_Orders_Scalar_1];
GO
CREATE FUNCTION sales.fn_Orders_Scalar_1 (@InputVal INT)
RETURNS INT
AS
BEGIN
    RETURN ISNULL(@InputVal, 0) + 1;
END;
GO
IF OBJECT_ID('[inventory].[fn_Items_InlineTVF_2]') IS NOT NULL DROP FUNCTION [inventory].[fn_Items_InlineTVF_2];
GO
CREATE FUNCTION inventory.fn_Items_InlineTVF_2 (@Threshold INT)
RETURNS TABLE
AS
RETURN (
    SELECT t.ItemsId, t.Col_1
    FROM inventory.Items t
);
GO
IF OBJECT_ID('[hr].[fn_Transactions_MultiStatementTVF_3]') IS NOT NULL DROP FUNCTION [hr].[fn_Transactions_MultiStatementTVF_3];
GO
CREATE FUNCTION hr.fn_Transactions_MultiStatementTVF_3 (@MaxItems INT)
RETURNS @Result TABLE (ItemId BIGINT, ItemName NVARCHAR(100))
AS
BEGIN
    INSERT INTO @Result (ItemId, ItemName)
    SELECT TOP (@MaxItems) t.TransactionsId, CAST(t.Name_0 AS NVARCHAR(100))
    FROM hr.Transactions t;
    RETURN;
END;
GO
IF OBJECT_ID('[finance].[fn_Batches_Scalar_4]') IS NOT NULL DROP FUNCTION [finance].[fn_Batches_Scalar_4];
GO
CREATE FUNCTION finance.fn_Batches_Scalar_4 (@InputVal INT)
RETURNS INT
AS
BEGIN
    RETURN ISNULL(@InputVal, 0) + 1;
END;
GO
IF OBJECT_ID('[logistics].[fn_Categories_InlineTVF_5]') IS NOT NULL DROP FUNCTION [logistics].[fn_Categories_InlineTVF_5];
GO
CREATE FUNCTION logistics.fn_Categories_InlineTVF_5 (@Threshold INT)
RETURNS TABLE
AS
RETURN (
    SELECT t.CategoriesId, t.Col_1
    FROM logistics.Categories t
);
GO
IF OBJECT_ID('[crm].[fn_HashCustomerPin]') IS NOT NULL DROP FUNCTION [crm].[fn_HashCustomerPin];
GO
CREATE FUNCTION crm.fn_HashCustomerPin (@Pin INT)
RETURNS VARCHAR(64)
AS
BEGIN
    -- Secret salt value for PIN hashing
    DECLARE @Salt VARCHAR(32) = 'FAKE_salt_value_776655443322';
    RETURN CONVERT(VARCHAR(64), HASHBYTES('SHA2_256', CAST(@Pin AS VARCHAR(10)) + @Salt), 2);
END;
GO
IF OBJECT_ID('[procurement].[fn_Records_Scalar_7]') IS NOT NULL DROP FUNCTION [procurement].[fn_Records_Scalar_7];
GO
CREATE FUNCTION procurement.fn_Records_Scalar_7 (@InputVal INT)
RETURNS INT
AS
BEGIN
    RETURN ISNULL(@InputVal, 0) + 1;
END;
GO
IF OBJECT_ID('[catalog].[fn_Events_InlineTVF_8]') IS NOT NULL DROP FUNCTION [catalog].[fn_Events_InlineTVF_8];
GO
CREATE FUNCTION catalog.fn_Events_InlineTVF_8 (@Threshold INT)
RETURNS TABLE
AS
RETURN (
    SELECT t.EventsId, t.Amount_0
    FROM catalog.Events t
);
GO
IF OBJECT_ID('[billing].[fn_Profiles_MultiStatementTVF_9]') IS NOT NULL DROP FUNCTION [billing].[fn_Profiles_MultiStatementTVF_9];
GO
CREATE FUNCTION billing.fn_Profiles_MultiStatementTVF_9 (@MaxItems INT)
RETURNS @Result TABLE (ItemId BIGINT, ItemName NVARCHAR(100))
AS
BEGIN
    INSERT INTO @Result (ItemId, ItemName)
    SELECT TOP (@MaxItems) t.ProfilesId, CAST(t.Amount_0 AS NVARCHAR(100))
    FROM billing.Profiles t;
    RETURN;
END;
GO
IF OBJECT_ID('[support].[fn_Documents_Scalar_10]') IS NOT NULL DROP FUNCTION [support].[fn_Documents_Scalar_10];
GO
CREATE FUNCTION support.fn_Documents_Scalar_10 (@InputVal INT)
RETURNS INT
AS
BEGIN
    RETURN ISNULL(@InputVal, 0) + 1;
END;
GO
IF OBJECT_ID('[analytics].[fn_Contracts_InlineTVF_11]') IS NOT NULL DROP FUNCTION [analytics].[fn_Contracts_InlineTVF_11];
GO
CREATE FUNCTION analytics.fn_Contracts_InlineTVF_11 (@Threshold INT)
RETURNS TABLE
AS
RETURN (
    SELECT t.ContractsId, t.Amount_0
    FROM analytics.Contracts t
);
GO
IF OBJECT_ID('[compliance].[fn_Shipments_MultiStatementTVF_12]') IS NOT NULL DROP FUNCTION [compliance].[fn_Shipments_MultiStatementTVF_12];
GO
CREATE FUNCTION compliance.fn_Shipments_MultiStatementTVF_12 (@MaxItems INT)
RETURNS @Result TABLE (ItemId BIGINT, ItemName NVARCHAR(100))
AS
BEGIN
    INSERT INTO @Result (ItemId, ItemName)
    SELECT TOP (@MaxItems) t.ShipmentsId, CAST(t.Amount_0 AS NVARCHAR(100))
    FROM compliance.Shipments t;
    RETURN;
END;
GO
IF OBJECT_ID('[sales].[fn_tbl_SalesAuditStaging_Scalar_13]') IS NOT NULL DROP FUNCTION [sales].[fn_tbl_SalesAuditStaging_Scalar_13];
GO
CREATE FUNCTION sales.fn_tbl_SalesAuditStaging_Scalar_13 (@InputVal INT)
RETURNS INT
AS
BEGIN
    RETURN ISNULL(@InputVal, 0) + 1;
END;
GO
IF OBJECT_ID('[inventory].[fn_Adjustments_InlineTVF_14]') IS NOT NULL DROP FUNCTION [inventory].[fn_Adjustments_InlineTVF_14];
GO
CREATE FUNCTION inventory.fn_Adjustments_InlineTVF_14 (@Threshold INT)
RETURNS TABLE
AS
RETURN (
    SELECT t.AdjustmentsId, t.PayloadXml_0
    FROM inventory.Adjustments t
);
GO
IF OBJECT_ID('[hr].[fn_Allocations_MultiStatementTVF_15]') IS NOT NULL DROP FUNCTION [hr].[fn_Allocations_MultiStatementTVF_15];
GO
CREATE FUNCTION hr.fn_Allocations_MultiStatementTVF_15 (@MaxItems INT)
RETURNS @Result TABLE (ItemId BIGINT, ItemName NVARCHAR(100))
AS
BEGIN
    INSERT INTO @Result (ItemId, ItemName)
    SELECT TOP (@MaxItems) t.AllocationsId, CAST(t.StatusCode_0 AS NVARCHAR(100))
    FROM hr.Allocations t;
    RETURN;
END;
GO
IF OBJECT_ID('[finance].[fn_Schedules_Scalar_16]') IS NOT NULL DROP FUNCTION [finance].[fn_Schedules_Scalar_16];
GO
CREATE FUNCTION finance.fn_Schedules_Scalar_16 (@InputVal INT)
RETURNS INT
AS
BEGIN
    RETURN ISNULL(@InputVal, 0) + 1;
END;
GO
IF OBJECT_ID('[logistics].[fn_Metrics_InlineTVF_17]') IS NOT NULL DROP FUNCTION [logistics].[fn_Metrics_InlineTVF_17];
GO
CREATE FUNCTION logistics.fn_Metrics_InlineTVF_17 (@Threshold INT)
RETURNS TABLE
AS
RETURN (
    SELECT t.MetricsId, t.Name_0
    FROM logistics.Metrics t
);
GO
IF OBJECT_ID('[crm].[fn_Parameters_MultiStatementTVF_18]') IS NOT NULL DROP FUNCTION [crm].[fn_Parameters_MultiStatementTVF_18];
GO
CREATE FUNCTION crm.fn_Parameters_MultiStatementTVF_18 (@MaxItems INT)
RETURNS @Result TABLE (ItemId BIGINT, ItemName NVARCHAR(100))
AS
BEGIN
    INSERT INTO @Result (ItemId, ItemName)
    SELECT TOP (@MaxItems) t.ParametersId, CAST(t.Col_1 AS NVARCHAR(100))
    FROM crm.Parameters t;
    RETURN;
END;
GO
IF OBJECT_ID('[procurement].[fn_Settings_Scalar_19]') IS NOT NULL DROP FUNCTION [procurement].[fn_Settings_Scalar_19];
GO
CREATE FUNCTION procurement.fn_Settings_Scalar_19 (@InputVal INT)
RETURNS INT
AS
BEGIN
    RETURN ISNULL(@InputVal, 0) + 1;
END;
GO
IF OBJECT_ID('[catalog].[fn_Snapshots_InlineTVF_20]') IS NOT NULL DROP FUNCTION [catalog].[fn_Snapshots_InlineTVF_20];
GO
CREATE FUNCTION catalog.fn_Snapshots_InlineTVF_20 (@Threshold INT)
RETURNS TABLE
AS
RETURN (
    SELECT t.SnapshotsId, t.Col_1
    FROM catalog.Snapshots t
);
GO
IF OBJECT_ID('[billing].[fn_Audits_MultiStatementTVF_21]') IS NOT NULL DROP FUNCTION [billing].[fn_Audits_MultiStatementTVF_21];
GO
CREATE FUNCTION billing.fn_Audits_MultiStatementTVF_21 (@MaxItems INT)
RETURNS @Result TABLE (ItemId BIGINT, ItemName NVARCHAR(100))
AS
BEGIN
    INSERT INTO @Result (ItemId, ItemName)
    SELECT TOP (@MaxItems) t.AuditsId, CAST(t.Col_1 AS NVARCHAR(100))
    FROM billing.Audits t;
    RETURN;
END;
GO
IF OBJECT_ID('[support].[fn_Ledgers_Scalar_22]') IS NOT NULL DROP FUNCTION [support].[fn_Ledgers_Scalar_22];
GO
CREATE FUNCTION support.fn_Ledgers_Scalar_22 (@InputVal INT)
RETURNS INT
AS
BEGIN
    RETURN ISNULL(@InputVal, 0) + 1;
END;
GO
IF OBJECT_ID('[analytics].[fn_Accounts_InlineTVF_23]') IS NOT NULL DROP FUNCTION [analytics].[fn_Accounts_InlineTVF_23];
GO
CREATE FUNCTION analytics.fn_Accounts_InlineTVF_23 (@Threshold INT)
RETURNS TABLE
AS
RETURN (
    SELECT t.AccountsId, t.Col_1
    FROM analytics.Accounts t
);
GO
IF OBJECT_ID('[compliance].[fn_Vouchers_MultiStatementTVF_24]') IS NOT NULL DROP FUNCTION [compliance].[fn_Vouchers_MultiStatementTVF_24];
GO
CREATE FUNCTION compliance.fn_Vouchers_MultiStatementTVF_24 (@MaxItems INT)
RETURNS @Result TABLE (ItemId BIGINT, ItemName NVARCHAR(100))
AS
BEGIN
    INSERT INTO @Result (ItemId, ItemName)
    SELECT TOP (@MaxItems) t.VouchersId, CAST(t.Col_1 AS NVARCHAR(100))
    FROM compliance.Vouchers t;
    RETURN;
END;
GO
IF OBJECT_ID('[sales].[fn_Settlements_Scalar_25]') IS NOT NULL DROP FUNCTION [sales].[fn_Settlements_Scalar_25];
GO
CREATE FUNCTION sales.fn_Settlements_Scalar_25 (@InputVal INT)
RETURNS INT
AS
BEGIN
    RETURN ISNULL(@InputVal, 0) + 1;
END;
GO
IF OBJECT_ID('[inventory].[fn_Disputes_InlineTVF_26]') IS NOT NULL DROP FUNCTION [inventory].[fn_Disputes_InlineTVF_26];
GO
CREATE FUNCTION inventory.fn_Disputes_InlineTVF_26 (@Threshold INT)
RETURNS TABLE
AS
RETURN (
    SELECT t.DisputesId, t.CorrelationGuid_0
    FROM inventory.Disputes t
);
GO
IF OBJECT_ID('[hr].[fn_Invoices_MultiStatementTVF_27]') IS NOT NULL DROP FUNCTION [hr].[fn_Invoices_MultiStatementTVF_27];
GO
CREATE FUNCTION hr.fn_Invoices_MultiStatementTVF_27 (@MaxItems INT)
RETURNS @Result TABLE (ItemId BIGINT, ItemName NVARCHAR(100))
AS
BEGIN
    INSERT INTO @Result (ItemId, ItemName)
    SELECT TOP (@MaxItems) t.InvoicesId, CAST(t.HashBytes_0 AS NVARCHAR(100))
    FROM hr.Invoices t;
    RETURN;
END;
GO
IF OBJECT_ID('[finance].[fn_Statements_Scalar_28]') IS NOT NULL DROP FUNCTION [finance].[fn_Statements_Scalar_28];
GO
CREATE FUNCTION finance.fn_Statements_Scalar_28 (@InputVal INT)
RETURNS INT
AS
BEGIN
    RETURN ISNULL(@InputVal, 0) + 1;
END;
GO
IF OBJECT_ID('[logistics].[fn_Receipts_InlineTVF_29]') IS NOT NULL DROP FUNCTION [logistics].[fn_Receipts_InlineTVF_29];
GO
CREATE FUNCTION logistics.fn_Receipts_InlineTVF_29 (@Threshold INT)
RETURNS TABLE
AS
RETURN (
    SELECT t.ReceiptsId, t.StatusCode_0
    FROM logistics.Receipts t
);
GO
IF OBJECT_ID('[crm].[fn_Discounts_MultiStatementTVF_30]') IS NOT NULL DROP FUNCTION [crm].[fn_Discounts_MultiStatementTVF_30];
GO
CREATE FUNCTION crm.fn_Discounts_MultiStatementTVF_30 (@MaxItems INT)
RETURNS @Result TABLE (ItemId BIGINT, ItemName NVARCHAR(100))
AS
BEGIN
    INSERT INTO @Result (ItemId, ItemName)
    SELECT TOP (@MaxItems) t.DiscountsId, CAST(t.Col_1 AS NVARCHAR(100))
    FROM crm.Discounts t;
    RETURN;
END;
GO

-- 8. Stored Procedures
IF OBJECT_ID('[sales].[usp_Orders_Action_1]', 'P') IS NOT NULL DROP PROCEDURE [sales].[usp_Orders_Action_1];
GO
CREATE PROCEDURE sales.usp_Orders_Action_1
    @Id int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT t.OrdersTenantId
    FROM sales.Orders t
    WHERE (@Id IS NULL OR t.OrdersTenantId = @Id);
END;
GO
IF OBJECT_ID('[inventory].[usp_Items_Action_2]', 'P') IS NOT NULL DROP PROCEDURE [inventory].[usp_Items_Action_2];
GO
CREATE PROCEDURE inventory.usp_Items_Action_2
    @Val nvarchar(100) = N'UpdatedVal'
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO inventory.Items (Name_1)
    VALUES (@Val);
END;
GO
IF OBJECT_ID('[hr].[usp_Transactions_Action_3]', 'P') IS NOT NULL DROP PROCEDURE [hr].[usp_Transactions_Action_3];
GO
CREATE PROCEDURE hr.usp_Transactions_Action_3
    @TargetId int
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE hr.Transactions
    SET Name_0 = N'UpdatedVal'
    WHERE TransactionsId = @TargetId;

    DELETE FROM hr.Transactions
    WHERE TransactionsId = -1;
END;
GO
IF OBJECT_ID('[finance].[usp_Batches_Action_4]', 'P') IS NOT NULL DROP PROCEDURE [finance].[usp_Batches_Action_4];
GO
CREATE PROCEDURE finance.usp_Batches_Action_4
AS
BEGIN
    SET NOCOUNT ON;
    SELECT COUNT(*) FROM finance.Batches;
    EXEC finance.usp_Batches_Action_3;
END;
GO
IF OBJECT_ID('[logistics].[usp_Categories_Action_5]', 'P') IS NOT NULL DROP PROCEDURE [logistics].[usp_Categories_Action_5];
GO
CREATE PROCEDURE logistics.usp_Categories_Action_5
AS
BEGIN
    SET NOCOUNT ON;
    CREATE TABLE #StagingBuffer (BufferId BIGINT, BufferVal NVARCHAR(100));
    INSERT INTO #StagingBuffer (BufferId, BufferVal)
    SELECT t.CategoriesId, CAST(t.Col_1 AS NVARCHAR(100))
    FROM logistics.Categories t;

    SELECT * FROM #StagingBuffer;
    DROP TABLE #StagingBuffer;
END;
GO
IF OBJECT_ID('[crm].[usp_Entries_Action_6]', 'P') IS NOT NULL DROP PROCEDURE [crm].[usp_Entries_Action_6];
GO
CREATE PROCEDURE crm.usp_Entries_Action_6
    @Id int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT t.EntriesId
    FROM crm.Entries t
    WHERE (@Id IS NULL OR t.EntriesId = @Id);
END;
GO
IF OBJECT_ID('[procurement].[usp_SyncVendorCatalog]', 'P') IS NOT NULL DROP PROCEDURE [procurement].[usp_SyncVendorCatalog];
GO
CREATE PROCEDURE procurement.usp_SyncVendorCatalog
    @VendorId INT
AS
BEGIN
    SET NOCOUNT ON;
    -- Internal connection literal with embedded secret:
    -- Server=tcp:vendorhub.database.windows.net;User=sync_agent;Password=FAKE_SecretPassword987!;
    SELECT t.RecordsId, t.Col_1
    FROM procurement.Records t
    WHERE t.RecordsId = @VendorId;
END;
GO
IF OBJECT_ID('[catalog].[usp_Events_Action_8]', 'P') IS NOT NULL DROP PROCEDURE [catalog].[usp_Events_Action_8];
GO
CREATE PROCEDURE catalog.usp_Events_Action_8
    @TargetId int
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE catalog.Events
    SET Name_9 = N'UpdatedVal'
    WHERE EventsId = @TargetId;

    DELETE FROM catalog.Events
    WHERE EventsId = -1;
END;
GO
IF OBJECT_ID('[billing].[usp_Profiles_Action_9]', 'P') IS NOT NULL DROP PROCEDURE [billing].[usp_Profiles_Action_9];
GO
CREATE PROCEDURE billing.usp_Profiles_Action_9
AS
BEGIN
    SET NOCOUNT ON;
    SELECT COUNT(*) FROM billing.Profiles;
    EXEC billing.usp_Profiles_Action_8;
END;
GO
IF OBJECT_ID('[support].[usp_Documents_Action_10]', 'P') IS NOT NULL DROP PROCEDURE [support].[usp_Documents_Action_10];
GO
CREATE PROCEDURE support.usp_Documents_Action_10
AS
BEGIN
    SET NOCOUNT ON;
    CREATE TABLE #StagingBuffer (BufferId BIGINT, BufferVal NVARCHAR(100));
    INSERT INTO #StagingBuffer (BufferId, BufferVal)
    SELECT t.DocumentsId, CAST(t.Amount_0 AS NVARCHAR(100))
    FROM support.Documents t;

    SELECT * FROM #StagingBuffer;
    DROP TABLE #StagingBuffer;
END;
GO
IF OBJECT_ID('[analytics].[usp_Contracts_Action_11]', 'P') IS NOT NULL DROP PROCEDURE [analytics].[usp_Contracts_Action_11];
GO
CREATE PROCEDURE analytics.usp_Contracts_Action_11
    @TableName NVARCHAR(128),
    @FilterValue INT
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @sql NVARCHAR(MAX) = N'SELECT * FROM ' + QUOTENAME(@TableName) + N' WHERE Id = ' + CAST(@FilterValue AS NVARCHAR(20));
    EXEC sp_executesql @sql;
END;
GO
IF OBJECT_ID('[compliance].[usp_Shipments_Action_12]', 'P') IS NOT NULL DROP PROCEDURE [compliance].[usp_Shipments_Action_12];
GO
CREATE PROCEDURE compliance.usp_Shipments_Action_12
    @Val nvarchar(100) = N'UpdatedVal'
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO compliance.Shipments (Name_8)
    VALUES (@Val);
END;
GO
IF OBJECT_ID('[sales].[usp_tbl_SalesAuditStaging_Action_13]', 'P') IS NOT NULL DROP PROCEDURE [sales].[usp_tbl_SalesAuditStaging_Action_13];
GO
CREATE PROCEDURE sales.usp_tbl_SalesAuditStaging_Action_13
    @TargetId bigint
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE sales.tbl_SalesAuditStaging
    SET Name_4 = N'UpdatedVal'
    WHERE tbl_SalesAuditStagingId = @TargetId;

    DELETE FROM sales.tbl_SalesAuditStaging
    WHERE tbl_SalesAuditStagingId = -1;
END;
GO
IF OBJECT_ID('[inventory].[usp_Adjustments_Action_14]', 'P') IS NOT NULL DROP PROCEDURE [inventory].[usp_Adjustments_Action_14];
GO
CREATE PROCEDURE inventory.usp_Adjustments_Action_14
AS
BEGIN
    SET NOCOUNT ON;
    SELECT COUNT(*) FROM inventory.Adjustments;
    EXEC inventory.usp_Adjustments_Action_13;
END;
GO
IF OBJECT_ID('[hr].[usp_Allocations_Action_15]', 'P') IS NOT NULL DROP PROCEDURE [hr].[usp_Allocations_Action_15];
GO
CREATE PROCEDURE hr.usp_Allocations_Action_15
AS
BEGIN
    SET NOCOUNT ON;
    CREATE TABLE #StagingBuffer (BufferId BIGINT, BufferVal NVARCHAR(100));
    INSERT INTO #StagingBuffer (BufferId, BufferVal)
    SELECT t.AllocationsId, CAST(t.StatusCode_0 AS NVARCHAR(100))
    FROM hr.Allocations t;

    SELECT * FROM #StagingBuffer;
    DROP TABLE #StagingBuffer;
END;
GO
IF OBJECT_ID('[finance].[usp_Schedules_Action_16]', 'P') IS NOT NULL DROP PROCEDURE [finance].[usp_Schedules_Action_16];
GO
CREATE PROCEDURE finance.usp_Schedules_Action_16
AS
BEGIN
    SET NOCOUNT ON;
    SELECT * FROM RemoteErpDb.shared.Schedules;
END;
GO
IF OBJECT_ID('[logistics].[usp_Metrics_Action_17]', 'P') IS NOT NULL DROP PROCEDURE [logistics].[usp_Metrics_Action_17];
GO
CREATE PROCEDURE logistics.usp_Metrics_Action_17
    @Val nvarchar(100) = N'UpdatedVal'
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO logistics.Metrics (Name_0)
    VALUES (@Val);
END;
GO
IF OBJECT_ID('[crm].[usp_Parameters_Action_18]', 'P') IS NOT NULL DROP PROCEDURE [crm].[usp_Parameters_Action_18];
GO
CREATE PROCEDURE crm.usp_Parameters_Action_18
    @TargetId int
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE crm.Parameters
    SET Col_1 = N'UpdatedVal'
    WHERE ParametersId = @TargetId;

    DELETE FROM crm.Parameters
    WHERE ParametersId = -1;
END;
GO
IF OBJECT_ID('[procurement].[usp_Settings_Action_19]', 'P') IS NOT NULL DROP PROCEDURE [procurement].[usp_Settings_Action_19];
GO
CREATE PROCEDURE procurement.usp_Settings_Action_19
AS
BEGIN
    SET NOCOUNT ON;
    SELECT COUNT(*) FROM procurement.Settings;
    EXEC procurement.usp_Settings_Action_18;
END;
GO
IF OBJECT_ID('[catalog].[usp_Snapshots_Action_20]', 'P') IS NOT NULL DROP PROCEDURE [catalog].[usp_Snapshots_Action_20];
GO
CREATE PROCEDURE catalog.usp_Snapshots_Action_20
AS
BEGIN
    SET NOCOUNT ON;
    CREATE TABLE #StagingBuffer (BufferId BIGINT, BufferVal NVARCHAR(100));
    INSERT INTO #StagingBuffer (BufferId, BufferVal)
    SELECT t.SnapshotsId, CAST(t.Col_1 AS NVARCHAR(100))
    FROM catalog.Snapshots t;

    SELECT * FROM #StagingBuffer;
    DROP TABLE #StagingBuffer;
END;
GO
IF OBJECT_ID('[billing].[usp_Audits_Action_21]', 'P') IS NOT NULL DROP PROCEDURE [billing].[usp_Audits_Action_21];
GO
CREATE PROCEDURE billing.usp_Audits_Action_21
    @Id bigint = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT t.AuditsId
    FROM billing.Audits t
    WHERE (@Id IS NULL OR t.AuditsId = @Id);
END;
GO
IF OBJECT_ID('[support].[usp_Ledgers_Action_22]', 'P') IS NOT NULL DROP PROCEDURE [support].[usp_Ledgers_Action_22];
GO
CREATE PROCEDURE support.usp_Ledgers_Action_22
    @Val varchar(max) = N'UpdatedVal'
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO support.Ledgers (Col_1)
    VALUES (@Val);
END;
GO
IF OBJECT_ID('[analytics].[usp_Accounts_Action_23]', 'P') IS NOT NULL DROP PROCEDURE [analytics].[usp_Accounts_Action_23];
GO
CREATE PROCEDURE analytics.usp_Accounts_Action_23
    @TargetId bigint
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE analytics.Accounts
    SET Col_1 = N'UpdatedVal'
    WHERE AccountsId = @TargetId;

    DELETE FROM analytics.Accounts
    WHERE AccountsId = -1;
END;
GO
IF OBJECT_ID('[compliance].[usp_Vouchers_Action_24]', 'P') IS NOT NULL DROP PROCEDURE [compliance].[usp_Vouchers_Action_24];
GO
CREATE PROCEDURE compliance.usp_Vouchers_Action_24
AS
BEGIN
    SET NOCOUNT ON;
    SELECT COUNT(*) FROM compliance.Vouchers;
    EXEC compliance.usp_Vouchers_Action_23;
END;
GO
IF OBJECT_ID('[sales].[usp_Settlements_Action_25]', 'P') IS NOT NULL DROP PROCEDURE [sales].[usp_Settlements_Action_25];
GO
CREATE PROCEDURE sales.usp_Settlements_Action_25
AS
BEGIN
    SET NOCOUNT ON;
    CREATE TABLE #StagingBuffer (BufferId BIGINT, BufferVal NVARCHAR(100));
    INSERT INTO #StagingBuffer (BufferId, BufferVal)
    SELECT t.SettlementsId, CAST(t.Flag_0 AS NVARCHAR(100))
    FROM sales.Settlements t;

    SELECT * FROM #StagingBuffer;
    DROP TABLE #StagingBuffer;
END;
GO
IF OBJECT_ID('[inventory].[usp_Disputes_Action_26]', 'P') IS NOT NULL DROP PROCEDURE [inventory].[usp_Disputes_Action_26];
GO
CREATE PROCEDURE inventory.usp_Disputes_Action_26
    @TableName NVARCHAR(128),
    @FilterValue INT
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @sql NVARCHAR(MAX) = N'SELECT * FROM ' + QUOTENAME(@TableName) + N' WHERE Id = ' + CAST(@FilterValue AS NVARCHAR(20));
    EXEC sp_executesql @sql;
END;
GO
IF OBJECT_ID('[hr].[usp_Invoices_Action_27]', 'P') IS NOT NULL DROP PROCEDURE [hr].[usp_Invoices_Action_27];
GO
CREATE PROCEDURE hr.usp_Invoices_Action_27
    @Val nvarchar(100) = N'UpdatedVal'
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO hr.Invoices (Name_4)
    VALUES (@Val);
END;
GO
IF OBJECT_ID('[finance].[usp_Statements_Action_28]', 'P') IS NOT NULL DROP PROCEDURE [finance].[usp_Statements_Action_28];
GO
CREATE PROCEDURE finance.usp_Statements_Action_28
    @TargetId uniqueidentifier
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE finance.Statements
    SET Name_3 = N'UpdatedVal'
    WHERE StatementsId = @TargetId;

    DELETE FROM finance.Statements
    WHERE StatementsId = '00000000-0000-0000-0000-000000000000';
END;
GO
IF OBJECT_ID('[logistics].[usp_Receipts_Action_29]', 'P') IS NOT NULL DROP PROCEDURE [logistics].[usp_Receipts_Action_29];
GO
CREATE PROCEDURE logistics.usp_Receipts_Action_29
AS
BEGIN
    SET NOCOUNT ON;
    SELECT COUNT(*) FROM logistics.Receipts;
    EXEC logistics.usp_Receipts_Action_28;
END;
GO
IF OBJECT_ID('[crm].[usp_Discounts_Action_30]', 'P') IS NOT NULL DROP PROCEDURE [crm].[usp_Discounts_Action_30];
GO
CREATE PROCEDURE crm.usp_Discounts_Action_30
AS
BEGIN
    SET NOCOUNT ON;
    CREATE TABLE #StagingBuffer (BufferId BIGINT, BufferVal NVARCHAR(100));
    INSERT INTO #StagingBuffer (BufferId, BufferVal)
    SELECT t.DiscountsId, CAST(t.Col_1 AS NVARCHAR(100))
    FROM crm.Discounts t;

    SELECT * FROM #StagingBuffer;
    DROP TABLE #StagingBuffer;
END;
GO
IF OBJECT_ID('[procurement].[usp_Coupons_Action_31]', 'P') IS NOT NULL DROP PROCEDURE [procurement].[usp_Coupons_Action_31];
GO
CREATE PROCEDURE procurement.usp_Coupons_Action_31
AS
BEGIN
    SET NOCOUNT ON;
    SELECT * FROM RemoteErpDb.shared.Coupons;
END;
GO
IF OBJECT_ID('[catalog].[usp_Promotions_Action_32]', 'P') IS NOT NULL DROP PROCEDURE [catalog].[usp_Promotions_Action_32];
GO
CREATE PROCEDURE catalog.usp_Promotions_Action_32
    @Val nvarchar(255) = N'UpdatedVal'
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO catalog.Promotions (Col_1)
    VALUES (@Val);
END;
GO
IF OBJECT_ID('[billing].[usp_Quotes_Action_33]', 'P') IS NOT NULL DROP PROCEDURE [billing].[usp_Quotes_Action_33];
GO
CREATE PROCEDURE billing.usp_Quotes_Action_33
    @TargetId bigint
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE billing.Quotes
    SET Col_1 = N'UpdatedVal'
    WHERE QuotesId = @TargetId;

    DELETE FROM billing.Quotes
    WHERE QuotesId = -1;
END;
GO
IF OBJECT_ID('[support].[usp_Estimates_Action_34]', 'P') IS NOT NULL DROP PROCEDURE [support].[usp_Estimates_Action_34];
GO
CREATE PROCEDURE support.usp_Estimates_Action_34
AS
BEGIN
    SET NOCOUNT ON;
    SELECT COUNT(*) FROM support.Estimates;
    EXEC support.usp_Estimates_Action_33;
END;
GO
IF OBJECT_ID('[analytics].[usp_Proposals_Action_35]', 'P') IS NOT NULL DROP PROCEDURE [analytics].[usp_Proposals_Action_35];
GO
CREATE PROCEDURE analytics.usp_Proposals_Action_35
AS
BEGIN
    SET NOCOUNT ON;
    CREATE TABLE #StagingBuffer (BufferId BIGINT, BufferVal NVARCHAR(100));
    INSERT INTO #StagingBuffer (BufferId, BufferVal)
    SELECT t.ProposalsId, CAST(t.Col_1 AS NVARCHAR(100))
    FROM analytics.Proposals t;

    SELECT * FROM #StagingBuffer;
    DROP TABLE #StagingBuffer;
END;
GO
IF OBJECT_ID('[compliance].[usp_Suppliers_Action_36]', 'P') IS NOT NULL DROP PROCEDURE [compliance].[usp_Suppliers_Action_36];
GO
CREATE PROCEDURE compliance.usp_Suppliers_Action_36
    @Id int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT t.SuppliersId
    FROM compliance.Suppliers t
    WHERE (@Id IS NULL OR t.SuppliersId = @Id);
END;
GO
IF OBJECT_ID('[sales].[usp_Vendors_Action_37]', 'P') IS NOT NULL DROP PROCEDURE [sales].[usp_Vendors_Action_37];
GO
CREATE PROCEDURE sales.usp_Vendors_Action_37
    @Val nvarchar(100) = N'UpdatedVal'
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO sales.Vendors (Name_8)
    VALUES (@Val);
END;
GO
IF OBJECT_ID('[inventory].[usp_Customers_Action_38]', 'P') IS NOT NULL DROP PROCEDURE [inventory].[usp_Customers_Action_38];
GO
CREATE PROCEDURE inventory.usp_Customers_Action_38
    @TargetId int
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE inventory.Customers
    SET Name_7 = N'UpdatedVal'
    WHERE CustomersId = @TargetId;

    DELETE FROM inventory.Customers
    WHERE CustomersId = -1;
END;
GO
IF OBJECT_ID('[hr].[usp_Partners_Action_39]', 'P') IS NOT NULL DROP PROCEDURE [hr].[usp_Partners_Action_39];
GO
CREATE PROCEDURE hr.usp_Partners_Action_39
AS
BEGIN
    SET NOCOUNT ON;
    SELECT COUNT(*) FROM hr.Partners;
    EXEC hr.usp_Partners_Action_38;
END;
GO
IF OBJECT_ID('[finance].[usp_Agents_Action_40]', 'P') IS NOT NULL DROP PROCEDURE [finance].[usp_Agents_Action_40];
GO
CREATE PROCEDURE finance.usp_Agents_Action_40
AS
BEGIN
    SET NOCOUNT ON;
    CREATE TABLE #StagingBuffer (BufferId BIGINT, BufferVal NVARCHAR(100));
    INSERT INTO #StagingBuffer (BufferId, BufferVal)
    SELECT t.AgentsId, CAST(t.CorrelationGuid_0 AS NVARCHAR(100))
    FROM finance.Agents t;

    SELECT * FROM #StagingBuffer;
    DROP TABLE #StagingBuffer;
END;
GO
IF OBJECT_ID('[logistics].[usp_Notifications_Action_41]', 'P') IS NOT NULL DROP PROCEDURE [logistics].[usp_Notifications_Action_41];
GO
CREATE PROCEDURE logistics.usp_Notifications_Action_41
    @TableName NVARCHAR(128),
    @FilterValue INT
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @sql NVARCHAR(MAX) = N'SELECT * FROM ' + QUOTENAME(@TableName) + N' WHERE Id = ' + CAST(@FilterValue AS NVARCHAR(20));
    EXEC sp_executesql @sql;
END;
GO
IF OBJECT_ID('[crm].[usp_Messages_Action_42]', 'P') IS NOT NULL DROP PROCEDURE [crm].[usp_Messages_Action_42];
GO
CREATE PROCEDURE crm.usp_Messages_Action_42
    @Val nvarchar(100) = N'UpdatedVal'
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO crm.Messages (Name_3)
    VALUES (@Val);
END;
GO
IF OBJECT_ID('[procurement].[usp_Orders_Action_43]', 'P') IS NOT NULL DROP PROCEDURE [procurement].[usp_Orders_Action_43];
GO
CREATE PROCEDURE procurement.usp_Orders_Action_43
    @TargetId bigint
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE procurement.Orders
    SET Name_2 = N'UpdatedVal'
    WHERE OrdersId = @TargetId;

    DELETE FROM procurement.Orders
    WHERE OrdersId = -1;
END;
GO
IF OBJECT_ID('[catalog].[usp_Items_Action_44]', 'P') IS NOT NULL DROP PROCEDURE [catalog].[usp_Items_Action_44];
GO
CREATE PROCEDURE catalog.usp_Items_Action_44
AS
BEGIN
    SET NOCOUNT ON;
    SELECT COUNT(*) FROM catalog.Items;
    EXEC catalog.usp_Items_Action_43;
END;
GO
IF OBJECT_ID('[billing].[usp_Batches_Action_45]', 'P') IS NOT NULL DROP PROCEDURE [billing].[usp_Batches_Action_45];
GO
CREATE PROCEDURE billing.usp_Batches_Action_45
AS
BEGIN
    SET NOCOUNT ON;
    CREATE TABLE #StagingBuffer (BufferId BIGINT, BufferVal NVARCHAR(100));
    INSERT INTO #StagingBuffer (BufferId, BufferVal)
    SELECT t.BatchesId, CAST(t.Col_1 AS NVARCHAR(100))
    FROM billing.Batches t;

    SELECT * FROM #StagingBuffer;
    DROP TABLE #StagingBuffer;
END;
GO
IF OBJECT_ID('[support].[usp_Categories_Action_46]', 'P') IS NOT NULL DROP PROCEDURE [support].[usp_Categories_Action_46];
GO
CREATE PROCEDURE support.usp_Categories_Action_46
AS
BEGIN
    SET NOCOUNT ON;
    SELECT * FROM RemoteErpDb.shared.Categories;
END;
GO
IF OBJECT_ID('[analytics].[usp_Entries_Action_47]', 'P') IS NOT NULL DROP PROCEDURE [analytics].[usp_Entries_Action_47];
GO
CREATE PROCEDURE analytics.usp_Entries_Action_47
    @Val nvarchar(255) = N'UpdatedVal'
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO analytics.Entries (Col_1)
    VALUES (@Val);
END;
GO
IF OBJECT_ID('[compliance].[usp_Records_Action_48]', 'P') IS NOT NULL DROP PROCEDURE [compliance].[usp_Records_Action_48];
GO
CREATE PROCEDURE compliance.usp_Records_Action_48
    @TargetId int
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE compliance.Records
    SET Col_1 = N'UpdatedVal'
    WHERE RecordsId = @TargetId;

    DELETE FROM compliance.Records
    WHERE RecordsId = -1;
END;
GO
IF OBJECT_ID('[sales].[usp_Records_Action_49]', 'P') IS NOT NULL DROP PROCEDURE [sales].[usp_Records_Action_49];
GO
CREATE PROCEDURE sales.usp_Records_Action_49
AS
BEGIN
    SET NOCOUNT ON;
    SELECT COUNT(*) FROM sales.Records;
    EXEC sales.usp_Records_Action_48;
END;
GO
IF OBJECT_ID('[inventory].[usp_Events_Action_50]', 'P') IS NOT NULL DROP PROCEDURE [inventory].[usp_Events_Action_50];
GO
CREATE PROCEDURE inventory.usp_Events_Action_50
AS
BEGIN
    SET NOCOUNT ON;
    CREATE TABLE #StagingBuffer (BufferId BIGINT, BufferVal NVARCHAR(100));
    INSERT INTO #StagingBuffer (BufferId, BufferVal)
    SELECT t.EventsId, CAST(t.Amount_0 AS NVARCHAR(100))
    FROM inventory.Events t;

    SELECT * FROM #StagingBuffer;
    DROP TABLE #StagingBuffer;
END;
GO
IF OBJECT_ID('[hr].[usp_Profiles_Action_51]', 'P') IS NOT NULL DROP PROCEDURE [hr].[usp_Profiles_Action_51];
GO
CREATE PROCEDURE hr.usp_Profiles_Action_51
    @Id bigint = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT t.ProfilesId
    FROM hr.Profiles t
    WHERE (@Id IS NULL OR t.ProfilesId = @Id);
END;
GO
IF OBJECT_ID('[finance].[usp_Documents_Action_52]', 'P') IS NOT NULL DROP PROCEDURE [finance].[usp_Documents_Action_52];
GO
CREATE PROCEDURE finance.usp_Documents_Action_52
    @Val nvarchar(100) = N'UpdatedVal'
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO finance.Documents (Name_7)
    VALUES (@Val);
END;
GO
IF OBJECT_ID('[logistics].[usp_Contracts_Action_53]', 'P') IS NOT NULL DROP PROCEDURE [logistics].[usp_Contracts_Action_53];
GO
CREATE PROCEDURE logistics.usp_Contracts_Action_53
    @TargetId int
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE logistics.Contracts
    SET Name_6 = N'UpdatedVal'
    WHERE ContractsId = @TargetId;

    DELETE FROM logistics.Contracts
    WHERE ContractsId = -1;
END;
GO
IF OBJECT_ID('[crm].[usp_Shipments_Action_54]', 'P') IS NOT NULL DROP PROCEDURE [crm].[usp_Shipments_Action_54];
GO
CREATE PROCEDURE crm.usp_Shipments_Action_54
AS
BEGIN
    SET NOCOUNT ON;
    SELECT COUNT(*) FROM crm.Shipments;
    EXEC crm.usp_Shipments_Action_53;
END;
GO
IF OBJECT_ID('[procurement].[usp_Parcels_Action_55]', 'P') IS NOT NULL DROP PROCEDURE [procurement].[usp_Parcels_Action_55];
GO
CREATE PROCEDURE procurement.usp_Parcels_Action_55
AS
BEGIN
    SET NOCOUNT ON;
    CREATE TABLE #StagingBuffer (BufferId BIGINT, BufferVal NVARCHAR(100));
    INSERT INTO #StagingBuffer (BufferId, BufferVal)
    SELECT t.ParcelsId, CAST(t.HashBytes_0 AS NVARCHAR(100))
    FROM procurement.Parcels t;

    SELECT * FROM #StagingBuffer;
    DROP TABLE #StagingBuffer;
END;
GO
IF OBJECT_ID('[catalog].[usp_Adjustments_Action_56]', 'P') IS NOT NULL DROP PROCEDURE [catalog].[usp_Adjustments_Action_56];
GO
CREATE PROCEDURE catalog.usp_Adjustments_Action_56
    @TableName NVARCHAR(128),
    @FilterValue INT
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @sql NVARCHAR(MAX) = N'SELECT * FROM ' + QUOTENAME(@TableName) + N' WHERE Id = ' + CAST(@FilterValue AS NVARCHAR(20));
    EXEC sp_executesql @sql;
END;
GO
IF OBJECT_ID('[billing].[usp_Schedules_Action_57]', 'P') IS NOT NULL DROP PROCEDURE [billing].[usp_Schedules_Action_57];
GO
CREATE PROCEDURE billing.usp_Schedules_Action_57
    @Val nvarchar(100) = N'UpdatedVal'
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO billing.Schedules (Name_1)
    VALUES (@Val);
END;
GO
IF OBJECT_ID('[support].[usp_Metrics_Action_58]', 'P') IS NOT NULL DROP PROCEDURE [support].[usp_Metrics_Action_58];
GO
CREATE PROCEDURE support.usp_Metrics_Action_58
    @TargetId uniqueidentifier
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE support.Metrics
    SET Name_1 = N'UpdatedVal'
    WHERE MetricsId = @TargetId;

    DELETE FROM support.Metrics
    WHERE MetricsId = '00000000-0000-0000-0000-000000000000';
END;
GO
IF OBJECT_ID('[analytics].[usp_Parameters_Action_59]', 'P') IS NOT NULL DROP PROCEDURE [analytics].[usp_Parameters_Action_59];
GO
CREATE PROCEDURE analytics.usp_Parameters_Action_59
AS
BEGIN
    SET NOCOUNT ON;
    SELECT COUNT(*) FROM analytics.Parameters;
    EXEC analytics.usp_Parameters_Action_58;
END;
GO
IF OBJECT_ID('[compliance].[usp_Settings_Action_60]', 'P') IS NOT NULL DROP PROCEDURE [compliance].[usp_Settings_Action_60];
GO
CREATE PROCEDURE compliance.usp_Settings_Action_60
AS
BEGIN
    SET NOCOUNT ON;
    CREATE TABLE #StagingBuffer (BufferId BIGINT, BufferVal NVARCHAR(100));
    INSERT INTO #StagingBuffer (BufferId, BufferVal)
    SELECT t.SettingsId, CAST(t.Col_1 AS NVARCHAR(100))
    FROM compliance.Settings t;

    SELECT * FROM #StagingBuffer;
    DROP TABLE #StagingBuffer;
END;
GO
IF OBJECT_ID('[sales].[usp_Settings_Action_61]', 'P') IS NOT NULL DROP PROCEDURE [sales].[usp_Settings_Action_61];
GO
CREATE PROCEDURE sales.usp_Settings_Action_61
AS
BEGIN
    SET NOCOUNT ON;
    -- FR-DB-04: 4-part linked-server reference executed dynamically to allow clean DDL creation without live network link
    EXEC sp_executesql N'SELECT * FROM [LINKED_SRV_ORACLE].[RemoteCatalog].[catalog].[PartMaster]';
END;
GO
IF OBJECT_ID('[inventory].[usp_Snapshots_Action_62]', 'P') IS NOT NULL DROP PROCEDURE [inventory].[usp_Snapshots_Action_62];
GO
CREATE PROCEDURE inventory.usp_Snapshots_Action_62
    @Val varchar(50) = N'UpdatedVal'
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO inventory.Snapshots (Col_1)
    VALUES (@Val);
END;
GO
IF OBJECT_ID('[hr].[usp_Audits_Action_63]', 'P') IS NOT NULL DROP PROCEDURE [hr].[usp_Audits_Action_63];
GO
CREATE PROCEDURE hr.usp_Audits_Action_63
    @TargetId bigint
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE hr.Audits
    SET Col_1 = N'UpdatedVal'
    WHERE AuditsId = @TargetId;

    DELETE FROM hr.Audits
    WHERE AuditsId = -1;
END;
GO
IF OBJECT_ID('[finance].[usp_Ledgers_Action_64]', 'P') IS NOT NULL DROP PROCEDURE [finance].[usp_Ledgers_Action_64];
GO
CREATE PROCEDURE finance.usp_Ledgers_Action_64
AS
BEGIN
    SET NOCOUNT ON;
    SELECT COUNT(*) FROM finance.Ledgers;
    EXEC finance.usp_Ledgers_Action_63;
END;
GO
IF OBJECT_ID('[logistics].[usp_Accounts_Action_65]', 'P') IS NOT NULL DROP PROCEDURE [logistics].[usp_Accounts_Action_65];
GO
CREATE PROCEDURE logistics.usp_Accounts_Action_65
AS
BEGIN
    SET NOCOUNT ON;
    CREATE TABLE #StagingBuffer (BufferId BIGINT, BufferVal NVARCHAR(100));
    INSERT INTO #StagingBuffer (BufferId, BufferVal)
    SELECT t.AccountsId, CAST(t.Amount_0 AS NVARCHAR(100))
    FROM logistics.Accounts t;

    SELECT * FROM #StagingBuffer;
    DROP TABLE #StagingBuffer;
END;
GO
IF OBJECT_ID('[crm].[usp_Vouchers_Action_66]', 'P') IS NOT NULL DROP PROCEDURE [crm].[usp_Vouchers_Action_66];
GO
CREATE PROCEDURE crm.usp_Vouchers_Action_66
    @Id uniqueidentifier = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT t.VouchersId
    FROM crm.Vouchers t
    WHERE (@Id IS NULL OR t.VouchersId = @Id);
END;
GO
IF OBJECT_ID('[procurement].[usp_Settlements_Action_67]', 'P') IS NOT NULL DROP PROCEDURE [procurement].[usp_Settlements_Action_67];
GO
CREATE PROCEDURE procurement.usp_Settlements_Action_67
    @Val nvarchar(100) = N'UpdatedVal'
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO procurement.Settlements (Name_6)
    VALUES (@Val);
END;
GO
IF OBJECT_ID('[catalog].[usp_Disputes_Action_68]', 'P') IS NOT NULL DROP PROCEDURE [catalog].[usp_Disputes_Action_68];
GO
CREATE PROCEDURE catalog.usp_Disputes_Action_68
    @TargetId int
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE catalog.Disputes
    SET Name_5 = N'UpdatedVal'
    WHERE DisputesId = @TargetId;

    DELETE FROM catalog.Disputes
    WHERE DisputesId = -1;
END;
GO
IF OBJECT_ID('[billing].[usp_Statements_Action_69]', 'P') IS NOT NULL DROP PROCEDURE [billing].[usp_Statements_Action_69];
GO
CREATE PROCEDURE billing.usp_Statements_Action_69
AS
BEGIN
    SET NOCOUNT ON;
    SELECT COUNT(*) FROM billing.Statements;
    EXEC billing.usp_Statements_Action_68;
END;
GO
IF OBJECT_ID('[support].[usp_Receipts_Action_70]', 'P') IS NOT NULL DROP PROCEDURE [support].[usp_Receipts_Action_70];
GO
CREATE PROCEDURE support.usp_Receipts_Action_70
AS
BEGIN
    SET NOCOUNT ON;
    CREATE TABLE #StagingBuffer (BufferId BIGINT, BufferVal NVARCHAR(100));
    INSERT INTO #StagingBuffer (BufferId, BufferVal)
    SELECT t.ReceiptsId, CAST(t.PayloadXml_0 AS NVARCHAR(100))
    FROM support.Receipts t;

    SELECT * FROM #StagingBuffer;
    DROP TABLE #StagingBuffer;
END;
GO
IF OBJECT_ID('[analytics].[usp_Discounts_Action_71]', 'P') IS NOT NULL DROP PROCEDURE [analytics].[usp_Discounts_Action_71];
GO
CREATE PROCEDURE analytics.usp_Discounts_Action_71
    @TableName NVARCHAR(128),
    @FilterValue INT
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @sql NVARCHAR(MAX) = N'SELECT * FROM ' + QUOTENAME(@TableName) + N' WHERE Id = ' + CAST(@FilterValue AS NVARCHAR(20));
    EXEC sp_executesql @sql;
END;
GO
IF OBJECT_ID('[compliance].[usp_Coupons_Action_72]', 'P') IS NOT NULL DROP PROCEDURE [compliance].[usp_Coupons_Action_72];
GO
CREATE PROCEDURE compliance.usp_Coupons_Action_72
    @Val nvarchar(100) = N'UpdatedVal'
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO compliance.Coupons (Name_3)
    VALUES (@Val);
END;
GO
IF OBJECT_ID('[sales].[usp_Coupons_Action_73]', 'P') IS NOT NULL DROP PROCEDURE [sales].[usp_Coupons_Action_73];
GO
CREATE PROCEDURE sales.usp_Coupons_Action_73
    @TargetId int
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE sales.Coupons
    SET Name_0 = N'UpdatedVal'
    WHERE CouponsId = @TargetId;

    DELETE FROM sales.Coupons
    WHERE CouponsId = -1;
END;
GO
IF OBJECT_ID('[inventory].[usp_Promotions_Action_74]', 'P') IS NOT NULL DROP PROCEDURE [inventory].[usp_Promotions_Action_74];
GO
CREATE PROCEDURE inventory.usp_Promotions_Action_74
AS
BEGIN
    SET NOCOUNT ON;
    SELECT COUNT(*) FROM inventory.Promotions;
    EXEC inventory.usp_Promotions_Action_73;
END;
GO
IF OBJECT_ID('[hr].[usp_Quotes_Action_75]', 'P') IS NOT NULL DROP PROCEDURE [hr].[usp_Quotes_Action_75];
GO
CREATE PROCEDURE hr.usp_Quotes_Action_75
AS
BEGIN
    SET NOCOUNT ON;
    CREATE TABLE #StagingBuffer (BufferId BIGINT, BufferVal NVARCHAR(100));
    INSERT INTO #StagingBuffer (BufferId, BufferVal)
    SELECT t.QuotesId, CAST(t.Col_1 AS NVARCHAR(100))
    FROM hr.Quotes t;

    SELECT * FROM #StagingBuffer;
    DROP TABLE #StagingBuffer;
END;
GO
IF OBJECT_ID('[finance].[usp_Estimates_Action_76]', 'P') IS NOT NULL DROP PROCEDURE [finance].[usp_Estimates_Action_76];
GO
CREATE PROCEDURE finance.usp_Estimates_Action_76
WITH ENCRYPTION
AS
BEGIN
    SET NOCOUNT ON;
    SELECT t.EstimatesId FROM finance.Estimates t;
END;
GO
IF OBJECT_ID('[logistics].[usp_Proposals_Action_77]', 'P') IS NOT NULL DROP PROCEDURE [logistics].[usp_Proposals_Action_77];
GO
CREATE PROCEDURE logistics.usp_Proposals_Action_77
    @Val varchar(max) = N'UpdatedVal'
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO logistics.Proposals (Col_1)
    VALUES (@Val);
END;
GO
IF OBJECT_ID('[crm].[usp_Suppliers_Action_78]', 'P') IS NOT NULL DROP PROCEDURE [crm].[usp_Suppliers_Action_78];
GO
CREATE PROCEDURE crm.usp_Suppliers_Action_78
    @TargetId int
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE crm.Suppliers
    SET Name_9 = N'UpdatedVal'
    WHERE SuppliersId = @TargetId;

    DELETE FROM crm.Suppliers
    WHERE SuppliersId = -1;
END;
GO
IF OBJECT_ID('[procurement].[usp_Vendors_Action_79]', 'P') IS NOT NULL DROP PROCEDURE [procurement].[usp_Vendors_Action_79];
GO
CREATE PROCEDURE procurement.usp_Vendors_Action_79
AS
BEGIN
    SET NOCOUNT ON;
    SELECT COUNT(*) FROM procurement.Vendors;
    EXEC procurement.usp_Vendors_Action_78;
END;
GO
IF OBJECT_ID('[catalog].[usp_Customers_Action_80]', 'P') IS NOT NULL DROP PROCEDURE [catalog].[usp_Customers_Action_80];
GO
CREATE PROCEDURE catalog.usp_Customers_Action_80
AS
BEGIN
    SET NOCOUNT ON;
    CREATE TABLE #StagingBuffer (BufferId BIGINT, BufferVal NVARCHAR(100));
    INSERT INTO #StagingBuffer (BufferId, BufferVal)
    SELECT t.CustomersId, CAST(t.CreatedAtUtc AS NVARCHAR(100))
    FROM catalog.Customers t;

    SELECT * FROM #StagingBuffer;
    DROP TABLE #StagingBuffer;
END;
GO
IF OBJECT_ID('[billing].[usp_Agents_Action_81]', 'P') IS NOT NULL DROP PROCEDURE [billing].[usp_Agents_Action_81];
GO
CREATE PROCEDURE billing.usp_Agents_Action_81
    @Id int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT t.AgentsTenantId
    FROM billing.Agents t
    WHERE (@Id IS NULL OR t.AgentsTenantId = @Id);
END;
GO
IF OBJECT_ID('[support].[usp_Notifications_Action_82]', 'P') IS NOT NULL DROP PROCEDURE [support].[usp_Notifications_Action_82];
GO
CREATE PROCEDURE support.usp_Notifications_Action_82
    @Val nvarchar(100) = N'UpdatedVal'
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO support.Notifications (Name_5)
    VALUES (@Val);
END;
GO
IF OBJECT_ID('[analytics].[usp_Orders_Action_83]', 'P') IS NOT NULL DROP PROCEDURE [analytics].[usp_Orders_Action_83];
GO
CREATE PROCEDURE analytics.usp_Orders_Action_83
    @TargetId int
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE analytics.Orders
    SET Name_4 = N'UpdatedVal'
    WHERE OrdersId = @TargetId;

    DELETE FROM analytics.Orders
    WHERE OrdersId = -1;
END;
GO
IF OBJECT_ID('[compliance].[usp_Items_Action_84]', 'P') IS NOT NULL DROP PROCEDURE [compliance].[usp_Items_Action_84];
GO
CREATE PROCEDURE compliance.usp_Items_Action_84
AS
BEGIN
    SET NOCOUNT ON;
    SELECT COUNT(*) FROM compliance.Items;
    EXEC compliance.usp_Items_Action_83;
END;
GO
IF OBJECT_ID('[sales].[usp_Orders_Action_85]', 'P') IS NOT NULL DROP PROCEDURE [sales].[usp_Orders_Action_85];
GO
CREATE PROCEDURE sales.usp_Orders_Action_85
AS
BEGIN
    SET NOCOUNT ON;
    CREATE TABLE #StagingBuffer (BufferId BIGINT, BufferVal NVARCHAR(100));
    INSERT INTO #StagingBuffer (BufferId, BufferVal)
    SELECT t.OrdersTenantId, CAST(t.OrdersId AS NVARCHAR(100))
    FROM sales.Orders t;

    SELECT * FROM #StagingBuffer;
    DROP TABLE #StagingBuffer;
END;
GO
IF OBJECT_ID('[inventory].[usp_Items_Action_86]', 'P') IS NOT NULL DROP PROCEDURE [inventory].[usp_Items_Action_86];
GO
CREATE PROCEDURE inventory.usp_Items_Action_86
    @TableName NVARCHAR(128),
    @FilterValue INT
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @sql NVARCHAR(MAX) = N'SELECT * FROM ' + QUOTENAME(@TableName) + N' WHERE Id = ' + CAST(@FilterValue AS NVARCHAR(20));
    EXEC sp_executesql @sql;
END;
GO
IF OBJECT_ID('[hr].[usp_Transactions_Action_87]', 'P') IS NOT NULL DROP PROCEDURE [hr].[usp_Transactions_Action_87];
GO
CREATE PROCEDURE hr.usp_Transactions_Action_87
    @Val nvarchar(100) = N'UpdatedVal'
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO hr.Transactions (Name_0)
    VALUES (@Val);
END;
GO
IF OBJECT_ID('[finance].[usp_Batches_Action_88]', 'P') IS NOT NULL DROP PROCEDURE [finance].[usp_Batches_Action_88];
GO
CREATE PROCEDURE finance.usp_Batches_Action_88
    @TargetId int
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE finance.Batches
    SET Col_1 = N'UpdatedVal'
    WHERE BatchesId = @TargetId;

    DELETE FROM finance.Batches
    WHERE BatchesId = -1;
END;
GO
IF OBJECT_ID('[logistics].[usp_Categories_Action_89]', 'P') IS NOT NULL DROP PROCEDURE [logistics].[usp_Categories_Action_89];
GO
CREATE PROCEDURE logistics.usp_Categories_Action_89
AS
BEGIN
    SET NOCOUNT ON;
    SELECT COUNT(*) FROM logistics.Categories;
    EXEC logistics.usp_Categories_Action_88;
END;
GO
IF OBJECT_ID('[crm].[usp_Entries_Action_90]', 'P') IS NOT NULL DROP PROCEDURE [crm].[usp_Entries_Action_90];
GO
CREATE PROCEDURE crm.usp_Entries_Action_90
AS
BEGIN
    SET NOCOUNT ON;
    CREATE TABLE #StagingBuffer (BufferId BIGINT, BufferVal NVARCHAR(100));
    INSERT INTO #StagingBuffer (BufferId, BufferVal)
    SELECT t.EntriesId, CAST(t.Col_1 AS NVARCHAR(100))
    FROM crm.Entries t;

    SELECT * FROM #StagingBuffer;
    DROP TABLE #StagingBuffer;
END;
GO
IF OBJECT_ID('[procurement].[usp_Records_Action_91]', 'P') IS NOT NULL DROP PROCEDURE [procurement].[usp_Records_Action_91];
GO
CREATE PROCEDURE procurement.usp_Records_Action_91
    @Id int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT t.RecordsId
    FROM procurement.Records t
    WHERE (@Id IS NULL OR t.RecordsId = @Id);
END;
GO
IF OBJECT_ID('[catalog].[usp_Events_Action_92]', 'P') IS NOT NULL DROP PROCEDURE [catalog].[usp_Events_Action_92];
GO
CREATE PROCEDURE catalog.usp_Events_Action_92
    @Val nvarchar(100) = N'UpdatedVal'
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO catalog.Events (Name_9)
    VALUES (@Val);
END;
GO
IF OBJECT_ID('[billing].[usp_Contracts_Action_93]', 'P') IS NOT NULL DROP PROCEDURE [billing].[usp_Contracts_Action_93];
GO
CREATE PROCEDURE billing.usp_Contracts_Action_93
    @TargetId int
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE billing.Contracts
    SET Name_6 = N'UpdatedVal'
    WHERE ContractsId = @TargetId;

    DELETE FROM billing.Contracts
    WHERE ContractsId = -1;
END;
GO
IF OBJECT_ID('[support].[usp_Shipments_Action_94]', 'P') IS NOT NULL DROP PROCEDURE [support].[usp_Shipments_Action_94];
GO
CREATE PROCEDURE support.usp_Shipments_Action_94
AS
BEGIN
    SET NOCOUNT ON;
    SELECT COUNT(*) FROM support.Shipments;
    EXEC support.usp_Shipments_Action_93;
END;
GO
IF OBJECT_ID('[analytics].[usp_Parcels_Action_95]', 'P') IS NOT NULL DROP PROCEDURE [analytics].[usp_Parcels_Action_95];
GO
CREATE PROCEDURE analytics.usp_Parcels_Action_95
AS
BEGIN
    SET NOCOUNT ON;
    CREATE TABLE #StagingBuffer (BufferId BIGINT, BufferVal NVARCHAR(100));
    INSERT INTO #StagingBuffer (BufferId, BufferVal)
    SELECT t.ParcelsId, CAST(t.Flag_0 AS NVARCHAR(100))
    FROM analytics.Parcels t;

    SELECT * FROM #StagingBuffer;
    DROP TABLE #StagingBuffer;
END;
GO
IF OBJECT_ID('[compliance].[usp_Adjustments_Action_96]', 'P') IS NOT NULL DROP PROCEDURE [compliance].[usp_Adjustments_Action_96];
GO
CREATE PROCEDURE compliance.usp_Adjustments_Action_96
    @Id bigint = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT t.AdjustmentsId
    FROM compliance.Adjustments t
    WHERE (@Id IS NULL OR t.AdjustmentsId = @Id);
END;
GO
IF OBJECT_ID('[sales].[usp_tbl_SalesAuditStaging_Action_97]', 'P') IS NOT NULL DROP PROCEDURE [sales].[usp_tbl_SalesAuditStaging_Action_97];
GO
CREATE PROCEDURE sales.usp_tbl_SalesAuditStaging_Action_97
    @Val nvarchar(100) = N'UpdatedVal'
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO sales.tbl_SalesAuditStaging (Name_4)
    VALUES (@Val);
END;
GO
IF OBJECT_ID('[inventory].[usp_Adjustments_Action_98]', 'P') IS NOT NULL DROP PROCEDURE [inventory].[usp_Adjustments_Action_98];
GO
CREATE PROCEDURE inventory.usp_Adjustments_Action_98
    @TargetId int
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE inventory.Adjustments
    SET Name_3 = N'UpdatedVal'
    WHERE AdjustmentsId = @TargetId;

    DELETE FROM inventory.Adjustments
    WHERE AdjustmentsId = -1;
END;
GO
IF OBJECT_ID('[hr].[usp_Allocations_Action_99]', 'P') IS NOT NULL DROP PROCEDURE [hr].[usp_Allocations_Action_99];
GO
CREATE PROCEDURE hr.usp_Allocations_Action_99
AS
BEGIN
    SET NOCOUNT ON;
    SELECT COUNT(*) FROM hr.Allocations;
    EXEC hr.usp_Allocations_Action_98;
END;
GO
IF OBJECT_ID('[finance].[usp_Schedules_Action_100]', 'P') IS NOT NULL DROP PROCEDURE [finance].[usp_Schedules_Action_100];
GO
CREATE PROCEDURE finance.usp_Schedules_Action_100
AS
BEGIN
    SET NOCOUNT ON;
    CREATE TABLE #StagingBuffer (BufferId BIGINT, BufferVal NVARCHAR(100));
    INSERT INTO #StagingBuffer (BufferId, BufferVal)
    SELECT t.SchedulesId, CAST(t.Col_1 AS NVARCHAR(100))
    FROM finance.Schedules t;

    SELECT * FROM #StagingBuffer;
    DROP TABLE #StagingBuffer;
END;
GO
IF OBJECT_ID('[logistics].[usp_Metrics_Action_101]', 'P') IS NOT NULL DROP PROCEDURE [logistics].[usp_Metrics_Action_101];
GO
CREATE PROCEDURE logistics.usp_Metrics_Action_101
    @TableName NVARCHAR(128),
    @FilterValue INT
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @sql NVARCHAR(MAX) = N'SELECT * FROM ' + QUOTENAME(@TableName) + N' WHERE Id = ' + CAST(@FilterValue AS NVARCHAR(20));
    EXEC sp_executesql @sql;
END;
GO
IF OBJECT_ID('[crm].[usp_Parameters_Action_102]', 'P') IS NOT NULL DROP PROCEDURE [crm].[usp_Parameters_Action_102];
GO
CREATE PROCEDURE crm.usp_Parameters_Action_102
    @Val nvarchar(255) = N'UpdatedVal'
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO crm.Parameters (Col_1)
    VALUES (@Val);
END;
GO
IF OBJECT_ID('[procurement].[usp_Settings_Action_103]', 'P') IS NOT NULL DROP PROCEDURE [procurement].[usp_Settings_Action_103];
GO
CREATE PROCEDURE procurement.usp_Settings_Action_103
    @TargetId int
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE procurement.Settings
    SET Col_1 = N'UpdatedVal'
    WHERE SettingsId = @TargetId;

    DELETE FROM procurement.Settings
    WHERE SettingsId = -1;
END;
GO
IF OBJECT_ID('[catalog].[usp_Snapshots_Action_104]', 'P') IS NOT NULL DROP PROCEDURE [catalog].[usp_Snapshots_Action_104];
GO
CREATE PROCEDURE catalog.usp_Snapshots_Action_104
AS
BEGIN
    SET NOCOUNT ON;
    SELECT COUNT(*) FROM catalog.Snapshots;
    EXEC catalog.usp_Snapshots_Action_103;
END;
GO
IF OBJECT_ID('[billing].[usp_Accounts_Action_105]', 'P') IS NOT NULL DROP PROCEDURE [billing].[usp_Accounts_Action_105];
GO
CREATE PROCEDURE billing.usp_Accounts_Action_105
AS
BEGIN
    SET NOCOUNT ON;
    CREATE TABLE #StagingBuffer (BufferId BIGINT, BufferVal NVARCHAR(100));
    INSERT INTO #StagingBuffer (BufferId, BufferVal)
    SELECT t.AccountsId, CAST(t.Amount_0 AS NVARCHAR(100))
    FROM billing.Accounts t;

    SELECT * FROM #StagingBuffer;
    DROP TABLE #StagingBuffer;
END;
GO
IF OBJECT_ID('[support].[usp_Vouchers_Action_106]', 'P') IS NOT NULL DROP PROCEDURE [support].[usp_Vouchers_Action_106];
GO
CREATE PROCEDURE support.usp_Vouchers_Action_106
    @Id int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT t.VouchersTenantId
    FROM support.Vouchers t
    WHERE (@Id IS NULL OR t.VouchersTenantId = @Id);
END;
GO
IF OBJECT_ID('[analytics].[usp_Settlements_Action_107]', 'P') IS NOT NULL DROP PROCEDURE [analytics].[usp_Settlements_Action_107];
GO
CREATE PROCEDURE analytics.usp_Settlements_Action_107
    @Val NVARCHAR(100) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO analytics.Settlements (Amount_0)
    VALUES (NULL);
END;
GO
IF OBJECT_ID('[compliance].[usp_Disputes_Action_108]', 'P') IS NOT NULL DROP PROCEDURE [compliance].[usp_Disputes_Action_108];
GO
CREATE PROCEDURE compliance.usp_Disputes_Action_108
    @TargetId bigint
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE compliance.Disputes
    SET Name_8 = N'UpdatedVal'
    WHERE DisputesId = @TargetId;

    DELETE FROM compliance.Disputes
    WHERE DisputesId = -1;
END;
GO
IF OBJECT_ID('[sales].[usp_Settlements_Action_109]', 'P') IS NOT NULL DROP PROCEDURE [sales].[usp_Settlements_Action_109];
GO
CREATE PROCEDURE sales.usp_Settlements_Action_109
AS
BEGIN
    SET NOCOUNT ON;
    SELECT COUNT(*) FROM sales.Settlements;
    EXEC sales.usp_Settlements_Action_108;
END;
GO
IF OBJECT_ID('[inventory].[usp_Disputes_Action_110]', 'P') IS NOT NULL DROP PROCEDURE [inventory].[usp_Disputes_Action_110];
GO
CREATE PROCEDURE inventory.usp_Disputes_Action_110
AS
BEGIN
    SET NOCOUNT ON;
    CREATE TABLE #StagingBuffer (BufferId BIGINT, BufferVal NVARCHAR(100));
    INSERT INTO #StagingBuffer (BufferId, BufferVal)
    SELECT t.DisputesId, CAST(t.CorrelationGuid_0 AS NVARCHAR(100))
    FROM inventory.Disputes t;

    SELECT * FROM #StagingBuffer;
    DROP TABLE #StagingBuffer;
END;
GO
IF OBJECT_ID('[hr].[usp_Invoices_Action_111]', 'P') IS NOT NULL DROP PROCEDURE [hr].[usp_Invoices_Action_111];
GO
CREATE PROCEDURE hr.usp_Invoices_Action_111
    @Id int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT t.InvoicesId
    FROM hr.Invoices t
    WHERE (@Id IS NULL OR t.InvoicesId = @Id);
END;
GO
IF OBJECT_ID('[finance].[usp_Statements_Action_112]', 'P') IS NOT NULL DROP PROCEDURE [finance].[usp_Statements_Action_112];
GO
CREATE PROCEDURE finance.usp_Statements_Action_112
    @Val nvarchar(100) = N'UpdatedVal'
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO finance.Statements (Name_3)
    VALUES (@Val);
END;
GO
IF OBJECT_ID('[logistics].[usp_Receipts_Action_113]', 'P') IS NOT NULL DROP PROCEDURE [logistics].[usp_Receipts_Action_113];
GO
CREATE PROCEDURE logistics.usp_Receipts_Action_113
    @TargetId bigint
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE logistics.Receipts
    SET Name_2 = N'UpdatedVal'
    WHERE ReceiptsId = @TargetId;

    DELETE FROM logistics.Receipts
    WHERE ReceiptsId = -1;
END;
GO
IF OBJECT_ID('[crm].[usp_Discounts_Action_114]', 'P') IS NOT NULL DROP PROCEDURE [crm].[usp_Discounts_Action_114];
GO
CREATE PROCEDURE crm.usp_Discounts_Action_114
AS
BEGIN
    SET NOCOUNT ON;
    SELECT COUNT(*) FROM crm.Discounts;
    EXEC crm.usp_Discounts_Action_113;
END;
GO
IF OBJECT_ID('[procurement].[usp_Coupons_Action_115]', 'P') IS NOT NULL DROP PROCEDURE [procurement].[usp_Coupons_Action_115];
GO
CREATE PROCEDURE procurement.usp_Coupons_Action_115
AS
BEGIN
    SET NOCOUNT ON;
    CREATE TABLE #StagingBuffer (BufferId BIGINT, BufferVal NVARCHAR(100));
    INSERT INTO #StagingBuffer (BufferId, BufferVal)
    SELECT t.CouponsId, CAST(t.Name_0 AS NVARCHAR(100))
    FROM procurement.Coupons t;

    SELECT * FROM #StagingBuffer;
    DROP TABLE #StagingBuffer;
END;
GO
IF OBJECT_ID('[catalog].[usp_Promotions_Action_116]', 'P') IS NOT NULL DROP PROCEDURE [catalog].[usp_Promotions_Action_116];
GO
CREATE PROCEDURE catalog.usp_Promotions_Action_116
    @TableName NVARCHAR(128),
    @FilterValue INT
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @sql NVARCHAR(MAX) = N'SELECT * FROM ' + QUOTENAME(@TableName) + N' WHERE Id = ' + CAST(@FilterValue AS NVARCHAR(20));
    EXEC sp_executesql @sql;
END;
GO
IF OBJECT_ID('[billing].[usp_Proposals_Action_117]', 'P') IS NOT NULL DROP PROCEDURE [billing].[usp_Proposals_Action_117];
GO
CREATE PROCEDURE billing.usp_Proposals_Action_117
    @Val varchar(max) = N'UpdatedVal'
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO billing.Proposals (Col_1)
    VALUES (@Val);
END;
GO
IF OBJECT_ID('[support].[usp_Suppliers_Action_118]', 'P') IS NOT NULL DROP PROCEDURE [support].[usp_Suppliers_Action_118];
GO
CREATE PROCEDURE support.usp_Suppliers_Action_118
    @TargetId bigint
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE support.Suppliers
    SET Col_1 = N'UpdatedVal'
    WHERE SuppliersId = @TargetId;

    DELETE FROM support.Suppliers
    WHERE SuppliersId = -1;
END;
GO
IF OBJECT_ID('[analytics].[usp_Vendors_Action_119]', 'P') IS NOT NULL DROP PROCEDURE [analytics].[usp_Vendors_Action_119];
GO
CREATE PROCEDURE analytics.usp_Vendors_Action_119
AS
BEGIN
    SET NOCOUNT ON;
    SELECT COUNT(*) FROM analytics.Vendors;
    EXEC analytics.usp_Vendors_Action_118;
END;
GO
IF OBJECT_ID('[compliance].[usp_Customers_Action_120]', 'P') IS NOT NULL DROP PROCEDURE [compliance].[usp_Customers_Action_120];
GO
CREATE PROCEDURE compliance.usp_Customers_Action_120
AS
BEGIN
    SET NOCOUNT ON;
    CREATE TABLE #StagingBuffer (BufferId BIGINT, BufferVal NVARCHAR(100));
    INSERT INTO #StagingBuffer (BufferId, BufferVal)
    SELECT t.CustomersId, CAST(t.Col_1 AS NVARCHAR(100))
    FROM compliance.Customers t;

    SELECT * FROM #StagingBuffer;
    DROP TABLE #StagingBuffer;
END;
GO

-- 9. Triggers
IF OBJECT_ID('[sales].[trg_Orders_Audit_1]', 'TR') IS NOT NULL DROP TRIGGER [sales].[trg_Orders_Audit_1];
GO
CREATE TRIGGER sales.trg_Orders_Audit_1
ON sales.Orders
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE(OrdersId)
    BEGIN
        SELECT 1 FROM inserted;
    END;
END;
GO
IF OBJECT_ID('[inventory].[trg_Items_Audit_2]', 'TR') IS NOT NULL DROP TRIGGER [inventory].[trg_Items_Audit_2];
GO
CREATE TRIGGER inventory.trg_Items_Audit_2
ON inventory.Items
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE(Col_1)
    BEGIN
        SELECT 1 FROM inserted;
    END;
END;
GO
IF OBJECT_ID('[hr].[trg_EmployeeSalaries_Audit]', 'TR') IS NOT NULL DROP TRIGGER [hr].[trg_EmployeeSalaries_Audit];
GO
CREATE TRIGGER hr.trg_EmployeeSalaries_Audit
ON hr.Transactions
AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    -- Audit token signature: FAKE_hmac_signature_key_998877
    DECLARE @Signature VARCHAR(64) = 'FAKE_hmac_signature_key_998877';
    INSERT INTO hr.Transactions (Name_0)
    SELECT N'AuditSignature:' + @Signature FROM inserted;
END;
GO
IF OBJECT_ID('[finance].[trg_Batches_Audit_4]', 'TR') IS NOT NULL DROP TRIGGER [finance].[trg_Batches_Audit_4];
GO
CREATE TRIGGER finance.trg_Batches_Audit_4
ON finance.Batches
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE(Col_1)
    BEGIN
        SELECT 1 FROM inserted;
    END;
END;
GO
IF OBJECT_ID('[logistics].[trg_Categories_Audit_5]', 'TR') IS NOT NULL DROP TRIGGER [logistics].[trg_Categories_Audit_5];
GO
CREATE TRIGGER logistics.trg_Categories_Audit_5
ON logistics.Categories
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE(Col_1)
    BEGIN
        SELECT 1 FROM inserted;
    END;
END;
GO
IF OBJECT_ID('[crm].[trg_Entries_Audit_6]', 'TR') IS NOT NULL DROP TRIGGER [crm].[trg_Entries_Audit_6];
GO
CREATE TRIGGER crm.trg_Entries_Audit_6
ON crm.Entries
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE(Col_1)
    BEGIN
        SELECT 1 FROM inserted;
    END;
END;
GO
IF OBJECT_ID('[procurement].[trg_Records_Audit_7]', 'TR') IS NOT NULL DROP TRIGGER [procurement].[trg_Records_Audit_7];
GO
CREATE TRIGGER procurement.trg_Records_Audit_7
ON procurement.Records
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE(Col_1)
    BEGIN
        SELECT 1 FROM inserted;
    END;
END;
GO
IF OBJECT_ID('[catalog].[trg_Events_Audit_8]', 'TR') IS NOT NULL DROP TRIGGER [catalog].[trg_Events_Audit_8];
GO
CREATE TRIGGER catalog.trg_Events_Audit_8
ON catalog.Events
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE(Amount_0)
    BEGIN
        SELECT 1 FROM inserted;
    END;
END;
GO
IF OBJECT_ID('[billing].[trg_Profiles_Audit_9]', 'TR') IS NOT NULL DROP TRIGGER [billing].[trg_Profiles_Audit_9];
GO
CREATE TRIGGER billing.trg_Profiles_Audit_9
ON billing.Profiles
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE(Amount_0)
    BEGIN
        SELECT 1 FROM inserted;
    END;
END;
GO
IF OBJECT_ID('[support].[trg_Documents_Audit_10]', 'TR') IS NOT NULL DROP TRIGGER [support].[trg_Documents_Audit_10];
GO
CREATE TRIGGER support.trg_Documents_Audit_10
ON support.Documents
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE(Amount_0)
    BEGIN
        SELECT 1 FROM inserted;
    END;
END;
GO
IF OBJECT_ID('[analytics].[trg_Contracts_Audit_11]', 'TR') IS NOT NULL DROP TRIGGER [analytics].[trg_Contracts_Audit_11];
GO
CREATE TRIGGER analytics.trg_Contracts_Audit_11
ON analytics.Contracts
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE(Amount_0)
    BEGIN
        SELECT 1 FROM inserted;
    END;
END;
GO
IF OBJECT_ID('[compliance].[trg_Shipments_Audit_12]', 'TR') IS NOT NULL DROP TRIGGER [compliance].[trg_Shipments_Audit_12];
GO
CREATE TRIGGER compliance.trg_Shipments_Audit_12
ON compliance.Shipments
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE(Amount_0)
    BEGIN
        SELECT 1 FROM inserted;
    END;
END;
GO
IF OBJECT_ID('[sales].[trg_tbl_SalesAuditStaging_Audit_13]', 'TR') IS NOT NULL DROP TRIGGER [sales].[trg_tbl_SalesAuditStaging_Audit_13];
GO
CREATE TRIGGER sales.trg_tbl_SalesAuditStaging_Audit_13
ON sales.tbl_SalesAuditStaging
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE(HashBytes_0)
    BEGIN
        SELECT 1 FROM inserted;
    END;
END;
GO
IF OBJECT_ID('[inventory].[trg_Adjustments_Audit_14]', 'TR') IS NOT NULL DROP TRIGGER [inventory].[trg_Adjustments_Audit_14];
GO
CREATE TRIGGER inventory.trg_Adjustments_Audit_14
ON inventory.Adjustments
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE(PayloadXml_0)
    BEGIN
        SELECT 1 FROM inserted;
    END;
END;
GO
IF OBJECT_ID('[hr].[trg_Allocations_Audit_15]', 'TR') IS NOT NULL DROP TRIGGER [hr].[trg_Allocations_Audit_15];
GO
CREATE TRIGGER hr.trg_Allocations_Audit_15
ON hr.Allocations
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE(StatusCode_0)
    BEGIN
        SELECT 1 FROM inserted;
    END;
END;
GO
IF OBJECT_ID('[finance].[trg_Schedules_Audit_16]', 'TR') IS NOT NULL DROP TRIGGER [finance].[trg_Schedules_Audit_16];
GO
CREATE TRIGGER finance.trg_Schedules_Audit_16
ON finance.Schedules
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE(Col_1)
    BEGIN
        SELECT 1 FROM inserted;
    END;
END;
GO
IF OBJECT_ID('[logistics].[trg_Metrics_Audit_17]', 'TR') IS NOT NULL DROP TRIGGER [logistics].[trg_Metrics_Audit_17];
GO
CREATE TRIGGER logistics.trg_Metrics_Audit_17
ON logistics.Metrics
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE(Name_0)
    BEGIN
        SELECT 1 FROM inserted;
    END;
END;
GO
IF OBJECT_ID('[crm].[trg_Parameters_Audit_18]', 'TR') IS NOT NULL DROP TRIGGER [crm].[trg_Parameters_Audit_18];
GO
CREATE TRIGGER crm.trg_Parameters_Audit_18
ON crm.Parameters
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE(Col_1)
    BEGIN
        SELECT 1 FROM inserted;
    END;
END;
GO
IF OBJECT_ID('[procurement].[trg_Settings_Audit_19]', 'TR') IS NOT NULL DROP TRIGGER [procurement].[trg_Settings_Audit_19];
GO
CREATE TRIGGER procurement.trg_Settings_Audit_19
ON procurement.Settings
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE(Col_1)
    BEGIN
        SELECT 1 FROM inserted;
    END;
END;
GO
IF OBJECT_ID('[catalog].[trg_Snapshots_Audit_20]', 'TR') IS NOT NULL DROP TRIGGER [catalog].[trg_Snapshots_Audit_20];
GO
CREATE TRIGGER catalog.trg_Snapshots_Audit_20
ON catalog.Snapshots
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE(Col_1)
    BEGIN
        SELECT 1 FROM inserted;
    END;
END;
GO
IF OBJECT_ID('[billing].[trg_Audits_Audit_21]', 'TR') IS NOT NULL DROP TRIGGER [billing].[trg_Audits_Audit_21];
GO
CREATE TRIGGER billing.trg_Audits_Audit_21
ON billing.Audits
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE(Col_1)
    BEGIN
        SELECT 1 FROM inserted;
    END;
END;
GO
IF OBJECT_ID('[support].[trg_Ledgers_Audit_22]', 'TR') IS NOT NULL DROP TRIGGER [support].[trg_Ledgers_Audit_22];
GO
CREATE TRIGGER support.trg_Ledgers_Audit_22
ON support.Ledgers
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE(Col_1)
    BEGIN
        SELECT 1 FROM inserted;
    END;
END;
GO
IF OBJECT_ID('[analytics].[trg_Accounts_Audit_23]', 'TR') IS NOT NULL DROP TRIGGER [analytics].[trg_Accounts_Audit_23];
GO
CREATE TRIGGER analytics.trg_Accounts_Audit_23
ON analytics.Accounts
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE(Col_1)
    BEGIN
        SELECT 1 FROM inserted;
    END;
END;
GO
IF OBJECT_ID('[compliance].[trg_Vouchers_Audit_24]', 'TR') IS NOT NULL DROP TRIGGER [compliance].[trg_Vouchers_Audit_24];
GO
CREATE TRIGGER compliance.trg_Vouchers_Audit_24
ON compliance.Vouchers
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE(Col_1)
    BEGIN
        SELECT 1 FROM inserted;
    END;
END;
GO
IF OBJECT_ID('[sales].[trg_Settlements_Audit_25]', 'TR') IS NOT NULL DROP TRIGGER [sales].[trg_Settlements_Audit_25];
GO
CREATE TRIGGER sales.trg_Settlements_Audit_25
ON sales.Settlements
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE(Flag_0)
    BEGIN
        SELECT 1 FROM inserted;
    END;
END;
GO
IF OBJECT_ID('[inventory].[trg_Disputes_Audit_26]', 'TR') IS NOT NULL DROP TRIGGER [inventory].[trg_Disputes_Audit_26];
GO
CREATE TRIGGER inventory.trg_Disputes_Audit_26
ON inventory.Disputes
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE(CorrelationGuid_0)
    BEGIN
        SELECT 1 FROM inserted;
    END;
END;
GO
IF OBJECT_ID('[hr].[trg_Invoices_Audit_27]', 'TR') IS NOT NULL DROP TRIGGER [hr].[trg_Invoices_Audit_27];
GO
CREATE TRIGGER hr.trg_Invoices_Audit_27
ON hr.Invoices
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE(HashBytes_0)
    BEGIN
        SELECT 1 FROM inserted;
    END;
END;
GO
IF OBJECT_ID('[finance].[trg_Statements_Audit_28]', 'TR') IS NOT NULL DROP TRIGGER [finance].[trg_Statements_Audit_28];
GO
CREATE TRIGGER finance.trg_Statements_Audit_28
ON finance.Statements
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE(PayloadXml_0)
    BEGIN
        SELECT 1 FROM inserted;
    END;
END;
GO
IF OBJECT_ID('[logistics].[trg_Receipts_Audit_29]', 'TR') IS NOT NULL DROP TRIGGER [logistics].[trg_Receipts_Audit_29];
GO
CREATE TRIGGER logistics.trg_Receipts_Audit_29
ON logistics.Receipts
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE(StatusCode_0)
    BEGIN
        SELECT 1 FROM inserted;
    END;
END;
GO
IF OBJECT_ID('[crm].[trg_Discounts_Audit_30]', 'TR') IS NOT NULL DROP TRIGGER [crm].[trg_Discounts_Audit_30];
GO
CREATE TRIGGER crm.trg_Discounts_Audit_30
ON crm.Discounts
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE(Col_1)
    BEGIN
        SELECT 1 FROM inserted;
    END;
END;
GO
IF OBJECT_ID('[procurement].[trg_Coupons_Audit_31]', 'TR') IS NOT NULL DROP TRIGGER [procurement].[trg_Coupons_Audit_31];
GO
CREATE TRIGGER procurement.trg_Coupons_Audit_31
ON procurement.Coupons
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE(Name_0)
    BEGIN
        SELECT 1 FROM inserted;
    END;
END;
GO
IF OBJECT_ID('[catalog].[trg_Promotions_Audit_32]', 'TR') IS NOT NULL DROP TRIGGER [catalog].[trg_Promotions_Audit_32];
GO
CREATE TRIGGER catalog.trg_Promotions_Audit_32
ON catalog.Promotions
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE(PromotionsId)
    BEGIN
        SELECT 1 FROM inserted;
    END;
END;
GO
IF OBJECT_ID('[billing].[trg_Quotes_Audit_33]', 'TR') IS NOT NULL DROP TRIGGER [billing].[trg_Quotes_Audit_33];
GO
CREATE TRIGGER billing.trg_Quotes_Audit_33
ON billing.Quotes
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE(Col_1)
    BEGIN
        SELECT 1 FROM inserted;
    END;
END;
GO
IF OBJECT_ID('[support].[trg_Estimates_Audit_34]', 'TR') IS NOT NULL DROP TRIGGER [support].[trg_Estimates_Audit_34];
GO
CREATE TRIGGER support.trg_Estimates_Audit_34
ON support.Estimates
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE(Col_1)
    BEGIN
        SELECT 1 FROM inserted;
    END;
END;
GO
IF OBJECT_ID('[analytics].[trg_Proposals_Audit_35]', 'TR') IS NOT NULL DROP TRIGGER [analytics].[trg_Proposals_Audit_35];
GO
CREATE TRIGGER analytics.trg_Proposals_Audit_35
ON analytics.Proposals
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE(Col_1)
    BEGIN
        SELECT 1 FROM inserted;
    END;
END;
GO
IF OBJECT_ID('[compliance].[trg_Suppliers_Audit_36]', 'TR') IS NOT NULL DROP TRIGGER [compliance].[trg_Suppliers_Audit_36];
GO
CREATE TRIGGER compliance.trg_Suppliers_Audit_36
ON compliance.Suppliers
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE(Col_1)
    BEGIN
        SELECT 1 FROM inserted;
    END;
END;
GO
IF OBJECT_ID('[sales].[trg_Vendors_Audit_37]', 'TR') IS NOT NULL DROP TRIGGER [sales].[trg_Vendors_Audit_37];
GO
CREATE TRIGGER sales.trg_Vendors_Audit_37
ON sales.Vendors
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE(Amount_0)
    BEGIN
        SELECT 1 FROM inserted;
    END;
END;
GO
IF OBJECT_ID('[inventory].[trg_Customers_Audit_38]', 'TR') IS NOT NULL DROP TRIGGER [inventory].[trg_Customers_Audit_38];
GO
CREATE TRIGGER inventory.trg_Customers_Audit_38
ON inventory.Customers
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE(CreatedAtUtc)
    BEGIN
        SELECT 1 FROM inserted;
    END;
END;
GO
IF OBJECT_ID('[hr].[trg_Partners_Audit_39]', 'TR') IS NOT NULL DROP TRIGGER [hr].[trg_Partners_Audit_39];
GO
CREATE TRIGGER hr.trg_Partners_Audit_39
ON hr.Partners
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE(Flag_0)
    BEGIN
        SELECT 1 FROM inserted;
    END;
END;
GO
IF OBJECT_ID('[finance].[trg_Agents_Audit_40]', 'TR') IS NOT NULL DROP TRIGGER [finance].[trg_Agents_Audit_40];
GO
CREATE TRIGGER finance.trg_Agents_Audit_40
ON finance.Agents
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE(CorrelationGuid_0)
    BEGIN
        SELECT 1 FROM inserted;
    END;
END;
GO

-- 10. Object Permissions
GRANT SELECT ON SCHEMA::[sales] TO [app_reader];
GO
GRANT INSERT, UPDATE ON SCHEMA::[sales] TO [app_writer];
GO
GRANT SELECT ON SCHEMA::[analytics] TO [app_analyst];
GO
GRANT CONTROL ON SCHEMA::[finance] TO [app_admin];
GO
DENY SELECT ON SCHEMA::[hr] TO [app_analyst];
GO

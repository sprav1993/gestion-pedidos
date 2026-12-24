/* Tablas de OrdersApi (generado desde el modelo de EF Core). */
IF DB_ID('OrdersDev') IS NULL CREATE DATABASE OrdersDev;
GO
USE OrdersDev;
GO
CREATE TABLE [Orders] (
    [Id] int NOT NULL IDENTITY,
    [CustomerId] int NOT NULL,
    [Reference] nvarchar(50) NOT NULL,
    [Total] decimal(18,2) NOT NULL,
    [Status] varchar(20) NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_Orders] PRIMARY KEY ([Id])
);
GO

CREATE TABLE [IdempotencyKeys] (
    [CustomerId] int NOT NULL,
    [Key] nvarchar(100) NOT NULL,
    [RequestHash] varchar(64) NOT NULL,
    [OrderId] int NOT NULL,
    CONSTRAINT [PK_IdempotencyKeys] PRIMARY KEY ([CustomerId], [Key]),
    CONSTRAINT [FK_IdempotencyKeys_Orders_OrderId] FOREIGN KEY ([OrderId]) REFERENCES [Orders] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [Users] (
    [Id] int NOT NULL IDENTITY,
    [Username] nvarchar(50) NOT NULL,
    [FullName] nvarchar(100) NOT NULL,
    [PasswordHash] varchar(200) NOT NULL,
    [CustomerId] int NOT NULL,
    CONSTRAINT [PK_Users] PRIMARY KEY ([Id])
);
GO

CREATE INDEX [IX_IdempotencyKeys_OrderId] ON [IdempotencyKeys] ([OrderId]);
GO

CREATE INDEX [IX_Orders_CustomerId_CreatedAt_Id] ON [Orders] ([CustomerId], [CreatedAt] DESC, [Id] DESC);
GO

CREATE UNIQUE INDEX [IX_Orders_CustomerId_Reference] ON [Orders] ([CustomerId], [Reference]);
GO

CREATE UNIQUE INDEX [IX_Users_Username] ON [Users] ([Username]);
GO

-- Evim Yönetim Sistemi - SQL Server başlangıç şeması
-- Uygulama ilk açılışta EF Core EnsureCreated ile tabloları otomatik oluşturur.
-- Bu dosya şema yapısını SQL Server tarafında görmek/manuel kurmak içindir.
CREATE DATABASE EvimYonetimDb;
GO
USE EvimYonetimDb;
GO
CREATE TABLE Tasks (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Title NVARCHAR(160) NOT NULL,
    Description NVARCHAR(MAX) NULL,
    Priority NVARCHAR(20) NOT NULL DEFAULT N'Normal',
    DueDate DATE NULL,
    Status NVARCHAR(30) NOT NULL DEFAULT N'Bekliyor',
    CreatedAt DATETIME2 NOT NULL DEFAULT SYSDATETIME()
);
CREATE TABLE Expenses (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Title NVARCHAR(160) NOT NULL,
    Category NVARCHAR(40) NOT NULL DEFAULT N'Diğer',
    Amount DECIMAL(12,2) NOT NULL,
    ExpenseDate DATE NOT NULL,
    CreatedAt DATETIME2 NOT NULL DEFAULT SYSDATETIME()
);
CREATE TABLE Inventory (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Name NVARCHAR(120) NOT NULL,
    Quantity DECIMAL(12,2) NOT NULL DEFAULT 0,
    Unit NVARCHAR(20) NOT NULL DEFAULT N'adet',
    MinimumQuantity DECIMAL(12,2) NOT NULL DEFAULT 0
);
GO

-- New modules (also created automatically by Program.cs when upgrading an existing local database)
CREATE TABLE Users (Id int IDENTITY PRIMARY KEY, Name nvarchar(100) NOT NULL, Email nvarchar(180) NOT NULL UNIQUE, PasswordHash nvarchar(500) NOT NULL, Role nvarchar(20) NOT NULL, CreatedAt datetime2 NOT NULL);
CREATE TABLE CalendarEvents (Id int IDENTITY PRIMARY KEY, Title nvarchar(160) NOT NULL, Description nvarchar(max) NULL, EventDate date NOT NULL, EventTime nvarchar(5) NULL, CreatedAt datetime2 NOT NULL);
CREATE TABLE MealPlans (Id int IDENTITY PRIMARY KEY, PlanDate date NOT NULL, MealType nvarchar(30) NOT NULL, Dish nvarchar(180) NOT NULL, Notes nvarchar(max) NULL, CreatedAt datetime2 NOT NULL);

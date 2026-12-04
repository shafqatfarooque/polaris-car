USE [PolarisCar];
GO
SELECT DB_NAME() AS DatabaseName;
SELECT name AS TableName FROM sys.tables ORDER BY name;
SELECT Number, Title, Status, Severity, DueDate FROM dbo.Cars ORDER BY Number;
SELECT TOP (50) * FROM dbo.History ORDER BY OccurredAtUtc DESC;

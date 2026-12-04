USE [PolarisCar];
GO
SELECT DB_NAME() AS DatabaseName;
SELECT name AS TableName FROM sys.tables ORDER BY name;
SELECT Number, Title, Status, Severity, DueDate FROM dbo.Cars ORDER BY Number;
SELECT TOP (50) * FROM dbo.CarHistory ORDER BY OccurredAtUtc DESC;
SELECT EventId, EventType, Channel, RecipientKey, Attempts, SentAtUtc FROM dbo.NotificationOutbox;
SELECT UserId, Operation, [Key], CarId, CreatedAtUtc FROM dbo.IdempotencyRecords;

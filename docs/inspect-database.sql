USE [PolarisCar];
GO
SELECT DB_NAME() AS DatabaseName;
SELECT name AS TableName FROM sys.tables ORDER BY name;
SELECT 'Cars' AS TableName, COUNT(*) AS [RowCount] FROM dbo.Cars
UNION ALL SELECT 'CarHistory', COUNT(*) FROM dbo.CarHistory
UNION ALL SELECT 'Attachments', COUNT(*) FROM dbo.Attachments
UNION ALL SELECT 'AspNetUsers', COUNT(*) FROM dbo.AspNetUsers
UNION ALL SELECT 'NotificationOutbox', COUNT(*) FROM dbo.NotificationOutbox;
SELECT Number, Title, Status, Severity, DueDate FROM dbo.Cars ORDER BY Number;
SELECT TOP (50) * FROM dbo.CarHistory ORDER BY OccurredAtUtc DESC;
SELECT TOP (50) Id, CarId, OriginalName, SizeBytes, UploadedAtUtc, DeletedAtUtc
FROM dbo.Attachments ORDER BY UploadedAtUtc DESC;
SELECT DisplayName, UserName, IsActive FROM dbo.AspNetUsers ORDER BY DisplayName;
SELECT EventId, EventType, Channel, RecipientKey, Attempts, SentAtUtc FROM dbo.NotificationOutbox;
SELECT UserId, Operation, [Key], CarId, CreatedAtUtc FROM dbo.IdempotencyRecords;

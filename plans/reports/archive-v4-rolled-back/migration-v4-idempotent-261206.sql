IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205171526_InitialCreate'
)
BEGIN
    CREATE TABLE [BookingEvents] (
        [BookingEventId] int NOT NULL IDENTITY,
        [EventId] nvarchar(64) NOT NULL,
        [BookingId] int NOT NULL,
        [EventType] nvarchar(20) NOT NULL,
        [Direction] nvarchar(20) NOT NULL,
        [Payload] nvarchar(max) NOT NULL,
        [Status] nvarchar(20) NOT NULL,
        [Attempts] int NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [LastAttemptAt] datetime2 NULL,
        [LastError] nvarchar(1000) NULL,
        CONSTRAINT [PK_BookingEvents] PRIMARY KEY ([BookingEventId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205171526_InitialCreate'
)
BEGIN
    CREATE TABLE [Bookings] (
        [BookingId] int NOT NULL IDENTITY,
        [BookingCode] nvarchar(32) NOT NULL,
        [RoomId] int NOT NULL,
        [GuestName] nvarchar(120) NOT NULL,
        [GuestCount] int NOT NULL,
        [CheckInDate] date NOT NULL,
        [CheckOutDate] date NOT NULL,
        [Status] nvarchar(20) NOT NULL,
        [Source] nvarchar(20) NOT NULL,
        [Note] nvarchar(500) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_Bookings] PRIMARY KEY ([BookingId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205171526_InitialCreate'
)
BEGIN
    CREATE TABLE [InboundReceipts] (
        [EventId] nvarchar(64) NOT NULL,
        [RoomCode] nvarchar(16) NOT NULL,
        [TurnoverNo] int NOT NULL,
        [AppliedStatus] nvarchar(20) NOT NULL,
        [Inspection] nvarchar(20) NOT NULL,
        [ReceivedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_InboundReceipts] PRIMARY KEY ([EventId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205171526_InitialCreate'
)
BEGIN
    CREATE TABLE [IntegrationSettings] (
        [IntegrationSettingId] int NOT NULL IDENTITY,
        [Mode] nvarchar(20) NOT NULL,
        [HotelOpsBaseUrl] nvarchar(300) NOT NULL,
        [ApiKeyRef] nvarchar(120) NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_IntegrationSettings] PRIMARY KEY ([IntegrationSettingId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205171526_InitialCreate'
)
BEGIN
    CREATE TABLE [RoomMoveHistories] (
        [RoomMoveHistoryId] int NOT NULL IDENTITY,
        [BookingId] int NOT NULL,
        [FromRoomId] int NOT NULL,
        [ToRoomId] int NOT NULL,
        [MovedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_RoomMoveHistories] PRIMARY KEY ([RoomMoveHistoryId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205171526_InitialCreate'
)
BEGIN
    CREATE TABLE [Rooms] (
        [RoomId] int NOT NULL IDENTITY,
        [RoomCode] nvarchar(16) NOT NULL,
        [BranchCode] nvarchar(16) NOT NULL,
        [Floor] int NOT NULL,
        [RoomTypeCode] nvarchar(16) NOT NULL,
        [Capacity] int NOT NULL,
        [Status] nvarchar(20) NOT NULL,
        [IsBlocked] bit NOT NULL,
        [CurrentBookingId] int NULL,
        [TurnoverNo] int NOT NULL,
        [LastStatusSource] nvarchar(20) NOT NULL,
        [LastStatusAt] datetime2 NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_Rooms] PRIMARY KEY ([RoomId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205171526_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_BookingEvents_BookingId_CreatedAt] ON [BookingEvents] ([BookingId], [CreatedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205171526_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_BookingEvents_EventId_Direction] ON [BookingEvents] ([EventId], [Direction]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205171526_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Bookings_BookingCode] ON [Bookings] ([BookingCode]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205171526_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Bookings_RoomId_CheckInDate_CheckOutDate] ON [Bookings] ([RoomId], [CheckInDate], [CheckOutDate]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205171526_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_RoomMoveHistories_BookingId] ON [RoomMoveHistories] ([BookingId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205171526_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Rooms_BranchCode_RoomCode] ON [Rooms] ([BranchCode], [RoomCode]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205171526_InitialCreate'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261205171526_InitialCreate', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205182000_AlignBookingEventsForInbound'
)
BEGIN
    DECLARE @var nvarchar(max);
    SELECT @var = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[BookingEvents]') AND [c].[name] = N'BookingId');
    IF @var IS NOT NULL EXEC(N'ALTER TABLE [BookingEvents] DROP CONSTRAINT ' + @var + ';');
    ALTER TABLE [BookingEvents] ALTER COLUMN [BookingId] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205182000_AlignBookingEventsForInbound'
)
BEGIN
    ALTER TABLE [BookingEvents] ADD [OccurredAt] datetime2 NOT NULL DEFAULT '0001-01-01T00:00:00.0000000';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205182000_AlignBookingEventsForInbound'
)
BEGIN
    ALTER TABLE [BookingEvents] ADD [RoomCode] nvarchar(20) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205182000_AlignBookingEventsForInbound'
)
BEGIN
    ALTER TABLE [BookingEvents] ADD [Source] nvarchar(20) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205182000_AlignBookingEventsForInbound'
)
BEGIN
    ALTER TABLE [BookingEvents] ADD [TurnoverNo] int NOT NULL DEFAULT 0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205182000_AlignBookingEventsForInbound'
)
BEGIN
    UPDATE BookingEvents SET
        RoomCode = ISNULL(JSON_VALUE(Payload, '$.roomCode'), ''),
        TurnoverNo = ISNULL(TRY_CAST(JSON_VALUE(Payload, '$.turnoverNo') AS int), 0),
        OccurredAt = CreatedAt,
        Source = 'SIMULATOR'
    WHERE Source = '';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205182000_AlignBookingEventsForInbound'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261205182000_AlignBookingEventsForInbound', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206021156_RoomStatusV2'
)
BEGIN
    UPDATE [Rooms] SET [Status] = N'DIRTY' WHERE [Status] = N'AVAILABLE';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206021156_RoomStatusV2'
)
BEGIN
    ALTER TABLE [RoomMoveHistories] ADD [Reason] nvarchar(500) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206021156_RoomStatusV2'
)
BEGIN
    ALTER TABLE [RoomMoveHistories] ADD [SourceRoomCondition] nvarchar(30) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206021156_RoomStatusV2'
)
BEGIN
    ALTER TABLE [RoomMoveHistories] ADD [SourceStatusAfter] nvarchar(30) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206021156_RoomStatusV2'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261206021156_RoomStatusV2', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206034011_BookingInformation'
)
BEGIN
    ALTER TABLE [Bookings] ADD [ActualCheckInAt] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206034011_BookingInformation'
)
BEGIN
    ALTER TABLE [Bookings] ADD [AdultCount] int NOT NULL DEFAULT 0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206034011_BookingInformation'
)
BEGIN
    ALTER TABLE [Bookings] ADD [BookingChannel] nvarchar(20) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206034011_BookingInformation'
)
BEGIN
    ALTER TABLE [Bookings] ADD [ChildCount] int NOT NULL DEFAULT 0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206034011_BookingInformation'
)
BEGIN
    ALTER TABLE [Bookings] ADD [DepositAmount] decimal(18,2) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206034011_BookingInformation'
)
BEGIN
    ALTER TABLE [Bookings] ADD [ExpectedArrivalTime] time NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206034011_BookingInformation'
)
BEGIN
    ALTER TABLE [Bookings] ADD [ExpectedDepartureTime] time NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206034011_BookingInformation'
)
BEGIN
    ALTER TABLE [Bookings] ADD [ExpectedTotal] decimal(18,2) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206034011_BookingInformation'
)
BEGIN
    ALTER TABLE [Bookings] ADD [GuestEmail] nvarchar(254) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206034011_BookingInformation'
)
BEGIN
    ALTER TABLE [Bookings] ADD [GuestIdNumber] nvarchar(30) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206034011_BookingInformation'
)
BEGIN
    ALTER TABLE [Bookings] ADD [GuestPhone] nvarchar(20) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206034011_BookingInformation'
)
BEGIN
    ALTER TABLE [Bookings] ADD [NightlyRate] decimal(18,2) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206034011_BookingInformation'
)
BEGIN
    ALTER TABLE [Bookings] ADD [OtaReference] nvarchar(50) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206034011_BookingInformation'
)
BEGIN
    UPDATE [Bookings] SET [AdultCount] = [GuestCount], [ChildCount] = 0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206034011_BookingInformation'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261206034011_BookingInformation', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206073156_MultiDimensionalRoomStatus'
)
BEGIN
    ALTER TABLE [Rooms] ADD [Cleaning] nvarchar(20) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206073156_MultiDimensionalRoomStatus'
)
BEGIN
    ALTER TABLE [Rooms] ADD [CleaningUpdatedAt] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206073156_MultiDimensionalRoomStatus'
)
BEGIN
    ALTER TABLE [Rooms] ADD [HasOpenIssue] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206073156_MultiDimensionalRoomStatus'
)
BEGIN
    ALTER TABLE [Rooms] ADD [IsOutOfService] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206073156_MultiDimensionalRoomStatus'
)
BEGIN
    ALTER TABLE [Rooms] ADD [Maintenance] nvarchar(20) NOT NULL DEFAULT N'NONE';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206073156_MultiDimensionalRoomStatus'
)
BEGIN
    ALTER TABLE [Rooms] ADD [MaintenanceUpdatedAt] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206073156_MultiDimensionalRoomStatus'
)
BEGIN
    ALTER TABLE [Rooms] ADD [Occupancy] nvarchar(20) NOT NULL DEFAULT N'VACANT';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206073156_MultiDimensionalRoomStatus'
)
BEGIN
    EXEC(N'
    UPDATE [Rooms] SET
        [Occupancy] = CASE [Status]
            WHEN N''OCCUPIED'' THEN N''OCCUPIED''
            WHEN N''RESERVED'' THEN N''RESERVED''
            ELSE N''VACANT'' END,
        [Cleaning] = CASE [Status]
            WHEN N''OCCUPIED'' THEN NULL
            WHEN N''READY'' THEN N''CLEAN''
            WHEN N''RESERVED'' THEN N''CLEAN''
            WHEN N''DIRTY'' THEN N''DIRTY''
            WHEN N''CLEANING'' THEN N''CLEANING''
            WHEN N''INSPECTION'' THEN N''INSPECTION''
            ELSE N''DIRTY'' END,
        [Maintenance] = CASE [Status]
            WHEN N''MAINTENANCE'' THEN N''IN_PROGRESS''
            ELSE N''NONE'' END,
        [IsOutOfService] = CASE [Status] WHEN N''OUT_OF_SERVICE'' THEN 1 ELSE 0 END,
        [HasOpenIssue] = 0;');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206073156_MultiDimensionalRoomStatus'
)
BEGIN
    ALTER TABLE [RoomMoveHistories] ADD [SourceCleaningAfter] nvarchar(20) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206073156_MultiDimensionalRoomStatus'
)
BEGIN
    ALTER TABLE [RoomMoveHistories] ADD [SourceMaintenanceAfter] nvarchar(20) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206073156_MultiDimensionalRoomStatus'
)
BEGIN
    ALTER TABLE [RoomMoveHistories] ADD [SourceTurnoverNo] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206073156_MultiDimensionalRoomStatus'
)
BEGIN
    ALTER TABLE [InboundReceipts] ADD [RequestCode] nvarchar(40) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206073156_MultiDimensionalRoomStatus'
)
BEGIN
    ALTER TABLE [InboundReceipts] ADD [ResultByDimension] nvarchar(max) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206073156_MultiDimensionalRoomStatus'
)
BEGIN
    ALTER TABLE [InboundReceipts] ADD [SchemaVersion] nvarchar(8) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206073156_MultiDimensionalRoomStatus'
)
BEGIN
    DECLARE @var1 nvarchar(max);
    SELECT @var1 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[BookingEvents]') AND [c].[name] = N'Status');
    IF @var1 IS NOT NULL EXEC(N'ALTER TABLE [BookingEvents] DROP CONSTRAINT ' + @var1 + ';');
    ALTER TABLE [BookingEvents] ALTER COLUMN [Status] nvarchar(30) NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206073156_MultiDimensionalRoomStatus'
)
BEGIN
    DECLARE @var2 nvarchar(max);
    SELECT @var2 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[BookingEvents]') AND [c].[name] = N'EventType');
    IF @var2 IS NOT NULL EXEC(N'ALTER TABLE [BookingEvents] DROP CONSTRAINT ' + @var2 + ';');
    ALTER TABLE [BookingEvents] ALTER COLUMN [EventType] nvarchar(30) NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206073156_MultiDimensionalRoomStatus'
)
BEGIN
    CREATE TABLE [GuestSupportRequests] (
        [RequestId] int NOT NULL IDENTITY,
        [RequestCode] nvarchar(40) NOT NULL,
        [RoomId] int NOT NULL,
        [BookingId] int NOT NULL,
        [Category] nvarchar(20) NOT NULL,
        [ItemCode] nvarchar(40) NULL,
        [Quantity] int NULL,
        [Priority] nvarchar(20) NOT NULL,
        [Content] nvarchar(500) NULL,
        [Status] nvarchar(20) NOT NULL,
        [ReasonText] nvarchar(500) NULL,
        [IdempotencyKey] nvarchar(100) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        [ClosedAt] datetime2 NULL,
        [Source] nvarchar(20) NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_GuestSupportRequests] PRIMARY KEY ([RequestId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206073156_MultiDimensionalRoomStatus'
)
BEGIN
    CREATE TABLE [RoomHistoryEvents] (
        [HistoryId] int NOT NULL IDENTITY,
        [RoomId] int NOT NULL,
        [BookingId] int NULL,
        [SupportRequestId] int NULL,
        [RoomMoveId] int NULL,
        [TurnoverNo] int NOT NULL,
        [Group] nvarchar(20) NOT NULL,
        [EventType] nvarchar(40) NOT NULL,
        [FromValue] nvarchar(40) NULL,
        [ToValue] nvarchar(40) NULL,
        [Note] nvarchar(500) NULL,
        [OccurredAt] datetime2 NOT NULL,
        [ReceivedAt] datetime2 NOT NULL,
        [Source] nvarchar(20) NOT NULL,
        CONSTRAINT [PK_RoomHistoryEvents] PRIMARY KEY ([HistoryId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206073156_MultiDimensionalRoomStatus'
)
BEGIN
    CREATE INDEX [IX_GuestSupportRequests_BookingId_IdempotencyKey] ON [GuestSupportRequests] ([BookingId], [IdempotencyKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206073156_MultiDimensionalRoomStatus'
)
BEGIN
    CREATE UNIQUE INDEX [IX_GuestSupportRequests_RequestCode] ON [GuestSupportRequests] ([RequestCode]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206073156_MultiDimensionalRoomStatus'
)
BEGIN
    CREATE INDEX [IX_GuestSupportRequests_RoomId_Status] ON [GuestSupportRequests] ([RoomId], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206073156_MultiDimensionalRoomStatus'
)
BEGIN
    CREATE INDEX [IX_RoomHistoryEvents_BookingId_OccurredAt] ON [RoomHistoryEvents] ([BookingId], [OccurredAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206073156_MultiDimensionalRoomStatus'
)
BEGIN
    CREATE INDEX [IX_RoomHistoryEvents_RoomId_OccurredAt] ON [RoomHistoryEvents] ([RoomId], [OccurredAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206073156_MultiDimensionalRoomStatus'
)
BEGIN
    CREATE INDEX [IX_RoomHistoryEvents_SupportRequestId] ON [RoomHistoryEvents] ([SupportRequestId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206073156_MultiDimensionalRoomStatus'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261206073156_MultiDimensionalRoomStatus', N'10.0.15');
END;

COMMIT;
GO


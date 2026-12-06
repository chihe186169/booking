# Evidence — RoomStatusV2 isolated migration & restore rehearsal (T025)

- Date: 2026-12-06. Server: localhost,1433 (SQL Server 2022, Windows auth). Target: isolated `BookingSimulatorDB_Test_<guid>` only; `BookingSimulatorDB` not touched.
- Steps: migrate to `20261205182000_AlignBookingEventsForInbound` (dotnet-ef --connection) → insert rooms with AVAILABLE/READY/OCCUPIED → `BACKUP ... COPY_ONLY, CHECKSUM` + `RESTORE VERIFYONLY` → migrate to latest → `RESTORE ... WITH MOVE` under a new name → verify → drop both DBs and delete .bak.
- Result: AVAILABLE→DIRTY (block flag and turnover kept); READY/OCCUPIED unchanged; 3 new nullable RoomMoveHistories columns. The restored copy returns to the pre-migration state (AVAILABLE, last migration Align, 0 new columns) = rollback path proven. Leftover test DBs: 0; .bak removed.
- Automated equivalent: `tests/BookingSimulator.Api.Tests/Persistence/RoomStatusMigrationTests.cs` (passes in `dotnet test`).
- Script: kept in the session scratchpad (not part of the repo); the log is below.

```text
== DB: BookingSimulatorDB_Test_f970a1e3b75f4ab1981fe10dee1b5b23
== 1. migrate to AlignBookingEventsForInbound
Applying migration '20261205171526_InitialCreate'.
Applying migration '20261205182000_AlignBookingEventsForInbound'.
Done.
== 2. insert pre-migration rooms
Status N
------ -
AVAILABLE 2
OCCUPIED 1
READY 2
== 3. BACKUP COPY_ONLY
BACKUP DATABASE successfully processed 442 pages in 0.016 seconds (215.576 MB/sec).
The backup set on file 1 is valid.
== 4. migrate to latest (RoomStatusV2)
Applying migration '20261206021156_RoomStatusV2'.
Done.
RoomCode Status IsBlocked TurnoverNo
-------- ------ --------- ----------
101 DIRTY 0 2
102 READY 0 0
104 READY 1 0
203 OCCUPIED 0 1
302 DIRTY 1 0
MigrationId
-----------
20261206021156_RoomStatusV2
NewCols
-------
3
== 5. RESTORE backup as new DB (rollback rehearsal)
RESTORE DATABASE successfully processed 442 pages in 0.011 seconds (313.565 MB/sec).
RoomCode Status IsBlocked TurnoverNo
-------- ------ --------- ----------
101 AVAILABLE 0 2
102 READY 0 0
104 READY 1 0
203 OCCUPIED 0 1
302 AVAILABLE 1 0
MigrationId
-----------
20261205182000_AlignBookingEventsForInbound
NewCols
-------
0
== 6. cleanup
LeftoverTestDbs
---------------
0
name
----
BookingSimulatorDB
```

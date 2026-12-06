# Booking Simulator: bug fix F-01..F-12 and final verification

- Feature: `booking-simulator`, SPEC v1.0.3 APPROVED & LOCKED, PLAN v1.0.1 APPROVED, TASKS v1.1.0 APPROVED
- Scope executed: T021–T024 (T001–T020 not redone)
- Status: **DONE: awaiting Human Final Review.** Nothing has been committed or pushed. Final Delivery has not been approved.
- Date: 2026-12-06

## 1. Bug status

| Bug | Task | Fix (minimal) | Regression test |
| :--- | :--- | :--- | :--- |
| F-01, F-02, F-03, F-11 | T021 | Same-day reservations hold the room (`CurrentBookingId` = holder). Check-in is accepted from READY with no holder, or from RESERVED held by the same booking. Check-in validates the business date (VN). Cancellation releases only the correct holder and never makes a DIRTY, CLEANING, INSPECTION, OUT_OF_SERVICE or blocked room READY. | `BookingLifecycleTests`, `ReservationAndWalkInTests` |
| F-04..F-09 | T022 | Inbound changes: an OCCUPIED room is rejected without being overwritten, and the received `blocked` warning is recorded. A RESERVED room keeps its holder on READY and releases it on an unready or blocked status. `STALE_EVENT` is raised by comparing UTC `occurredAt` at the same turnover. `IsBlocked` is synced. Validation and safety changes: `schemaVersion` must be `"1.0"`; numeric enums are rejected; reset is blocked in INTEGRATED mode. Concurrency: retry at most 3 times, then `CONCURRENCY_CONFLICT`. | `InboundRoomStatusTests`, `SimulationTests`, `SqlServerIsolatedDbTests` |
| F-10 | T023 | The Room Board offers `CHECK_IN` for a due reservation that holds the room. The drawer shows check-in only when the booking is due. | `RoomBoardQueryTests` |
| F-12 | T024 | The E2E no longer checks in early. It reserves for today, the room becomes RESERVED, and check-in is done from the Room Board. | `web/e2e/room-turnover-loop.spec.ts` |

## 2. STOP CONDITION

| # | Condition | Result |
| :--- | :--- | :--- |
| 1 | Reservation, Check-in, Walk-in, Check-out, Room Move and Cancellation are correct | PASS: unit tests on real usecases plus E2E |
| 2 | No CRITICAL or HIGH bug affecting the MVP remains | PASS: F-01..F-12 fixed; no new CRITICAL or HIGH found |
| 3 | No regression in the main flows | PASS: 104 PASS / 0 FAIL; E2E 2/2 |
| 4 | Standalone E2E on the real API and SQL Server | PASS: `npm run test:e2e` 2/2, API on `:5220`, `BookingSimulatorDB` |
| 5 | Two-way API meets the contract on the Simulator side | PASS: unit tests plus a smoke test on the real API (`evidence-261206-0208-inbound-validation-smoke.txt`) |
| 6 | The three main screens work | PASS: screenshots in `screenshots-261206-0208/` |
| 7 | All nine exact commands run | PASS: all exit 0 (`evidence-261206-0208-nine-commands.txt`) |

AC `[IN]` (sending to and receiving from the real HotelOps): **BLOCKED**. Two tests are skipped with that reason and are **not counted as PASS**.

## 3. Nine exact commands

| Command | Result |
| :--- | :--- |
| `dotnet restore BookingSimulator.slnx` | exit 0 |
| `dotnet build BookingSimulator.slnx -c Debug --nologo` | exit 0, 0 warnings |
| `dotnet test BookingSimulator.slnx -c Debug --nologo` | exit 0: 104 PASS, 0 FAIL, 2 SKIP (`[IN]` BLOCKED) |
| `npm install` | exit 0 |
| `npm run typecheck` | exit 0 |
| `npm run lint` | exit 0: 0 errors, 2 warnings (Known Issue KI-01) |
| `npm run test` | exit 0: 1/1 PASS |
| `npm run build` | exit 0 |
| `npm run test:e2e` | exit 0: 2/2 PASS |

The E2E used `dotnet run --launch-profile http` (port 5220) as a support command only. The API and preview server I started have been stopped, and ports 5220 and 4173 are free.

## 4. Transaction retry safety (AS-10)

The unique index is **not** relied on as proof of idempotency. These are the guarantees:

1. **Each attempt starts clean.**
   - Each attempt uses a new Serializable transaction and `ChangeTracker.Clear()`.
   - Each handler reads all of its state, including `now`, inside the lambda. A retry therefore re-reads the database and keeps no partial write.
2. **Only safe errors are retried.**
   - Retried: SQL 1205 (deadlock) and 3960, plus `DbUpdateConcurrencyException`, only **before commit**.
   - An error during `CommitAsync` (unknown outcome) is not retried.
3. **Business idempotency is checked inside the transaction.**
   - A repeated check-out or check-in returns the idempotent result and creates no event.
   - Inbound with an existing `eventId` returns duplicate.
   - Overlap and holder are checked under Serializable range locks. Two concurrent requests therefore deadlock rather than both inserting; the victim is retried and sees the data already committed.
4. **Outbound goes out once.** It is sent after commit, outside the transaction, so a retry cannot send it twice.
5. **Empirical evidence on real SQL Server.**
   - Test DB: isolated `BookingSimulatorDB_Test_<guid>`, created and dropped by the test. Confirmed afterwards that no copy remains.
   - Each scenario ran 6 requests in parallel:

     | Scenario | Result |
     | :--- | :--- |
     | Reservations on the same room | exactly 1 booking and 1 outbound event |
     | Check-outs | turnover +1 exactly once, 1 `CHECK_OUT` event |
     | Inbound with the same `eventId` | 1 event and 1 receipt |
     | All scenarios | no unhandled exception; every failure is a business error or `CONCURRENCY_CONFLICT` |

   - The unique indexes (`BookingCode`, `(EventId, Direction)`) remain only as a final defence.

## 5. Reset (isolated DB only)

| Where | Test | Result |
| :--- | :--- | :--- |
| `BookingSimulatorDB_Test_<guid>` | Reset in STANDALONE | Bookings and events are deleted; rooms whose status came from HotelOps keep their status and `LastStatusSource=HOTELOPS`; other rooms go back to seed |
| `BookingSimulatorDB_Test_<guid>` | Reset in INTEGRATED | `RESET_NOT_ALLOWED`; data unchanged |
| `BookingSimulatorDB` | — | Never reset. Before the E2E I took a `COPY_ONLY` backup to `BookingSimulatorDB_pre_T024_261206.bak` (SQL Server default backup folder). |

No HotelOps database was accessed.

## 6. Known Issues (not CRITICAL or HIGH)

- **KI-01:** two lint warnings remain in `web/src/lib/use-resource.ts`: `set-state-in-effect` and a spread deps array. They were not fixed because no change could guarantee unchanged loading behaviour. Lint still passes with 0 errors.
- **KI-02:** booking **BK-2026-983A3C** (room 102, IN_HOUSE, check-in date 07/12) in the dev DB `BookingSimulatorDB` was created by the **pre-fix** T020 E2E run, which used the early check-in now forbidden. It is old data, not a new bug. Whether to keep it, or reset it in STANDALONE, is your decision.
- **KI-03:** the drawer works out "today" from the browser clock, not from Asia/Ho_Chi_Minh. The backend still enforces `CHECK_IN_DATE_INVALID`, so this only affects whether the button is shown, for users outside UTC+7.
- **KI-04:** if a unique index violation (2601/2627) ever occurs despite the Serializable locks, it is not retried and is not mapped to a business error. It would only happen if, for example, two booking codes were randomly generated identical.
- **KI-05:** the dev configuration has no `Integration:InboundApiKey`, so inbound always returns 401 until the key is set through configuration or the `BOOKING_SIMULATOR_INBOUND_API_KEY` environment variable. This is intended behaviour (no hardcoded key); the setup still has to be done for `[IN]`.

## 7. Files changed in T021–T024

- **Backend.**
  - `Domain/Entities/Room.cs`, `Shared/Errors/ErrorCodes.cs`, `Interface/Middleware/ErrorHandlingMiddleware.cs`.
  - `UseCase/Bookings/{CreateReservation,CheckIn,CancelBooking}Handler.cs`, `UseCase/Integration/ApplyInboundRoomStatusHandler.cs`.
  - `UseCase/Ports/IBookingEventRepository.cs`, `Infra/Persistence/Repositories/BookingEventRepository.cs`, `Infra/Persistence/UnitOfWork.cs`.
  - `UseCase/Simulation/ResetSimulationHandler.cs`, `UseCase/Rooms/RoomBoardQuery.cs`.
  - `Interface/Contracts/IntegrationContracts.cs`, `Program.cs`.
- **Tests.**
  - `Fakes/{TestWorld,InMemoryPorts}.cs`.
  - `Bookings/*`, `Integration/InboundRoomStatusTests.cs`, `Rooms/RoomBoardQueryTests.cs`, `Simulation/SimulationTests.cs`.
  - New: `Persistence/SqlServerIsolatedDbTests.cs`.
- **Frontend:** `web/src/components/BookingDetailDrawer.tsx`, `web/e2e/room-turnover-loop.spec.ts`.
- **SDD records:** `SPEC.md`, `PLAN.md`, `TASKS.md` (Progress Log T021–T024), `.sdd/README.md`.

There is no migration, new package, new screen or stack change.

## 8. For Human Final Review

1. Review the code and the screenshots.
2. Decide on KI-02, the old record in the dev DB.
3. If accepted, run `/sdd-review --feature=booking-simulator --artifact=tasks` to record the delivery review, then commit when you choose.

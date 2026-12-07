using System.Text.Json;
using BookingSimulator.Api.Domain;
using BookingSimulator.Api.Domain.Entities;
using BookingSimulator.Api.Domain.Enums;
using BookingSimulator.Api.Shared;
using BookingSimulator.Api.Shared.Errors;
using BookingSimulator.Api.UseCase.Bookings;
using BookingSimulator.Api.UseCase.Ports;

namespace BookingSimulator.Api.UseCase.Integration;

/// <summary>
/// Cửa vào của mọi thao tác booking. Standalone chạy nghiệp vụ cục bộ; Integrated gọi HotelOps trước và chỉ
/// lưu booking sau khi HotelOps chấp nhận.
/// </summary>
public sealed class BookingCommandService(
    CreateReservationHandler createReservationHandler,
    CheckInHandler checkInHandler,
    WalkInHandler walkInHandler,
    CheckOutHandler checkOutHandler,
    RoomMoveHandler roomMoveHandler,
    CancelBookingHandler cancelBookingHandler,
    IIntegrationSettingRepository settingRepository,
    IRoomRepository roomRepository,
    IBookingRepository bookingRepository,
    IBookingEventRepository bookingEventRepository,
    IHotelOpsOperationRepository operationRepository,
    IHotelOpsGateway gateway,
    HotelOpsSyncService syncService,
    HotelOpsGate gate,
    IUnitOfWork unitOfWork,
    IClock clock)
{
    public const int MoveReasonMinLength = 10;

    private const string Reserve = "reserve";
    private const string CancelReservation = "cancel-reservation";
    private const string CheckInAction = "check-in";
    private const string CheckOutAction = "check-out";
    private const string Move = "move";

    /// <summary>Các lỗi HotelOps kiểm tra trước khi nhận ra khóa thao tác đã xử lý.</summary>
    private static readonly string[] InconclusiveCodes =
        ["BRANCH_INACTIVE", "STALE_ROW_VERSION", "TRANSACTION_RETRY_REQUIRED", "ROOM_INACTIVE"];

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-189</summary>
    public async Task<ReservationResult> CreateReservationAsync(
        CreateReservationCommand command,
        CancellationToken cancellationToken = default)
    {
        var room = await FindRoomAsync(command.BranchCode, command.RoomCode, cancellationToken);
        var stored = new StoredCommand(HotelOpsOperationKind.RESERVE, Reservation: command);
        var result = await ExecuteAsync(stored, room, null, cancellationToken);

        return result.Reservation!;
    }

    public async Task<BookingActionResult> WalkInAsync(
        WalkInCommand command,
        CancellationToken cancellationToken = default)
    {
        var room = await FindRoomAsync(command.BranchCode, command.RoomCode, cancellationToken);
        var stored = new StoredCommand(HotelOpsOperationKind.WALK_IN, WalkIn: command);

        return (await ExecuteAsync(stored, room, null, cancellationToken)).Action!;
    }

    public Task<BookingActionResult> CheckInAsync(
        string bookingCode,
        CheckInSupplement? supplement,
        CancellationToken cancellationToken = default) =>
        ForBookingAsync(
            new StoredCommand(HotelOpsOperationKind.CHECK_IN, bookingCode, CheckIn: supplement), cancellationToken);

    public Task<BookingActionResult> CheckOutAsync(string bookingCode, CancellationToken cancellationToken = default) =>
        ForBookingAsync(new StoredCommand(HotelOpsOperationKind.CHECK_OUT, bookingCode), cancellationToken);

    public Task<BookingActionResult> CancelAsync(string bookingCode, CancellationToken cancellationToken = default) =>
        ForBookingAsync(new StoredCommand(HotelOpsOperationKind.CANCEL, bookingCode), cancellationToken);

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-192</summary>
    public async Task<BookingActionResult> MoveRoomAsync(
        string bookingCode,
        string targetRoomCode,
        SourceRoomCondition? condition,
        bool unusedConfirmed,
        string? reason,
        CancellationToken cancellationToken = default)
    {
        var (_, source) = await BookingLookup.GetWithRoomAsync(
            bookingRepository, roomRepository, bookingCode, cancellationToken);

        if (!await IsIntegratedAsync(cancellationToken) && !source.IsFromHotelOps)
        {
            return await roomMoveHandler.ExecuteAsync(
                bookingCode, targetRoomCode, condition, unusedConfirmed, reason, cancellationToken);
        }

        if (condition != SourceRoomCondition.USED)
        {
            throw new DomainRuleException(
                ErrorCodes.ValidationError,
                "HotelOps chỉ hỗ trợ chuyển phòng với tình trạng phòng nguồn \"Đã sử dụng\" (chờ dọn).");
        }

        var trimmed = reason?.Trim() ?? string.Empty;
        if (trimmed.Length < MoveReasonMinLength || trimmed.Length > RoomMoveHandler.ReasonMaxLength)
        {
            throw new DomainRuleException(
                ErrorCodes.ValidationError,
                $"Chế độ tích hợp yêu cầu lý do chuyển phòng từ {MoveReasonMinLength} đến {RoomMoveHandler.ReasonMaxLength} ký tự.");
        }

        var target = await roomRepository.GetByCodeAsync(source.BranchCode, targetRoomCode.Trim(), cancellationToken);
        var stored = new StoredCommand(
            HotelOpsOperationKind.MOVE, bookingCode, TargetRoomCode: targetRoomCode, Reason: trimmed);

        return (await ExecuteAsync(stored, source, target, cancellationToken)).Action!;
    }

    /// <summary>
    /// Kiểm tra và hoàn tất một thao tác dở dang: gửi lại đúng khóa thao tác cũ hoặc chỉ lưu phần cục bộ.
    /// </summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-190</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-191</summary>
    public async Task ResumeAsync(Guid operationId, CancellationToken cancellationToken = default)
    {
        using var entered = await gate.EnterAsync(cancellationToken);
        var operation = await GetUnresolvedAsync(operationId, cancellationToken);
        var baseUrl = await RequireBaseUrlAsync(cancellationToken);
        var command = JsonSerializer.Deserialize<StoredCommand>(operation.CommandJson)!;

        if (operation.Status == HotelOpsOperationStatus.PENDING)
        {
            var steps = ReadSteps(operation);
            if (steps.Any(step => step.IsCompensation))
            {
                await CompensateAsync(baseUrl, operation, steps);
                await RefreshAsync(baseUrl);
                return;
            }

            await SendStepsAsync(baseUrl, operation, steps);
        }

        await CompleteAsync(baseUrl, operationId, command);
    }

    /// <summary>Bỏ theo dõi một thao tác dở dang sau khi người dùng đã tự đối chiếu trên HotelOps.</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-190</summary>
    public async Task AbandonAsync(Guid operationId, CancellationToken cancellationToken = default)
    {
        using var entered = await gate.EnterAsync(cancellationToken);
        var operation = await GetUnresolvedAsync(operationId, cancellationToken);
        operation.ChangeStatus(
            HotelOpsOperationStatus.ABANDONED, operation.LastError, clock.UtcNow);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        if (await settingRepository.GetAsync(cancellationToken) is { HotelOpsBaseUrl: { Length: > 0 } baseUrl })
        {
            await syncService.SyncAsync(baseUrl, CancellationToken.None);
        }
    }

    /// <summary>
    /// Đóng booking mà HotelOps đã trả phòng bằng đường khác. Chỉ lưu ở Simulator: không gửi lệnh và không đổi
    /// trạng thái phòng, vì phòng lúc này thuộc quy trình hoặc khách khác trên HotelOps.
    /// </summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-199</summary>
    public async Task<BookingActionResult> CloseDepartedStayAsync(
        string bookingCode,
        CancellationToken cancellationToken = default)
    {
        using var entered = await gate.EnterAsync(cancellationToken);
        var baseUrl = await RequireBaseUrlAsync(cancellationToken);
        var (booking, room) = await BookingLookup.GetWithRoomAsync(
            bookingRepository, roomRepository, bookingCode, cancellationToken);

        if (!room.IsFromHotelOps)
        {
            throw new DomainRuleException(
                ErrorCodes.RoomStateConflict,
                $"Phòng {room.RoomCode} là dữ liệu Standalone; dùng Trả phòng ở chế độ độc lập.");
        }

        if (booking.Status == BookingStatus.CHECKED_OUT)
        {
            return await BookingActionResult.IdempotentAsync(
                bookingEventRepository, booking, room, BookingEventType.CHECK_OUT, cancellationToken);
        }

        if (booking.Status != BookingStatus.IN_HOUSE)
        {
            throw new DomainRuleException(ErrorCodes.BookingStatusInvalid, "Chỉ đóng được booking đang lưu trú.");
        }

        await EnsureNoUnresolvedAsync(booking.BookingCode, room, null, cancellationToken);

        var live = FindLive(await ReadSnapshotAsync(baseUrl, cancellationToken), room);
        await syncService.ApplyAsync([live], cancellationToken);
        if (live.State.Status == RoomStatus.OCCUPIED
            && !await HasStayEndedAsync(booking.BookingCode, live, cancellationToken))
        {
            throw new DomainRuleException(
                ErrorCodes.RoomStateConflict,
                $"HotelOps vẫn ghi nhận khách đang ở phòng {live.State.RoomCode}. Dùng Trả phòng. Booking không thay đổi.");
        }

        var result = await unitOfWork.ExecuteSerializableAsync(
            async token =>
            {
                var (current, currentRoom) = await BookingLookup.GetWithRoomAsync(
                    bookingRepository, roomRepository, bookingCode, token);
                var now = clock.UtcNow;
                current.CheckOut(now);
                if (currentRoom.CurrentBookingId == current.BookingId)
                {
                    currentRoom.DetachBooking();
                }

                var record = HotelOpsOperation.Create(
                    HotelOpsOperationKind.CLOSE_LOCAL, current.BookingCode, currentRoom, null, "{}", "[]", now);
                record.ChangeStatus(HotelOpsOperationStatus.SUCCEEDED, null, now);
                await operationRepository.AddAsync(record, token);

                return new BookingActionResult(
                    current.BookingCode,
                    currentRoom.RoomCode,
                    current.Status,
                    currentRoom.Status,
                    currentRoom.TurnoverNo,
                    now,
                    false,
                    null,
                    null);
            },
            cancellationToken);

        await RefreshAsync(baseUrl);

        return result;
    }

    private sealed record LocalResult(ReservationResult? Reservation, BookingActionResult? Action)
    {
        public string BookingCode => Reservation?.BookingCode ?? Action!.BookingCode;

        public bool Idempotent => Action?.Idempotent ?? false;

        public RoomStatus RoomStatus => Reservation?.RoomStatus ?? Action!.RoomStatus;

        public string? OutboundEventId => Reservation?.OutboundEventId ?? Action!.OutboundEventId;

        public LocalResult Acknowledged() => this with
        {
            Reservation = Reservation is null ? null : Reservation with { OutboundStatus = DeliveryStatus.ACKNOWLEDGED },
            Action = Action is null ? null : Action with { OutboundStatus = DeliveryStatus.ACKNOWLEDGED },
        };
    }

    private async Task<BookingActionResult> ForBookingAsync(StoredCommand command, CancellationToken cancellationToken)
    {
        var (_, room) = await BookingLookup.GetWithRoomAsync(
            bookingRepository, roomRepository, command.BookingCode!, cancellationToken);

        return (await ExecuteAsync(command, room, null, cancellationToken)).Action!;
    }

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-189</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-195</summary>
    private async Task<LocalResult> ExecuteAsync(
        StoredCommand command,
        Room? room,
        Room? target,
        CancellationToken cancellationToken)
    {
        var integrated = await IsIntegratedAsync(cancellationToken);

        // Không tìm thấy phòng: để handler trả đúng lỗi nghiệp vụ.
        if (room is null || (!integrated && !room.IsFromHotelOps))
        {
            return await RunLocalAsync(command, cancellationToken);
        }

        if (integrated != room.IsFromHotelOps || (target is not null && integrated != target.IsFromHotelOps))
        {
            throw new DomainRuleException(
                ErrorCodes.RoomStateConflict,
                integrated
                    ? $"Phòng {room.RoomCode} là dữ liệu Standalone, không thao tác được khi đang tích hợp HotelOps."
                    : $"Phòng {room.RoomCode} thuộc HotelOps; chuyển sang chế độ tích hợp để thao tác.");
        }

        using var entered = await gate.EnterAsync(cancellationToken);
        var baseUrl = await RequireBaseUrlAsync(cancellationToken);
        await EnsureNoUnresolvedAsync(command.BookingCode, room, target, cancellationToken);

        var snapshot = await ReadSnapshotAsync(baseUrl, cancellationToken);
        var live = FindLive(snapshot, room);
        var liveTarget = target is null ? null : FindLive(snapshot, target);
        await syncService.ApplyAsync(liveTarget is null ? [live] : [live, liveTarget], cancellationToken);

        var heldByBooking = command.BookingCode is not null
            && await bookingRepository.GetByCodeAsync(command.BookingCode.Trim(), cancellationToken) is { } booking
            && room.RoomId == booking.RoomId
            && (await roomRepository.GetByIdAsync(room.RoomId, cancellationToken))!.IsHeldBy(booking.BookingId);

        var preview = await unitOfWork.DryRunAsync(token => RunLocalAsync(command, token), cancellationToken);
        if (preview.Idempotent)
        {
            return preview;
        }

        if (command.Kind is HotelOpsOperationKind.CHECK_OUT or HotelOpsOperationKind.MOVE)
        {
            await EnsureSameStayAsync(command.BookingCode!.Trim(), live, cancellationToken);
        }

        var steps = PlanSteps(command, preview, heldByBooking, live, liveTarget);
        if (steps.Count == 0)
        {
            // Không có lệnh nào cho HotelOps (reservation tương lai): sự kiện giữ trạng thái chưa gửi.
            return await RunLocalAsync(command, cancellationToken);
        }

        var operation = HotelOpsOperation.Create(
            command.Kind,
            command.BookingCode?.Trim(),
            room,
            target,
            JsonSerializer.Serialize(command),
            JsonSerializer.Serialize(steps),
            clock.UtcNow);
        await operationRepository.AddAsync(operation, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        // Từ đây không hủy theo request: lệnh đã gửi phải luôn được ghi nhận kết quả.
        await SendStepsAsync(baseUrl, operation, steps);

        return await CompleteAsync(baseUrl, operation.OperationId, command);
    }

    private static List<HotelOpsStep> PlanSteps(
        StoredCommand command,
        LocalResult preview,
        bool heldByBooking,
        HotelOpsRoom live,
        HotelOpsRoom? liveTarget)
    {
        HotelOpsStep Step(string action) => new()
        {
            Action = action,
            RoomId = live.State.HotelOpsRoomId,
            OperationKey = Guid.NewGuid(),
        };

        return command.Kind switch
        {
            HotelOpsOperationKind.RESERVE => preview.RoomStatus == RoomStatus.RESERVED ? [Step(Reserve)] : [],
            HotelOpsOperationKind.CANCEL => heldByBooking ? [Step(CancelReservation)] : [],
            HotelOpsOperationKind.CHECK_IN => heldByBooking
                ? [Step(CheckInAction)]
                : [Step(Reserve), Step(CheckInAction)],
            HotelOpsOperationKind.WALK_IN => [Step(Reserve), Step(CheckInAction)],
            HotelOpsOperationKind.CHECK_OUT => [Step(CheckOutAction)],
            HotelOpsOperationKind.MOVE =>
            [
                Step(Move) with { TargetRoomId = liveTarget!.State.HotelOpsRoomId, Reason = command.Reason },
            ],
            _ => throw new InvalidOperationException($"Chưa hỗ trợ {command.Kind}."),
        };
    }

    /// <summary>
    /// Gửi lần lượt các bước chưa được chấp nhận. Bước bị từ chối thì hoàn lại phần đã giữ; bước không rõ
    /// kết quả thì dừng và chờ người dùng kiểm tra, không tự gửi lại.
    /// </summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-189</summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-190</summary>
    private async Task SendStepsAsync(string baseUrl, HotelOpsOperation operation, List<HotelOpsStep> steps)
    {
        foreach (var step in steps.Where(step => !step.Accepted()).ToList())
        {
            var maybeApplied = step.MaybeApplied();
            var result = await SendAsync(baseUrl, operation, steps, step);
            if (result.Accepted)
            {
                continue;
            }

            if (result.Outcome == HotelOpsOutcome.UNKNOWN
                || (maybeApplied && (result.Outcome == HotelOpsOutcome.NOT_SENT
                    || InconclusiveCodes.Contains(result.ErrorCode))))
            {
                step.Outcome = HotelOpsOutcome.UNKNOWN;
                await SaveAsync(operation, steps, HotelOpsOperationStatus.PENDING, Describe(result));
                throw new DomainRuleException(
                    ErrorCodes.HotelOpsOperationUnresolved,
                    "Chưa rõ HotelOps đã xử lý hay chưa. Booking chưa ghi nhận; bấm trạng thái kết nối HotelOps để kiểm tra và hoàn tất.");
            }

            var message = Describe(result);
            if (steps.Any(done => done.Accepted()))
            {
                steps.Add(new HotelOpsStep
                {
                    Action = CancelReservation,
                    RoomId = step.RoomId,
                    OperationKey = Guid.NewGuid(),
                    IsCompensation = true,
                });
                await SaveAsync(operation, steps, HotelOpsOperationStatus.PENDING, message);
                await CompensateAsync(baseUrl, operation, steps);
            }
            else
            {
                await SaveAsync(operation, steps, HotelOpsOperationStatus.FAILED, message);
            }

            await RefreshAsync(baseUrl);
            throw new DomainRuleException(
                result.Outcome == HotelOpsOutcome.NOT_SENT
                    ? ErrorCodes.HotelOpsUnreachable
                    : ErrorCodes.HotelOpsRejected,
                $"{message} Booking không thay đổi.");
        }
    }

    private async Task CompensateAsync(string baseUrl, HotelOpsOperation operation, List<HotelOpsStep> steps)
    {
        var compensation = steps.Last(step => step.IsCompensation);
        var result = await SendAsync(baseUrl, operation, steps, compensation);

        await SaveAsync(
            operation,
            steps,
            result.Accepted ? HotelOpsOperationStatus.FAILED : HotelOpsOperationStatus.PENDING,
            result.Accepted
                ? operation.LastError
                : $"{operation.LastError} Chưa hủy giữ được phòng trên HotelOps: {Describe(result)}");
    }

    private async Task<HotelOpsCommandResult> SendAsync(
        string baseUrl,
        HotelOpsOperation operation,
        List<HotelOpsStep> steps,
        HotelOpsStep step)
    {
        HotelOpsCommandResult result;
        try
        {
            var snapshot = await gateway.ReadSnapshotAsync(baseUrl, CancellationToken.None);
            var live = snapshot.Rooms.First(room => room.State.HotelOpsRoomId == step.RoomId);
            var liveTarget = step.TargetRoomId is { } targetId
                ? snapshot.Rooms.First(room => room.State.HotelOpsRoomId == targetId)
                : null;

            step.RowVersion = live.RowVersion;
            step.TargetRowVersion = liveTarget?.RowVersion;
            step.StayTurnoverNo ??= step.Action switch
            {
                CheckInAction => live.State.TurnoverNo,
                Move => liveTarget!.State.TurnoverNo,
                _ => null,
            };
            step.SentAt = clock.UtcNow;
            step.Outcome = null;
            await SaveAsync(operation, steps, HotelOpsOperationStatus.PENDING, operation.LastError);

            result = await gateway.SendAsync(
                baseUrl,
                new HotelOpsCommand(
                    step.Action,
                    step.RoomId,
                    step.OperationKey,
                    live.RowVersion,
                    step.Reason,
                    step.TargetRoomId,
                    liveTarget?.RowVersion),
                CancellationToken.None);
        }
        catch (Exception exception) when (exception is HotelOpsUnavailableException or InvalidOperationException)
        {
            result = new HotelOpsCommandResult(HotelOpsOutcome.NOT_SENT, "ROOM_READ_FAILED", null);
        }

        step.Outcome = result.Outcome;
        step.ErrorCode = result.ErrorCode;
        step.Response = result.ResponseBody;
        await SaveAsync(operation, steps, HotelOpsOperationStatus.PENDING, operation.LastError);

        return result;
    }

    private async Task SaveAsync(
        HotelOpsOperation operation,
        List<HotelOpsStep> steps,
        HotelOpsOperationStatus status,
        string? error)
    {
        operation.RecordSteps(JsonSerializer.Serialize(steps), clock.UtcNow);
        operation.ChangeStatus(status, error, clock.UtcNow);
        await unitOfWork.SaveChangesAsync(CancellationToken.None);
    }

    /// <summary>
    /// HotelOps đã chấp nhận: lưu booking, đánh dấu sự kiện đã xác nhận và đóng thao tác trong một giao dịch.
    /// </summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-191</summary>
    private async Task<LocalResult> CompleteAsync(string baseUrl, Guid operationId, StoredCommand command)
    {
        var operation = await GetUnresolvedAsync(operationId, CancellationToken.None);
        operation.ChangeStatus(HotelOpsOperationStatus.LOCAL_PENDING, null, clock.UtcNow);
        await unitOfWork.SaveChangesAsync(CancellationToken.None);

        LocalResult result;
        try
        {
            result = await unitOfWork.ExecuteSerializableAsync(
                async token =>
                {
                    var local = await RunLocalAsync(command, token);
                    var current = (await operationRepository.GetAsync(operationId, token))!;
                    current.LinkBooking(local.BookingCode);
                    current.ChangeStatus(HotelOpsOperationStatus.SUCCEEDED, null, clock.UtcNow);

                    if (!local.Idempotent && local.OutboundEventId is { } eventId
                        && await bookingEventRepository.GetByEventIdAsync(eventId, EventDirection.OUTBOUND, token)
                            is { } outbound)
                    {
                        outbound.RecordAttempt(true, null, clock.UtcNow);
                    }

                    return local;
                },
                CancellationToken.None);
        }
        catch (Exception exception)
        {
            unitOfWork.DiscardChanges();
            var pending = await GetUnresolvedAsync(operationId, CancellationToken.None);
            var reason = exception is DomainRuleException rule ? rule.Message : "Lỗi lưu dữ liệu Booking.";
            pending.ChangeStatus(HotelOpsOperationStatus.LOCAL_PENDING, reason, clock.UtcNow);
            await unitOfWork.SaveChangesAsync(CancellationToken.None);

            throw new DomainRuleException(
                ErrorCodes.HotelOpsOperationUnresolved,
                $"HotelOps đã thực hiện nhưng Booking chưa lưu được ({reason}). Bấm trạng thái kết nối HotelOps để hoàn tất.");
        }

        await RefreshAsync(baseUrl);

        return result.Acknowledged();
    }

    private async Task<LocalResult> RunLocalAsync(StoredCommand command, CancellationToken token) => command.Kind switch
    {
        HotelOpsOperationKind.RESERVE => new(
            await createReservationHandler.ExecuteAsync(command.Reservation!, token), null),
        HotelOpsOperationKind.WALK_IN => new(null, await walkInHandler.ExecuteAsync(command.WalkIn!, token)),
        HotelOpsOperationKind.CHECK_IN => new(
            null, await checkInHandler.ExecuteAsync(command.BookingCode!, command.CheckIn, token)),
        HotelOpsOperationKind.CHECK_OUT => new(
            null, await checkOutHandler.ExecuteAsync(command.BookingCode!, token)),
        HotelOpsOperationKind.CANCEL => new(
            null, await cancelBookingHandler.ExecuteAsync(command.BookingCode!, token)),
        HotelOpsOperationKind.MOVE => new(
            null,
            await roomMoveHandler.ExecuteAsync(
                command.BookingCode!, command.TargetRoomCode!, SourceRoomCondition.USED, false, command.Reason, token)),
        _ => throw new InvalidOperationException($"Chưa hỗ trợ {command.Kind}."),
    };

    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-187</summary>
    private async Task RefreshAsync(string baseUrl)
    {
        unitOfWork.DiscardChanges();
        await syncService.SyncAsync(baseUrl, CancellationToken.None);
    }

    private async Task<Room?> FindRoomAsync(string? branchCode, string roomCode, CancellationToken cancellationToken) =>
        await roomRepository.GetByCodeAsync(
            string.IsNullOrWhiteSpace(branchCode) ? HotelDefaults.BranchCode : branchCode.Trim(),
            roomCode.Trim(),
            cancellationToken);

    private async Task<bool> IsIntegratedAsync(CancellationToken cancellationToken) =>
        (await settingRepository.GetAsync(cancellationToken))?.Mode == IntegrationMode.INTEGRATED;

    private async Task<string> RequireBaseUrlAsync(CancellationToken cancellationToken)
    {
        var setting = await settingRepository.GetAsync(cancellationToken);
        if (setting is not { Mode: IntegrationMode.INTEGRATED })
        {
            throw new DomainRuleException(
                ErrorCodes.RoomStateConflict, "Chế độ tích hợp HotelOps đang tắt.");
        }

        return setting.HotelOpsBaseUrl is { Length: > 0 } url
            ? url
            : throw new DomainRuleException(ErrorCodes.HotelOpsUnreachable, "Chưa cấu hình địa chỉ HotelOps.");
    }

    private async Task<HotelOpsSnapshot> ReadSnapshotAsync(string baseUrl, CancellationToken cancellationToken)
    {
        try
        {
            return await gateway.ReadSnapshotAsync(baseUrl, cancellationToken);
        }
        catch (HotelOpsUnavailableException exception)
        {
            throw new DomainRuleException(
                ErrorCodes.HotelOpsUnreachable, $"{exception.Message} Booking không thay đổi.");
        }
    }

    private static HotelOpsRoom FindLive(HotelOpsSnapshot snapshot, Room room) =>
        snapshot.Rooms.FirstOrDefault(remote => remote.State.HotelOpsRoomId == room.HotelOpsRoomId)
        ?? throw new DomainRuleException(
            ErrorCodes.RoomStateConflict,
            $"HotelOps không còn trả về phòng {room.RoomCode}.");

    private async Task EnsureNoUnresolvedAsync(
        string? bookingCode,
        Room room,
        Room? target,
        CancellationToken cancellationToken)
    {
        var unresolved = await operationRepository.ListUnresolvedAsync(cancellationToken);
        var blocked = unresolved.Any(operation =>
            operation.Involves(room.RoomId)
            || (target is not null && operation.Involves(target.RoomId))
            || (bookingCode is not null
                && string.Equals(operation.BookingCode, bookingCode.Trim(), StringComparison.OrdinalIgnoreCase)));

        if (blocked)
        {
            throw new DomainRuleException(
                ErrorCodes.HotelOpsOperationUnresolved,
                "Phòng hoặc booking đang có thao tác chưa rõ kết quả. Bấm trạng thái kết nối HotelOps để xử lý trước.");
        }
    }

    /// <summary>
    /// Lệnh của HotelOps tác động theo phòng, không theo khách: nếu phòng đã được trả sau khi booking này vào
    /// ở, trả hoặc chuyển phòng tiếp có thể tác động lên khách khác.
    /// </summary>
    /// <summary>@ears .sdd/features/booking-simulator/SPEC.md#REQ-189</summary>
    private async Task EnsureSameStayAsync(string bookingCode, HotelOpsRoom live, CancellationToken cancellationToken)
    {
        if (await HasStayEndedAsync(bookingCode, live, cancellationToken))
        {
            throw new DomainRuleException(
                ErrorCodes.RoomStateConflict,
                $"HotelOps đã trả phòng {live.State.RoomCode} sau khi booking này nhận phòng. "
                + "Không gửi lệnh để tránh tác động khách khác; hãy đối chiếu trên HotelOps. Booking không thay đổi.");
        }
    }

    /// <summary>HotelOps đã trả phòng này sau lần booking vào ở (lượt khách của phòng đã tăng).</summary>
    private async Task<bool> HasStayEndedAsync(
        string bookingCode,
        HotelOpsRoom live,
        CancellationToken cancellationToken)
    {
        var operations = await operationRepository.ListSucceededAsync(bookingCode, cancellationToken);
        var arrival = operations
            .Select(operation => ReadSteps(operation)
                .LastOrDefault(step => step.Accepted() && step.StayTurnoverNo is not null))
            .FirstOrDefault(step => step is not null);

        return arrival is not null
            && (arrival.TargetRoomId ?? arrival.RoomId) == live.State.HotelOpsRoomId
            && arrival.StayTurnoverNo != live.State.TurnoverNo;
    }

    private async Task<HotelOpsOperation> GetUnresolvedAsync(Guid operationId, CancellationToken cancellationToken)
    {
        var operation = await operationRepository.GetAsync(operationId, cancellationToken);

        return operation is { IsUnresolved: true }
            ? operation
            : throw new DomainRuleException(
                ErrorCodes.DeliveryStateInvalid, "Thao tác không tồn tại hoặc đã kết thúc.");
    }

    private static List<HotelOpsStep> ReadSteps(HotelOpsOperation operation) =>
        JsonSerializer.Deserialize<List<HotelOpsStep>>(operation.StepsJson) ?? [];

    private static string Describe(HotelOpsCommandResult result) => result.ErrorCode switch
    {
        "STALE_ROW_VERSION" or "TRANSACTION_RETRY_REQUIRED" => "Phòng vừa thay đổi trên HotelOps, hãy thử lại.",
        "ROOM_NOT_READY" => "HotelOps báo phòng chưa sẵn sàng.",
        "ROOM_NOT_RESERVED" => "HotelOps báo phòng chưa được giữ.",
        "ROOM_NOT_OCCUPIED" => "HotelOps báo phòng không có khách.",
        "ACTIVE_ROOM_WORK_BLOCKS_DEPARTURE" => "HotelOps còn công việc buồng phòng đang mở, chưa trả phòng được.",
        "BRANCH_INACTIVE" => "Chi nhánh đã ngừng hoạt động trên HotelOps.",
        "ROOM_INACTIVE" => "Phòng đã ngừng hoạt động trên HotelOps.",
        "TARGET_ROOM_NOT_FOUND" => "HotelOps không tìm thấy phòng đích.",
        "PMS_KEY_MISSING" => "Chưa cấu hình API Key tích hợp.",
        "PMS_KEY_REJECTED" => "HotelOps từ chối API Key tích hợp.",
        _ => result.Outcome switch
        {
            HotelOpsOutcome.NOT_SENT => "Không kết nối được HotelOps.",
            HotelOpsOutcome.UNKNOWN => "HotelOps không phản hồi rõ kết quả.",
            _ => $"HotelOps từ chối ({result.ErrorCode}).",
        },
    };
}

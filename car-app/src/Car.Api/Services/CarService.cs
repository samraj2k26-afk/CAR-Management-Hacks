using System.Data;
using System.Globalization;
using System.Security.Cryptography;
using Car.Api.Data;
using Car.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Car.Api.Services;

public sealed class CarService(CarDb db, PlantClock clock, OutboxWriter outbox, IAttachmentStore store, ILogger<CarService> log)
{
    // ---------- helpers ----------
    CarHistory Hist(Guid carId, string kind, Caller who, string? field = null, string? old = null, string? @new = null,
        string? from = null, string? to = null, string? comment = null) => new()
    {
        Id = Guid.CreateVersion7(), CarId = carId, Kind = kind, Field = field, OldValue = Trunc(old), NewValue = Trunc(@new),
        FromStatus = from, ToStatus = to, Comment = comment, UserId = who.Id, UserName = who.Name, At = clock.UtcNow
    };

    static string? Trunc(string? s) => s is { Length: > 4000 } ? s[..4000] : s;

    async Task<CarRecord> Load(Guid id, CancellationToken ct) =>
        await db.Cars.FirstOrDefaultAsync(c => c.Id == id, ct) ?? throw CarException.NotFound();

    static byte[] ParseVersion(string? v)
    {
        try { return Convert.FromBase64String(v ?? ""); }
        catch (FormatException) { throw CarException.Invalid("rowVersion", "A valid version token is required."); }
    }

    /// <summary>FR-05: reject early when the client's copy is stale, and again at save time via the rowversion token.</summary>
    void ApplyVersion(CarRecord car, string? token)
    {
        var v = ParseVersion(token);
        if (!car.RowVersion.AsSpan().SequenceEqual(v)) throw CarException.Reload();
        db.Entry(car).Property(c => c.RowVersion).OriginalValue = v;
    }

    async Task SaveAsync(CancellationToken ct)
    {
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { throw CarException.Reload(); }
    }

    async Task<long> NextNumberAsync(CancellationToken ct)
    {
        for (var i = 0; i < 1000; i++)
        {
            var connection = db.Database.GetDbConnection();
            var closeConnection = connection.State != ConnectionState.Open;
            if (closeConnection) await db.Database.OpenConnectionAsync(ct);
            long n;
            try
            {
                await using var command = connection.CreateCommand();
                command.CommandText = "SELECT NEXT VALUE FOR dbo.CarNumbers";
                command.Transaction = db.Database.CurrentTransaction?.GetDbTransaction();
                var result = await command.ExecuteScalarAsync(ct);
                if (result is null or DBNull) throw new InvalidOperationException("The CAR number sequence returned no value.");
                n = Convert.ToInt64(result, CultureInfo.InvariantCulture);
            }
            finally
            {
                if (closeConnection) await db.Database.CloseConnectionAsync();
            }
            var number = $"CAR-{clock.UtcNow.Year}-{n:D4}";
            if (!await db.Cars.AnyAsync(c => c.Number == number, ct)) return n; // skips numbers already used by imported seed data
        }
        throw new InvalidOperationException("Could not allocate a CAR number.");
    }

    async Task<AppUser> RequirePerson(Guid id, CarRole minimum, string field)
    {
        var u = await db.Users.AsNoTracking().Include(x => x.RoleAssignments)
            .FirstOrDefaultAsync(x => x.Id == id && x.IsActive);
        if (u is null) throw CarException.Invalid(field, "User not found.");
        if (Roles.Effective(u.RoleList) < minimum)
            throw CarException.Invalid(field, minimum == CarRole.Approver ? "The approver must hold the Car.Approver role." : "The owner must hold the Car.Owner role or higher.");
        return u;
    }

    async Task<string?> NameOf(Guid? id) =>
        id is null ? null : await db.Users.AsNoTracking().Where(u => u.Id == id).Select(u => u.DisplayName).FirstOrDefaultAsync();

    // ---------- create ----------
    public async Task<CarDetailDto> CreateAsync(Caller who, CreateCarRequest r, CancellationToken ct)
    {
        if (who.Role < CarRole.Initiator) throw CarException.Forbidden();
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(r.Title)) errors["title"] = ["Title is required."];
        else if (r.Title.Length > 200) errors["title"] = ["Title must be 200 characters or fewer."];
        if (string.IsNullOrWhiteSpace(r.Description)) errors["description"] = ["Description is required."];
        else if (r.Description.Length > 4000) errors["description"] = ["Description must be 4,000 characters or fewer."];
        if (r.Source is null) errors["source"] = ["Source is required."];
        if (r.Severity is null) errors["severity"] = ["Severity is required."];
        if (string.IsNullOrWhiteSpace(r.Plant)) errors["plant"] = ["Plant is required."];
        if (errors.Count > 0) throw new CarException(400, "Some required fields are missing or invalid.", errors);

        if (r.OwnerId is { } o) await RequirePerson(o, CarRole.Owner, "ownerId");
        if (r.ApproverId is { } a) await RequirePerson(a, CarRole.Approver, "approverId");

        var n = await NextNumberAsync(ct);
        var car = new CarRecord
        {
            Id = Guid.CreateVersion7(), Number = $"CAR-{clock.UtcNow.Year}-{n:D4}", Title = r.Title!.Trim(), Description = r.Description!.Trim(),
            Source = r.Source!.Value, Severity = r.Severity!.Value, Plant = r.Plant!.Trim(), Line = Blank(r.Line), PartNumber = Blank(r.PartNumber),
            InitiatorId = who.Id, OwnerId = r.OwnerId, ApproverId = r.ApproverId, DueDate = r.DueDate,
            Status = CarStatus.Draft, CreatedAt = clock.UtcNow
        };
        db.Cars.Add(car);
        db.History.Add(Hist(car.Id, "Created", who, to: nameof(CarStatus.Draft)));
        await db.SaveChangesAsync(ct);
        return await GetAsync(who, car.Id, ct);
    }

    static string? Blank(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    // ---------- update fields ----------
    public async Task<CarDetailDto> UpdateAsync(Caller who, Guid id, UpdateCarRequest r, CancellationToken ct)
    {
        var car = await Load(id, ct);
        ApplyVersion(car, r.RowVersion);
        var editable = Workflow.EditableFields(car, who.Actor);
        var changes = new List<CarHistory>();
        var errors = new Dictionary<string, string[]>();

        void Change(string field, string? oldV, string? newV, Action apply)
        {
            if (oldV == newV) return;
            if (!editable.Contains(field))
                throw CarException.Forbidden($"'{field}' cannot be edited by you while the CAR is {car.Status}.");
            apply();
            changes.Add(Hist(car.Id, "FieldChanged", who, field, oldV, newV));
        }
        void Text(string field, string? supplied, string? current, int max, bool required, Action<string?> set)
        {
            if (supplied is null) return;
            var v = supplied.Trim();
            if (required && v.Length == 0) { errors[Camel(field)] = [$"{field} is required."]; return; }
            if (v.Length > max) { errors[Camel(field)] = [$"{field} must be {max:N0} characters or fewer."]; return; }
            Change(field, current, v.Length == 0 ? null : v, () => set(v.Length == 0 ? null : v));
        }

        Text(Fields.Title, r.Title, car.Title, 200, true, v => car.Title = v!);
        Text(Fields.Description, r.Description, car.Description, 4000, true, v => car.Description = v!);
        Text(Fields.Plant, r.Plant, car.Plant, 200, true, v => car.Plant = v!);
        Text(Fields.Line, r.Line, car.Line, 100, false, v => car.Line = v);
        Text(Fields.PartNumber, r.PartNumber, car.PartNumber, 100, false, v => car.PartNumber = v);
        Text(Fields.Containment, r.ContainmentAction, car.ContainmentAction, 4000, false, v => car.ContainmentAction = v);
        Text(Fields.RootCause, r.RootCause, car.RootCause, 4000, false, v => car.RootCause = v);
        Text(Fields.CorrectiveAction, r.CorrectiveActionPlan, car.CorrectiveActionPlan, 4000, false, v => car.CorrectiveActionPlan = v);
        Text(Fields.VerificationNotes, r.VerificationNotes, car.VerificationNotes, 4000, false, v => car.VerificationNotes = v);
        if (r.Source is { } s) Change(Fields.Source, car.Source.ToString(), s.ToString(), () => car.Source = s);
        if (r.Severity is { } sv) Change(Fields.Severity, car.Severity.ToString(), sv.ToString(), () => car.Severity = sv);
        if (r.DueDate is { } d) Change(Fields.DueDate, car.DueDate?.ToString("yyyy-MM-dd"), d.ToString("yyyy-MM-dd"), () => car.DueDate = d);
        if (r.OwnerId is { } o && o != car.OwnerId)
        {
            var ou = await RequirePerson(o, CarRole.Owner, "ownerId");
            Change(Fields.Owner, await NameOf(car.OwnerId), ou.DisplayName, () => car.OwnerId = o);
        }
        if (r.ApproverId is { } a && a != car.ApproverId)
        {
            var au = await RequirePerson(a, CarRole.Approver, "approverId");
            Change(Fields.Approver, await NameOf(car.ApproverId), au.DisplayName, () => car.ApproverId = a);
        }
        if (errors.Count > 0) throw new CarException(400, "Some fields are invalid.", errors);

        if (changes.Count > 0)
        {
            db.History.AddRange(changes);
            await SaveAsync(ct);
        }
        return await GetAsync(who, id, ct);
    }

    static string Camel(string s) => char.ToLowerInvariant(s[0]) + s[1..];

    // ---------- reassign (FR-03) ----------
    public async Task<CarDetailDto> ReassignAsync(Caller who, Guid id, ReassignRequest r, CancellationToken ct)
    {
        var car = await Load(id, ct);
        if (!AccessRules.CanReassign(car, who.Actor)) throw CarException.Forbidden("Only an approver can reassign the owner of a CAR that is not Closed or Cancelled.");
        ApplyVersion(car, r.RowVersion);
        var user = await RequirePerson(r.OwnerId, CarRole.Owner, "ownerId");
        if (car.OwnerId == r.OwnerId) return await GetAsync(who, id, ct);
        var oldName = await NameOf(car.OwnerId);
        car.OwnerId = r.OwnerId;
        var h = Hist(car.Id, "OwnerReassigned", who, Fields.Owner, oldName, user.DisplayName);
        db.History.Add(h);
        if (car.Status != CarStatus.Draft) outbox.Enqueue(car, NotificationEvent.Reassigned, $"Owner changed to {user.DisplayName}", h.Id.ToString());
        await SaveAsync(ct);
        return await GetAsync(who, id, ct);
    }

    // ---------- transitions ----------
    public async Task<CarDetailDto> TransitionAsync(Caller who, Guid id, TransitionRequest r, CancellationToken ct)
    {
        var car = await Load(id, ct);
        ApplyVersion(car, r.RowVersion);
        var res = Workflow.Evaluate(car, who.Actor, r.Action, r.Comment, clock.Today);
        if (!res.Allowed)
        {
            throw res.Failure switch
            {
                FailureKind.Forbidden => CarException.Forbidden(res.Message!),
                FailureKind.Validation => new CarException(400, res.Message!, new Dictionary<string, string[]> { ["fields"] = res.Missing.ToArray() }),
                _ => CarException.Conflict(res.Message!)
            };
        }

        var from = car.Status;
        car.Status = res.To;
        if (res.To == CarStatus.Closed) car.ClosedAt = clock.UtcNow;
        var h = Hist(car.Id, "Transition", who, from: from.ToString(), to: res.To.ToString(), comment: Blank(r.Comment));
        db.History.Add(h);

        var evt = r.Action switch
        {
            CarAction.Open => NotificationEvent.Opened,
            CarAction.ToVerification => NotificationEvent.SentToVerification,
            CarAction.Reject => NotificationEvent.Rejected,
            CarAction.Close => NotificationEvent.Closed,
            CarAction.Cancel => NotificationEvent.Cancelled,
            _ => (NotificationEvent?)null
        };
        if (evt is { } e) outbox.Enqueue(car, e, $"Status changed from {from} to {res.To}", h.Id.ToString());

        await SaveAsync(ct);   // CAR, history and outbox rows commit together
        return await GetAsync(who, id, ct);
    }

    // ---------- comments (FR-06) ----------
    public async Task<CarDetailDto> CommentAsync(Caller who, Guid id, string? text, CancellationToken ct)
    {
        var car = await Load(id, ct);
        if (!AccessRules.CanComment(car, who.Actor)) throw CarException.Forbidden("Comments are closed on this CAR.");
        if (string.IsNullOrWhiteSpace(text)) throw CarException.Invalid("comment", "Comment is required.");
        if (text.Length > 2000) throw CarException.Invalid("comment", "Comment must be 2,000 characters or fewer.");
        db.History.Add(Hist(id, "Comment", who, comment: text.Trim()));
        await db.SaveChangesAsync(ct);
        return await GetAsync(who, id, ct);
    }

    // ---------- attachments ----------
    public async Task<CarDetailDto> AddAttachmentAsync(Caller who, Guid carId, string fileName, long size, Stream content, CancellationToken ct)
    {
        var car = await Load(carId, ct);
        if (!AccessRules.CanAddAttachment(car, who.Actor))
            throw CarException.Forbidden(car.IsFinal ? "Attachments are read-only on a Closed or Cancelled CAR." : "Only the initiator, the assigned owner or an approver can add attachments.");
        var count = await db.Attachments.CountAsync(a => a.CarId == carId && a.RemovedAt == null, ct);
        if (count >= FileRules.MaxFilesPerCar) throw CarException.Invalid("file", $"A CAR can have at most {FileRules.MaxFilesPerCar} files.");

        var check = FileRules.Validate(fileName, size, content);
        if (!check.Ok) throw CarException.Invalid("file", check.Error!);

        var hash = Convert.ToHexString(await SHA256.HashDataAsync(content, ct));
        content.Position = 0;

        var id = Guid.CreateVersion7();
        var key = $"{carId:N}/{id:N}";             // GUID name only; the user's file name is metadata
        await store.SaveAsync(key, content, ct);
        var display = FileRules.CleanDisplayName(fileName);
        try
        {
            db.Attachments.Add(new Attachment
            {
                Id = id, CarId = carId, FileName = display, SizeBytes = size, ContentType = check.ContentType!, Sha256 = hash, StorageKey = key,
                UploadedById = who.Id, UploadedByName = who.Name, UploadedAt = clock.UtcNow
            });
            db.History.Add(Hist(carId, "AttachmentAdded", who, "Attachment", null, display));
            await db.SaveChangesAsync(ct);
        }
        catch
        {
            await store.DeleteAsync(key, ct);
            throw;
        }
        return await GetAsync(who, carId, ct);
    }

    public async Task<(Stream Stream, string FileName, string ContentType)> OpenAttachmentAsync(Caller who, Guid carId, Guid attId, CancellationToken ct)
    {
        if (who.Role < CarRole.Initiator) throw CarException.Forbidden();
        var a = await db.Attachments.AsNoTracking().FirstOrDefaultAsync(x => x.Id == attId && x.CarId == carId && x.RemovedAt == null, ct)
                ?? throw CarException.NotFound("Attachment");
        return (await store.OpenAsync(a.StorageKey, ct), a.FileName, a.ContentType);
    }

    public async Task<CarDetailDto> RemoveAttachmentAsync(Caller who, Guid carId, Guid attId, CancellationToken ct)
    {
        var car = await Load(carId, ct);
        var a = await db.Attachments.FirstOrDefaultAsync(x => x.Id == attId && x.CarId == carId && x.RemovedAt == null, ct)
                ?? throw CarException.NotFound("Attachment");
        if (!AccessRules.CanRemoveAttachment(car, who.Actor, a.UploadedById))
            throw CarException.Forbidden(car.IsFinal ? "Attachments are read-only on a Closed or Cancelled CAR." : "Only the uploader or an approver can remove this attachment.");
        a.RemovedAt = clock.UtcNow;   // soft delete: the stored file is kept for audit
        a.RemovedById = who.Id;
        db.History.Add(Hist(carId, "AttachmentRemoved", who, "Attachment", a.FileName, null));
        await db.SaveChangesAsync(ct);
        return await GetAsync(who, carId, ct);
    }

    // ---------- queries ----------
    public async Task<CarDetailDto> GetAsync(Caller who, Guid id, CancellationToken ct)
    {
        var car = await db.Cars.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id, ct) ?? throw CarException.NotFound();
        var ids = new[] { car.InitiatorId, car.OwnerId ?? Guid.Empty, car.ApproverId ?? Guid.Empty };
        var names = await db.Users.AsNoTracking().Where(u => ids.Contains(u.Id)).ToDictionaryAsync(u => u.Id, u => u.DisplayName, ct);
        string? N(Guid? g) => g is { } x && names.TryGetValue(x, out var n) ? n : null;

        var rules = Workflow.AllowedFor(car, who.Actor);
        var actions = rules.Select(r => new ActionInfo(r.Action, r.RequiresComment, Workflow.Missing(r, car).ToArray())).ToArray();

        var history = await db.History.AsNoTracking().Where(h => h.CarId == id).OrderByDescending(h => h.At).ThenByDescending(h => h.Id)
            .Select(h => new HistoryDto(h.Id, h.At, h.UserName, h.Kind, h.Field, h.OldValue, h.NewValue, h.FromStatus, h.ToStatus, h.Comment)).ToListAsync(ct);
        var atts = await db.Attachments.AsNoTracking().Where(a => a.CarId == id && a.RemovedAt == null).OrderBy(a => a.UploadedAt).ToListAsync(ct);

        return new CarDetailDto(car.Id, car.Number, car.Title, car.Description, car.Source, car.Severity, car.Plant, car.Line, car.PartNumber,
            car.Status, N(car.InitiatorId) ?? "unknown", car.OwnerId, N(car.OwnerId), car.ApproverId, N(car.ApproverId), car.DueDate,
            car.ContainmentAction, car.RootCause, car.CorrectiveActionPlan, car.VerificationNotes, car.CreatedAt, car.ClosedAt,
            car.IsOverdue(clock.Today), Convert.ToBase64String(car.RowVersion), actions, Workflow.EditableFields(car, who.Actor).ToArray(),
            AccessRules.CanAddAttachment(car, who.Actor), AccessRules.CanComment(car, who.Actor), AccessRules.CanReassign(car, who.Actor), history,
            atts.Select(a => new AttachmentDto(a.Id, a.FileName, a.SizeBytes, a.ContentType, a.UploadedByName, a.UploadedAt,
                AccessRules.CanRemoveAttachment(car, who.Actor, a.UploadedById))).ToList());
    }

    public async Task<PagedResult<CarListItem>> ListAsync(CarStatus? status, Severity? severity, string? plant, Guid? ownerId, bool? overdue,
        string? q, string? sort, int page, int pageSize, CancellationToken ct)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var today = clock.Today;
        IQueryable<CarRecord> query = db.Cars.AsNoTracking();
        if (status is { } s) query = query.Where(c => c.Status == s);
        if (severity is { } sv) query = query.Where(c => c.Severity == sv);
        if (!string.IsNullOrWhiteSpace(plant)) query = query.Where(c => c.Plant == plant);
        if (ownerId is { } o) query = query.Where(c => c.OwnerId == o);
        if (overdue == true) query = query.Where(c => c.DueDate != null && c.DueDate < today && c.Status != CarStatus.Closed && c.Status != CarStatus.Cancelled);
        if (!string.IsNullOrWhiteSpace(q))
        {
            var t = q.Trim();
            query = query.Where(c => c.Number.Contains(t) || c.Title.Contains(t) || (c.PartNumber != null && c.PartNumber.Contains(t)));
        }
        query = sort switch
        {
            "dueDate" => query.OrderBy(c => c.DueDate == null).ThenBy(c => c.DueDate),
            "-dueDate" => query.OrderBy(c => c.DueDate == null).ThenByDescending(c => c.DueDate),
            "created" => query.OrderBy(c => c.CreatedAt),
            _ => query.OrderByDescending(c => c.CreatedAt)
        };
        var total = await query.CountAsync(ct);
        var rows = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        var ownerIds = rows.Where(r => r.OwnerId != null).Select(r => r.OwnerId!.Value).Distinct().ToList();
        var names = await db.Users.AsNoTracking().Where(u => ownerIds.Contains(u.Id)).ToDictionaryAsync(u => u.Id, u => u.DisplayName, ct);
        var items = rows.Select(c => new CarListItem(c.Id, c.Number, c.Title, c.Status, c.Severity, c.Plant,
            c.OwnerId is { } oid && names.TryGetValue(oid, out var n) ? n : null, c.DueDate, c.CreatedAt, c.IsOverdue(today))).ToList();
        return new PagedResult<CarListItem>(items, total, page, pageSize);
    }

    public async Task<DashboardDto> DashboardAsync(CancellationToken ct)
    {
        var today = clock.Today;
        var byStatus = await db.Cars.AsNoTracking().GroupBy(c => c.Status).Select(g => new { g.Key, N = g.Count() }).ToListAsync(ct);
        var bySev = await db.Cars.AsNoTracking().GroupBy(c => c.Severity).Select(g => new { g.Key, N = g.Count() }).ToListAsync(ct);
        var overdue = await db.Cars.AsNoTracking().CountAsync(c => c.DueDate != null && c.DueDate < today && c.Status != CarStatus.Closed && c.Status != CarStatus.Cancelled, ct);
        var status = Enum.GetValues<CarStatus>().ToDictionary(x => x.ToString(), x => byStatus.FirstOrDefault(b => b.Key == x)?.N ?? 0);
        var sev = Enum.GetValues<Severity>().ToDictionary(x => x.ToString(), x => bySev.FirstOrDefault(b => b.Key == x)?.N ?? 0);
        var open = status.Where(kv => kv.Key is not (nameof(CarStatus.Closed) or nameof(CarStatus.Cancelled))).Sum(kv => kv.Value);
        return new DashboardDto(status.Values.Sum(), open, overdue, status, sev);
    }

    public async Task<IReadOnlyList<PersonDto>> PeopleAsync(CancellationToken ct) =>
        (await db.Users.AsNoTracking().Include(u => u.RoleAssignments).Where(u => u.IsActive)
            .OrderBy(u => u.DisplayName).ToListAsync(ct))
            .Select(u => new PersonDto(u.Id, u.DisplayName, u.RoleList)).ToList();
}

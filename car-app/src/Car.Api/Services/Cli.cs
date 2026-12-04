using System.Globalization;
using Car.Api.Data;
using Car.Domain;
using Microsoft.EntityFrameworkCore;

namespace Car.Api.Services;

/// <summary>
/// Dev-only commands run from the command line (never exposed over HTTP):
///   dotnet run --project src/Car.Api -- migrate
///   dotnet run --project src/Car.Api -- bootstrap-users        (needs Bootstrap:DemoPassword in user-secrets)
///   dotnet run --project src/Car.Api -- seed-import data/car-seed.csv
/// </summary>
public static class Cli
{
    public static readonly string[] Commands = ["migrate", "bootstrap-users", "seed-import"];
    public static bool IsCommand(string[] args) => args.Length > 0 && Commands.Contains(args[0]);

    public static async Task<int> RunAsync(WebApplication app, string[] args)
    {
        if (app.Environment.IsProduction()) { Console.Error.WriteLine("CLI commands are disabled in Production."); return 2; }
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CarDb>();
        switch (args[0])
        {
            case "migrate":
                await db.Database.MigrateAsync();
                Console.WriteLine("Database migrated.");
                return 0;
            case "bootstrap-users":
                return await BootstrapUsers(db, app.Configuration);
            case "seed-import":
                if (args.Length < 2 || !File.Exists(args[1])) { Console.Error.WriteLine("Usage: seed-import <path-to-car-seed.csv>"); return 2; }
                return await SeedImport(db, scope.ServiceProvider.GetRequiredService<PlantClock>(), args[1]);
        }
        return 2;
    }

    static async Task<int> BootstrapUsers(CarDb db, IConfiguration cfg)
    {
        var pwd = cfg["Bootstrap:DemoPassword"];
        if (string.IsNullOrWhiteSpace(pwd) || pwd.Length < 12)
        {
            Console.Error.WriteLine("Set a demo password (12+ chars) first:  dotnet user-secrets set \"Bootstrap:DemoPassword\" \"<password>\" --project src/Car.Api");
            return 2;
        }
        (string User, string Name, string Role)[] demo =
        [
            ("initiator", "Ivy Initiator (demo)", Roles.Initiator),
            ("owner", "Oscar Owner (demo)", Roles.Owner),
            ("owner2", "Olga Owner (demo)", Roles.Owner),
            ("approver", "Alma Approver (demo)", Roles.Approver),
        ];
        foreach (var d in demo)
        {
            if (await db.Users.AnyAsync(u => u.UserName == d.User)) { Console.WriteLine($"exists   {d.User}"); continue; }
            var u = new AppUser
            {
                Id = Guid.CreateVersion7(), UserName = d.User, DisplayName = d.Name, Email = $"{d.User}@acme.test",
                RoleAssignments = [new UserRoleAssignment { Role = d.Role }]
            };
            u.PasswordHash = AuthService.Hash(u, pwd);
            db.Users.Add(u);
            Console.WriteLine($"created  {d.User} ({d.Role})");
        }
        await db.SaveChangesAsync();
        return 0;
    }

    static string Norm(string? s) => new string((s ?? "").Where(char.IsLetterOrDigit).ToArray()).ToLowerInvariant();

    static async Task<int> SeedImport(CarDb db, PlantClock clock, string path)
    {
        var rows = Csv.Parse(await File.ReadAllTextAsync(path));
        int created = 0, skipped = 0, conflicts = 0;
        var seedUser = new Caller(Guid.Empty, "seed-import", CarRole.None);
        foreach (var (row, i) in rows.Select((r, i) => (r, i + 2)))
        {
            string G(string k) => row.TryGetValue(Norm(k), out var v) ? v.Trim() : "";
            var number = G("Number");
            if (number.Length == 0) { Console.WriteLine($"row {i}: conflict - no Number"); conflicts++; continue; }
            if (await db.Cars.AnyAsync(c => c.Number == number)) { Console.WriteLine($"row {i}: skipped {number} (already exists, nothing overwritten)"); skipped++; continue; }

            if (!TryEnum<CarStatus>(G("Status"), out var status) || !TryEnum<Severity>(G("Severity"), out var sev) || !TryEnum<CarSource>(G("Source"), out var src))
            { Console.WriteLine($"row {i}: conflict - {number} has an unrecognised Status, Severity or Source"); conflicts++; continue; }

            var initiator = await ResolveUser(db, G("Initiator"), CarRole.Initiator);
            var owner = await ResolveUser(db, G("Owner"), CarRole.Owner);
            var approver = await ResolveUser(db, G("Approver"), CarRole.Approver);
            await db.SaveChangesAsync();

            var created_ = DateTimeOffset.TryParse(G("CreatedAt"), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var ca) ? ca : clock.UtcNow;
            var car = new CarRecord
            {
                Id = Guid.CreateVersion7(), Number = number, Title = G("Title"), Description = G("Description"), Source = src, Severity = sev,
                Plant = G("Plant"), Line = NullIfEmpty(G("Line")), PartNumber = NullIfEmpty(G("PartNumber")),
                InitiatorId = (initiator ?? owner ?? approver)?.Id ?? Guid.Empty, OwnerId = owner?.Id, ApproverId = approver?.Id,
                DueDate = DateOnly.TryParse(G("DueDate"), CultureInfo.InvariantCulture, out var dd) ? dd : null,
                ContainmentAction = NullIfEmpty(G("ContainmentAction")), RootCause = NullIfEmpty(G("RootCause")),
                CorrectiveActionPlan = NullIfEmpty(G("CorrectiveActionPlan")), VerificationNotes = NullIfEmpty(G("VerificationNotes")),
                Status = status, CreatedAt = created_,
                ClosedAt = DateTimeOffset.TryParse(G("ClosedAt"), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var cl) ? cl : null
            };
            if (car.InitiatorId == Guid.Empty) { Console.WriteLine($"row {i}: conflict - {number} has no initiator, owner or approver"); conflicts++; continue; }
            db.Cars.Add(car);
            // One clearly labelled entry; no invented history. No outbox rows are written, so no notifications are sent.
            db.History.Add(new CarHistory
            {
                Id = Guid.CreateVersion7(), CarId = car.Id, Kind = "SeedImport", ToStatus = status.ToString(), UserName = seedUser.Name, At = clock.UtcNow,
                Comment = $"Imported from seed snapshot. Initial values: status {status}, severity {sev}, source {src}, plant {car.Plant}."
            });
            await db.SaveChangesAsync();
            created++;
            Console.WriteLine($"row {i}: imported {number}");
        }
        Console.WriteLine($"Done. imported={created} skipped={skipped} conflicts={conflicts}");
        return conflicts > 0 ? 1 : 0;
    }

    static string? NullIfEmpty(string s) => s.Length == 0 ? null : s;

    static bool TryEnum<T>(string value, out T result) where T : struct, Enum
    {
        foreach (var v in Enum.GetValues<T>())
            if (Norm(v.ToString()) == Norm(value)) { result = v; return true; }
        result = default;
        return false;
    }

    /// <summary>Seed aliases (owner-1@acme.test etc.) are placeholders: no password, so they cannot sign in. Real test users come from bootstrap-users.</summary>
    static async Task<AppUser?> ResolveUser(CarDb db, string alias, CarRole role)
    {
        if (string.IsNullOrWhiteSpace(alias)) return null;
        var email = alias.Contains('@') ? alias.ToLowerInvariant() : $"{alias.ToLowerInvariant()}@acme.test";
        var roleName = role switch
        {
            CarRole.Approver => Roles.Approver,
            CarRole.Owner => Roles.Owner,
            _ => Roles.Initiator
        };
        var u = db.Users.Local.FirstOrDefault(x => x.Email == email)
            ?? await db.Users.Include(x => x.RoleAssignments).FirstOrDefaultAsync(x => x.Email == email);
        if (u is null)
        {
            var local = email.Split('@')[0];
            u = new AppUser
            {
                Id = Guid.CreateVersion7(), UserName = local, DisplayName = $"{local} (seed placeholder)", Email = email,
                RoleAssignments = [new UserRoleAssignment { Role = roleName }], PasswordHash = null
            };
            db.Users.Add(u);
        }
        else if (!u.RoleAssignments.Any(x => x.Role == roleName))
        {
            u.RoleAssignments.Add(new UserRoleAssignment { Role = roleName });
        }
        return u;
    }
}

public static class Csv
{
    /// <summary>Minimal RFC 4180 reader. Keys are normalised (letters and digits, lower case) so "Part Number" matches "PartNumber".</summary>
    public static List<Dictionary<string, string>> Parse(string text)
    {
        var records = new List<List<string>>();
        var row = new List<string>();
        var cell = new System.Text.StringBuilder();
        var quoted = false;
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (quoted)
            {
                if (c == '"' && i + 1 < text.Length && text[i + 1] == '"') { cell.Append('"'); i++; }
                else if (c == '"') quoted = false;
                else cell.Append(c);
            }
            else if (c == '"') quoted = true;
            else if (c == ',') { row.Add(cell.ToString()); cell.Clear(); }
            else if (c is '\r' or '\n')
            {
                if (c == '\r' && i + 1 < text.Length && text[i + 1] == '\n') i++;
                row.Add(cell.ToString()); cell.Clear();
                if (row.Any(x => x.Length > 0)) records.Add(row);
                row = [];
            }
            else cell.Append(c);
        }
        if (cell.Length > 0 || row.Count > 0) { row.Add(cell.ToString()); if (row.Any(x => x.Length > 0)) records.Add(row); }
        if (records.Count == 0) return [];
        var headers = records[0].Select(h => new string(h.Where(char.IsLetterOrDigit).ToArray()).ToLowerInvariant()).ToList();
        return records.Skip(1).Select(r => headers.Select((h, i) => (h, v: i < r.Count ? r[i] : "")).Where(x => x.h.Length > 0)
            .GroupBy(x => x.h).ToDictionary(g => g.Key, g => g.First().v)).ToList();
    }
}

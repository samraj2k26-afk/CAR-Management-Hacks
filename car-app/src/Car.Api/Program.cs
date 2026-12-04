using System.Text;
using System.Text.Json.Serialization;
using Car.Api;
using Car.Api.Data;
using Car.Api.Services;
using Car.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);
var cfg = builder.Configuration;

// NFR-02: the signing key is never in source control. Set it with `dotnet user-secrets` (see README).
var jwtKey = cfg["Jwt:Key"];
if (string.IsNullOrWhiteSpace(jwtKey) || jwtKey.Length < 32)
    throw new InvalidOperationException("Jwt:Key is missing or shorter than 32 characters. Run: dotnet user-secrets set \"Jwt:Key\" \"<32+ random chars>\" --project src/Car.Api");

const long MaxBody = 40L * 1024 * 1024; // above the 25 MB rule so oversized files get a clear 400 from the endpoint, not a bare 413
builder.WebHost.ConfigureKestrel(o => { o.Limits.MaxRequestBodySize = MaxBody; o.AddServerHeader = false; });
builder.Services.Configure<FormOptions>(o => o.MultipartBodyLengthLimit = MaxBody);

builder.Services.AddDbContext<CarDb>(o => o.UseSqlServer(cfg.GetConnectionString("Car")));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.Configure<PlantOptions>(cfg.GetSection("Plant"));
builder.Services.AddSingleton<IAttachmentStore, LocalAttachmentStore>();
builder.Services.AddSingleton<IEmailSender, LogEmailSender>();
builder.Services.AddSingleton<ITeamsNotifier, LogTeamsNotifier>();
builder.Services.AddScoped<PlantClock>();
builder.Services.AddScoped<OutboxWriter>();
builder.Services.AddScoped<OutboxProcessor>();
builder.Services.AddScoped<ReminderService>();
builder.Services.AddScoped<CarService>();
builder.Services.AddScoped<AuthService>();
if (cfg.GetValue("Jobs:Enabled", true))
{
    builder.Services.AddHostedService<OutboxDispatcher>();
    builder.Services.AddHostedService<ReminderJob>();
}

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o =>
{
    o.MapInboundClaims = false;
    o.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true, ValidIssuer = cfg["Jwt:Issuer"],
        ValidateAudience = true, ValidAudience = cfg["Jwt:Audience"],
        ValidateLifetime = true, ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
        ClockSkew = TimeSpan.FromMinutes(1), NameClaimType = "name", RoleClaimType = "role"
    };
});

static bool HasRank(AuthorizationHandlerContext c, CarRole min) =>
    Roles.Effective(c.User.FindAll("role").Select(x => x.Value)) >= min;

builder.Services.AddAuthorizationBuilder()
    // Fail closed: anything without explicit [AllowAnonymous] needs a signed-in user.
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build())
    .AddPolicy("Initiator", p => p.RequireAuthenticatedUser().RequireAssertion(c => HasRank(c, CarRole.Initiator)))
    .AddPolicy("Approver", p => p.RequireAuthenticatedUser().RequireAssertion(c => HasRank(c, CarRole.Approver)));

builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<CarExceptionHandler>();
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks()
    .AddCheck<ReadyCheck>("ready", tags: ["ready"]);

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
if (!app.Environment.IsDevelopment()) app.UseHsts();
app.UseHttpsRedirection();
app.Use(async (ctx, next) =>
{
    var h = ctx.Response.Headers;
    h["X-Content-Type-Options"] = "nosniff";
    h["X-Frame-Options"] = "DENY";
    h["Referrer-Policy"] = "no-referrer";
    h["Content-Security-Policy"] = "default-src 'self'; style-src 'self' 'unsafe-inline'; img-src 'self' data:; frame-ancestors 'none'";
    await next();
});
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();

Endpoints.Map(app);

if (Cli.IsCommand(args)) return await Cli.RunAsync(app, args);
await app.RunAsync();
return 0;

public partial class Program;

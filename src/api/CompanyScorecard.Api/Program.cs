using CompanyScorecard.Api.Data;
using CompanyScorecard.Api.Data.Seed;
using CompanyScorecard.Api.Health;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
        policy.AllowAnyHeader().AllowAnyMethod().WithOrigins(
            "http://localhost:5173",
            "http://127.0.0.1:5173"));
});

var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException(
        "ConnectionStrings:Default is not configured (env ConnectionStrings__Default or appsettings.Development.json).");

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(connectionString));

builder.Services.AddScoped<IDbConnectivity, EfDbConnectivity>();
builder.Services.AddHealthChecks()
    .AddCheck<DatabaseHealthCheck>("database");

builder.Services.AddOpenApi();

var app = builder.Build();

app.UseCors();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapHealthChecks("/health");

app.MapGet("/api/organizations", async (AppDbContext db, CancellationToken ct) =>
{
    var orgs = await db.Organizations
        .OrderBy(o => o.Name)
        .Select(o => new { o.Id, o.Name })
        .ToListAsync(ct);
    return Results.Ok(orgs);
});

var shouldSeed = app.Environment.IsDevelopment()
    && string.Equals(app.Configuration["Seed:Demo"], "true", StringComparison.OrdinalIgnoreCase);

if (shouldSeed)
{
    try
    {
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await DemoOrganizationSeed.EnsureDemoOrganizationAsync(db);
    }
    catch (Exception ex)
    {
        app.Logger.LogError(ex, "Demo seed skipped: database unreachable at startup");
    }
}

app.Run();

public partial class Program;

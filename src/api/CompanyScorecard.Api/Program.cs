using System.Security.Claims;
using CompanyScorecard.Api.Data;
using CompanyScorecard.Api.Data.Entities;
using CompanyScorecard.Api.Data.Seed;
using CompanyScorecard.Api.Health;
using CompanyScorecard.Api.Modules.Customers;
using CompanyScorecard.Api.Modules.Expenses;
using CompanyScorecard.Api.Modules.Identity;
using CompanyScorecard.Api.Modules.Jobs;
using CompanyScorecard.Api.Modules.Quotes;
using CompanyScorecard.Api.Modules.Targets;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
        policy.AllowAnyHeader().AllowAnyMethod().AllowCredentials().WithOrigins(
            "http://localhost:5173",
            "http://127.0.0.1:5173"));
});

var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException(
        "ConnectionStrings:Default is not configured (env ConnectionStrings__Default or appsettings.Development.json).");

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(connectionString));

builder.Services.AddScoped<IDbConnectivity, EfDbConnectivity>();
builder.Services.AddSingleton<IPasswordHasher<AppUser>, PasswordHasher<AppUser>>();
builder.Services.AddScoped<RegistrationService>();
builder.Services.AddScoped<OrganizationService>();
builder.Services.AddScoped<CustomerService>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<JobService>();
builder.Services.AddScoped<QuoteService>();
builder.Services.AddScoped<ExpenseService>();
builder.Services.AddScoped<TargetService>();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "scorecard.auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        options.Events.OnRedirectToLogin = context =>
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        };
        options.Events.OnRedirectToAccessDenied = context =>
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        };
    });
builder.Services.AddAuthorization();
builder.Services.AddHealthChecks()
    .AddCheck<DatabaseHealthCheck>("database");

builder.Services.AddOpenApi();

var app = builder.Build();

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.Use(async (context, next) =>
{
    var db = context.RequestServices.GetRequiredService<AppDbContext>();
    db.TenantFilterEnabled = true;
    var orgClaim = context.User.FindFirst("org_id")?.Value;
    if (Guid.TryParse(orgClaim, out var organizationId))
    {
        db.CurrentOrganizationId = organizationId;
    }

    await next();
});

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapHealthChecks("/health");

app.MapPost("/api/auth/register", async (
    RegisterBody body,
    RegistrationService registration,
    HttpContext http,
    CancellationToken cancellationToken) =>
{
    var outcome = await registration.RegisterAsync(body.Name, body.Email, body.Password, cancellationToken);
    if (!outcome.Succeeded || outcome.Account is null || outcome.Failure is not null)
    {
        var failure = outcome.Failure!;
        return AuthResults.Problem(failure.Status, failure.Code, failure.Title);
    }

    await AuthResults.SignInAsync(http, outcome.Account);
    return Results.Ok(AuthResults.AccountBody(outcome.Account));
});

app.MapPost("/api/auth/login", async (
    LoginBody body,
    RegistrationService registration,
    HttpContext http,
    CancellationToken cancellationToken) =>
{
    var account = await registration.LoginAsync(body.Email, body.Password, cancellationToken);
    if (account is null)
    {
        return AuthResults.Problem(StatusCodes.Status401Unauthorized, "AUTH_FAILED", "E-posta veya parola hatalı.");
    }

    await AuthResults.SignInAsync(http, account);
    return Results.Ok(AuthResults.AccountBody(account));
});

app.MapPost("/api/auth/logout", async (HttpContext http) =>
{
    await http.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    return Results.NoContent();
});

app.MapGet("/api/me", async (HttpContext http, OrganizationService organizations, CancellationToken cancellationToken) =>
{
    if (http.User.Identity?.IsAuthenticated != true)
    {
        return AuthResults.Problem(StatusCodes.Status401Unauthorized, "AUTH_FAILED", "Oturum gerekli.");
    }

    var userId = Guid.Parse(http.User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    var session = await organizations.ReadSessionAsync(userId, cancellationToken);
    if (session is null)
    {
        return AuthResults.Problem(StatusCodes.Status401Unauthorized, "AUTH_FAILED", "Oturum gerekli.");
    }

    return Results.Ok(new
    {
        name = session.Name,
        role = session.Role.ToString(),
        organizationName = session.OrganizationName,
        organizations = session.OrganizationNames,
        members = session.Members.Select(member => new { member.Name, member.Email })
    });
});

app.MapPatch("/api/organization", async (
    RenameBody body,
    HttpContext http,
    OrganizationService organizations,
    CancellationToken cancellationToken) =>
{
    if (http.User.Identity?.IsAuthenticated != true)
    {
        return AuthResults.Problem(StatusCodes.Status401Unauthorized, "AUTH_FAILED", "Oturum gerekli.");
    }

    var userId = Guid.Parse(http.User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    var outcome = await organizations.RenameAsync(userId, body.Name, cancellationToken);
    if (outcome.Failure is not null)
    {
        return AuthResults.Problem(outcome.Failure.Status, outcome.Failure.Code, outcome.Failure.Title);
    }

    if (outcome.Status == StatusCodes.Status403Forbidden)
    {
        return AuthResults.Problem(StatusCodes.Status403Forbidden, "FORBIDDEN", "Bu işlem için yetkiniz yok.");
    }

    if (outcome.Status != StatusCodes.Status200OK)
    {
        return AuthResults.Problem(StatusCodes.Status401Unauthorized, "AUTH_FAILED", "Oturum gerekli.");
    }

    return Results.Ok(new { organizationName = outcome.OrganizationName });
});

app.MapGet("/api/customers", async (HttpContext http, CustomerService customers, CancellationToken cancellationToken) =>
{
    if (http.User.Identity?.IsAuthenticated != true)
    {
        return AuthResults.Problem(StatusCodes.Status401Unauthorized, "AUTH_FAILED", "Oturum gerekli.");
    }

    return Results.Ok(await customers.ListAsync(cancellationToken));
});

app.MapPost("/api/customers", async (
    CustomerBody body,
    HttpContext http,
    CustomerService customers,
    AppDbContext db,
    CancellationToken cancellationToken) =>
{
    if (http.User.Identity?.IsAuthenticated != true)
    {
        return AuthResults.Problem(StatusCodes.Status401Unauthorized, "AUTH_FAILED", "Oturum gerekli.");
    }

    if (!Enum.TryParse<MemberRole>(http.User.FindFirstValue(ClaimTypes.Role), out var role))
    {
        return AuthResults.Problem(StatusCodes.Status401Unauthorized, "AUTH_FAILED", "Oturum gerekli.");
    }

    var outcome = await customers.CreateAsync(
        role,
        db.CurrentOrganizationId,
        body.Name,
        body.Contact,
        body.Tags,
        cancellationToken);
    return ToCustomerResult(outcome, created: true);
});

app.MapPatch("/api/customers/{id:guid}", async (
    Guid id,
    CustomerBody body,
    HttpContext http,
    CustomerService customers,
    CancellationToken cancellationToken) =>
{
    if (http.User.Identity?.IsAuthenticated != true)
    {
        return AuthResults.Problem(StatusCodes.Status401Unauthorized, "AUTH_FAILED", "Oturum gerekli.");
    }

    if (!Enum.TryParse<MemberRole>(http.User.FindFirstValue(ClaimTypes.Role), out var role))
    {
        return AuthResults.Problem(StatusCodes.Status401Unauthorized, "AUTH_FAILED", "Oturum gerekli.");
    }

    var outcome = await customers.UpdateAsync(role, id, body.Name, body.Contact, body.Tags, cancellationToken);
    return ToCustomerResult(outcome, created: false);
});

app.MapGet("/api/quotes", async (HttpContext http, QuoteService quotes, CancellationToken cancellationToken) =>
{
    if (http.User.Identity?.IsAuthenticated != true)
    {
        return AuthResults.Problem(StatusCodes.Status401Unauthorized, "AUTH_FAILED", "Oturum gerekli.");
    }

    return Results.Ok(await quotes.ListOpenAsync(cancellationToken));
});

app.MapPost("/api/quotes", async (
    QuoteBody body,
    HttpContext http,
    QuoteService quotes,
    AppDbContext db,
    CancellationToken cancellationToken) =>
{
    if (!TryWriter(http, out var role, out var unauthorized))
    {
        return unauthorized;
    }

    var outcome = await quotes.CreateAsync(
        role,
        db.CurrentOrganizationId,
        http.User.FindFirstValue(ClaimTypes.Name) ?? "",
        body.CustomerId,
        body.Title,
        body.Amount,
        body.ValidUntil,
        body.ScopeNote,
        cancellationToken);
    return ToQuoteResult(outcome, created: true);
});

app.MapPatch("/api/quotes/{id:guid}", async (
    Guid id,
    QuoteBody body,
    HttpContext http,
    QuoteService quotes,
    CancellationToken cancellationToken) =>
{
    if (!TryWriter(http, out var role, out var unauthorized))
    {
        return unauthorized;
    }

    var outcome = await quotes.UpdateDraftAsync(
        role,
        id,
        body.CustomerId,
        body.Title,
        body.Amount,
        body.ValidUntil,
        body.ScopeNote,
        cancellationToken);
    return ToQuoteResult(outcome, created: false);
});

app.MapPost("/api/quotes/{id:guid}/send", async (
    Guid id,
    HttpContext http,
    QuoteService quotes,
    CancellationToken cancellationToken) =>
{
    if (!TryWriter(http, out var role, out var unauthorized))
    {
        return unauthorized;
    }

    return ToQuoteResult(await quotes.SendAsync(role, id, cancellationToken), created: false);
});

app.MapPost("/api/quotes/{id:guid}/revisions", async (
    Guid id,
    RevisionBody body,
    HttpContext http,
    QuoteService quotes,
    CancellationToken cancellationToken) =>
{
    if (!TryWriter(http, out var role, out var unauthorized))
    {
        return unauthorized;
    }

    return ToQuoteResult(await quotes.ReviseAsync(role, id, body.Amount, body.ScopeNote, cancellationToken), created: false);
});

app.MapGet("/api/quotes/{id:guid}/revisions", async (
    Guid id,
    HttpContext http,
    QuoteService quotes,
    CancellationToken cancellationToken) =>
{
    if (http.User.Identity?.IsAuthenticated != true)
    {
        return AuthResults.Problem(StatusCodes.Status401Unauthorized, "AUTH_FAILED", "Oturum gerekli.");
    }

    var revisions = await quotes.ListRevisionsAsync(id, cancellationToken);
    return revisions is null
        ? AuthResults.Problem(StatusCodes.Status404NotFound, "NOT_FOUND", "Teklif bulunamadı.")
        : Results.Ok(revisions);
});

app.MapPost("/api/quotes/{id:guid}/lose", async (
    Guid id,
    LoseBody body,
    HttpContext http,
    QuoteService quotes,
    CancellationToken cancellationToken) =>
{
    if (!TryWriter(http, out var role, out var unauthorized))
    {
        return unauthorized;
    }

    return ToQuoteResult(await quotes.LoseAsync(role, id, body.Reason, cancellationToken), created: false);
});

app.MapPost("/api/quotes/{id:guid}/withdraw", async (
    Guid id,
    HttpContext http,
    QuoteService quotes,
    CancellationToken cancellationToken) =>
{
    if (!TryWriter(http, out var role, out var unauthorized))
    {
        return unauthorized;
    }

    return ToQuoteResult(await quotes.WithdrawAsync(role, id, cancellationToken), created: false);
});

app.MapPost("/api/quotes/{id:guid}/win", async (
    Guid id,
    AllocationBody body,
    HttpContext http,
    QuoteService quotes,
    CancellationToken cancellationToken) =>
{
    if (!TryWriter(http, out var role, out var unauthorized))
    {
        return unauthorized;
    }

    return ToQuoteResult(await quotes.WinAsync(role, id, body.ToInput(), cancellationToken), created: false);
});

app.MapGet("/api/jobs", async (HttpContext http, JobService jobs, CancellationToken cancellationToken) =>
{
    if (http.User.Identity?.IsAuthenticated != true)
    {
        return AuthResults.Problem(StatusCodes.Status401Unauthorized, "AUTH_FAILED", "Oturum gerekli.");
    }

    return Results.Ok(await jobs.ListAsync(cancellationToken));
});

app.MapPost("/api/jobs", async (
    JobBody body,
    HttpContext http,
    JobService jobs,
    AppDbContext db,
    CancellationToken cancellationToken) =>
{
    if (!TryWriter(http, out var role, out var unauthorized))
    {
        return unauthorized;
    }

    var outcome = await jobs.CreateAsync(
        role,
        db.CurrentOrganizationId,
        body.CustomerId,
        body.Amount,
        body.ToInput(),
        cancellationToken);
    return ToJobResult(outcome, created: true);
});

app.MapGet("/api/jobs/{id:guid}/lines", async (
    Guid id,
    HttpContext http,
    JobService jobs,
    CancellationToken cancellationToken) =>
{
    if (http.User.Identity?.IsAuthenticated != true)
    {
        return AuthResults.Problem(StatusCodes.Status401Unauthorized, "AUTH_FAILED", "Oturum gerekli.");
    }

    var lines = await jobs.ListLinesAsync(id, cancellationToken);
    return lines is null
        ? AuthResults.Problem(StatusCodes.Status404NotFound, "NOT_FOUND", "İş bulunamadı.")
        : Results.Ok(lines);
});

app.MapPost("/api/jobs/{id:guid}/lines/{period}/collect", async (
    Guid id,
    string period,
    CollectBody body,
    HttpContext http,
    JobService jobs,
    CancellationToken cancellationToken) =>
{
    if (!TryWriter(http, out var role, out var unauthorized))
    {
        return unauthorized;
    }

    return ToLineResult(await jobs.CollectAsync(role, id, period, body.CollectedOn, body.Note, cancellationToken));
});

app.MapPost("/api/jobs/{id:guid}/lines/{period}/undo", async (
    Guid id,
    string period,
    HttpContext http,
    JobService jobs,
    CancellationToken cancellationToken) =>
{
    if (!TryWriter(http, out var role, out var unauthorized))
    {
        return unauthorized;
    }

    return ToLineResult(await jobs.UndoCollectAsync(role, id, period, cancellationToken));
});

app.MapPost("/api/jobs/{id:guid}/complete", async (
    Guid id,
    HttpContext http,
    JobService jobs,
    CancellationToken cancellationToken) =>
{
    if (!TryWriter(http, out var role, out var unauthorized))
    {
        return unauthorized;
    }

    return ToJobResult(await jobs.CompleteAsync(role, id, cancellationToken), created: false);
});

app.MapPost("/api/jobs/{id:guid}/cancel", async (
    Guid id,
    HttpContext http,
    JobService jobs,
    CancellationToken cancellationToken) =>
{
    if (!TryWriter(http, out var role, out var unauthorized))
    {
        return unauthorized;
    }

    return ToJobResult(await jobs.CancelAsync(role, id, cancellationToken), created: false);
});

app.MapGet("/api/expenses", async (HttpContext http, ExpenseService expenses, CancellationToken cancellationToken) =>
{
    if (http.User.Identity?.IsAuthenticated != true)
    {
        return AuthResults.Problem(StatusCodes.Status401Unauthorized, "AUTH_FAILED", "Oturum gerekli.");
    }

    return Results.Ok(await expenses.ListAsync(cancellationToken));
});

app.MapPost("/api/expenses", async (
    ExpenseBody body,
    HttpContext http,
    ExpenseService expenses,
    AppDbContext db,
    CancellationToken cancellationToken) =>
{
    if (!TryWriter(http, out var role, out var unauthorized))
    {
        return unauthorized;
    }

    return ToExpenseResult(
        await expenses.CreateAsync(role, db.CurrentOrganizationId, body.Date, body.Category, body.Amount, cancellationToken),
        created: true);
});

app.MapPost("/api/expenses/{id:guid}", async (
    Guid id,
    ExpenseBody body,
    HttpContext http,
    ExpenseService expenses,
    CancellationToken cancellationToken) =>
{
    if (!TryWriter(http, out var role, out var unauthorized))
    {
        return unauthorized;
    }

    return ToExpenseResult(await expenses.UpdateAsync(role, id, body.Date, body.Category, body.Amount, cancellationToken), created: false);
});

app.MapGet("/api/targets", async (HttpContext http, TargetService targets, CancellationToken cancellationToken) =>
{
    if (http.User.Identity?.IsAuthenticated != true)
    {
        return AuthResults.Problem(StatusCodes.Status401Unauthorized, "AUTH_FAILED", "Oturum gerekli.");
    }

    return Results.Ok(await targets.ListAsync(cancellationToken));
});

app.MapGet("/api/targets/{id:guid}/history", async (
    Guid id,
    HttpContext http,
    TargetService targets,
    CancellationToken cancellationToken) =>
{
    if (http.User.Identity?.IsAuthenticated != true)
    {
        return AuthResults.Problem(StatusCodes.Status401Unauthorized, "AUTH_FAILED", "Oturum gerekli.");
    }

    var outcome = await targets.HistoryAsync(id, cancellationToken);
    if (outcome.Changes is null)
    {
        return AuthResults.Problem(StatusCodes.Status404NotFound, "NOT_FOUND", "Hedef bulunamadı.");
    }

    return Results.Ok(outcome.Changes);
});

app.MapPost("/api/targets", async (
    TargetBody body,
    HttpContext http,
    TargetService targets,
    AppDbContext db,
    CancellationToken cancellationToken) =>
{
    if (!TryWriter(http, out var role, out var unauthorized))
    {
        return unauthorized;
    }

    return ToTargetResult(
        await targets.CreateAsync(
            role,
            db.CurrentOrganizationId,
            http.User.FindFirstValue(ClaimTypes.Name) ?? "",
            body.Period,
            body.Amount,
            cancellationToken),
        created: true);
});

app.MapPost("/api/targets/{id:guid}", async (
    Guid id,
    TargetAmountBody body,
    HttpContext http,
    TargetService targets,
    CancellationToken cancellationToken) =>
{
    if (!TryWriter(http, out var role, out var unauthorized))
    {
        return unauthorized;
    }

    return ToTargetResult(
        await targets.UpdateAsync(
            role,
            id,
            http.User.FindFirstValue(ClaimTypes.Name) ?? "",
            body.Amount,
            cancellationToken),
        created: false);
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

static bool TryWriter(HttpContext http, out MemberRole role, out IResult unauthorized)
{
    role = default;
    unauthorized = AuthResults.Problem(StatusCodes.Status401Unauthorized, "AUTH_FAILED", "Oturum gerekli.");
    if (http.User.Identity?.IsAuthenticated != true)
    {
        return false;
    }

    return Enum.TryParse(http.User.FindFirstValue(ClaimTypes.Role), out role);
}

static IResult ToLineResult(LineOutcome outcome)
{
    if (outcome.Failure is not null)
    {
        return AuthResults.Problem(outcome.Failure.Status, outcome.Failure.Code, outcome.Failure.Title);
    }

    if (outcome.Status == StatusCodes.Status403Forbidden)
    {
        return AuthResults.Problem(StatusCodes.Status403Forbidden, "FORBIDDEN", "Bu işlem için yetkiniz yok.");
    }

    if (outcome.Line is null)
    {
        return AuthResults.Problem(StatusCodes.Status404NotFound, "NOT_FOUND", "İş bulunamadı.");
    }

    return Results.Ok(outcome.Line);
}

static IResult ToTargetResult(TargetOutcome outcome, bool created)
{
    if (outcome.Failure is not null)
    {
        return AuthResults.Problem(outcome.Failure.Status, outcome.Failure.Code, outcome.Failure.Title);
    }

    if (outcome.Status == StatusCodes.Status403Forbidden)
    {
        return AuthResults.Problem(StatusCodes.Status403Forbidden, "FORBIDDEN", "Bu işlem için yetkiniz yok.");
    }

    if (outcome.Target is null)
    {
        return AuthResults.Problem(StatusCodes.Status404NotFound, "NOT_FOUND", "Hedef bulunamadı.");
    }

    return created
        ? Results.Created($"/api/targets/{outcome.Target.Id}", outcome.Target)
        : Results.Ok(outcome.Target);
}

static IResult ToExpenseResult(ExpenseOutcome outcome, bool created)
{
    if (outcome.Failure is not null)
    {
        return AuthResults.Problem(outcome.Failure.Status, outcome.Failure.Code, outcome.Failure.Title);
    }

    if (outcome.Status == StatusCodes.Status403Forbidden)
    {
        return AuthResults.Problem(StatusCodes.Status403Forbidden, "FORBIDDEN", "Bu işlem için yetkiniz yok.");
    }

    if (outcome.Expense is null)
    {
        return AuthResults.Problem(StatusCodes.Status404NotFound, "NOT_FOUND", "Gider bulunamadı.");
    }

    return created
        ? Results.Created($"/api/expenses/{outcome.Expense.Id}", outcome.Expense)
        : Results.Ok(outcome.Expense);
}

static IResult ToJobResult(JobOutcome outcome, bool created)
{
    if (outcome.Failure is not null)
    {
        return AuthResults.Problem(outcome.Failure.Status, outcome.Failure.Code, outcome.Failure.Title);
    }

    if (outcome.Status == StatusCodes.Status403Forbidden)
    {
        return AuthResults.Problem(StatusCodes.Status403Forbidden, "FORBIDDEN", "Bu işlem için yetkiniz yok.");
    }

    if (outcome.Job is null)
    {
        return AuthResults.Problem(StatusCodes.Status404NotFound, "NOT_FOUND", "İş bulunamadı.");
    }

    return created
        ? Results.Created($"/api/jobs/{outcome.Job.Id}", outcome.Job)
        : Results.Ok(outcome.Job);
}

static IResult ToQuoteResult(QuoteOutcome outcome, bool created)
{
    if (outcome.Failure is not null)
    {
        return AuthResults.Problem(outcome.Failure.Status, outcome.Failure.Code, outcome.Failure.Title);
    }

    if (outcome.Status == StatusCodes.Status403Forbidden)
    {
        return AuthResults.Problem(StatusCodes.Status403Forbidden, "FORBIDDEN", "Bu işlem için yetkiniz yok.");
    }

    if (outcome.Quote is null)
    {
        return AuthResults.Problem(StatusCodes.Status404NotFound, "NOT_FOUND", "Teklif bulunamadı.");
    }

    return created
        ? Results.Created($"/api/quotes/{outcome.Quote.Id}", outcome.Quote)
        : Results.Ok(outcome.Quote);
}

static IResult ToCustomerResult(CustomerOutcome outcome, bool created)
{
    if (outcome.Failure is not null)
    {
        return AuthResults.Problem(outcome.Failure.Status, outcome.Failure.Code, outcome.Failure.Title);
    }

    if (outcome.Status == StatusCodes.Status403Forbidden)
    {
        return AuthResults.Problem(StatusCodes.Status403Forbidden, "FORBIDDEN", "Bu işlem için yetkiniz yok.");
    }

    if (outcome.Card is null)
    {
        return AuthResults.Problem(StatusCodes.Status404NotFound, "NOT_FOUND", "Müşteri bulunamadı.");
    }

    return created
        ? Results.Created($"/api/customers/{outcome.Card.Id}", outcome.Card)
        : Results.Ok(outcome.Card);
}

app.Run();

public partial class Program;

public sealed record RegisterBody(string? Name, string? Email, string? Password);
public sealed record LoginBody(string? Email, string? Password);
public sealed record RenameBody(string? Name);
public sealed record CustomerBody(string? Name, string? Contact, string? Tags);
public sealed record QuoteBody(Guid? CustomerId, string? Title, string? Amount, string? ValidUntil, string? ScopeNote);
public sealed record RevisionBody(string? Amount, string? ScopeNote);
public sealed record LoseBody(string? Reason);
public sealed record AllocationLineBody(string? Period, string? Amount);
public sealed record AllocationBody(
    string? Template,
    string? StartPeriod,
    int? InstallmentCount,
    string? EndPeriod,
    AllocationLineBody[]? Lines)
{
    public AllocationInput ToInput() =>
        new(
            Template,
            StartPeriod,
            InstallmentCount,
            EndPeriod,
            Lines?.Select(line => new AllocationLineInput(line.Period, line.Amount)).ToArray());
}
public sealed record ExpenseBody(string? Date, string? Category, string? Amount);

public sealed record TargetBody(string? Period, string? Amount);

public sealed record TargetAmountBody(string? Amount);

public sealed record CollectBody(string? CollectedOn, string? Note);

public sealed record JobBody(
    Guid? CustomerId,
    string? Amount,
    string? Template,
    string? StartPeriod,
    int? InstallmentCount,
    string? EndPeriod,
    AllocationLineBody[]? Lines)
{
    public AllocationInput ToInput() =>
        new(
            Template,
            StartPeriod,
            InstallmentCount,
            EndPeriod,
            Lines?.Select(line => new AllocationLineInput(line.Period, line.Amount)).ToArray());
}

public static class AuthResults
{
    public static IResult Problem(int status, string code, string title) =>
        Results.Problem(
            title: title,
            statusCode: status,
            extensions: new Dictionary<string, object?> { ["code"] = code });

    public static object AccountBody(RegisteredAccount account) => new
    {
        name = account.Name,
        role = account.Role.ToString(),
        organizationName = account.OrganizationName
    };

    public static Task SignInAsync(HttpContext http, RegisteredAccount account)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, account.UserId.ToString()),
            new(ClaimTypes.Name, account.Name),
            new("org_id", account.OrganizationId.ToString()),
            new(ClaimTypes.Role, account.Role.ToString())
        };
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        return http.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity));
    }
}

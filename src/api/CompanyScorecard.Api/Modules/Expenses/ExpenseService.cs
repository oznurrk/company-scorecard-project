using System.Globalization;
using CompanyScorecard.Api.Data;
using CompanyScorecard.Api.Data.Entities;
using CompanyScorecard.Api.Modules.Identity;
using Microsoft.EntityFrameworkCore;

namespace CompanyScorecard.Api.Modules.Expenses;

public sealed record ExpenseView(Guid Id, string Date, string Category, string Amount);

public sealed record ExpenseFailure(int Status, string Code, string Title);

public sealed class ExpenseOutcome
{
    public ExpenseView? Expense { get; private init; }
    public ExpenseFailure? Failure { get; private init; }
    public int Status { get; private init; }

    public static ExpenseOutcome Ok(ExpenseView expense) => new() { Expense = expense, Status = 200 };
    public static ExpenseOutcome Fail(int status, string code, string title) =>
        new() { Failure = new ExpenseFailure(status, code, title), Status = status };
    public static ExpenseOutcome StatusOnly(int status) => new() { Status = status };
}

public sealed class ExpenseService(AppDbContext db, TimeProvider clock)
{
    private static readonly HashSet<string> Categories = new(StringComparer.Ordinal)
    {
        "Kira",
        "Maaş",
        "Yazılım",
        "Pazarlama",
        "Diğer"
    };

    public async Task<IReadOnlyList<ExpenseView>> ListAsync(CancellationToken cancellationToken)
    {
        var rows = await db.Expenses.ToListAsync(cancellationToken);
        return rows
            .OrderByDescending(row => row.Date)
            .ThenByDescending(row => row.CreatedAtUtc)
            .Select(ToView)
            .ToArray();
    }

    public async Task<ExpenseOutcome> CreateAsync(
        MemberRole role,
        Guid organizationId,
        string? date,
        string? category,
        string? amount,
        CancellationToken cancellationToken)
    {
        if (!CanWrite(role))
        {
            return ExpenseOutcome.StatusOnly(403);
        }

        if (!TryNormalize(date, category, amount, out var normalized, out var failure))
        {
            return failure;
        }

        var row = new Expense
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            Date = normalized.Date,
            Category = normalized.Category,
            Amount = normalized.Amount,
            CreatedAtUtc = clock.GetUtcNow().UtcDateTime
        };
        db.Expenses.Add(row);
        await db.SaveChangesAsync(cancellationToken);
        return ExpenseOutcome.Ok(ToView(row));
    }

    public async Task<ExpenseOutcome> UpdateAsync(
        MemberRole role,
        Guid id,
        string? date,
        string? category,
        string? amount,
        CancellationToken cancellationToken)
    {
        if (!CanWrite(role))
        {
            return ExpenseOutcome.StatusOnly(403);
        }

        if (!TryNormalize(date, category, amount, out var normalized, out var failure))
        {
            return failure;
        }

        var row = await db.Expenses.SingleOrDefaultAsync(expense => expense.Id == id, cancellationToken);
        if (row is null)
        {
            return ExpenseOutcome.StatusOnly(404);
        }

        row.Date = normalized.Date;
        row.Category = normalized.Category;
        row.Amount = normalized.Amount;
        await db.SaveChangesAsync(cancellationToken);
        return ExpenseOutcome.Ok(ToView(row));
    }

    private static bool CanWrite(MemberRole role) => role is MemberRole.Owner or MemberRole.Finance;

    private readonly record struct Normalized(DateOnly Date, string Category, decimal Amount);

    private bool TryNormalize(
        string? date,
        string? category,
        string? amount,
        out Normalized normalized,
        out ExpenseOutcome failure)
    {
        if (!TryDate(date, out var day, out failure))
        {
            normalized = default;
            return false;
        }

        var trimmedCategory = category?.Trim() ?? "";
        if (!Categories.Contains(trimmedCategory))
        {
            normalized = default;
            failure = ExpenseOutcome.Fail(422, "CATEGORY_INVALID", "Kategori Kira, Maaş, Yazılım, Pazarlama veya Diğer olmalı.");
            return false;
        }

        if (!TryAmount(amount, out var parsed, out failure))
        {
            normalized = default;
            return false;
        }

        normalized = new Normalized(day, trimmedCategory, parsed);
        failure = ExpenseOutcome.Ok(new ExpenseView(Guid.Empty, "", "", ""));
        return true;
    }

    private bool TryDate(string? date, out DateOnly day, out ExpenseOutcome failure)
    {
        if (string.IsNullOrWhiteSpace(date))
        {
            day = Today();
            failure = ExpenseOutcome.Ok(new ExpenseView(Guid.Empty, "", "", ""));
            return true;
        }

        if (!DateOnly.TryParseExact(date.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out day))
        {
            failure = ExpenseOutcome.Fail(422, "DATE_INVALID", "Tarih geçerli bir takvim günü olmalı.");
            return false;
        }

        failure = ExpenseOutcome.Ok(new ExpenseView(Guid.Empty, "", "", ""));
        return true;
    }

    private static bool TryAmount(string? amount, out decimal parsed, out ExpenseOutcome failure)
    {
        parsed = 0;
        var raw = (amount ?? "").Trim().Replace(" ", "", StringComparison.Ordinal);
        if (raw.Contains(',', StringComparison.Ordinal))
        {
            failure = ExpenseOutcome.Fail(422, "AMOUNT_INVALID", "Tutar kuruşsuz tam sayı olmalı.");
            return false;
        }

        if (raw.Contains('.', StringComparison.Ordinal))
        {
            var parts = raw.Split('.');
            if (parts.Length < 2 || parts[0].Length is 0 or > 3 || parts.Skip(1).Any(part => part.Length != 3 || !part.All(char.IsDigit)))
            {
                failure = ExpenseOutcome.Fail(422, "AMOUNT_INVALID", "Tutar kuruşsuz tam sayı olmalı.");
                return false;
            }

            raw = string.Concat(parts);
        }

        if (!decimal.TryParse(raw, NumberStyles.None, CultureInfo.InvariantCulture, out parsed)
            || parsed != decimal.Truncate(parsed)
            || parsed < 1
            || parsed > 999_999_999)
        {
            failure = ExpenseOutcome.Fail(422, "AMOUNT_INVALID", "Tutar 1 ile 999999999 arasında olmalı.");
            return false;
        }

        failure = ExpenseOutcome.Ok(new ExpenseView(Guid.Empty, "", "", ""));
        return true;
    }

    private DateOnly Today() =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(clock.GetUtcNow().UtcDateTime, Istanbul()));

    private static TimeZoneInfo Istanbul()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.FindSystemTimeZoneById("Turkey Standard Time");
        }
    }

    private static ExpenseView ToView(Expense row) =>
        new(
            row.Id,
            row.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            row.Category,
            decimal.Truncate(row.Amount).ToString(CultureInfo.InvariantCulture));
}

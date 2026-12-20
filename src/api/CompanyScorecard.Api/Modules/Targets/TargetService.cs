using System.Globalization;
using CompanyScorecard.Api.Data;
using CompanyScorecard.Api.Data.Entities;
using CompanyScorecard.Api.Modules.Identity;
using Microsoft.EntityFrameworkCore;

namespace CompanyScorecard.Api.Modules.Targets;

public sealed record TargetView(Guid Id, string Period, string Amount);

public sealed record TargetChangeView(string ActorName, string ChangedOn, string ChangedAt, string OldAmount);

public sealed record TargetFailure(int Status, string Code, string Title);

public sealed class TargetOutcome
{
    public TargetView? Target { get; private init; }
    public TargetFailure? Failure { get; private init; }
    public int Status { get; private init; }

    public static TargetOutcome Ok(TargetView target) => new() { Target = target, Status = 200 };
    public static TargetOutcome Fail(int status, string code, string title) =>
        new() { Failure = new TargetFailure(status, code, title), Status = status };
    public static TargetOutcome StatusOnly(int status) => new() { Status = status };
}

public sealed class TargetHistoryOutcome
{
    public IReadOnlyList<TargetChangeView>? Changes { get; private init; }
    public int Status { get; private init; }

    public static TargetHistoryOutcome Ok(IReadOnlyList<TargetChangeView> changes) =>
        new() { Changes = changes, Status = 200 };
    public static TargetHistoryOutcome StatusOnly(int status) => new() { Status = status };
}

public sealed class TargetService(AppDbContext db, TimeProvider clock)
{
    public async Task<IReadOnlyList<TargetView>> ListAsync(CancellationToken cancellationToken)
    {
        var rows = await db.Targets.ToListAsync(cancellationToken);
        return rows
            .OrderByDescending(row => row.Period, StringComparer.Ordinal)
            .Select(ToView)
            .ToArray();
    }

    public async Task<TargetHistoryOutcome> HistoryAsync(Guid id, CancellationToken cancellationToken)
    {
        var exists = await db.Targets.AnyAsync(target => target.Id == id, cancellationToken);
        if (!exists)
        {
            return TargetHistoryOutcome.StatusOnly(404);
        }

        var rows = await db.TargetChanges.Where(change => change.TargetId == id).ToListAsync(cancellationToken);
        return TargetHistoryOutcome.Ok(
            rows
                .OrderByDescending(change => change.ChangedAtUtc)
                .Select(ToChangeView)
                .ToArray());
    }

    public async Task<TargetOutcome> CreateAsync(
        MemberRole role,
        Guid organizationId,
        string actorName,
        string? period,
        string? amount,
        CancellationToken cancellationToken)
    {
        if (!CanWrite(role))
        {
            return TargetOutcome.StatusOnly(403);
        }

        if (!TryPeriod(period, out var normalizedPeriod, out var periodFailure))
        {
            return periodFailure;
        }

        if (!TryAmount(amount, out var parsed, out var amountFailure))
        {
            return amountFailure;
        }

        if (await db.Targets.AnyAsync(target => target.Period == normalizedPeriod, cancellationToken))
        {
            return TargetOutcome.Fail(422, "PERIOD_TAKEN", "Bu ay için hedef zaten var.");
        }

        var row = new Target
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            Period = normalizedPeriod,
            Amount = parsed
        };

        var transaction = db.Database.CurrentTransaction;
        if (transaction is null && db.Database.IsRelational())
        {
            transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        }

        if (transaction is not null)
        {
            await transaction.CreateSavepointAsync("target_create", cancellationToken);
        }

        try
        {
            db.Targets.Add(row);
            await db.SaveChangesAsync(cancellationToken);
            if (transaction is not null && db.Database.CurrentTransaction == transaction)
            {
                await transaction.CommitAsync(cancellationToken);
            }
        }
        catch (DbUpdateException exception) when (IsUniqueViolation(exception))
        {
            if (transaction is not null)
            {
                await transaction.RollbackToSavepointAsync("target_create", cancellationToken);
            }

            db.ChangeTracker.Clear();
            return TargetOutcome.Fail(422, "PERIOD_TAKEN", "Bu ay için hedef zaten var.");
        }

        return TargetOutcome.Ok(ToView(row));
    }

    public async Task<TargetOutcome> UpdateAsync(
        MemberRole role,
        Guid id,
        string actorName,
        string? amount,
        CancellationToken cancellationToken)
    {
        if (!CanWrite(role))
        {
            return TargetOutcome.StatusOnly(403);
        }

        if (!TryAmount(amount, out var parsed, out var amountFailure))
        {
            return amountFailure;
        }

        var row = await db.Targets.SingleOrDefaultAsync(target => target.Id == id, cancellationToken);
        if (row is null)
        {
            return TargetOutcome.StatusOnly(404);
        }

        if (row.Amount == parsed)
        {
            return TargetOutcome.Ok(ToView(row));
        }

        db.TargetChanges.Add(new TargetChange
        {
            Id = Guid.NewGuid(),
            OrganizationId = row.OrganizationId,
            TargetId = row.Id,
            ActorName = actorName,
            OldAmount = row.Amount,
            ChangedAtUtc = clock.GetUtcNow().UtcDateTime
        });
        row.Amount = parsed;
        await db.SaveChangesAsync(cancellationToken);
        return TargetOutcome.Ok(ToView(row));
    }

    private static bool CanWrite(MemberRole role) => role is MemberRole.Owner;

    private static bool TryPeriod(string? period, out string normalized, out TargetOutcome failure)
    {
        normalized = (period ?? "").Trim();
        if (normalized.Length != 7
            || normalized[4] != '-'
            || !int.TryParse(normalized[..4], NumberStyles.None, CultureInfo.InvariantCulture, out _)
            || !int.TryParse(normalized[5..], NumberStyles.None, CultureInfo.InvariantCulture, out var month)
            || month is < 1 or > 12)
        {
            failure = TargetOutcome.Fail(422, "PERIOD_INVALID", "Dönem YYYY-MM olmalı.");
            return false;
        }

        failure = TargetOutcome.Ok(new TargetView(Guid.Empty, "", ""));
        return true;
    }

    private static bool TryAmount(string? amount, out decimal parsed, out TargetOutcome failure)
    {
        parsed = 0;
        var raw = (amount ?? "").Trim().Replace(" ", "", StringComparison.Ordinal);
        if (raw.Contains(',', StringComparison.Ordinal))
        {
            failure = TargetOutcome.Fail(422, "AMOUNT_INVALID", "Tutar kuruşsuz tam sayı olmalı.");
            return false;
        }

        if (raw.Contains('.', StringComparison.Ordinal))
        {
            var parts = raw.Split('.');
            if (parts.Length < 2 || parts[0].Length is 0 or > 3 || parts.Skip(1).Any(part => part.Length != 3 || !part.All(char.IsDigit)))
            {
                failure = TargetOutcome.Fail(422, "AMOUNT_INVALID", "Tutar kuruşsuz tam sayı olmalı.");
                return false;
            }

            raw = string.Concat(parts);
        }

        if (!decimal.TryParse(raw, NumberStyles.None, CultureInfo.InvariantCulture, out parsed)
            || parsed != decimal.Truncate(parsed)
            || parsed < 1
            || parsed > 999_999_999)
        {
            failure = TargetOutcome.Fail(422, "AMOUNT_INVALID", "Tutar 1 ile 999999999 arasında olmalı.");
            return false;
        }

        failure = TargetOutcome.Ok(new TargetView(Guid.Empty, "", ""));
        return true;
    }

    private static TargetView ToView(Target row) =>
        new(
            row.Id,
            row.Period,
            decimal.Truncate(row.Amount).ToString(CultureInfo.InvariantCulture));

    private TargetChangeView ToChangeView(TargetChange row)
    {
        var local = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(row.ChangedAtUtc, DateTimeKind.Utc), Istanbul());
        return new TargetChangeView(
            row.ActorName,
            local.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            local.ToString("HH:mm", CultureInfo.InvariantCulture),
            decimal.Truncate(row.OldAmount).ToString(CultureInfo.InvariantCulture));
    }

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

    private static bool IsUniqueViolation(DbUpdateException exception)
    {
        for (var inner = exception.InnerException; inner is not null; inner = inner.InnerException)
        {
            var text = inner.Message;
            if (text.Contains("23505", StringComparison.Ordinal)
                || text.Contains("unique", StringComparison.OrdinalIgnoreCase)
                || text.Contains("duplicate", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return exception.Message.Contains("unique", StringComparison.OrdinalIgnoreCase)
            || exception.Message.Contains("duplicate", StringComparison.OrdinalIgnoreCase);
    }
}

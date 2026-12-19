using System.Globalization;
using CompanyScorecard.Api.Data;
using CompanyScorecard.Api.Data.Entities;
using CompanyScorecard.Api.Modules.Customers;
using CompanyScorecard.Api.Modules.Identity;
using Microsoft.EntityFrameworkCore;

namespace CompanyScorecard.Api.Modules.Jobs;

public sealed record JobView(
    Guid Id,
    Guid CustomerId,
    Guid? QuoteId,
    string? QuoteNumber,
    string Number,
    string CustomerName,
    string Amount,
    string Status);

public sealed record RevenueLineView(
    string Period,
    string Amount,
    string Status,
    string? CollectedOn,
    string? Note,
    bool Overdue);

public sealed record AllocationLineInput(string? Period, string? Amount);

public sealed record AllocationInput(
    string? Template,
    string? StartPeriod,
    int? InstallmentCount,
    string? EndPeriod,
    IReadOnlyList<AllocationLineInput>? Lines);

public sealed record JobFailure(int Status, string Code, string Title);

public sealed class JobOutcome
{
    public JobView? Job { get; private init; }
    public JobFailure? Failure { get; private init; }
    public int Status { get; private init; }

    public static JobOutcome Ok(JobView job) => new() { Job = job, Status = 200 };
    public static JobOutcome Fail(int status, string code, string title) =>
        new() { Failure = new JobFailure(status, code, title), Status = status };
    public static JobOutcome StatusOnly(int status) => new() { Status = status };
}

public sealed class LineOutcome
{
    public RevenueLineView? Line { get; private init; }
    public JobFailure? Failure { get; private init; }
    public int Status { get; private init; }

    public static LineOutcome Ok(RevenueLineView line) => new() { Line = line, Status = 200 };
    public static LineOutcome Fail(int status, string code, string title) =>
        new() { Failure = new JobFailure(status, code, title), Status = status };
    public static LineOutcome StatusOnly(int status) => new() { Status = status };
}

public sealed class JobService(AppDbContext db, CustomerService customers, TimeProvider clock)
{
    public const string Active = "AKTİF";
    public const string Completed = "TAMAMLANDI";
    public const string Cancelled = "İPTAL";
    public const string Waiting = "BEKLIYOR";
    public const string Collected = "TAHSIL_EDILDI";
    public const string OneShot = "oneshot";
    public const string Equal = "equal";
    public const string Monthly = "monthly";
    public const string Manual = "manual";

    public async Task<IReadOnlyList<JobView>> ListAsync(CancellationToken cancellationToken)
    {
        var jobs = await db.Jobs.ToListAsync(cancellationToken);
        var names = await customers.NamesByIdAsync(cancellationToken);
        return jobs
            .OrderByDescending(job => job.CreatedAtUtc)
            .Select(job => ToView(job, names))
            .ToArray();
    }

    public async Task<IReadOnlyList<RevenueLineView>?> ListLinesAsync(Guid id, CancellationToken cancellationToken)
    {
        var job = await db.Jobs.SingleOrDefaultAsync(row => row.Id == id, cancellationToken);
        if (job is null)
        {
            return null;
        }

        var lines = await db.RevenueLines.Where(line => line.JobId == id).ToListAsync(cancellationToken);
        var today = Today();
        return lines
            .OrderBy(line => line.Period, StringComparer.Ordinal)
            .Select(line => ToLineView(line, today))
            .ToArray();
    }

    public async Task<LineOutcome> CollectAsync(
        MemberRole role,
        Guid jobId,
        string period,
        string? collectedOn,
        string? note,
        CancellationToken cancellationToken)
    {
        if (!CanCollect(role))
        {
            return LineOutcome.StatusOnly(403);
        }

        var job = await db.Jobs.SingleOrDefaultAsync(row => row.Id == jobId, cancellationToken);
        if (job is null)
        {
            return LineOutcome.StatusOnly(404);
        }

        if (job.Status == Cancelled)
        {
            return LineOutcome.Fail(422, "JOB_CANCELLED", "İptal işte tahsil edilemez.");
        }

        if (job.Status is not (Active or Completed))
        {
            return LineOutcome.Fail(422, "JOB_NOT_COLLECTABLE", "Bu işte tahsil edilemez.");
        }

        if (!TryCollectedOn(collectedOn, out var day, out var dateFailure))
        {
            return dateFailure;
        }

        if (!TryNote(note, out var trimmedNote, out var noteFailure))
        {
            return noteFailure;
        }

        var line = await db.RevenueLines.SingleOrDefaultAsync(
            row => row.JobId == jobId && row.Period == period,
            cancellationToken);
        if (line is null)
        {
            return LineOutcome.StatusOnly(404);
        }

        var updated = await MarkCollectedAsync(line, day, trimmedNote, cancellationToken);
        if (!updated)
        {
            return LineOutcome.Fail(422, "LINE_NOT_WAITING", "Satır tahsil edilemez.");
        }

        return LineOutcome.Ok(ToLineView(line, Today()));
    }

    public async Task<LineOutcome> UndoCollectAsync(
        MemberRole role,
        Guid jobId,
        string period,
        CancellationToken cancellationToken)
    {
        if (!CanCollect(role))
        {
            return LineOutcome.StatusOnly(403);
        }

        var job = await db.Jobs.SingleOrDefaultAsync(row => row.Id == jobId, cancellationToken);
        if (job is null)
        {
            return LineOutcome.StatusOnly(404);
        }

        if (job.Status == Cancelled)
        {
            return LineOutcome.Fail(422, "JOB_CANCELLED", "İptal işte tahsil geri alınamaz.");
        }

        var line = await db.RevenueLines.SingleOrDefaultAsync(
            row => row.JobId == jobId && row.Period == period,
            cancellationToken);
        if (line is null)
        {
            return LineOutcome.StatusOnly(404);
        }

        var updated = await MarkWaitingAsync(line, cancellationToken);
        if (!updated)
        {
            return LineOutcome.Fail(422, "LINE_NOT_COLLECTED", "Satır geri alınamaz.");
        }

        return LineOutcome.Ok(ToLineView(line, Today()));
    }

    public async Task<JobOutcome> CreateAsync(
        MemberRole role,
        Guid organizationId,
        Guid? customerId,
        string? amount,
        AllocationInput allocation,
        CancellationToken cancellationToken)
    {
        if (!CanWrite(role))
        {
            return JobOutcome.StatusOnly(403);
        }

        if (customerId is null || !await customers.ExistsAsync(customerId.Value, cancellationToken))
        {
            return JobOutcome.Fail(422, "CUSTOMER_REQUIRED", "Müşteri gerekli.");
        }

        if (!TryAmount(amount, out var parsed, out var amountFailure))
        {
            return amountFailure;
        }

        return await OpenAsync(organizationId, customerId.Value, null, null, parsed, allocation, cancellationToken);
    }

    public async Task<JobOutcome> OpenFromWonQuoteAsync(
        Guid organizationId,
        Guid customerId,
        Guid quoteId,
        string quoteNumber,
        decimal amount,
        AllocationInput allocation,
        CancellationToken cancellationToken)
    {
        if (!await customers.ExistsAsync(customerId, cancellationToken))
        {
            return JobOutcome.Fail(422, "CUSTOMER_REQUIRED", "Müşteri gerekli.");
        }

        var taken = await db.Jobs.AnyAsync(job => job.QuoteId == quoteId, cancellationToken);
        if (taken)
        {
            return JobOutcome.Fail(422, "QUOTE_ALREADY_WON", "Bu teklif zaten kazanıldı.");
        }

        return await OpenAsync(organizationId, customerId, quoteId, quoteNumber, amount, allocation, cancellationToken);
    }

    public async Task<JobOutcome> CompleteAsync(MemberRole role, Guid id, CancellationToken cancellationToken) =>
        await CloseAsync(role, id, Completed, cancellationToken);

    public async Task<JobOutcome> CancelAsync(MemberRole role, Guid id, CancellationToken cancellationToken) =>
        await CloseAsync(role, id, Cancelled, cancellationToken);

    private async Task<JobOutcome> CloseAsync(
        MemberRole role,
        Guid id,
        string status,
        CancellationToken cancellationToken)
    {
        if (!CanWrite(role))
        {
            return JobOutcome.StatusOnly(403);
        }

        var job = await db.Jobs.SingleOrDefaultAsync(row => row.Id == id, cancellationToken);
        if (job is null)
        {
            return JobOutcome.StatusOnly(404);
        }

        if (job.Status != Active)
        {
            return JobOutcome.Fail(422, "JOB_CLOSED", "Kapanmış iş yeniden açılmaz.");
        }

        job.Status = status;
        await db.SaveChangesAsync(cancellationToken);
        return JobOutcome.Ok(await ViewAsync(job, cancellationToken));
    }

    private async Task<JobOutcome> OpenAsync(
        Guid organizationId,
        Guid customerId,
        Guid? quoteId,
        string? quoteNumber,
        decimal amount,
        AllocationInput allocation,
        CancellationToken cancellationToken)
    {
        if (!TryAllocate(amount, allocation, out var lines, out var failure))
        {
            return failure;
        }

        var job = new Job
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            CustomerId = customerId,
            QuoteId = quoteId,
            QuoteNumber = quoteNumber,
            Number = await NextNumberAsync(cancellationToken),
            Amount = amount,
            Status = Active,
            CreatedAtUtc = clock.GetUtcNow().UtcDateTime
        };
        db.Jobs.Add(job);
        foreach (var line in lines)
        {
            db.RevenueLines.Add(new RevenueLine
            {
                Id = Guid.NewGuid(),
                OrganizationId = organizationId,
                JobId = job.Id,
                Period = line.Period,
                Amount = line.Amount,
                Status = Waiting
            });
        }

        var transaction = db.Database.CurrentTransaction;
        if (transaction is not null)
        {
            await transaction.CreateSavepointAsync("job_open", cancellationToken);
        }

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (IsUniqueViolation(ex))
        {
            if (transaction is not null)
            {
                await transaction.RollbackToSavepointAsync("job_open", cancellationToken);
            }

            db.Entry(job).State = EntityState.Detached;
            foreach (var entry in db.ChangeTracker.Entries<RevenueLine>().Where(row => row.Entity.JobId == job.Id))
            {
                entry.State = EntityState.Detached;
            }

            if (IsQuoteUniqueViolation(ex))
            {
                return JobOutcome.Fail(422, "QUOTE_ALREADY_WON", "Bu teklif zaten kazanıldı.");
            }

            job.Id = Guid.NewGuid();
            job.Number = await NextNumberAsync(cancellationToken);
            db.Jobs.Add(job);
            foreach (var line in lines)
            {
                db.RevenueLines.Add(new RevenueLine
                {
                    Id = Guid.NewGuid(),
                    OrganizationId = organizationId,
                    JobId = job.Id,
                    Period = line.Period,
                    Amount = line.Amount,
                    Status = Waiting
                });
            }

            await db.SaveChangesAsync(cancellationToken);
        }

        return JobOutcome.Ok(await ViewAsync(job, cancellationToken));
    }

    private bool TryAllocate(
        decimal amount,
        AllocationInput allocation,
        out List<(string Period, decimal Amount)> lines,
        out JobOutcome failure)
    {
        lines = [];
        var template = allocation.Template?.Trim() ?? "";
        if (template is not (OneShot or Equal or Monthly or Manual))
        {
            failure = JobOutcome.Fail(422, "ALLOCATION_REQUIRED", "Dağıtım şablonu gerekli.");
            return false;
        }

        if (!TryStartPeriod(allocation.StartPeriod, out var start, out failure))
        {
            return false;
        }

        if (template == OneShot)
        {
            lines.Add((start, amount));
            failure = JobOutcome.Ok(EmptyView());
            return true;
        }

        if (template == Equal)
        {
            var count = allocation.InstallmentCount ?? 0;
            if (count is < 2 or > 36)
            {
                failure = JobOutcome.Fail(422, "ALLOCATION_INVALID", "Taksit sayısı 2 ile 36 arasında olmalı.");
                return false;
            }

            lines.AddRange(Split(amount, start, count));
            failure = JobOutcome.Ok(EmptyView());
            return true;
        }

        if (template == Monthly)
        {
            if (!TryPeriod(allocation.EndPeriod, out var end))
            {
                failure = JobOutcome.Fail(422, "PERIOD_INVALID", "Bitiş dönemi gerekli.");
                return false;
            }

            if (string.CompareOrdinal(end, start) < 0)
            {
                failure = JobOutcome.Fail(422, "PERIOD_INVALID", "Bitiş dönemi başlangıçtan önce olamaz.");
                return false;
            }

            var months = MonthCount(start, end);
            if (months > 36)
            {
                failure = JobOutcome.Fail(422, "ALLOCATION_INVALID", "Aylık dağıtım en çok 36 ay sürebilir.");
                return false;
            }

            lines.AddRange(Split(amount, start, months));
            failure = JobOutcome.Ok(EmptyView());
            return true;
        }

        var rows = allocation.Lines ?? [];
        if (rows.Count == 0)
        {
            failure = JobOutcome.Fail(422, "ALLOCATION_INVALID", "Elle plan satır ister.");
            return false;
        }

        var seen = new HashSet<string>(StringComparer.Ordinal);
        decimal sum = 0;
        foreach (var row in rows)
        {
            if (!TryPeriod(row.Period, out var period))
            {
                failure = JobOutcome.Fail(422, "PERIOD_INVALID", "Dönem YYYY-MM olmalı.");
                return false;
            }

            if (!seen.Add(period))
            {
                failure = JobOutcome.Fail(422, "ALLOCATION_INVALID", "Aynı dönem iki satır olamaz.");
                return false;
            }

            if (!TryAmount(row.Amount, out var lineAmount, out failure))
            {
                return false;
            }

            sum += lineAmount;
            lines.Add((period, lineAmount));
        }

        if (sum != amount)
        {
            failure = JobOutcome.Fail(422, "ALLOCATION_INVALID", "Satır toplamı sözleşme tutarına eşit olmalı.");
            return false;
        }

        failure = JobOutcome.Ok(EmptyView());
        return true;
    }

    private bool TryStartPeriod(string? raw, out string period, out JobOutcome failure)
    {
        var trimmed = raw?.Trim() ?? "";
        if (trimmed.Length == 0)
        {
            period = CurrentPeriod();
            failure = JobOutcome.Ok(EmptyView());
            return true;
        }

        if (!TryPeriod(trimmed, out period))
        {
            failure = JobOutcome.Fail(422, "PERIOD_INVALID", "Dönem YYYY-MM olmalı.");
            return false;
        }

        failure = JobOutcome.Ok(EmptyView());
        return true;
    }

    private static IEnumerable<(string Period, decimal Amount)> Split(decimal amount, string start, int count)
    {
        var total = decimal.ToInt32(decimal.Truncate(amount));
        var share = total / count;
        var remainder = total % count;
        for (var i = 0; i < count; i++)
        {
            var lineAmount = i == count - 1 ? share + remainder : share;
            yield return (AddMonths(start, i), lineAmount);
        }
    }

    private async Task<string> NextNumberAsync(CancellationToken cancellationToken)
    {
        var existing = await db.Jobs.Select(job => job.Number).ToListAsync(cancellationToken);
        var max = existing
            .Where(number => number.StartsWith("İŞ-", StringComparison.Ordinal))
            .Select(number => int.TryParse(number[3..], out var value) ? value : 0)
            .DefaultIfEmpty(0)
            .Max();
        return $"İŞ-{(max + 1).ToString("000", CultureInfo.InvariantCulture)}";
    }

    private async Task<JobView> ViewAsync(Job job, CancellationToken cancellationToken)
    {
        var names = new Dictionary<Guid, string>();
        var customerName = await customers.NameAsync(job.CustomerId, cancellationToken);
        if (customerName is not null)
        {
            names[job.CustomerId] = customerName;
        }

        return ToView(job, names);
    }

    private static JobView ToView(Job job, IReadOnlyDictionary<Guid, string> names)
    {
        names.TryGetValue(job.CustomerId, out var customerName);
        return new JobView(
            job.Id,
            job.CustomerId,
            job.QuoteId,
            job.QuoteNumber,
            job.Number,
            customerName ?? "",
            FormatAmount(job.Amount),
            job.Status);
    }

    private string CurrentPeriod()
    {
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(clock.GetUtcNow().UtcDateTime, Istanbul()));
        return $"{today.Year.ToString("0000", CultureInfo.InvariantCulture)}-{today.Month.ToString("00", CultureInfo.InvariantCulture)}";
    }

    private static bool TryPeriod(string? raw, out string period)
    {
        period = "";
        var trimmed = raw?.Trim() ?? "";
        if (trimmed.Length != 7 || trimmed[4] != '-')
        {
            return false;
        }

        if (!int.TryParse(trimmed[..4], NumberStyles.None, CultureInfo.InvariantCulture, out var year)
            || !int.TryParse(trimmed[5..], NumberStyles.None, CultureInfo.InvariantCulture, out var month)
            || month is < 1 or > 12)
        {
            return false;
        }

        period = $"{year.ToString("0000", CultureInfo.InvariantCulture)}-{month.ToString("00", CultureInfo.InvariantCulture)}";
        return year is >= 1 and <= 9999;
    }

    private static int MonthCount(string start, string end)
    {
        var startYear = int.Parse(start[..4], CultureInfo.InvariantCulture);
        var startMonth = int.Parse(start[5..], CultureInfo.InvariantCulture);
        var endYear = int.Parse(end[..4], CultureInfo.InvariantCulture);
        var endMonth = int.Parse(end[5..], CultureInfo.InvariantCulture);
        return ((endYear - startYear) * 12) + (endMonth - startMonth) + 1;
    }

    private static string AddMonths(string period, int add)
    {
        var year = int.Parse(period[..4], CultureInfo.InvariantCulture);
        var month = int.Parse(period[5..], CultureInfo.InvariantCulture) + add;
        year += (month - 1) / 12;
        month = ((month - 1) % 12) + 1;
        return $"{year.ToString("0000", CultureInfo.InvariantCulture)}-{month.ToString("00", CultureInfo.InvariantCulture)}";
    }

    private static bool TryAmount(string? amount, out decimal parsed, out JobOutcome failure)
    {
        parsed = 0;
        var raw = (amount ?? "").Trim().Replace(" ", "", StringComparison.Ordinal);
        if (raw.Contains(',', StringComparison.Ordinal))
        {
            failure = JobOutcome.Fail(422, "AMOUNT_INVALID", "Tutar kuruşsuz tam sayı olmalı.");
            return false;
        }

        if (raw.Contains('.', StringComparison.Ordinal))
        {
            var parts = raw.Split('.');
            if (parts.Length < 2 || parts[0].Length is 0 or > 3 || parts.Skip(1).Any(part => part.Length != 3 || !part.All(char.IsDigit)))
            {
                failure = JobOutcome.Fail(422, "AMOUNT_INVALID", "Tutar kuruşsuz tam sayı olmalı.");
                return false;
            }

            raw = string.Concat(parts);
        }

        if (!decimal.TryParse(raw, NumberStyles.None, CultureInfo.InvariantCulture, out parsed)
            || parsed != decimal.Truncate(parsed)
            || parsed < 1
            || parsed > 999_999_999)
        {
            failure = JobOutcome.Fail(422, "AMOUNT_INVALID", "Tutar 1 ile 999999999 arasında olmalı.");
            return false;
        }

        failure = JobOutcome.Ok(EmptyView());
        return true;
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

    private async Task<bool> MarkCollectedAsync(
        RevenueLine line,
        DateOnly day,
        string? note,
        CancellationToken cancellationToken)
    {
        try
        {
            var rows = await db.RevenueLines
                .Where(row => row.Id == line.Id && row.Status == Waiting)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(row => row.Status, Collected)
                        .SetProperty(row => row.CollectedOn, day)
                        .SetProperty(row => row.Note, note),
                    cancellationToken);
            if (rows == 0)
            {
                return false;
            }

            await db.Entry(line).ReloadAsync(cancellationToken);
            return true;
        }
        catch (InvalidOperationException)
        {
            await db.Entry(line).ReloadAsync(cancellationToken);
            if (line.Status != Waiting)
            {
                return false;
            }

            line.Status = Collected;
            line.CollectedOn = day;
            line.Note = note;
            await db.SaveChangesAsync(cancellationToken);
            return true;
        }
    }

    private async Task<bool> MarkWaitingAsync(RevenueLine line, CancellationToken cancellationToken)
    {
        try
        {
            var rows = await db.RevenueLines
                .Where(row => row.Id == line.Id && row.Status == Collected)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(row => row.Status, Waiting)
                        .SetProperty(row => row.CollectedOn, (DateOnly?)null)
                        .SetProperty(row => row.Note, (string?)null),
                    cancellationToken);
            if (rows == 0)
            {
                return false;
            }

            await db.Entry(line).ReloadAsync(cancellationToken);
            return true;
        }
        catch (InvalidOperationException)
        {
            await db.Entry(line).ReloadAsync(cancellationToken);
            if (line.Status != Collected)
            {
                return false;
            }

            line.Status = Waiting;
            line.CollectedOn = null;
            line.Note = null;
            await db.SaveChangesAsync(cancellationToken);
            return true;
        }
    }

    private bool TryCollectedOn(string? collectedOn, out DateOnly day, out LineOutcome failure)
    {
        var today = Today();
        if (string.IsNullOrWhiteSpace(collectedOn))
        {
            day = today;
            failure = LineOutcome.Ok(EmptyLine());
            return true;
        }

        if (!DateOnly.TryParseExact(collectedOn.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out day))
        {
            failure = LineOutcome.Fail(422, "DATE_INVALID", "Tahsil tarihi geçersiz.");
            return false;
        }

        if (day > today)
        {
            failure = LineOutcome.Fail(422, "DATE_FUTURE", "Tahsil tarihi bugünden sonra olamaz.");
            return false;
        }

        failure = LineOutcome.Ok(EmptyLine());
        return true;
    }

    private static bool TryNote(string? note, out string? trimmed, out LineOutcome failure)
    {
        trimmed = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        if (trimmed is { Length: > 200 })
        {
            failure = LineOutcome.Fail(422, "NOTE_INVALID", "Not en çok 200 karakter olabilir.");
            return false;
        }

        failure = LineOutcome.Ok(EmptyLine());
        return true;
    }

    private DateOnly Today() =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(clock.GetUtcNow().UtcDateTime, Istanbul()));

    private RevenueLineView ToLineView(RevenueLine line, DateOnly today)
    {
        var month = today.ToString("yyyy-MM", CultureInfo.InvariantCulture);
        var overdue = line.Status == Waiting && string.CompareOrdinal(line.Period, month) < 0;
        return new RevenueLineView(
            line.Period,
            FormatAmount(line.Amount),
            line.Status,
            line.CollectedOn?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            line.Note,
            overdue);
    }

    private static RevenueLineView EmptyLine() => new("", "", "", null, null, false);

    private static bool CanWrite(MemberRole role) => role is MemberRole.Owner or MemberRole.Sales;

    private static bool CanCollect(MemberRole role) => role is MemberRole.Owner or MemberRole.Finance;

    public static string FormatAmount(decimal amount) =>
        decimal.Truncate(amount).ToString(CultureInfo.InvariantCulture);

    private static JobView EmptyView() => new(Guid.Empty, Guid.Empty, null, null, "", "", "", "");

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

    private static bool IsQuoteUniqueViolation(DbUpdateException exception)
    {
        for (var inner = exception.InnerException; inner is not null; inner = inner.InnerException)
        {
            if (inner.Message.Contains("IX_Jobs_QuoteId", StringComparison.OrdinalIgnoreCase)
                || inner.Message.Contains("QuoteId", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return exception.Message.Contains("IX_Jobs_QuoteId", StringComparison.OrdinalIgnoreCase)
            || exception.Message.Contains("QuoteId", StringComparison.OrdinalIgnoreCase);
    }
}

using System.Globalization;
using CompanyScorecard.Api.Data;
using CompanyScorecard.Api.Data.Entities;
using CompanyScorecard.Api.Modules.Customers;
using CompanyScorecard.Api.Modules.Jobs;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace CompanyScorecard.Api.Modules.Quotes;

public sealed record QuoteView(
    Guid Id,
    Guid CustomerId,
    string Number,
    string CustomerName,
    string Title,
    string Amount,
    string Status,
    string OwnerName,
    int AgeDays,
    string ValidUntil,
    string ScopeNote);

public sealed record QuoteRevisionView(int Version, string Amount, string ScopeNote, bool Current);

public sealed record QuoteFailure(int Status, string Code, string Title);

public sealed class QuoteOutcome
{
    public QuoteView? Quote { get; private init; }
    public QuoteFailure? Failure { get; private init; }
    public int Status { get; private init; }

    public static QuoteOutcome Ok(QuoteView quote) => new() { Quote = quote, Status = 200 };
    public static QuoteOutcome Fail(int status, string code, string title) =>
        new() { Failure = new QuoteFailure(status, code, title), Status = status };
    public static QuoteOutcome StatusOnly(int status) => new() { Status = status };
}

public sealed class QuoteService(AppDbContext db, CustomerService customers, JobService jobs, TimeProvider clock)
{
    public const string Draft = "TASLAK";
    public const string Sent = "GÖNDERİLDİ";
    public const string Revising = "REVİZYONDA";
    public const string Won = "KAZANILDI";
    public const string Lost = "KAYBEDİLDİ";
    public const string Withdrawn = "VAZGEÇİLDİ";

    private static readonly HashSet<string> LossReasons = ["fiyat", "rakip", "zamanlama", "diğer"];
    private static readonly HashSet<string> OpenStatuses = [Draft, Sent, Revising];

    public async Task<IReadOnlyList<QuoteView>> ListOpenAsync(CancellationToken cancellationToken)
    {
        var quotes = await db.Quotes.ToListAsync(cancellationToken);
        var revisions = await db.QuoteRevisions.ToListAsync(cancellationToken);
        var names = await customers.NamesByIdAsync(cancellationToken);
        var today = Today();

        return quotes
            .Where(quote => OpenStatuses.Contains(quote.Status))
            .OrderByDescending(quote => quote.CreatedAtUtc)
            .Select(quote => ToView(quote, revisions, names, today))
            .ToArray();
    }

    public async Task<QuoteOutcome> CreateAsync(
        MemberRole role,
        Guid organizationId,
        string ownerName,
        Guid? customerId,
        string? title,
        string? amount,
        string? validUntil,
        string? scopeNote,
        CancellationToken cancellationToken)
    {
        if (!CanWrite(role))
        {
            return QuoteOutcome.StatusOnly(403);
        }

        if (!TryDraft(title, amount, validUntil, scopeNote, out var draft, out var failure))
        {
            return failure;
        }

        if (customerId is null || !await customers.ExistsAsync(customerId.Value, cancellationToken))
        {
            return QuoteOutcome.Fail(422, "CUSTOMER_REQUIRED", "Müşteri gerekli.");
        }

        var quote = new Quote
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            CustomerId = customerId.Value,
            Number = await NextNumberAsync(cancellationToken),
            Title = draft.Title,
            ValidUntil = draft.ValidUntil,
            Status = Draft,
            OwnerName = ownerName,
            CreatedAtUtc = clock.GetUtcNow().UtcDateTime,
            DraftAmount = draft.Amount,
            DraftScopeNote = draft.ScopeNote
        };
        db.Quotes.Add(quote);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (IsUniqueViolation(ex))
        {
            db.Entry(quote).State = EntityState.Detached;
            quote.Number = await NextNumberAsync(cancellationToken);
            db.Quotes.Add(quote);
            await db.SaveChangesAsync(cancellationToken);
        }

        return QuoteOutcome.Ok(await ViewAsync(quote, cancellationToken));
    }

    public async Task<QuoteOutcome> UpdateDraftAsync(
        MemberRole role,
        Guid id,
        Guid? customerId,
        string? title,
        string? amount,
        string? validUntil,
        string? scopeNote,
        CancellationToken cancellationToken)
    {
        if (!CanWrite(role))
        {
            return QuoteOutcome.StatusOnly(403);
        }

        if (!TryDraft(title, amount, validUntil, scopeNote, out var draft, out var failure))
        {
            return failure;
        }

        var quote = await db.Quotes.SingleOrDefaultAsync(row => row.Id == id, cancellationToken);
        if (quote is null)
        {
            return QuoteOutcome.StatusOnly(404);
        }

        if (quote.Status != Draft)
        {
            return QuoteOutcome.Fail(422, "QUOTE_NOT_DRAFT", "Yalnız taslak değiştirilir.");
        }

        if (customerId is null || !await customers.ExistsAsync(customerId.Value, cancellationToken))
        {
            return QuoteOutcome.Fail(422, "CUSTOMER_REQUIRED", "Müşteri gerekli.");
        }

        quote.CustomerId = customerId.Value;
        quote.Title = draft.Title;
        quote.ValidUntil = draft.ValidUntil;
        quote.DraftAmount = draft.Amount;
        quote.DraftScopeNote = draft.ScopeNote;
        await db.SaveChangesAsync(cancellationToken);
        return QuoteOutcome.Ok(await ViewAsync(quote, cancellationToken));
    }

    public async Task<QuoteOutcome> SendAsync(MemberRole role, Guid id, CancellationToken cancellationToken)
    {
        if (!CanWrite(role))
        {
            return QuoteOutcome.StatusOnly(403);
        }

        var quote = await db.Quotes.SingleOrDefaultAsync(row => row.Id == id, cancellationToken);
        if (quote is null)
        {
            return QuoteOutcome.StatusOnly(404);
        }

        if (quote.Status is not (Draft or Revising))
        {
            return QuoteOutcome.Fail(422, "QUOTE_NOT_SENDABLE", "Bu teklif gönderilemez.");
        }

        if (quote.ValidUntil < Today())
        {
            return QuoteOutcome.Fail(422, "VALIDITY_PAST", "Geçerlilik bugünden önce olamaz.");
        }

        if (quote.Status == Draft)
        {
            db.QuoteRevisions.Add(new QuoteRevision
            {
                Id = Guid.NewGuid(),
                OrganizationId = quote.OrganizationId,
                QuoteId = quote.Id,
                Version = 0,
                Amount = quote.DraftAmount,
                ScopeNote = quote.DraftScopeNote,
                CreatedAtUtc = clock.GetUtcNow().UtcDateTime
            });
        }

        quote.Status = Sent;
        await db.SaveChangesAsync(cancellationToken);
        return QuoteOutcome.Ok(await ViewAsync(quote, cancellationToken));
    }

    public async Task<QuoteOutcome> ReviseAsync(
        MemberRole role,
        Guid id,
        string? amount,
        string? scopeNote,
        CancellationToken cancellationToken)
    {
        if (!CanWrite(role))
        {
            return QuoteOutcome.StatusOnly(403);
        }

        if (!TryAmount(amount, out var parsed, out var amountFailure))
        {
            return amountFailure;
        }

        if (!TryScope(scopeNote, out var note, out var scopeFailure))
        {
            return scopeFailure;
        }

        var quote = await db.Quotes.SingleOrDefaultAsync(row => row.Id == id, cancellationToken);
        if (quote is null)
        {
            return QuoteOutcome.StatusOnly(404);
        }

        if (quote.Status != Sent)
        {
            return QuoteOutcome.Fail(422, "QUOTE_NOT_SENT", "Sürüm yalnız gönderilmiş teklife eklenir.");
        }

        var versions = await db.QuoteRevisions.Where(revision => revision.QuoteId == quote.Id).ToListAsync(cancellationToken);
        var next = versions.Count == 0 ? 0 : versions.Max(revision => revision.Version) + 1;
        db.QuoteRevisions.Add(new QuoteRevision
        {
            Id = Guid.NewGuid(),
            OrganizationId = quote.OrganizationId,
            QuoteId = quote.Id,
            Version = next,
            Amount = parsed,
            ScopeNote = note,
            CreatedAtUtc = clock.GetUtcNow().UtcDateTime
        });
        quote.Status = Revising;
        await db.SaveChangesAsync(cancellationToken);
        return QuoteOutcome.Ok(await ViewAsync(quote, cancellationToken));
    }

    public async Task<QuoteOutcome> LoseAsync(MemberRole role, Guid id, string? reason, CancellationToken cancellationToken)
    {
        if (!CanWrite(role))
        {
            return QuoteOutcome.StatusOnly(403);
        }

        var quote = await db.Quotes.SingleOrDefaultAsync(row => row.Id == id, cancellationToken);
        if (quote is null)
        {
            return QuoteOutcome.StatusOnly(404);
        }

        if (quote.Status is not (Sent or Revising))
        {
            return QuoteOutcome.Fail(422, "QUOTE_NOT_LOSEABLE", "Taslak kaybedilemez.");
        }

        var code = reason?.Trim() ?? "";
        if (!LossReasons.Contains(code))
        {
            return QuoteOutcome.Fail(422, "LOSS_REASON_REQUIRED", "Kayıp nedeni gerekli.");
        }

        quote.Status = Lost;
        quote.LossReason = code;
        await db.SaveChangesAsync(cancellationToken);
        return QuoteOutcome.Ok(await ViewAsync(quote, cancellationToken));
    }

    public async Task<QuoteOutcome> WithdrawAsync(MemberRole role, Guid id, CancellationToken cancellationToken)
    {
        if (!CanWrite(role))
        {
            return QuoteOutcome.StatusOnly(403);
        }

        var quote = await db.Quotes.SingleOrDefaultAsync(row => row.Id == id, cancellationToken);
        if (quote is null)
        {
            return QuoteOutcome.StatusOnly(404);
        }

        if (!OpenStatuses.Contains(quote.Status))
        {
            return QuoteOutcome.Fail(422, "QUOTE_CLOSED", "Kapalı tekliften vazgeçilemez.");
        }

        quote.Status = Withdrawn;
        await db.SaveChangesAsync(cancellationToken);
        return QuoteOutcome.Ok(await ViewAsync(quote, cancellationToken));
    }

    public async Task<QuoteOutcome> WinAsync(
        MemberRole role,
        Guid id,
        AllocationInput allocation,
        CancellationToken cancellationToken)
    {
        if (!CanWrite(role))
        {
            return QuoteOutcome.StatusOnly(403);
        }

        var quote = await db.Quotes.SingleOrDefaultAsync(row => row.Id == id, cancellationToken);
        if (quote is null)
        {
            return QuoteOutcome.StatusOnly(404);
        }

        if (quote.Status != Sent)
        {
            return QuoteOutcome.Fail(422, "QUOTE_NOT_WINNABLE", "Yalnız gönderilmiş teklif kazanılır.");
        }

        var revisions = await db.QuoteRevisions.Where(revision => revision.QuoteId == quote.Id).ToListAsync(cancellationToken);
        var latest = revisions.OrderByDescending(revision => revision.Version).FirstOrDefault();
        var amount = latest?.Amount ?? quote.DraftAmount;

        IDbContextTransaction? transaction = null;
        if (db.Database.IsRelational())
        {
            transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        }

        try
        {
            var opened = await jobs.OpenFromWonQuoteAsync(
                quote.OrganizationId,
                quote.CustomerId,
                quote.Id,
                quote.Number,
                amount,
                allocation,
                cancellationToken);
            if (opened.Failure is not null || opened.Job is null)
            {
                if (transaction is not null)
                {
                    await transaction.RollbackAsync(cancellationToken);
                }

                return opened.Failure is null
                    ? QuoteOutcome.Fail(422, "ALLOCATION_INVALID", "Dağıtım uygulanamadı.")
                    : QuoteOutcome.Fail(opened.Failure.Status, opened.Failure.Code, opened.Failure.Title);
            }

            quote.Status = Won;
            await db.SaveChangesAsync(cancellationToken);
            if (transaction is not null)
            {
                await transaction.CommitAsync(cancellationToken);
            }

            return QuoteOutcome.Ok(await ViewAsync(quote, cancellationToken));
        }
        catch
        {
            if (transaction is not null)
            {
                await transaction.RollbackAsync(cancellationToken);
            }

            throw;
        }
        finally
        {
            if (transaction is not null)
            {
                await transaction.DisposeAsync();
            }
        }
    }

    public async Task<IReadOnlyList<QuoteRevisionView>?> ListRevisionsAsync(Guid id, CancellationToken cancellationToken)
    {
        var quote = await db.Quotes.SingleOrDefaultAsync(row => row.Id == id, cancellationToken);
        if (quote is null)
        {
            return null;
        }

        var revisions = await db.QuoteRevisions.Where(revision => revision.QuoteId == id).ToListAsync(cancellationToken);
        var current = revisions.Count == 0 ? -1 : revisions.Max(revision => revision.Version);
        return revisions
            .OrderBy(revision => revision.Version)
            .Select(revision => new QuoteRevisionView(
                revision.Version,
                FormatAmount(revision.Amount),
                revision.ScopeNote,
                revision.Version == current))
            .ToArray();
    }

    private async Task<string> NextNumberAsync(CancellationToken cancellationToken)
    {
        var year = Today().Year;
        var prefix = $"TKF-{year}-";
        var existing = await db.Quotes.Select(quote => quote.Number).ToListAsync(cancellationToken);
        var max = existing
            .Where(number => number.StartsWith(prefix, StringComparison.Ordinal))
            .Select(number => int.TryParse(number[prefix.Length..], out var value) ? value : 0)
            .DefaultIfEmpty(0)
            .Max();
        return $"{prefix}{(max + 1).ToString("000", CultureInfo.InvariantCulture)}";
    }

    private async Task<QuoteView> ViewAsync(Quote quote, CancellationToken cancellationToken)
    {
        var revisions = await db.QuoteRevisions.Where(revision => revision.QuoteId == quote.Id).ToListAsync(cancellationToken);
        var names = new Dictionary<Guid, string>();
        var customerName = await customers.NameAsync(quote.CustomerId, cancellationToken);
        if (customerName is not null)
        {
            names[quote.CustomerId] = customerName;
        }

        return ToView(quote, revisions, names, Today());
    }

    private QuoteView ToView(
        Quote quote,
        IReadOnlyList<QuoteRevision> revisions,
        IReadOnlyDictionary<Guid, string> names,
        DateOnly today)
    {
        var latest = revisions
            .Where(revision => revision.QuoteId == quote.Id)
            .OrderByDescending(revision => revision.Version)
            .FirstOrDefault();
        var amount = latest?.Amount ?? quote.DraftAmount;
        var note = latest?.ScopeNote ?? quote.DraftScopeNote;
        var created = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(quote.CreatedAtUtc, Istanbul()));
        names.TryGetValue(quote.CustomerId, out var customerName);
        return new QuoteView(
            quote.Id,
            quote.CustomerId,
            quote.Number,
            customerName ?? "",
            quote.Title,
            FormatAmount(amount),
            quote.Status,
            quote.OwnerName,
            today.DayNumber - created.DayNumber,
            quote.ValidUntil.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            note);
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

    private static bool CanWrite(MemberRole role) => role is MemberRole.Owner or MemberRole.Sales;

    private readonly record struct DraftInput(string Title, decimal Amount, DateOnly ValidUntil, string ScopeNote);

    private bool TryDraft(
        string? title,
        string? amount,
        string? validUntil,
        string? scopeNote,
        out DraftInput draft,
        out QuoteOutcome failure)
    {
        var trimmed = title?.Trim() ?? "";
        if (trimmed.Length is 0 or > 200)
        {
            draft = default;
            failure = QuoteOutcome.Fail(422, "TITLE_REQUIRED", "Başlık gerekli.");
            return false;
        }

        if (!TryAmount(amount, out var parsed, out failure))
        {
            draft = default;
            return false;
        }

        if (!DateOnly.TryParseExact(validUntil, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
        {
            draft = default;
            failure = QuoteOutcome.Fail(422, "VALIDITY_REQUIRED", "Geçerlilik gerekli.");
            return false;
        }

        if (date < Today())
        {
            draft = default;
            failure = QuoteOutcome.Fail(422, "VALIDITY_PAST", "Geçerlilik bugünden önce olamaz.");
            return false;
        }

        if (!TryScope(scopeNote, out var note, out failure))
        {
            draft = default;
            return false;
        }

        draft = new DraftInput(trimmed, parsed, date, note);
        failure = QuoteOutcome.Ok(new QuoteView(Guid.Empty, Guid.Empty, "", "", "", "", "", "", 0, "", ""));
        return true;
    }

    private static bool TryAmount(string? amount, out decimal parsed, out QuoteOutcome failure)
    {
        parsed = 0;
        var raw = (amount ?? "").Trim().Replace(" ", "", StringComparison.Ordinal);
        if (raw.Contains(',', StringComparison.Ordinal))
        {
            failure = QuoteOutcome.Fail(422, "AMOUNT_INVALID", "Tutar kuruşsuz tam sayı olmalı.");
            return false;
        }

        if (raw.Contains('.', StringComparison.Ordinal))
        {
            var parts = raw.Split('.');
            if (parts.Length < 2 || parts[0].Length is 0 or > 3 || parts.Skip(1).Any(part => part.Length != 3 || !part.All(char.IsDigit)))
            {
                failure = QuoteOutcome.Fail(422, "AMOUNT_INVALID", "Tutar kuruşsuz tam sayı olmalı.");
                return false;
            }

            raw = string.Concat(parts);
        }

        if (!decimal.TryParse(raw, NumberStyles.None, CultureInfo.InvariantCulture, out parsed)
            || parsed != decimal.Truncate(parsed)
            || parsed < 1
            || parsed > 999_999_999)
        {
            failure = QuoteOutcome.Fail(422, "AMOUNT_INVALID", "Tutar 1 ile 999999999 arasında olmalı.");
            return false;
        }

        failure = QuoteOutcome.Ok(new QuoteView(Guid.Empty, Guid.Empty, "", "", "", "", "", "", 0, "", ""));
        return true;
    }

    private static bool TryScope(string? scopeNote, out string note, out QuoteOutcome failure)
    {
        note = scopeNote?.Trim() ?? "";
        if (note.Length > 500)
        {
            failure = QuoteOutcome.Fail(422, "SCOPE_INVALID", "Kapsam notu en çok 500 karakter olabilir.");
            return false;
        }

        failure = QuoteOutcome.Ok(new QuoteView(Guid.Empty, Guid.Empty, "", "", "", "", "", "", 0, "", ""));
        return true;
    }

    public static string FormatAmount(decimal amount) =>
        decimal.Truncate(amount).ToString(CultureInfo.InvariantCulture);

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

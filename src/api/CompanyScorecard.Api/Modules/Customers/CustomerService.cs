using System.Globalization;
using CompanyScorecard.Api.Data;
using CompanyScorecard.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace CompanyScorecard.Api.Modules.Customers;

public sealed record CustomerView(Guid Id, string Name, string Contact, string[] Tags);

public sealed record CustomerFailure(int Status, string Code, string Title);

public sealed class CustomerOutcome
{
    public CustomerView? Card { get; private init; }
    public CustomerFailure? Failure { get; private init; }
    public int Status { get; private init; }

    public static CustomerOutcome Ok(CustomerView card) => new() { Card = card, Status = 200 };
    public static CustomerOutcome Fail(int status, string code, string title) =>
        new() { Failure = new CustomerFailure(status, code, title), Status = status };
    public static CustomerOutcome StatusOnly(int status) => new() { Status = status };
}

public sealed class CustomerService(AppDbContext db)
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");
    private static readonly StringComparer NameOrder = StringComparer.Create(Turkish, ignoreCase: false);

    public async Task<IReadOnlyList<CustomerView>> ListAsync(CancellationToken cancellationToken)
    {
        var rows = await db.Customers.ToListAsync(cancellationToken);
        return rows
            .OrderBy(row => row.Name, NameOrder)
            .Select(ToView)
            .ToArray();
    }

    public async Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken) =>
        await db.Customers.AnyAsync(customer => customer.Id == id, cancellationToken);

    public async Task<IReadOnlyDictionary<Guid, string>> NamesByIdAsync(CancellationToken cancellationToken)
    {
        var rows = await db.Customers.ToListAsync(cancellationToken);
        return rows.ToDictionary(row => row.Id, row => row.Name);
    }

    public async Task<string?> NameAsync(Guid id, CancellationToken cancellationToken)
    {
        var row = await db.Customers.SingleOrDefaultAsync(customer => customer.Id == id, cancellationToken);
        return row?.Name;
    }

    public async Task<CustomerOutcome> CreateAsync(
        MemberRole role,
        Guid organizationId,
        string? name,
        string? contact,
        string? tags,
        CancellationToken cancellationToken)
    {
        if (!CanWrite(role))
        {
            return CustomerOutcome.StatusOnly(403);
        }

        if (!TryNormalize(name, contact, tags, out var normalized, out var failure))
        {
            return failure;
        }

        var row = new Customer
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            Name = normalized.Name,
            Contact = normalized.Contact,
            Tags = normalized.StoredTags
        };
        db.Customers.Add(row);
        await db.SaveChangesAsync(cancellationToken);
        return CustomerOutcome.Ok(ToView(row));
    }

    public async Task<CustomerOutcome> UpdateAsync(
        MemberRole role,
        Guid id,
        string? name,
        string? contact,
        string? tags,
        CancellationToken cancellationToken)
    {
        if (!CanWrite(role))
        {
            return CustomerOutcome.StatusOnly(403);
        }

        if (!TryNormalize(name, contact, tags, out var normalized, out var failure))
        {
            return failure;
        }

        var row = await db.Customers.SingleOrDefaultAsync(customer => customer.Id == id, cancellationToken);
        if (row is null)
        {
            return CustomerOutcome.StatusOnly(404);
        }

        row.Name = normalized.Name;
        row.Contact = normalized.Contact;
        row.Tags = normalized.StoredTags;
        await db.SaveChangesAsync(cancellationToken);
        return CustomerOutcome.Ok(ToView(row));
    }

    private static bool CanWrite(MemberRole role) => role is MemberRole.Owner or MemberRole.Sales;

    private readonly record struct Normalized(string Name, string Contact, string StoredTags);

    private static bool TryNormalize(
        string? name,
        string? contact,
        string? tags,
        out Normalized normalized,
        out CustomerOutcome failure)
    {
        var trimmedName = name?.Trim() ?? "";
        if (trimmedName.Length is 0 or > 200)
        {
            normalized = default;
            failure = CustomerOutcome.Fail(422, "NAME_REQUIRED", "Unvan gerekli.");
            return false;
        }

        var trimmedContact = contact?.Trim() ?? "";
        if (trimmedContact.Length > 200)
        {
            normalized = default;
            failure = CustomerOutcome.Fail(422, "CONTACT_LENGTH", "İletişim en çok 200 karakter olabilir.");
            return false;
        }

        var parts = (tags ?? "")
            .Split(',', StringSplitOptions.None)
            .Select(part => part.Trim())
            .Where(part => part.Length > 0)
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        if (parts.Length > 8 || parts.Any(part => part.Length > 40))
        {
            normalized = default;
            failure = CustomerOutcome.Fail(422, "TAG_INVALID", "Etiket en çok 8 adet ve her biri en çok 40 karakter olabilir.");
            return false;
        }

        normalized = new Normalized(trimmedName, trimmedContact, string.Join(',', parts));
        failure = CustomerOutcome.Ok(new CustomerView(Guid.Empty, "", "", []));
        return true;
    }

    private static CustomerView ToView(Customer row) =>
        new(
            row.Id,
            row.Name,
            row.Contact,
            string.IsNullOrEmpty(row.Tags) ? [] : row.Tags.Split(','));
}

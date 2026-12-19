using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CompanyScorecard.Api.Data;
using CompanyScorecard.Api.Data.Entities;
using CompanyScorecard.Api.Tests.Identity;
using CompanyScorecard.Api.Tests.Quotes;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CompanyScorecard.Api.Tests.Jobs;

public class JobEndpointTests
{
    [Fact]
    public async Task Owner_WinsRevisedQuote_UsesLastRevisionAmount()
    {
        await using var factory = new QuoteApiFactory();
        using var client = await RegisterAsync(factory, "ayse@demo.test");
        var customerId = await CreateCustomerAsync(client, "Ada Ltd");
        var quote = await CreateSentQuoteAsync(client, customerId, "Cephe", "1000");
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync($"/api/quotes/{quote.Id}/revisions", new { amount = "1800", scopeNote = "" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync($"/api/quotes/{quote.Id}/send", null)).StatusCode);

        var won = await client.PostAsJsonAsync($"/api/quotes/{quote.Id}/win", OneShot("2026-12"));
        Assert.Equal(HttpStatusCode.OK, won.StatusCode);
        var quoteBody = JsonDocument.Parse(await won.Content.ReadAsStringAsync()).RootElement;
        Assert.Equal("KAZANILDI", quoteBody.GetProperty("status").GetString());

        var jobs = JsonDocument.Parse(await client.GetStringAsync("/api/jobs")).RootElement;
        Assert.Equal(1, jobs.GetArrayLength());
        var job = jobs[0];
        Assert.StartsWith("İŞ-", job.GetProperty("number").GetString());
        Assert.Equal(JsonValueKind.String, job.GetProperty("amount").ValueKind);
        Assert.Equal("1800", job.GetProperty("amount").GetString());
        Assert.Equal(quote.Id, job.GetProperty("quoteId").GetGuid());
        Assert.Equal(quote.Number, job.GetProperty("quoteNumber").GetString());
        Assert.Equal("Ada Ltd", job.GetProperty("customerName").GetString());
        Assert.Equal("AKTİF", job.GetProperty("status").GetString());

        var open = await client.GetStringAsync("/api/quotes") ?? "";
        Assert.DoesNotContain(quote.Number, open);
    }

    [Fact]
    public async Task Owner_WinsExpiredSentQuote()
    {
        await using var factory = new QuoteApiFactory();
        using var client = await RegisterAsync(factory, "ayse@demo.test");
        var customerId = await CreateCustomerAsync(client, "Ada Ltd");
        var quoteId = SeedSentQuote(factory, "ayse@demo.test", customerId, "TKF-2026-099", 2500, new DateOnly(2026, 12, 18));

        var won = await client.PostAsJsonAsync($"/api/quotes/{quoteId}/win", OneShot("2026-12"));
        Assert.Equal(HttpStatusCode.OK, won.StatusCode);
        Assert.Equal("KAZANILDI", JsonDocument.Parse(await won.Content.ReadAsStringAsync()).RootElement.GetProperty("status").GetString());
        var jobs = JsonDocument.Parse(await client.GetStringAsync("/api/jobs")).RootElement;
        Assert.Equal("2500", jobs[0].GetProperty("amount").GetString());
    }

    [Fact]
    public async Task UnwinnableQuotes_RejectAndLeaveCounts()
    {
        await using var factory = new QuoteApiFactory();
        using var client = await RegisterAsync(factory, "ayse@demo.test");
        var customerId = await CreateCustomerAsync(client, "Ada Ltd");
        var draft = await CreateQuoteAsync(client, customerId, "Taslak", "1000");
        var sent = await CreateSentQuoteAsync(client, customerId, "Gonder", "1000");
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync($"/api/quotes/{sent.Id}/revisions", new { amount = "1100", scopeNote = "" })).StatusCode);
        var lost = await CreateSentQuoteAsync(client, customerId, "Kayip", "1000");
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync($"/api/quotes/{lost.Id}/lose", new { reason = "fiyat" })).StatusCode);
        var withdrawn = await CreateQuoteAsync(client, customerId, "Vazgec", "1000");
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync($"/api/quotes/{withdrawn.Id}/withdraw", null)).StatusCode);
        var jobsBefore = JobCount(factory);

        await AssertWinRejected(client, draft.Id, OneShot("2026-12"));
        await AssertWinRejected(client, sent.Id, OneShot("2026-12"));
        await AssertWinRejected(client, lost.Id, OneShot("2026-12"));
        await AssertWinRejected(client, withdrawn.Id, OneShot("2026-12"));
        Assert.Equal("TASLAK", StoredQuoteStatus(factory, draft.Id));
        Assert.Equal("REVİZYONDA", StoredQuoteStatus(factory, sent.Id));
        Assert.Equal(jobsBefore, JobCount(factory));

        var winner = await CreateSentQuoteAsync(client, customerId, "Kazan", "1000");
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync($"/api/quotes/{winner.Id}/win", OneShot("2026-12"))).StatusCode);
        var afterWin = JobCount(factory);
        await AssertWinRejected(client, winner.Id, OneShot("2026-12"));
        Assert.Equal(afterWin, JobCount(factory));

        var invalid = await CreateSentQuoteAsync(client, customerId, "Bozuk", "1000");
        await AssertWinRejected(client, invalid.Id, new { template = "equal", startPeriod = "2026-12", installmentCount = 1 });
        Assert.Equal("GÖNDERİLDİ", StoredQuoteStatus(factory, invalid.Id));
        Assert.Equal(afterWin, JobCount(factory));
    }

    [Fact]
    public async Task DirectJob_AmountCustomerPeriodAndTemplateRules()
    {
        await using var factory = new QuoteApiFactory();
        using var client = await RegisterAsync(factory, "ayse@demo.test");
        using var other = await RegisterAsync(factory, "veli@diger.test");
        var customerId = await CreateCustomerAsync(client, "Ada Ltd");
        var foreignId = await CreateCustomerAsync(other, "Yabanci");
        var before = JobCount(factory);

        await AssertJobRejected(client, JobBody(customerId, "0"));
        await AssertJobRejected(client, JobBody(customerId, "10,5"));
        await AssertJobRejected(client, JobBody(customerId, "1000000000"));
        await AssertJobRejected(client, JobBody(null, "1000"));
        await AssertJobRejected(client, JobBody(foreignId, "1000"));
        await AssertJobRejected(client, new { customerId, amount = "1000", startPeriod = "2026-12" });
        await AssertJobRejected(client, new { customerId, amount = "1000", template = "weekly", startPeriod = "2026-12" });
        Assert.Equal(before, JobCount(factory));

        var created = await client.PostAsJsonAsync("/api/jobs", JobBody(customerId, "1.000"));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var body = JsonDocument.Parse(await created.Content.ReadAsStringAsync()).RootElement;
        Assert.Equal(JsonValueKind.String, body.GetProperty("amount").ValueKind);
        Assert.Equal("1000", body.GetProperty("amount").GetString());
        var lines = JsonDocument.Parse(await client.GetStringAsync($"/api/jobs/{body.GetProperty("id").GetGuid()}/lines")).RootElement;
        Assert.Equal("2026-12", lines[0].GetProperty("period").GetString());

        var past = await client.PostAsJsonAsync("/api/jobs", JobBody(customerId, "1000", "2026-11"));
        Assert.Equal(HttpStatusCode.Created, past.StatusCode);
        var future = await client.PostAsJsonAsync("/api/jobs", JobBody(customerId, "1000", "2027-01"));
        Assert.Equal(HttpStatusCode.Created, future.StatusCode);
    }

    [Fact]
    public async Task AllocationTemplates_WriteWaitingLinesAndRejectBounds()
    {
        await using var factory = new QuoteApiFactory();
        using var client = await RegisterAsync(factory, "ayse@demo.test");
        var customerId = await CreateCustomerAsync(client, "Ada Ltd");

        var one = await CreateJobAsync(client, customerId, "1000", OneShot("2026-12"));
        var oneLines = await LinesAsync(client, one);
        Assert.Single(oneLines);
        Assert.Equal("2026-12", oneLines[0].Period);
        Assert.Equal("1000", oneLines[0].Amount);
        Assert.Equal("BEKLIYOR", oneLines[0].Status);

        var equal = await CreateJobAsync(client, customerId, "1000", new { template = "equal", startPeriod = "2026-12", installmentCount = 3 });
        var equalLines = await LinesAsync(client, equal);
        Assert.Equal(new[] { "333", "333", "334" }, equalLines.Select(line => line.Amount).ToArray());
        Assert.All(equalLines, line => Assert.Equal("BEKLIYOR", line.Status));

        var monthly = await CreateJobAsync(client, customerId, "1000", new { template = "monthly", startPeriod = "2026-12", endPeriod = "2027-02" });
        var monthlyLines = await LinesAsync(client, monthly);
        Assert.Equal(new[] { "333", "333", "334" }, monthlyLines.Select(line => line.Amount).ToArray());
        Assert.All(monthlyLines, line => Assert.Equal("BEKLIYOR", line.Status));

        var manual = await CreateJobAsync(client, customerId, "1000", new
        {
            template = "manual",
            startPeriod = "2026-12",
            lines = new[] { new { period = "2026-12", amount = "400" }, new { period = "2027-01", amount = "600" } }
        });
        var manualLines = await LinesAsync(client, manual);
        Assert.Equal(1000, manualLines.Sum(line => int.Parse(line.Amount)));
        Assert.All(manualLines, line => Assert.Equal("BEKLIYOR", line.Status));

        var before = JobCount(factory);
        await AssertJobRejected(client, JobBody(customerId, "1000", "2026-12", "equal", 1));
        await AssertJobRejected(client, JobBody(customerId, "1000", "2026-12", "equal", 37));
        await AssertJobRejected(client, new { customerId, amount = "1000", template = "monthly", startPeriod = "2026-01", endPeriod = "2029-01" });
        await AssertJobRejected(client, new { customerId, amount = "1000", template = "monthly", startPeriod = "2026-12", endPeriod = "2026-11" });
        await AssertJobRejected(client, new
        {
            customerId,
            amount = "1000",
            template = "manual",
            startPeriod = "2026-12",
            lines = new[] { new { period = "2026-12", amount = "400" }, new { period = "2026-12", amount = "600" } }
        });
        await AssertJobRejected(client, new
        {
            customerId,
            amount = "1000",
            template = "manual",
            startPeriod = "2026-12",
            lines = new[] { new { period = "2026-12", amount = "400" }, new { period = "2027-01", amount = "500" } }
        });
        Assert.Equal(before, JobCount(factory));
    }

    [Fact]
    public async Task Sales_Writes_FinanceAndViewer_ReadOnly()
    {
        await using var factory = new QuoteApiFactory();
        using var owner = await RegisterAsync(factory, "ayse@demo.test");
        var customerId = await CreateCustomerAsync(owner, "Ada Ltd");
        await AddMemberAsync(factory, "ayse@demo.test", MemberRole.Sales, "satis@demo.test");
        await AddMemberAsync(factory, "ayse@demo.test", MemberRole.Finance, "finans@demo.test");
        await AddMemberAsync(factory, "ayse@demo.test", MemberRole.Viewer, "izle@demo.test");

        using var sales = await LoginAsync(factory, "satis@demo.test");
        var created = await sales.PostAsJsonAsync("/api/jobs", JobBody(customerId, "1000"));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var jobId = JsonDocument.Parse(await created.Content.ReadAsStringAsync()).RootElement.GetProperty("id").GetGuid();
        var quote = await CreateSentQuoteAsync(sales, customerId, "Satis", "1200");
        Assert.Equal(HttpStatusCode.OK, (await sales.PostAsJsonAsync($"/api/quotes/{quote.Id}/win", OneShot("2026-12"))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await sales.PostAsync($"/api/jobs/{jobId}/complete", null)).StatusCode);

        foreach (var email in new[] { "finans@demo.test", "izle@demo.test" })
        {
            using var client = await LoginAsync(factory, email);
            await IdentityHttp.AssertProblemAsync(
                await client.PostAsJsonAsync("/api/jobs", JobBody(customerId, "1000")),
                HttpStatusCode.Forbidden,
                "FORBIDDEN");
            await IdentityHttp.AssertProblemAsync(
                await client.PostAsJsonAsync($"/api/quotes/{quote.Id}/win", OneShot("2026-12")),
                HttpStatusCode.Forbidden,
                "FORBIDDEN");
            await IdentityHttp.AssertProblemAsync(
                await client.PostAsync($"/api/jobs/{jobId}/complete", null),
                HttpStatusCode.Forbidden,
                "FORBIDDEN");
            await IdentityHttp.AssertProblemAsync(
                await client.PostAsync($"/api/jobs/{jobId}/cancel", null),
                HttpStatusCode.Forbidden,
                "FORBIDDEN");
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/jobs")).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/api/jobs/{jobId}/lines")).StatusCode);
        }
    }

    [Fact]
    public async Task OtherOrganization_CannotSeeJobOrLines()
    {
        await using var factory = new QuoteApiFactory();
        using var owner = await RegisterAsync(factory, "ayse@demo.test");
        using var other = await RegisterAsync(factory, "veli@diger.test");
        var customerId = await CreateCustomerAsync(owner, "Ada Ltd");
        var jobId = await CreateJobAsync(owner, customerId, "4321", OneShot("2026-12"));

        var otherList = await other.GetStringAsync("/api/jobs") ?? "";
        Assert.DoesNotContain("4321", otherList);
        await IdentityHttp.AssertProblemAsync(
            await other.GetAsync($"/api/jobs/{jobId}/lines"),
            HttpStatusCode.NotFound,
            "NOT_FOUND");
        await IdentityHttp.AssertProblemAsync(
            await other.PostAsync($"/api/jobs/{jobId}/cancel", null),
            HttpStatusCode.NotFound,
            "NOT_FOUND");
        Assert.Equal("AKTİF", StoredJobStatus(factory, jobId));
    }

    [Fact]
    public async Task Anonymous_ListAndCreate_AreUnauthorized()
    {
        await using var factory = new QuoteApiFactory();
        using var client = factory.CreateCookieClient();
        await IdentityHttp.AssertProblemAsync(await client.GetAsync("/api/jobs"), HttpStatusCode.Unauthorized, "AUTH_FAILED");
        await IdentityHttp.AssertProblemAsync(
            await client.PostAsJsonAsync("/api/jobs", JobBody(Guid.NewGuid(), "1000")),
            HttpStatusCode.Unauthorized,
            "AUTH_FAILED");
    }

    [Fact]
    public async Task List_ShowsFieldsNewestFirst_CloseKeepsPlan()
    {
        await using var factory = new QuoteApiFactory();
        using var client = await RegisterAsync(factory, "ayse@demo.test");
        var customerId = await CreateCustomerAsync(client, "Ada Ltd");
        var first = await CreateJobAsync(client, customerId, "1000", OneShot("2026-12"));
        factory.Clock.Now = factory.Clock.Now.AddSeconds(1);
        var quote = await CreateSentQuoteAsync(client, customerId, "Kaynak", "2000");
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync($"/api/quotes/{quote.Id}/win", OneShot("2026-12"))).StatusCode);

        var list = JsonDocument.Parse(await client.GetStringAsync("/api/jobs")).RootElement;
        Assert.Equal(2, list.GetArrayLength());
        Assert.Equal("2000", list[0].GetProperty("amount").GetString());
        Assert.Equal(quote.Id, list[0].GetProperty("quoteId").GetGuid());
        Assert.Equal(quote.Number, list[0].GetProperty("quoteNumber").GetString());
        Assert.Equal("Ada Ltd", list[0].GetProperty("customerName").GetString());
        Assert.StartsWith("İŞ-", list[0].GetProperty("number").GetString());
        Assert.Equal("AKTİF", list[0].GetProperty("status").GetString());
        Assert.NotEqual(list[0].GetProperty("number").GetString(), list[1].GetProperty("number").GetString());
        Assert.Equal(first, list[1].GetProperty("id").GetGuid());

        var before = await LinesAsync(client, first);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync($"/api/jobs/{first}/cancel", null)).StatusCode);
        Assert.Equal("İPTAL", StoredJobStatus(factory, first));
        var after = await LinesAsync(client, first);
        Assert.Equal(before.Select(line => (line.Period, line.Amount, line.Status)), after.Select(line => (line.Period, line.Amount, line.Status)));

        var second = list[0].GetProperty("id").GetGuid();
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync($"/api/jobs/{second}/complete", null)).StatusCode);
        await IdentityHttp.AssertProblemAsync(
            await client.PostAsync($"/api/jobs/{second}/complete", null),
            HttpStatusCode.UnprocessableEntity,
            "JOB_CLOSED");
        Assert.Equal("TAMAMLANDI", StoredJobStatus(factory, second));
    }

    [Fact]
    public async Task Owner_CollectsActiveAndCompleted_KeepsAmount()
    {
        await using var factory = new QuoteApiFactory();
        using var client = await RegisterAsync(factory, "ayse@demo.test");
        var customerId = await CreateCustomerAsync(client, "Ada Ltd");
        var active = await CreateJobAsync(client, customerId, "1000", OneShot("2026-12"));
        var collected = await client.PostAsJsonAsync(
            $"/api/jobs/{active}/lines/2026-12/collect",
            new { collectedOn = "", note = "  nakit  " });
        Assert.Equal(HttpStatusCode.OK, collected.StatusCode);
        var body = JsonDocument.Parse(await collected.Content.ReadAsStringAsync()).RootElement;
        Assert.Equal("1000", body.GetProperty("amount").GetString());
        Assert.Equal("TAHSIL_EDILDI", body.GetProperty("status").GetString());
        Assert.Equal("2026-12-19", body.GetProperty("collectedOn").GetString());
        Assert.Equal("nakit", body.GetProperty("note").GetString());
        Assert.False(body.GetProperty("overdue").GetBoolean());

        var past = await client.PostAsJsonAsync(
            $"/api/jobs/{active}/lines/2026-12/undo",
            new { });
        Assert.Equal(HttpStatusCode.OK, past.StatusCode);
        var pastCollect = await client.PostAsJsonAsync(
            $"/api/jobs/{active}/lines/2026-12/collect",
            new { collectedOn = "2026-11-01", note = "" });
        Assert.Equal(HttpStatusCode.OK, pastCollect.StatusCode);
        Assert.Equal("2026-11-01", JsonDocument.Parse(await pastCollect.Content.ReadAsStringAsync()).RootElement.GetProperty("collectedOn").GetString());

        var completed = await CreateJobAsync(client, customerId, "1500", OneShot("2026-12"));
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync($"/api/jobs/{completed}/complete", null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync(
            $"/api/jobs/{completed}/lines/2026-12/collect",
            new { collectedOn = "2026-12-19", note = "tamam" })).StatusCode);

        factory.Clock.Now = DateTimeOffset.Parse("2026-12-19T22:00:00Z");
        var overnight = await CreateJobAsync(client, customerId, "1100", OneShot("2026-12"));
        var overnightCollect = await client.PostAsJsonAsync(
            $"/api/jobs/{overnight}/lines/2026-12/collect",
            new { collectedOn = "", note = "" });
        Assert.Equal(HttpStatusCode.OK, overnightCollect.StatusCode);
        Assert.Equal("2026-12-20", JsonDocument.Parse(await overnightCollect.Content.ReadAsStringAsync()).RootElement.GetProperty("collectedOn").GetString());
    }

    [Fact]
    public async Task Collect_RejectsInvalidDateNoteCancelAndSecond()
    {
        await using var factory = new QuoteApiFactory();
        using var client = await RegisterAsync(factory, "ayse@demo.test");
        var customerId = await CreateCustomerAsync(client, "Ada Ltd");
        var jobId = await CreateJobAsync(client, customerId, "1000", OneShot("2026-12"));
        var twoHundred = new string('a', 200);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync(
            $"/api/jobs/{jobId}/lines/2026-12/collect",
            new { collectedOn = "2026-12-19", note = twoHundred })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync($"/api/jobs/{jobId}/lines/2026-12/undo", null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync(
            $"/api/jobs/{jobId}/lines/2026-12/collect",
            new { collectedOn = "2026-12-19", note = "   " })).StatusCode);
        var blank = (await CollectionLinesAsync(client, jobId))[0];
        Assert.Null(blank.Note);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync($"/api/jobs/{jobId}/lines/2026-12/undo", null)).StatusCode);

        await AssertCollectRejected(client, jobId, "2026-12", new { collectedOn = "2026-12-20", note = "" });
        await AssertCollectRejected(client, jobId, "2026-12", new { collectedOn = "2026-02-31", note = "" });
        await AssertCollectRejected(client, jobId, "2026-12", new { collectedOn = "2026-12-19", note = new string('b', 201) });
        var rejected = (await CollectionLinesAsync(client, jobId))[0];
        Assert.Equal("BEKLIYOR", rejected.Status);
        Assert.Null(rejected.CollectedOn);
        Assert.Null(rejected.Note);

        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync(
            $"/api/jobs/{jobId}/lines/2026-12/collect",
            new { collectedOn = "2026-12-19", note = "bir" })).StatusCode);
        await AssertCollectRejected(client, jobId, "2026-12", new { collectedOn = "2026-12-19", note = "iki" });
        Assert.Equal("TAHSIL_EDILDI", (await CollectionLinesAsync(client, jobId))[0].Status);
        Assert.Equal("bir", (await CollectionLinesAsync(client, jobId))[0].Note);

        var cancelled = await CreateJobAsync(client, customerId, "1200", OneShot("2026-12"));
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync($"/api/jobs/{cancelled}/cancel", null)).StatusCode);
        await AssertCollectRejected(client, cancelled, "2026-12", new { collectedOn = "", note = "" });
        Assert.Equal("BEKLIYOR", (await CollectionLinesAsync(client, cancelled))[0].Status);
    }

    [Fact]
    public async Task Owner_UndoesCollection_AndRejectsWaitingOrCancelled()
    {
        await using var factory = new QuoteApiFactory();
        using var client = await RegisterAsync(factory, "ayse@demo.test");
        var customerId = await CreateCustomerAsync(client, "Ada Ltd");
        var jobId = await CreateJobAsync(client, customerId, "1000", OneShot("2026-12"));
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync(
            $"/api/jobs/{jobId}/lines/2026-12/collect",
            new { collectedOn = "2026-12-19", note = "not" })).StatusCode);
        var undone = await client.PostAsync($"/api/jobs/{jobId}/lines/2026-12/undo", null);
        Assert.Equal(HttpStatusCode.OK, undone.StatusCode);
        var line = (await CollectionLinesAsync(client, jobId))[0];
        Assert.Equal("BEKLIYOR", line.Status);
        Assert.Null(line.CollectedOn);
        Assert.Null(line.Note);

        await IdentityHttp.AssertProblemAsync(
            await client.PostAsync($"/api/jobs/{jobId}/lines/2026-12/undo", null),
            HttpStatusCode.UnprocessableEntity,
            "LINE_NOT_COLLECTED");
        Assert.Equal("BEKLIYOR", (await CollectionLinesAsync(client, jobId))[0].Status);

        var completed = await CreateJobAsync(client, customerId, "1300", OneShot("2026-12"));
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync($"/api/jobs/{completed}/complete", null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync(
            $"/api/jobs/{completed}/lines/2026-12/collect",
            new { collectedOn = "", note = "" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync($"/api/jobs/{completed}/lines/2026-12/undo", null)).StatusCode);

        var cancelled = await CreateJobAsync(client, customerId, "1400", OneShot("2026-12"));
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync($"/api/jobs/{cancelled}/cancel", null)).StatusCode);
        await IdentityHttp.AssertProblemAsync(
            await client.PostAsync($"/api/jobs/{cancelled}/lines/2026-12/undo", null),
            HttpStatusCode.UnprocessableEntity,
            "JOB_CANCELLED");
    }

    [Fact]
    public async Task Overdue_IsComputedAndClearsWhenCollected()
    {
        await using var factory = new QuoteApiFactory();
        using var client = await RegisterAsync(factory, "ayse@demo.test");
        var customerId = await CreateCustomerAsync(client, "Ada Ltd");
        var past = await CreateJobAsync(client, customerId, "1000", OneShot("2026-11"));
        var current = await CreateJobAsync(client, customerId, "1000", OneShot("2026-12"));
        var pastLine = (await CollectionLinesAsync(client, past))[0];
        Assert.Equal("BEKLIYOR", pastLine.Status);
        Assert.True(pastLine.Overdue);
        Assert.False((await CollectionLinesAsync(client, current))[0].Overdue);

        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync(
            $"/api/jobs/{past}/lines/2026-11/collect",
            new { collectedOn = "2026-12-19", note = "" })).StatusCode);
        var collected = (await CollectionLinesAsync(client, past))[0];
        Assert.Equal("TAHSIL_EDILDI", collected.Status);
        Assert.False(collected.Overdue);
    }

    [Fact]
    public async Task Finance_Collects_SalesAndViewer_ReadOnly()
    {
        await using var factory = new QuoteApiFactory();
        using var owner = await RegisterAsync(factory, "ayse@demo.test");
        var customerId = await CreateCustomerAsync(owner, "Ada Ltd");
        await AddMemberAsync(factory, "ayse@demo.test", MemberRole.Sales, "satis@demo.test");
        await AddMemberAsync(factory, "ayse@demo.test", MemberRole.Finance, "finans@demo.test");
        await AddMemberAsync(factory, "ayse@demo.test", MemberRole.Viewer, "izle@demo.test");
        var active = await CreateJobAsync(owner, customerId, "1000", OneShot("2026-11"));
        var completed = await CreateJobAsync(owner, customerId, "1100", OneShot("2026-12"));
        Assert.Equal(HttpStatusCode.OK, (await owner.PostAsync($"/api/jobs/{completed}/complete", null)).StatusCode);

        using var finance = await LoginAsync(factory, "finans@demo.test");
        Assert.Equal(HttpStatusCode.OK, (await finance.PostAsJsonAsync(
            $"/api/jobs/{active}/lines/2026-11/collect",
            new { collectedOn = "2026-12-19", note = "finans" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await finance.PostAsync($"/api/jobs/{active}/lines/2026-11/undo", null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await finance.PostAsJsonAsync(
            $"/api/jobs/{completed}/lines/2026-12/collect",
            new { collectedOn = "", note = "" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await finance.PostAsync($"/api/jobs/{completed}/lines/2026-12/undo", null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await finance.PostAsJsonAsync(
            $"/api/jobs/{active}/lines/2026-11/collect",
            new { collectedOn = "2026-12-19", note = "finans" })).StatusCode);

        foreach (var email in new[] { "satis@demo.test", "izle@demo.test" })
        {
            using var client = await LoginAsync(factory, email);
            await IdentityHttp.AssertProblemAsync(
                await client.PostAsJsonAsync($"/api/jobs/{active}/lines/2026-11/collect", new { collectedOn = "", note = "" }),
                HttpStatusCode.Forbidden,
                "FORBIDDEN");
            await IdentityHttp.AssertProblemAsync(
                await client.PostAsync($"/api/jobs/{active}/lines/2026-11/undo", null),
                HttpStatusCode.Forbidden,
                "FORBIDDEN");
            var line = (await CollectionLinesAsync(client, active))[0];
            Assert.Equal("TAHSIL_EDILDI", line.Status);
            Assert.Equal("2026-12-19", line.CollectedOn);
            Assert.Equal("finans", line.Note);
            Assert.False(line.Overdue);
        }
    }

    [Fact]
    public async Task OtherOrganization_CannotSeeCollection()
    {
        await using var factory = new QuoteApiFactory();
        using var owner = await RegisterAsync(factory, "ayse@demo.test");
        using var other = await RegisterAsync(factory, "veli@diger.test");
        var customerId = await CreateCustomerAsync(owner, "Ada Ltd");
        var jobId = await CreateJobAsync(owner, customerId, "4321", OneShot("2026-12"));
        Assert.Equal(HttpStatusCode.OK, (await owner.PostAsJsonAsync(
            $"/api/jobs/{jobId}/lines/2026-12/collect",
            new { collectedOn = "2026-12-19", note = "gizli" })).StatusCode);

        await IdentityHttp.AssertProblemAsync(
            await other.GetAsync($"/api/jobs/{jobId}/lines"),
            HttpStatusCode.NotFound,
            "NOT_FOUND");
        await IdentityHttp.AssertProblemAsync(
            await other.PostAsJsonAsync($"/api/jobs/{jobId}/lines/2026-12/collect", new { collectedOn = "", note = "" }),
            HttpStatusCode.NotFound,
            "NOT_FOUND");
        await IdentityHttp.AssertProblemAsync(
            await other.PostAsync($"/api/jobs/{jobId}/lines/2026-12/undo", null),
            HttpStatusCode.NotFound,
            "NOT_FOUND");
        Assert.Equal("TAHSIL_EDILDI", (await CollectionLinesAsync(owner, jobId))[0].Status);
        Assert.Equal("gizli", (await CollectionLinesAsync(owner, jobId))[0].Note);
    }

    [Fact]
    public async Task Anonymous_CollectAndUndo_AreUnauthorized()
    {
        await using var factory = new QuoteApiFactory();
        using var client = factory.CreateCookieClient();
        await IdentityHttp.AssertProblemAsync(
            await client.PostAsJsonAsync($"/api/jobs/{Guid.NewGuid()}/lines/2026-12/collect", new { collectedOn = "", note = "" }),
            HttpStatusCode.Unauthorized,
            "AUTH_FAILED");
        await IdentityHttp.AssertProblemAsync(
            await client.PostAsync($"/api/jobs/{Guid.NewGuid()}/lines/2026-12/undo", null),
            HttpStatusCode.Unauthorized,
            "AUTH_FAILED");
    }

    private static object OneShot(string start) => new { template = "oneshot", startPeriod = start };

    private static object JobBody(
        Guid? customerId,
        string amount,
        string startPeriod = "",
        string template = "oneshot",
        int? installmentCount = null) =>
        new { customerId, amount, template, startPeriod, installmentCount };

    private static async Task AssertWinRejected(HttpClient client, Guid quoteId, object body)
    {
        var response = await client.PostAsJsonAsync($"/api/quotes/{quoteId}/win", body);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    }

    private static async Task AssertJobRejected(HttpClient client, object body)
    {
        var response = await client.PostAsJsonAsync("/api/jobs", body);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    }

    private static async Task<HttpClient> RegisterAsync(QuoteApiFactory factory, string email)
    {
        var client = factory.CreateCookieClient();
        var response = await IdentityHttp.RegisterAsync(client, "Ayşe", email, "parola123");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return client;
    }

    private static async Task<HttpClient> LoginAsync(QuoteApiFactory factory, string email)
    {
        var client = factory.CreateCookieClient();
        var response = await IdentityHttp.LoginAsync(client, email, "parola123");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return client;
    }

    private static async Task<Guid> CreateCustomerAsync(HttpClient client, string name)
    {
        var response = await client.PostAsJsonAsync("/api/customers", new { name, contact = "", tags = "" });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement.GetProperty("id").GetGuid();
    }

    private static async Task<QuoteRow> CreateQuoteAsync(HttpClient client, Guid customerId, string title, string amount)
    {
        var response = await client.PostAsJsonAsync("/api/quotes", new
        {
            customerId,
            title,
            amount,
            validUntil = "2026-12-19",
            scopeNote = ""
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var root = JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;
        return new QuoteRow(root.GetProperty("id").GetGuid(), root.GetProperty("number").GetString() ?? "");
    }

    private static async Task<QuoteRow> CreateSentQuoteAsync(HttpClient client, Guid customerId, string title, string amount)
    {
        var quote = await CreateQuoteAsync(client, customerId, title, amount);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync($"/api/quotes/{quote.Id}/send", null)).StatusCode);
        return quote;
    }

    private static async Task<Guid> CreateJobAsync(HttpClient client, Guid customerId, string amount, object allocation)
    {
        using var merged = JsonDocument.Parse(JsonSerializer.Serialize(allocation));
        var payload = new Dictionary<string, object?>
        {
            ["customerId"] = customerId,
            ["amount"] = amount
        };
        foreach (var property in merged.RootElement.EnumerateObject())
        {
            payload[property.Name] = property.Value.Clone();
        }

        var response = await client.PostAsJsonAsync("/api/jobs", payload);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement.GetProperty("id").GetGuid();
    }

    private static async Task<LineRow[]> LinesAsync(HttpClient client, Guid jobId)
    {
        var response = await client.GetAsync($"/api/jobs/{jobId}/lines");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement
            .EnumerateArray()
            .Select(line => new LineRow(
                line.GetProperty("period").GetString() ?? "",
                line.GetProperty("amount").GetString() ?? "",
                line.GetProperty("status").GetString() ?? ""))
            .ToArray();
    }

    private static async Task<CollectionLineRow[]> CollectionLinesAsync(HttpClient client, Guid jobId)
    {
        var response = await client.GetAsync($"/api/jobs/{jobId}/lines");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement
            .EnumerateArray()
            .Select(line => new CollectionLineRow(
                line.GetProperty("period").GetString() ?? "",
                line.GetProperty("amount").GetString() ?? "",
                line.GetProperty("status").GetString() ?? "",
                line.GetProperty("collectedOn").ValueKind == JsonValueKind.Null ? null : line.GetProperty("collectedOn").GetString(),
                line.GetProperty("note").ValueKind == JsonValueKind.Null ? null : line.GetProperty("note").GetString(),
                line.GetProperty("overdue").GetBoolean()))
            .ToArray();
    }

    private static async Task AssertCollectRejected(HttpClient client, Guid jobId, string period, object body)
    {
        var response = await client.PostAsJsonAsync($"/api/jobs/{jobId}/lines/{period}/collect", body);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    }

    private static Guid SeedSentQuote(
        QuoteApiFactory factory,
        string email,
        Guid customerId,
        string number,
        decimal amount,
        DateOnly validUntil)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.TenantFilterEnabled = false;
        var user = db.Users.Single(row => row.NormalizedEmail == email);
        var organizationId = db.Memberships.Single(row => row.UserId == user.Id).OrganizationId;
        var quote = new Quote
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            CustomerId = customerId,
            Number = number,
            Title = "Gecmis",
            ValidUntil = validUntil,
            Status = "GÖNDERİLDİ",
            OwnerName = "Ayşe",
            CreatedAtUtc = factory.Clock.GetUtcNow().UtcDateTime,
            DraftAmount = amount,
            DraftScopeNote = ""
        };
        db.Quotes.Add(quote);
        db.QuoteRevisions.Add(new QuoteRevision
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            QuoteId = quote.Id,
            Version = 0,
            Amount = amount,
            ScopeNote = "",
            CreatedAtUtc = factory.Clock.GetUtcNow().UtcDateTime
        });
        db.SaveChanges();
        return quote.Id;
    }

    private static async Task AddMemberAsync(QuoteApiFactory factory, string ownerEmail, MemberRole role, string email)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<AppUser>>();
        db.TenantFilterEnabled = false;
        var owner = db.Users.Single(user => user.NormalizedEmail == ownerEmail);
        var organizationId = db.Memberships.Single(membership => membership.UserId == owner.Id).OrganizationId;
        var user = new AppUser
        {
            Id = Guid.NewGuid(),
            Name = "Ekip",
            NormalizedEmail = email,
            PasswordHash = "pending"
        };
        user.PasswordHash = hasher.HashPassword(user, "parola123");
        db.Users.Add(user);
        db.Memberships.Add(new Membership
        {
            Id = Guid.NewGuid(),
            User = user,
            OrganizationId = organizationId,
            Role = role
        });
        await db.SaveChangesAsync();
    }

    private static int JobCount(QuoteApiFactory factory) => Read(factory, db => db.Jobs.Count());

    private static string StoredQuoteStatus(QuoteApiFactory factory, Guid id) =>
        Read(factory, db => db.Quotes.Single(quote => quote.Id == id).Status);

    private static string StoredJobStatus(QuoteApiFactory factory, Guid id) =>
        Read(factory, db => db.Jobs.Single(job => job.Id == id).Status);

    private static T Read<T>(QuoteApiFactory factory, Func<AppDbContext, T> read)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.TenantFilterEnabled = false;
        return read(db);
    }

    private sealed record QuoteRow(Guid Id, string Number);
    private sealed record LineRow(string Period, string Amount, string Status);
    private sealed record CollectionLineRow(
        string Period,
        string Amount,
        string Status,
        string? CollectedOn,
        string? Note,
        bool Overdue);
}

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace ClaimsWorkbench.Tests;

public class ApiTests : IClassFixture<TestApiFactory>
{
    private readonly HttpClient _client;

    public ApiTests(TestApiFactory factory) => _client = factory.CreateClient();

    // ---------- helpers ----------

    private static async Task<JsonElement> Json(HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<JsonElement>();

    /// <summary>Fails with the response body in the message, which makes failures easy to read.</summary>
    private static async Task<HttpResponseMessage> Expect(HttpStatusCode expected, Task<HttpResponseMessage> request)
    {
        var response = await request;
        Assert.True(response.StatusCode == expected,
            $"Expected {(int)expected} but got {(int)response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
        return response;
    }

    private Task<HttpResponseMessage> Post(string url, object body) => _client.PostAsJsonAsync(url, body);

    private Task<HttpResponseMessage> SetStatus(string claim, string status) =>
        Post($"/api/claims/{claim}/status", new { newStatus = status });

    private async Task<string> CreateClaim(decimal estimate = 1_000m)
    {
        var response = await Expect(HttpStatusCode.Created, Post("/api/claims", new
        {
            policyNumber = "POL-001",
            claimantName = "Test Person",
            claimantPhone = "123",
            type = "Motor",
            description = "Test claim",
            estimatedAmount = estimate,
            adjuster = "Tester"
        }));
        return (await Json(response)).GetProperty("claimNumber").GetString()!;
    }

    private async Task<string> CreateApprovedClaim(decimal estimate = 1_000m)
    {
        var number = await CreateClaim(estimate);
        await Expect(HttpStatusCode.OK, SetStatus(number, "UnderReview"));
        await Expect(HttpStatusCode.OK, Post($"/api/claims/{number}/documents",
            new { fileName = "estimate.pdf", description = "Quote" }));
        await Expect(HttpStatusCode.OK, SetStatus(number, "Approved"));
        return number;
    }

    // ---------- reads ----------

    [Fact]
    public async Task Listing_returns_claims_with_enums_as_text()
    {
        var json = await Json(await Expect(HttpStatusCode.OK, _client.GetAsync("/api/claims")));

        Assert.True(json.GetArrayLength() >= 3);
        Assert.Equal(JsonValueKind.String, json[0].GetProperty("status").ValueKind);
    }

    [Fact]
    public async Task Listing_by_status_returns_only_that_status()
    {
        var json = await Json(await Expect(HttpStatusCode.OK, _client.GetAsync("/api/claims?status=Approved")));

        Assert.True(json.GetArrayLength() >= 1);
        foreach (var item in json.EnumerateArray())
            Assert.Equal("Approved", item.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Listing_with_an_invalid_status_returns_400() =>
        await Expect(HttpStatusCode.BadRequest, _client.GetAsync("/api/claims?status=Banana"));

    [Fact]
    public async Task Unknown_claim_returns_404_with_a_readable_message()
    {
        var response = await Expect(HttpStatusCode.NotFound, _client.GetAsync("/api/claims/CLM-9999"));
        var json = await Json(response);
        Assert.Contains("CLM-9999", json.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task Policies_endpoint_lists_the_seed_policies()
    {
        var json = await Json(await Expect(HttpStatusCode.OK, _client.GetAsync("/api/policies")));
        Assert.True(json.GetArrayLength() >= 3);
    }

    [Fact]
    public async Task Exposure_endpoint_reports_totals_by_market()
    {
        var json = await Json(await Expect(HttpStatusCode.OK, _client.GetAsync("/api/exposure")));

        Assert.True(json.GetProperty("totalExposure").GetDecimal() > 0);
        Assert.True(json.GetProperty("byMarket").TryGetProperty("India", out _));
    }

    // ---------- create ----------

    [Fact]
    public async Task New_claim_starts_submitted_and_offers_only_the_legal_next_status()
    {
        var number = await CreateClaim();

        var json = await Json(await Expect(HttpStatusCode.OK, _client.GetAsync($"/api/claims/{number}")));

        Assert.Equal("Submitted", json.GetProperty("status").GetString());
        var allowed = json.GetProperty("allowedNextStatuses").EnumerateArray().Select(e => e.GetString()).ToList();
        Assert.Single(allowed);
        Assert.Equal("UnderReview", allowed[0]);
    }

    [Fact]
    public async Task Creating_with_a_zero_estimate_returns_400()
    {
        var response = await Expect(HttpStatusCode.BadRequest, Post("/api/claims", new
        {
            policyNumber = "POL-001", claimantName = "X", type = "Motor",
            description = "Y", estimatedAmount = 0
        }));
        Assert.Equal("Business rule violated", (await Json(response)).GetProperty("title").GetString());
    }

    [Fact]
    public async Task Creating_against_an_unknown_policy_returns_400() =>
        await Expect(HttpStatusCode.BadRequest, Post("/api/claims", new
        {
            policyNumber = "POL-999", claimantName = "X", type = "Motor",
            description = "Y", estimatedAmount = 100
        }));

    // ---------- workflow rules over HTTP ----------

    [Fact]
    public async Task Approving_without_a_document_returns_400()
    {
        var number = await CreateClaim();
        await Expect(HttpStatusCode.OK, SetStatus(number, "UnderReview"));

        var response = await Expect(HttpStatusCode.BadRequest, SetStatus(number, "Approved"));

        Assert.Contains("document", (await Json(response)).GetProperty("detail").GetString(),
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task An_illegal_transition_returns_400()
    {
        var number = await CreateClaim();
        await Expect(HttpStatusCode.BadRequest, SetStatus(number, "Settled"));
    }

    [Fact]
    public async Task An_unknown_status_value_returns_400()
    {
        var number = await CreateClaim();
        await Expect(HttpStatusCode.BadRequest, SetStatus(number, "Banana"));
    }

    [Fact]
    public async Task Paying_more_than_is_outstanding_returns_400()
    {
        var number = await CreateApprovedClaim(1_000m);
        await Expect(HttpStatusCode.BadRequest, Post($"/api/claims/{number}/payments", new { amount = 5_000 }));
    }

    [Fact]
    public async Task Full_lifecycle_ends_closed_with_zero_exposure()
    {
        var number = await CreateApprovedClaim(1_000m);

        await Expect(HttpStatusCode.OK, Post($"/api/claims/{number}/payments", new { amount = 1_000 }));
        await Expect(HttpStatusCode.OK, SetStatus(number, "Settled"));
        var closed = await Json(await Expect(HttpStatusCode.OK, SetStatus(number, "Closed")));

        Assert.Equal("Closed", closed.GetProperty("status").GetString());
        Assert.Equal(0m, closed.GetProperty("outstandingExposure").GetDecimal());
        Assert.Equal(0, closed.GetProperty("allowedNextStatuses").GetArrayLength());
    }

    // ---------- failure handling over HTTP ----------

    [Fact]
    public async Task Message_to_an_unreachable_repairer_returns_200_and_is_stored_as_failed()
    {
        var number = await CreateClaim();

        var response = await Expect(HttpStatusCode.OK,
            Post($"/api/claims/{number}/messages", new { repairer = "FixIt Garage", text = "Quote please" }));

        Assert.Equal("Failed", (await Json(response)).GetProperty("delivery").GetString());

        var detail = await Json(await Expect(HttpStatusCode.OK, _client.GetAsync($"/api/claims/{number}")));
        Assert.Equal(1, detail.GetProperty("messages").GetArrayLength());
    }
}
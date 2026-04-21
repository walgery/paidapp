using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using AuthApi.Tests.Infrastructure;
using Contracts;
using FluentAssertions;
using Xunit;

namespace AuthApi.Tests.Licensing;

public sealed class RedeemActivationCodeTests : IClassFixture<TestApiFactory>
{
    private readonly TestApiFactory _factory;
    private readonly HttpClient _client;

    public RedeemActivationCodeTests(TestApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Redeem_binds_code_to_account_and_upgrades_entitlements()
    {
        var tokens = await TestUserFlow.CreateVerifiedUserAndLoginAsync(
            _client, _factory, "pro-upgrade@example.com");

        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", tokens.AccessToken);

        var redeemResponse = await _client.PostAsJsonAsync("/api/licensing/redeem",
            new RedeemActivationCodeRequest(TestUserFlow.SeededActivationCode));

        redeemResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var entitlements = await _client.GetFromJsonAsync<EntitlementSnapshot>("/api/me/entitlements");

        entitlements!.Tier.Should().Be("pro_personal");
        entitlements.Features.Should().Contain(FeatureFlag.ExportPanel);
        entitlements.MaxDevices.Should().Be(3);
    }

    [Fact]
    public async Task Redeem_rejects_unknown_code()
    {
        var tokens = await TestUserFlow.CreateVerifiedUserAndLoginAsync(
            _client, _factory, "unknown-code@example.com");

        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", tokens.AccessToken);

        var response = await _client.PostAsJsonAsync("/api/licensing/redeem",
            new RedeemActivationCodeRequest("DOES-NOT-EXIST"));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Redeem_rejects_code_already_bound_to_another_account()
    {
        var first = await TestUserFlow.CreateVerifiedUserAndLoginAsync(
            _client, _factory, "first-owner@example.com");

        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", first.AccessToken);

        await _client.PostAsJsonAsync("/api/licensing/redeem",
            new RedeemActivationCodeRequest("TEST-PRO-2026-0002"));

        _client.DefaultRequestHeaders.Authorization = null;

        var second = await TestUserFlow.CreateVerifiedUserAndLoginAsync(
            _client, _factory, "second-owner@example.com");

        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", second.AccessToken);

        var response = await _client.PostAsJsonAsync("/api/licensing/redeem",
            new RedeemActivationCodeRequest("TEST-PRO-2026-0002"));

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }
}

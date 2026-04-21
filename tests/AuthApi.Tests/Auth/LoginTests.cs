using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using AuthApi.Tests.Infrastructure;
using Contracts;
using FluentAssertions;
using Xunit;

namespace AuthApi.Tests.Auth;

public sealed class LoginTests : IClassFixture<TestApiFactory>
{
    private readonly TestApiFactory _factory;
    private readonly HttpClient _client;

    public LoginTests(TestApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Verified_free_user_can_login_and_read_limited_entitlements()
    {
        var tokens = await TestUserFlow.CreateVerifiedUserAndLoginAsync(
            _client, _factory, "free-login@example.com");

        tokens.AccessToken.Should().NotBeNullOrWhiteSpace();
        tokens.EmailVerified.Should().BeTrue();

        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", tokens.AccessToken);

        var entitlements = await _client.GetFromJsonAsync<EntitlementSnapshot>("/api/me/entitlements");

        entitlements!.Tier.Should().Be("free");
        entitlements.Features.Should().Contain(FeatureFlag.BasicShell);
        entitlements.Features.Should().NotContain(FeatureFlag.PremiumPanel);
        entitlements.MaxDevices.Should().Be(1);
    }

    [Fact]
    public async Task Login_rejects_unverified_email()
    {
        await _client.PostAsJsonAsync("/api/auth/register",
            new RegisterRequest("unverified@example.com", "Passw0rd!"));

        var response = await _client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest("unverified@example.com", "Passw0rd!"));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}

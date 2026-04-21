using System.Net;
using System.Net.Http.Json;
using AuthApi.Tests.Infrastructure;
using Contracts;
using FluentAssertions;
using Xunit;

namespace AuthApi.Tests.Auth;

public sealed class RegisterTests : IClassFixture<TestApiFactory>
{
    private readonly TestApiFactory _factory;
    private readonly HttpClient _client;

    public RegisterTests(TestApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Register_creates_free_user_and_sends_verification_email()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/register",
            new RegisterRequest("new-user@example.com", "Passw0rd!"));

        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var payload = await response.Content.ReadFromJsonAsync<RegisterResponse>();
        payload!.EmailVerificationSent.Should().BeTrue();
        payload.UserId.Should().NotBeNullOrWhiteSpace();

        _factory.Emails.SentMessages.Should().ContainSingle(x => x.Email == "new-user@example.com");
    }

    [Fact]
    public async Task Register_rejects_duplicate_email()
    {
        await _client.PostAsJsonAsync("/api/auth/register",
            new RegisterRequest("dup@example.com", "Passw0rd!"));

        var second = await _client.PostAsJsonAsync("/api/auth/register",
            new RegisterRequest("dup@example.com", "Passw0rd!"));

        second.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }
}

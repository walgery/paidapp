using System.Net;
using System.Net.Http.Json;
using AuthApi.Tests.Infrastructure;
using Contracts;
using FluentAssertions;
using Xunit;

namespace AuthApi.Tests.Auth;

public sealed class EmailVerificationExpiryTests : IClassFixture<TestApiFactory>
{
    private readonly HttpClient _client;

    public EmailVerificationExpiryTests(TestApiFactory factory) => _client = factory.CreateClient();

    [Fact]
    public async Task Wrong_code_is_rejected()
    {
        await _client.PostAsJsonAsync("/api/auth/register",
            new RegisterRequest("late@example.com", "Passw0rd!"));

        var response = await _client.PostAsJsonAsync("/api/auth/verify-email",
            new VerifyEmailRequest("late@example.com", "000000"));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}

using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using AuthApi.Tests.Infrastructure;
using Contracts;
using FluentAssertions;
using Xunit;

namespace AuthApi.Tests.Devices;

public sealed class SessionHeartbeatTests : IClassFixture<TestApiFactory>
{
    private readonly TestApiFactory _factory;

    public SessionHeartbeatTests(TestApiFactory factory) => _factory = factory;

    [Fact]
    public async Task Second_full_session_is_rejected_when_first_session_is_active()
    {
        var clientA = _factory.CreateClient();
        var tokensA = await TestUserFlow.CreateVerifiedProUserAndLoginAsync(
            clientA, _factory, "sessions-a@example.com");

        clientA.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", tokensA.AccessToken);

        var first = await clientA.PostAsJsonAsync("/api/devices/check-in",
            new DeviceCheckInRequest("inst-primary", "Primary", "windows", "1.0.0", false));
        first.StatusCode.Should().Be(HttpStatusCode.OK);

        var heartbeat = await clientA.PostAsync("/api/sessions/heartbeat", content: null);
        heartbeat.StatusCode.Should().Be(HttpStatusCode.OK);

        var clientB = _factory.CreateClient();
        var loginResponseB = await clientB.PostAsJsonAsync("/api/auth/login",
            new LoginRequest("sessions-a@example.com", TestUserFlow.DefaultPassword));
        var tokensB = (await loginResponseB.Content.ReadFromJsonAsync<AuthTokensResponse>())!;

        clientB.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", tokensB.AccessToken);

        var second = await clientB.PostAsJsonAsync("/api/devices/check-in",
            new DeviceCheckInRequest("inst-secondary", "Secondary", "windows", "1.0.0", false));

        second.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Force_takeover_replaces_active_session()
    {
        var clientA = _factory.CreateClient();
        var tokensA = await TestUserFlow.CreateVerifiedProUserAndLoginAsync(
            clientA, _factory, "sessions-take@example.com");

        clientA.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", tokensA.AccessToken);

        await clientA.PostAsJsonAsync("/api/devices/check-in",
            new DeviceCheckInRequest("inst-primary", "Primary", "windows", "1.0.0", false));
        await clientA.PostAsync("/api/sessions/heartbeat", content: null);

        var clientB = _factory.CreateClient();
        var loginResponseB = await clientB.PostAsJsonAsync("/api/auth/login",
            new LoginRequest("sessions-take@example.com", TestUserFlow.DefaultPassword));
        var tokensB = (await loginResponseB.Content.ReadFromJsonAsync<AuthTokensResponse>())!;

        clientB.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", tokensB.AccessToken);

        var second = await clientB.PostAsJsonAsync("/api/devices/check-in",
            new DeviceCheckInRequest("inst-secondary", "Secondary", "windows", "1.0.0", true));

        second.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}

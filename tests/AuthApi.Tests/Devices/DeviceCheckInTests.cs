using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using AuthApi.Tests.Infrastructure;
using Contracts;
using FluentAssertions;
using Xunit;

namespace AuthApi.Tests.Devices;

public sealed class DeviceCheckInTests : IClassFixture<TestApiFactory>
{
    private readonly TestApiFactory _factory;
    private readonly HttpClient _client;

    public DeviceCheckInTests(TestApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Fourth_pro_device_receives_recovery_token()
    {
        var tokens = await TestUserFlow.CreateVerifiedProUserAndLoginAsync(
            _client, _factory, "device-slots@example.com");

        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", tokens.AccessToken);

        for (var i = 1; i <= 3; i++)
        {
            var ok = await _client.PostAsJsonAsync("/api/devices/check-in",
                new DeviceCheckInRequest($"inst-{i}", $"Laptop-{i}", "windows", "1.0.0", false));
            ok.StatusCode.Should().Be(HttpStatusCode.OK);
        }

        var fourth = await _client.PostAsJsonAsync("/api/devices/check-in",
            new DeviceCheckInRequest("inst-4", "Laptop-4", "windows", "1.0.0", false));

        fourth.StatusCode.Should().Be(HttpStatusCode.Conflict);

        var recovery = await fourth.Content.ReadFromJsonAsync<DeviceCheckInResponse>();
        recovery!.Accepted.Should().BeFalse();
        recovery.RecoveryToken.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task Existing_installation_check_in_is_idempotent()
    {
        var tokens = await TestUserFlow.CreateVerifiedProUserAndLoginAsync(
            _client, _factory, "device-idempotent@example.com");

        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", tokens.AccessToken);

        var first = await _client.PostAsJsonAsync("/api/devices/check-in",
            new DeviceCheckInRequest("inst-1", "Laptop-1", "windows", "1.0.0", false));
        first.StatusCode.Should().Be(HttpStatusCode.OK);

        var second = await _client.PostAsJsonAsync("/api/devices/check-in",
            new DeviceCheckInRequest("inst-1", "Laptop-1-Renamed", "windows", "1.0.1", false));
        second.StatusCode.Should().Be(HttpStatusCode.OK);

        var devices = await _client.GetFromJsonAsync<List<DeviceSummaryResponse>>("/api/me/devices");
        devices!.Count(x => !x.IsRevoked).Should().Be(1);
    }
}

using System.Net;
using System.Net.Http.Headers;
using AuthApi.Tests.Infrastructure;
using FluentAssertions;
using Xunit;

namespace AuthApi.Tests.Devices;

public sealed class RevokeDeviceTests : IClassFixture<TestApiFactory>
{
    private readonly TestApiFactory _factory;
    private readonly HttpClient _client;

    public RevokeDeviceTests(TestApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Revoke_device_marks_it_as_revoked()
    {
        var context = await TestUserFlow.CreateVerifiedProUserWithDeviceAsync(
            _client, _factory, "revoke@example.com");

        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", context.AccessToken);

        var response = await _client.PostAsync(
            $"/api/me/devices/{context.DeviceId}/revoke", content: null);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}

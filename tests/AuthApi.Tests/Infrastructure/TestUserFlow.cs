using System.Net.Http.Headers;
using System.Net.Http.Json;
using Contracts;

namespace AuthApi.Tests.Infrastructure;

public static class TestUserFlow
{
    public const string DefaultPassword = "Passw0rd!";
    public const string SeededActivationCode = "TEST-PRO-2026-0001";

    public static async Task<AuthTokensResponse> CreateVerifiedUserAndLoginAsync(
        HttpClient client,
        TestApiFactory factory,
        string email)
    {
        await client.PostAsJsonAsync("/api/auth/register",
            new RegisterRequest(email, DefaultPassword));

        var code = factory.Emails.LatestCodeFor(email);

        await client.PostAsJsonAsync("/api/auth/verify-email",
            new VerifyEmailRequest(email, code));

        var loginResponse = await client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest(email, DefaultPassword));

        loginResponse.EnsureSuccessStatusCode();

        return (await loginResponse.Content.ReadFromJsonAsync<AuthTokensResponse>())!;
    }

    public static async Task<AuthTokensResponse> CreateVerifiedProUserAndLoginAsync(
        HttpClient client,
        TestApiFactory factory,
        string email)
    {
        var tokens = await CreateVerifiedUserAndLoginAsync(client, factory, email);

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", tokens.AccessToken);

        var uniqueCode = await factory.SeedProActivationCodeAsync();
        var redeemResponse = await client.PostAsJsonAsync("/api/licensing/redeem",
            new RedeemActivationCodeRequest(uniqueCode));

        redeemResponse.EnsureSuccessStatusCode();
        return tokens;
    }

    public static async Task<(string AccessToken, Guid DeviceId)> CreateVerifiedProUserWithDeviceAsync(
        HttpClient client,
        TestApiFactory factory,
        string email,
        string installationId = "inst-support")
    {
        var tokens = await CreateVerifiedProUserAndLoginAsync(client, factory, email);

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", tokens.AccessToken);

        var checkInResponse = await client.PostAsJsonAsync("/api/devices/check-in",
            new DeviceCheckInRequest(installationId, "Support Device", "windows", "1.0.0", false));

        checkInResponse.EnsureSuccessStatusCode();

        var devices = await client.GetFromJsonAsync<List<DeviceSummaryResponse>>("/api/me/devices");
        var deviceId = devices!.Single(x => x.InstallationId == installationId).DeviceId;

        return (tokens.AccessToken, deviceId);
    }
}

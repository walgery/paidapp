using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Contracts;

namespace DesktopClient.Services;

public sealed class AuthApiClient(HttpClient httpClient, SessionState sessionState)
{
    public async Task<RegisterResponse?> RegisterAsync(RegisterRequest request, CancellationToken ct = default)
    {
        var response = await httpClient.PostAsJsonAsync("/api/auth/register", request, ct);
        await EnsureSuccessAsync(response);
        return await response.Content.ReadFromJsonAsync<RegisterResponse>(cancellationToken: ct);
    }

    public async Task VerifyEmailAsync(VerifyEmailRequest request, CancellationToken ct = default)
    {
        var response = await httpClient.PostAsJsonAsync("/api/auth/verify-email", request, ct);
        await EnsureSuccessAsync(response);
    }

    public async Task<AuthTokensResponse> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        var response = await httpClient.PostAsJsonAsync("/api/auth/login", request, ct);
        await EnsureSuccessAsync(response);

        var tokens = await response.Content.ReadFromJsonAsync<AuthTokensResponse>(cancellationToken: ct)
                     ?? throw new InvalidOperationException("Login returned no tokens.");
        return tokens;
    }

    public async Task<DeviceCheckInResponse> CheckInDeviceAsync(DeviceCheckInRequest request, CancellationToken ct = default)
    {
        AttachAccessToken();
        var response = await httpClient.PostAsJsonAsync("/api/devices/check-in", request, ct);
        var payload = await response.Content.ReadFromJsonAsync<DeviceCheckInResponse>(cancellationToken: ct);

        if (response.StatusCode == HttpStatusCode.Conflict && payload is not null)
            return payload;

        await EnsureSuccessAsync(response);
        return payload ?? new DeviceCheckInResponse(true, null, null);
    }

    public async Task RedeemActivationCodeAsync(RedeemActivationCodeRequest request, CancellationToken ct = default)
    {
        AttachAccessToken();
        var response = await httpClient.PostAsJsonAsync("/api/licensing/redeem", request, ct);
        await EnsureSuccessAsync(response);
    }

    public async Task<EntitlementSnapshot> GetEntitlementsAsync(CancellationToken ct = default)
    {
        AttachAccessToken();
        var snapshot = await httpClient.GetFromJsonAsync<EntitlementSnapshot>("/api/me/entitlements", ct)
                       ?? throw new InvalidOperationException("Entitlements response was empty.");
        return snapshot;
    }

    public async Task<IReadOnlyList<DeviceSummaryResponse>> GetDevicesAsync(CancellationToken ct = default)
    {
        AttachAccessToken();
        var devices = await httpClient.GetFromJsonAsync<List<DeviceSummaryResponse>>("/api/me/devices", ct);
        return devices ?? new List<DeviceSummaryResponse>();
    }

    public async Task RevokeDeviceAsync(Guid deviceId, CancellationToken ct = default)
    {
        AttachAccessToken();
        var response = await httpClient.PostAsync($"/api/me/devices/{deviceId}/revoke", content: null, ct);
        await EnsureSuccessAsync(response);
    }

    public async Task HeartbeatAsync(CancellationToken ct = default)
    {
        AttachAccessToken();
        var response = await httpClient.PostAsync("/api/sessions/heartbeat", content: null, ct);
        await EnsureSuccessAsync(response);
    }

    private void AttachAccessToken()
    {
        if (!string.IsNullOrWhiteSpace(sessionState.AccessToken))
        {
            httpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", sessionState.AccessToken);
        }
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage response)
    {
        if (response.IsSuccessStatusCode)
            return;

        var body = await response.Content.ReadAsStringAsync();
        throw new HttpRequestException(
            $"{(int)response.StatusCode} {response.ReasonPhrase}: {body}",
            inner: null,
            statusCode: response.StatusCode);
    }
}

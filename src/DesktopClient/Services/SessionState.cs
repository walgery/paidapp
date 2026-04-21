using CommunityToolkit.Mvvm.ComponentModel;
using Contracts;

namespace DesktopClient.Services;

public sealed partial class SessionState : ObservableObject
{
    [ObservableProperty]
    private string? email;

    [ObservableProperty]
    private string accessToken = string.Empty;

    [ObservableProperty]
    private string refreshToken = string.Empty;

    [ObservableProperty]
    private EntitlementSnapshot? entitlements;

    [ObservableProperty]
    private bool isAuthenticated;

    public void UpdateTokens(string access, string refresh, string userEmail)
    {
        AccessToken = access;
        RefreshToken = refresh;
        Email = userEmail;
        IsAuthenticated = !string.IsNullOrWhiteSpace(access);
    }

    public void UpdateEntitlements(EntitlementSnapshot snapshot)
    {
        Entitlements = snapshot;
    }

    public void Clear()
    {
        AccessToken = string.Empty;
        RefreshToken = string.Empty;
        Email = null;
        Entitlements = null;
        IsAuthenticated = false;
    }
}

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Contracts;
using DesktopClient.Services;

namespace DesktopClient.ViewModels;

public sealed partial class AuthViewModel(
    AuthApiClient apiClient,
    TokenStore tokenStore,
    EntitlementCache entitlementCache,
    InstallationIdProvider installationIdProvider,
    SessionState sessionState) : ObservableObject
{
    [ObservableProperty]
    private string email = string.Empty;

    [ObservableProperty]
    private string password = string.Empty;

    [ObservableProperty]
    private string verificationCode = string.Empty;

    [ObservableProperty]
    private string activationCode = string.Empty;

    [ObservableProperty]
    private string status = string.Empty;

    [ObservableProperty]
    private bool isBusy;

    [RelayCommand]
    private async Task RegisterAsync()
    {
        try
        {
            IsBusy = true;
            Status = "Registering...";
            await apiClient.RegisterAsync(new RegisterRequest(Email, Password));
            Status = "Registered. A verification code has been sent. Check server logs in dev mode.";
        }
        catch (Exception ex)
        {
            Status = $"Register failed: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task VerifyEmailAsync()
    {
        try
        {
            IsBusy = true;
            Status = "Verifying email...";
            await apiClient.VerifyEmailAsync(new VerifyEmailRequest(Email, VerificationCode));
            Status = "Email verified. You can log in now.";
        }
        catch (Exception ex)
        {
            Status = $"Verify failed: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task LoginAsync()
    {
        try
        {
            IsBusy = true;
            Status = "Logging in...";
            var tokens = await apiClient.LoginAsync(new LoginRequest(Email, Password));
            tokenStore.Save(tokens.AccessToken, tokens.RefreshToken);
            sessionState.UpdateTokens(tokens.AccessToken, tokens.RefreshToken, Email);

            var checkIn = await apiClient.CheckInDeviceAsync(new DeviceCheckInRequest(
                installationIdProvider.GetOrCreate(),
                Environment.MachineName,
                "windows",
                "1.0.0",
                ForceTakeover: false));

            if (!checkIn.Accepted)
            {
                if (!string.IsNullOrWhiteSpace(checkIn.RecoveryToken))
                {
                    Status = "Device limit reached. Open Device Center to revoke an old device, then retry login.";
                    return;
                }

                Status = checkIn.Message ?? "Another device is active. Try again with takeover.";
                return;
            }

            var entitlements = await apiClient.GetEntitlementsAsync();
            entitlementCache.Save(entitlements);
            sessionState.UpdateEntitlements(entitlements);
            Status = $"Logged in as {entitlements.Tier}.";
        }
        catch (Exception ex)
        {
            Status = $"Login failed: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task RedeemActivationCodeAsync()
    {
        try
        {
            IsBusy = true;
            Status = "Redeeming activation code...";
            await apiClient.RedeemActivationCodeAsync(new RedeemActivationCodeRequest(ActivationCode));

            var entitlements = await apiClient.GetEntitlementsAsync();
            entitlementCache.Save(entitlements);
            sessionState.UpdateEntitlements(entitlements);
            Status = $"Activation successful. Tier: {entitlements.Tier}.";
        }
        catch (Exception ex)
        {
            Status = $"Activation failed: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void Logout()
    {
        tokenStore.Clear();
        entitlementCache.Clear();
        sessionState.Clear();
        Email = string.Empty;
        Password = string.Empty;
        VerificationCode = string.Empty;
        ActivationCode = string.Empty;
        Status = "Logged out.";
    }
}

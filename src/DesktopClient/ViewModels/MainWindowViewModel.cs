using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DesktopClient.Services;

namespace DesktopClient.ViewModels;

public sealed partial class MainWindowViewModel : ObservableObject
{
    public MainWindowViewModel(
        AuthViewModel auth,
        DashboardViewModel dashboard,
        DeviceCenterViewModel deviceCenter,
        SessionState sessionState)
    {
        Auth = auth;
        Dashboard = dashboard;
        DeviceCenter = deviceCenter;
        SessionState = sessionState;
        sessionState.PropertyChanged += (_, _) => OnPropertyChanged(nameof(StatusText));
    }

    public AuthViewModel Auth { get; }
    public DashboardViewModel Dashboard { get; }
    public DeviceCenterViewModel DeviceCenter { get; }
    public SessionState SessionState { get; }

    [ObservableProperty]
    private string currentPage = "login";

    public string StatusText =>
        SessionState.IsAuthenticated
            ? $"Signed in as {SessionState.Email} | Tier: {SessionState.Entitlements?.Tier ?? "unknown"}"
            : "Not signed in";

    [RelayCommand]
    private void Navigate(string? target)
    {
        if (string.IsNullOrWhiteSpace(target)) return;
        CurrentPage = target;

        if (target == "devices")
        {
            _ = DeviceCenter.LoadCommand.ExecuteAsync(null);
        }
    }
}

using CommunityToolkit.Mvvm.ComponentModel;
using Contracts;
using DesktopClient.Services;

namespace DesktopClient.ViewModels;

public sealed partial class DashboardViewModel : ObservableObject
{
    private readonly FeatureGateService _gates;
    private readonly SessionState _sessionState;

    public DashboardViewModel(FeatureGateService gates, SessionState sessionState)
    {
        _gates = gates;
        _sessionState = sessionState;
        _sessionState.PropertyChanged += (_, _) => Refresh();
        Refresh();
    }

    [ObservableProperty]
    private string tier = "not signed in";

    [ObservableProperty]
    private string upgradeMessage = "Please log in to see your entitlements.";

    [ObservableProperty]
    private bool canUseBasicShell;

    [ObservableProperty]
    private bool canUsePremiumPanel;

    [ObservableProperty]
    private bool canUseAdvancedControls;

    [ObservableProperty]
    private bool canUseExportPanel;

    public void Refresh()
    {
        var snapshot = _sessionState.Entitlements;
        Tier = snapshot?.Tier ?? "not signed in";

        CanUseBasicShell = _gates.IsEnabled(snapshot, FeatureFlag.BasicShell);
        CanUsePremiumPanel = _gates.IsEnabled(snapshot, FeatureFlag.PremiumPanel);
        CanUseAdvancedControls = _gates.IsEnabled(snapshot, FeatureFlag.AdvancedControls);
        CanUseExportPanel = _gates.IsEnabled(snapshot, FeatureFlag.ExportPanel);

        UpgradeMessage = snapshot?.Tier switch
        {
            "pro_personal" => "Pro account: all mock features are unlocked.",
            "free" => "Free account: premium mock features are locked. Redeem an activation code to upgrade.",
            _ => "Please log in to see your entitlements."
        };
    }
}

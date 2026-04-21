using Contracts;
using DesktopClient.Services;
using FluentAssertions;
using Xunit;

namespace DesktopClient.Tests;

public sealed class FeatureGateServiceTests
{
    [Fact]
    public void Free_snapshot_blocks_premium_features()
    {
        var snapshot = new EntitlementSnapshot(
            UserId: "user-1",
            Tier: "free",
            EmailVerified: true,
            Features: new[] { FeatureFlag.BasicShell, FeatureFlag.DeviceCenter, FeatureFlag.ActivationCenter },
            MaxDevices: 1,
            MaxConcurrentSessions: 1,
            SnapshotExpiresAt: DateTimeOffset.UtcNow.AddHours(1),
            OfflineGraceUntil: DateTimeOffset.UtcNow.AddDays(7),
            Signature: "signed");

        var service = new FeatureGateService();

        service.IsEnabled(snapshot, FeatureFlag.PremiumPanel).Should().BeFalse();
        service.IsEnabled(snapshot, FeatureFlag.BasicShell).Should().BeTrue();
    }

    [Fact]
    public void Null_snapshot_blocks_everything()
    {
        var service = new FeatureGateService();
        service.IsEnabled(null, FeatureFlag.BasicShell).Should().BeFalse();
    }

    [Fact]
    public void Pro_snapshot_enables_all_declared_features()
    {
        var snapshot = new EntitlementSnapshot(
            UserId: "user-2",
            Tier: "pro_personal",
            EmailVerified: true,
            Features: new[]
            {
                FeatureFlag.BasicShell,
                FeatureFlag.DeviceCenter,
                FeatureFlag.ActivationCenter,
                FeatureFlag.PremiumPanel,
                FeatureFlag.AdvancedControls,
                FeatureFlag.ExportPanel
            },
            MaxDevices: 3,
            MaxConcurrentSessions: 1,
            SnapshotExpiresAt: DateTimeOffset.UtcNow.AddHours(1),
            OfflineGraceUntil: DateTimeOffset.UtcNow.AddDays(7),
            Signature: "signed");

        var service = new FeatureGateService();

        service.IsEnabled(snapshot, FeatureFlag.PremiumPanel).Should().BeTrue();
        service.IsEnabled(snapshot, FeatureFlag.ExportPanel).Should().BeTrue();
    }
}

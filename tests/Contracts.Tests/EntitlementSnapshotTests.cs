using Contracts;
using FluentAssertions;
using Xunit;

namespace Contracts.Tests;

public sealed class EntitlementSnapshotTests
{
    [Fact]
    public void Pro_snapshot_contains_expected_limits_and_features()
    {
        var snapshot = new EntitlementSnapshot(
            UserId: "user-123",
            Tier: "pro_personal",
            EmailVerified: true,
            Features: new[] { FeatureFlag.BasicShell, FeatureFlag.PremiumPanel },
            MaxDevices: 3,
            MaxConcurrentSessions: 1,
            SnapshotExpiresAt: new DateTimeOffset(2026, 4, 21, 0, 0, 0, TimeSpan.Zero),
            OfflineGraceUntil: new DateTimeOffset(2026, 4, 28, 0, 0, 0, TimeSpan.Zero),
            Signature: "signed-value");

        snapshot.MaxDevices.Should().Be(3);
        snapshot.Features.Should().Contain(FeatureFlag.PremiumPanel);
    }

    [Fact]
    public void Free_snapshot_does_not_contain_premium_features()
    {
        var snapshot = new EntitlementSnapshot(
            UserId: "user-456",
            Tier: "free",
            EmailVerified: true,
            Features: new[] { FeatureFlag.BasicShell, FeatureFlag.DeviceCenter, FeatureFlag.ActivationCenter },
            MaxDevices: 1,
            MaxConcurrentSessions: 1,
            SnapshotExpiresAt: new DateTimeOffset(2026, 4, 21, 0, 0, 0, TimeSpan.Zero),
            OfflineGraceUntil: new DateTimeOffset(2026, 4, 28, 0, 0, 0, TimeSpan.Zero),
            Signature: "signed-value");

        snapshot.Features.Should().NotContain(FeatureFlag.PremiumPanel);
        snapshot.MaxDevices.Should().Be(1);
    }
}

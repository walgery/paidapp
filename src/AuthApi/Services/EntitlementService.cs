using AuthApi.Data.Entities;
using Contracts;

namespace AuthApi.Services;

public sealed class EntitlementService
{
    public EntitlementSnapshot BuildSnapshot(AppUser user)
    {
        var now = DateTimeOffset.UtcNow;
        return user.Tier switch
        {
            "pro_personal" => new EntitlementSnapshot(
                UserId: user.Id.ToString(),
                Tier: user.Tier,
                EmailVerified: user.EmailVerified,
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
                SnapshotExpiresAt: now.AddHours(6),
                OfflineGraceUntil: now.AddDays(7),
                Signature: "signed-dev-snapshot"),
            _ => new EntitlementSnapshot(
                UserId: user.Id.ToString(),
                Tier: "free",
                EmailVerified: user.EmailVerified,
                Features: new[]
                {
                    FeatureFlag.BasicShell,
                    FeatureFlag.DeviceCenter,
                    FeatureFlag.ActivationCenter
                },
                MaxDevices: 1,
                MaxConcurrentSessions: 1,
                SnapshotExpiresAt: now.AddHours(6),
                OfflineGraceUntil: now.AddDays(7),
                Signature: "signed-dev-snapshot")
        };
    }
}

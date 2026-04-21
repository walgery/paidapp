using Contracts;

namespace DesktopClient.Services;

public sealed class FeatureGateService
{
    public bool IsEnabled(EntitlementSnapshot? snapshot, FeatureFlag feature) =>
        snapshot is not null && snapshot.Features.Contains(feature);
}

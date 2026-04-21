namespace Contracts;

public sealed record RedeemActivationCodeRequest(string ActivationCode);

public sealed record EntitlementSnapshot(
    string UserId,
    string Tier,
    bool EmailVerified,
    IReadOnlyCollection<FeatureFlag> Features,
    int MaxDevices,
    int MaxConcurrentSessions,
    DateTimeOffset SnapshotExpiresAt,
    DateTimeOffset OfflineGraceUntil,
    string Signature);

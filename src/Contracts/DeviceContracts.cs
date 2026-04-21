namespace Contracts;

public sealed record DeviceCheckInRequest(
    string InstallationId,
    string DeviceName,
    string Platform,
    string AppVersion,
    bool ForceTakeover);

public sealed record DeviceSummaryResponse(
    Guid DeviceId,
    string DeviceName,
    string InstallationId,
    bool IsCurrentDevice,
    bool IsRevoked,
    DateTimeOffset LastSeenAt);

public sealed record DeviceCheckInResponse(
    bool Accepted,
    string? RecoveryToken,
    string? Message);

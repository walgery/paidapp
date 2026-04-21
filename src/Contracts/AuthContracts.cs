namespace Contracts;

public sealed record RegisterRequest(string Email, string Password);

public sealed record RegisterResponse(string UserId, bool EmailVerificationSent);

public sealed record VerifyEmailRequest(string Email, string Code);

public sealed record LoginRequest(string Email, string Password);

public sealed record AuthTokensResponse(
    string AccessToken,
    string RefreshToken,
    bool RequiresDeviceCheckIn,
    bool EmailVerified);

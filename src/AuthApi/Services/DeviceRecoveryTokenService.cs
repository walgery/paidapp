using AuthApi.Data.Entities;
using AuthApi.Security;

namespace AuthApi.Services;

public sealed class DeviceRecoveryTokenService(JwtService jwtService)
{
    public string Create(AppUser user) =>
        jwtService.CreateAccessToken(user.Id, user.Email, scope: "device_recovery");
}

using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using AuthApi.Data;
using AuthApi.Data.Entities;
using AuthApi.Services;
using Contracts;
using Microsoft.EntityFrameworkCore;

namespace AuthApi.Features.Devices;

public static class DeviceEndpoints
{
    private static readonly TimeSpan ActiveSessionWindow = TimeSpan.FromMinutes(15);

    public static IEndpointRouteBuilder MapDeviceEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/devices/check-in", CheckInAsync).RequireAuthorization("full");
        app.MapGet("/api/me/devices", ListDevicesAsync).RequireAuthorization();
        app.MapPost("/api/me/devices/{deviceId:guid}/revoke", RevokeDeviceAsync).RequireAuthorization();
        app.MapPost("/api/sessions/heartbeat", HeartbeatAsync).RequireAuthorization("full");
        return app;
    }

    private static async Task<IResult> CheckInAsync(
        DeviceCheckInRequest request,
        ClaimsPrincipal principal,
        AppDbContext db,
        EntitlementService entitlementService,
        DeviceRecoveryTokenService recoveryTokenService,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId(principal);
        var sessionId = TryGetSessionId(principal);

        var user = await db.Users.SingleAsync(x => x.Id == userId, cancellationToken);
        var limits = entitlementService.BuildSnapshot(user);

        var existing = await db.UserDevices.SingleOrDefaultAsync(
            x => x.UserId == userId && x.InstallationId == request.InstallationId,
            cancellationToken);

        UserDevice device;
        if (existing is not null)
        {
            if (existing.RevokedAt is not null)
            {
                existing.RevokedAt = null;
            }

            existing.LastSeenAt = DateTimeOffset.UtcNow;
            existing.DeviceName = request.DeviceName;
            existing.AppVersion = request.AppVersion;
            existing.Platform = request.Platform;
            device = existing;
        }
        else
        {
            var activeDeviceCount = await db.UserDevices
                .CountAsync(
                    x => x.UserId == userId && x.RevokedAt == null,
                    cancellationToken);

            if (activeDeviceCount >= limits.MaxDevices)
            {
                var recoveryToken = recoveryTokenService.Create(user);
                return Results.Conflict(new DeviceCheckInResponse(
                    Accepted: false,
                    RecoveryToken: recoveryToken,
                    Message: "Device limit reached. Revoke an old device."));
            }

            device = new UserDevice
            {
                UserId = userId,
                InstallationId = request.InstallationId,
                DeviceName = request.DeviceName,
                Platform = request.Platform,
                AppVersion = request.AppVersion
            };

            db.UserDevices.Add(device);
        }

        var activeCutoff = DateTimeOffset.UtcNow.Subtract(ActiveSessionWindow);

        var otherSessions = await db.UserSessions
            .Where(x => x.UserId == userId &&
                        x.Scope == "full" &&
                        x.RevokedAt == null &&
                        (sessionId == null || x.Id != sessionId))
            .ToListAsync(cancellationToken);

        foreach (var priorOnThisDevice in otherSessions.Where(x => x.DeviceId == device.Id))
            priorOnThisDevice.RevokedAt = DateTimeOffset.UtcNow;

        var activeOnOtherDevices = otherSessions
            .Where(x => x.DeviceId != device.Id)
            .Where(x => x.LastHeartbeatAt is not null && x.LastHeartbeatAt >= activeCutoff)
            .ToList();

        if (activeOnOtherDevices.Count >= limits.MaxConcurrentSessions)
        {
            if (!request.ForceTakeover)
            {
                return Results.Conflict(new DeviceCheckInResponse(
                    Accepted: false,
                    RecoveryToken: null,
                    Message: "Another device is active. Retry with ForceTakeover to sign out the other device."));
            }

            foreach (var stale in activeOnOtherDevices)
                stale.RevokedAt = DateTimeOffset.UtcNow;
        }

        if (sessionId is not null)
        {
            var currentSession = await db.UserSessions
                .SingleOrDefaultAsync(x => x.Id == sessionId.Value, cancellationToken);

            if (currentSession is not null)
            {
                currentSession.DeviceId = device.Id;
                currentSession.Scope = "full";
                currentSession.LastHeartbeatAt = DateTimeOffset.UtcNow;
            }
        }

        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(new DeviceCheckInResponse(true, null, null));
    }

    private static async Task<IResult> ListDevicesAsync(
        ClaimsPrincipal principal,
        AppDbContext db,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId(principal);

        var devices = await db.UserDevices
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.LastSeenAt)
            .Select(x => new DeviceSummaryResponse(
                x.Id,
                x.DeviceName,
                x.InstallationId,
                false,
                x.RevokedAt != null,
                x.LastSeenAt))
            .ToListAsync(cancellationToken);

        return Results.Ok(devices);
    }

    private static async Task<IResult> RevokeDeviceAsync(
        Guid deviceId,
        ClaimsPrincipal principal,
        AppDbContext db,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId(principal);

        var device = await db.UserDevices
            .SingleOrDefaultAsync(
                x => x.Id == deviceId && x.UserId == userId,
                cancellationToken);

        if (device is null)
            return Results.NotFound();

        device.RevokedAt = DateTimeOffset.UtcNow;

        var deviceSessions = await db.UserSessions
            .Where(x => x.UserId == userId &&
                        x.DeviceId == deviceId &&
                        x.RevokedAt == null)
            .ToListAsync(cancellationToken);

        foreach (var session in deviceSessions)
            session.RevokedAt = DateTimeOffset.UtcNow;

        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok();
    }

    private static async Task<IResult> HeartbeatAsync(
        ClaimsPrincipal principal,
        AppDbContext db,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId(principal);
        var sessionId = TryGetSessionId(principal);

        UserSession? session;
        if (sessionId is not null)
        {
            session = await db.UserSessions.SingleOrDefaultAsync(
                x => x.Id == sessionId.Value && x.UserId == userId && x.RevokedAt == null,
                cancellationToken);
        }
        else
        {
            session = await db.UserSessions
                .Where(x => x.UserId == userId && x.RevokedAt == null)
                .OrderByDescending(x => x.CreatedAt)
                .FirstOrDefaultAsync(cancellationToken);
        }

        if (session is null)
            return Results.Unauthorized();

        session.LastHeartbeatAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok();
    }

    private static Guid GetUserId(ClaimsPrincipal principal)
    {
        var sub = principal.FindFirstValue(JwtRegisteredClaimNames.Sub)
                  ?? principal.FindFirstValue(ClaimTypes.NameIdentifier)
                  ?? throw new InvalidOperationException("Missing sub claim.");
        return Guid.Parse(sub);
    }

    private static Guid? TryGetSessionId(ClaimsPrincipal principal)
    {
        var sid = principal.FindFirstValue("sid");
        return Guid.TryParse(sid, out var id) ? id : null;
    }
}

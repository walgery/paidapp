using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using AuthApi.Data;
using AuthApi.Data.Entities;
using AuthApi.Security;
using AuthApi.Services;
using Contracts;
using Microsoft.EntityFrameworkCore;

namespace AuthApi.Features.Licensing;

public static class LicensingEndpoints
{
    public static IEndpointRouteBuilder MapLicensingEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/me/entitlements", GetEntitlementsAsync).RequireAuthorization("full");
        app.MapPost("/api/licensing/redeem", RedeemAsync).RequireAuthorization("full");
        return app;
    }

    private static async Task<IResult> GetEntitlementsAsync(
        ClaimsPrincipal principal,
        AppDbContext db,
        EntitlementService entitlementService,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId(principal);
        var user = await db.Users.SingleAsync(x => x.Id == userId, cancellationToken);
        return Results.Ok(entitlementService.BuildSnapshot(user));
    }

    private static async Task<IResult> RedeemAsync(
        RedeemActivationCodeRequest request,
        ClaimsPrincipal principal,
        AppDbContext db,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.ActivationCode))
            return Results.BadRequest(new { message = "Activation code is required." });

        var userId = GetUserId(principal);
        var normalized = request.ActivationCode.Trim().ToUpperInvariant();
        var codeHash = TokenHasher.Sha256(normalized);

        var activation = await db.ActivationCodes
            .SingleOrDefaultAsync(x => x.CodeHash == codeHash, cancellationToken);

        if (activation is null || activation.RevokedAt is not null)
            return Results.NotFound(new { message = "Activation code not found." });

        if (activation.BoundUserId is not null && activation.BoundUserId != userId)
            return Results.Conflict(new { message = "Activation code already bound to another account." });

        activation.BoundUserId = userId;
        activation.RedeemedAt = DateTimeOffset.UtcNow;

        var user = await db.Users.SingleAsync(x => x.Id == userId, cancellationToken);
        user.Tier = activation.PlanCode;

        var existingGrant = await db.LicenseGrants.SingleOrDefaultAsync(
            x => x.UserId == userId && x.RevokedAt == null,
            cancellationToken);

        if (existingGrant is null)
        {
            db.LicenseGrants.Add(new LicenseGrant
            {
                UserId = userId,
                Tier = activation.PlanCode,
                Source = "activation_code"
            });
        }
        else
        {
            existingGrant.Tier = activation.PlanCode;
        }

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
}

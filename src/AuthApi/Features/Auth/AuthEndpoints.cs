using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using AuthApi.Data;
using AuthApi.Data.Entities;
using AuthApi.Security;
using AuthApi.Services;
using Contracts;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AuthApi.Features.Auth;

public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/auth");
        group.MapPost("/register", RegisterAsync);
        group.MapPost("/verify-email", VerifyEmailAsync);
        group.MapPost("/login", LoginAsync);
        return app;
    }

    private static async Task<IResult> RegisterAsync(
        RegisterRequest request,
        AppDbContext db,
        IPasswordHasher<AppUser> passwordHasher,
        IEmailSender emailSender,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
            return Results.BadRequest(new { message = "Email and password are required." });

        var email = request.Email.Trim().ToLowerInvariant();

        var existing = await db.Users
            .AnyAsync(x => x.Email == email, cancellationToken);

        if (existing)
            return Results.Conflict(new { message = "Email already exists." });

        var user = new AppUser { Email = email };
        user.PasswordHash = passwordHasher.HashPassword(user, request.Password);

        var token = new EmailVerificationToken
        {
            UserId = user.Id,
            Code = Random.Shared.Next(100000, 999999).ToString(),
            ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(15)
        };

        db.Users.Add(user);
        db.EmailVerificationTokens.Add(token);
        await db.SaveChangesAsync(cancellationToken);

        await emailSender.SendVerificationCodeAsync(user.Email, token.Code, cancellationToken);

        return Results.Created(
            $"/api/users/{user.Id}",
            new RegisterResponse(user.Id.ToString(), EmailVerificationSent: true));
    }

    private static async Task<IResult> VerifyEmailAsync(
        VerifyEmailRequest request,
        AppDbContext db,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Code))
            return Results.BadRequest(new { message = "Email and code are required." });

        var email = request.Email.Trim().ToLowerInvariant();

        var user = await db.Users
            .SingleOrDefaultAsync(x => x.Email == email, cancellationToken);

        if (user is null)
            return Results.NotFound(new { message = "User not found." });

        var token = await db.EmailVerificationTokens
            .Where(x => x.UserId == user.Id && x.ConsumedAt == null)
            .OrderByDescending(x => x.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

        if (token is null ||
            token.ExpiresAt < DateTimeOffset.UtcNow ||
            token.Code != request.Code)
        {
            return Results.BadRequest(new { message = "Invalid or expired verification code." });
        }

        token.ConsumedAt = DateTimeOffset.UtcNow;
        user.EmailVerified = true;
        await db.SaveChangesAsync(cancellationToken);

        return Results.Ok();
    }

    private static async Task<IResult> LoginAsync(
        LoginRequest request,
        AppDbContext db,
        IPasswordHasher<AppUser> passwordHasher,
        JwtService jwtService,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
            return Results.Unauthorized();

        var email = request.Email.Trim().ToLowerInvariant();

        var user = await db.Users
            .SingleOrDefaultAsync(x => x.Email == email, cancellationToken);

        if (user is null)
            return Results.Unauthorized();

        var verification = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
        if (verification == PasswordVerificationResult.Failed)
            return Results.Unauthorized();

        if (!user.EmailVerified)
            return Results.BadRequest(new { message = "Email is not verified." });

        var refreshToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));

        var session = new UserSession
        {
            UserId = user.Id,
            RefreshTokenHash = TokenHasher.Sha256(refreshToken),
            Scope = "full",
            ExpiresAt = DateTimeOffset.UtcNow.AddDays(30)
        };

        db.UserSessions.Add(session);
        await db.SaveChangesAsync(cancellationToken);

        var accessToken = jwtService.CreateAccessToken(
            user.Id,
            user.Email,
            scope: "full",
            sessionId: session.Id);

        return Results.Ok(new AuthTokensResponse(
            AccessToken: accessToken,
            RefreshToken: refreshToken,
            RequiresDeviceCheckIn: true,
            EmailVerified: user.EmailVerified));
    }
}

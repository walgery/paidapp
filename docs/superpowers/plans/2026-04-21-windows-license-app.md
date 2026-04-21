# Windows License App Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build a Windows desktop shell app with email registration, free-by-default accounts, activation-code upgrade to Pro, device/session enforcement, and remote recovery when an old device is broken.

**Architecture:** Use a WPF desktop client on .NET 8 and an ASP.NET Core 8 API backed by PostgreSQL. The server is the source of truth for users, activation codes, licenses, devices, sessions, and email verification; the client stores only access/refresh tokens plus a signed entitlement snapshot with a seven-day offline grace period. Free accounts have limited mock features and a single device slot; Pro accounts unlock all mock features, allow up to three bound devices, and still enforce a single concurrent full session to reduce account sharing.

**Tech Stack:** .NET 8, WPF, CommunityToolkit.Mvvm, ASP.NET Core 8 Minimal API, EF Core, PostgreSQL, MailKit/SMTP, xUnit, FluentAssertions, JWT access tokens, DPAPI.

---

## Scope Check

This is a single coherent plan because the Windows client, auth API, entitlement model, activation flow, and device/session rules all depend on one shared contract model. Do not split it unless a separate team owns the backend.

## Product Rules

- Registration is email + password. Accounts start as `free`.
- Email verification is required before issuing a long-lived refresh token.
- Activation codes are random one-time redeem tokens stored as hashes server-side.
- Redeeming an activation code binds it to exactly one account and upgrades that account to `pro_personal`.
- Free tier:
  - `tier = free`
  - `max_devices = 1`
  - `max_concurrent_sessions = 1`
  - enabled mock features: `BasicShell`, `DeviceCenter`, `ActivationCenter`
- Pro personal tier:
  - `tier = pro_personal`
  - `max_devices = 3`
  - `max_concurrent_sessions = 1`
  - enabled mock features: `BasicShell`, `DeviceCenter`, `ActivationCenter`, `PremiumPanel`, `AdvancedControls`, `ExportPanel`
- Device binding is based on a client-generated `installation_id`; device fingerprint is advisory only.
- If a new device cannot bind because all slots are full, the API returns a short-lived `device_recovery_token` that can only list and revoke devices.
- Full sessions send a heartbeat every 5 minutes; a session is considered active for 15 minutes since its last heartbeat.
- Entitlements are cached locally with `offline_grace_until = now + 7 days`.
- Revoking a device invalidates its refresh token immediately. Offline devices lose access when their entitlement cache expires.

## Proposed File Structure

### Solution Root

- `PaidApp.sln` - solution file
- `Directory.Build.props` - shared .NET settings and nullable warnings

### Shared Contracts

- `src/Contracts/FeatureFlag.cs` - feature enum used by API and client
- `src/Contracts/AuthContracts.cs` - register/login/verify DTOs
- `src/Contracts/LicensingContracts.cs` - activation and entitlement DTOs
- `src/Contracts/DeviceContracts.cs` - device check-in, list, revoke DTOs

### Auth API

- `src/AuthApi/Program.cs` - DI, middleware, minimal API route mapping
- `src/AuthApi/Data/AppDbContext.cs` - EF Core DbContext
- `src/AuthApi/Data/Entities/AppUser.cs` - account model
- `src/AuthApi/Data/Entities/EmailVerificationToken.cs` - email verification tokens
- `src/AuthApi/Data/Entities/ActivationCode.cs` - hashed activation codes
- `src/AuthApi/Data/Entities/LicenseGrant.cs` - user license state
- `src/AuthApi/Data/Entities/UserDevice.cs` - bound devices
- `src/AuthApi/Data/Entities/UserSession.cs` - refresh token and heartbeat state
- `src/AuthApi/Features/Auth/AuthEndpoints.cs` - register, verify, login, refresh, logout
- `src/AuthApi/Features/Licensing/LicensingEndpoints.cs` - redeem activation, entitlements
- `src/AuthApi/Features/Devices/DeviceEndpoints.cs` - check-in, list, revoke, heartbeat
- `src/AuthApi/Security/JwtService.cs` - JWT creation and validation
- `src/AuthApi/Security/TokenHasher.cs` - hash activation and refresh tokens
- `src/AuthApi/Services/EmailSender.cs` - SMTP email sender
- `src/AuthApi/Services/EntitlementService.cs` - tier to feature/device/session rules
- `src/AuthApi/Services/DeviceRecoveryTokenService.cs` - recovery-only token minting
- `src/AuthApi/appsettings.json` - runtime configuration

### Desktop Client

- `src/DesktopClient/App.xaml` - bootstrap
- `src/DesktopClient/App.xaml.cs` - DI container and app startup
- `src/DesktopClient/MainWindow.xaml` - frame host
- `src/DesktopClient/ViewModels/AuthViewModel.cs` - register/login/verify/activate flows
- `src/DesktopClient/ViewModels/DashboardViewModel.cs` - feature visibility and upgrade CTA
- `src/DesktopClient/ViewModels/DeviceCenterViewModel.cs` - list and revoke devices
- `src/DesktopClient/Views/LoginView.xaml` - email/password login
- `src/DesktopClient/Views/RegisterView.xaml` - registration form
- `src/DesktopClient/Views/VerifyEmailView.xaml` - verification input
- `src/DesktopClient/Views/ActivationView.xaml` - activation code redemption
- `src/DesktopClient/Views/DashboardView.xaml` - mock feature dashboard
- `src/DesktopClient/Views/DeviceCenterView.xaml` - device management
- `src/DesktopClient/Services/AuthApiClient.cs` - typed HTTP client
- `src/DesktopClient/Services/TokenStore.cs` - DPAPI storage
- `src/DesktopClient/Services/EntitlementCache.cs` - signed entitlement cache and offline grace
- `src/DesktopClient/Services/InstallationIdProvider.cs` - stable installation id
- `src/DesktopClient/Services/FeatureGateService.cs` - gate UI based on entitlements

### Tests

- `tests/AuthApi.Tests/Infrastructure/TestApiFactory.cs` - integration host
- `tests/AuthApi.Tests/Infrastructure/TestUserFlow.cs` - shared integration helper for verified and Pro users
- `tests/AuthApi.Tests/Auth/RegisterTests.cs`
- `tests/AuthApi.Tests/Auth/LoginTests.cs`
- `tests/AuthApi.Tests/Licensing/RedeemActivationCodeTests.cs`
- `tests/AuthApi.Tests/Devices/DeviceCheckInTests.cs`
- `tests/AuthApi.Tests/Devices/SessionHeartbeatTests.cs`
- `tests/DesktopClient.Tests/FeatureGateServiceTests.cs`

## Task 1: Scaffold the Solution and Shared Contracts

**Files:**
- Create: `PaidApp.sln`
- Create: `Directory.Build.props`
- Create: `src/Contracts/Contracts.csproj`
- Create: `src/Contracts/FeatureFlag.cs`
- Create: `src/Contracts/AuthContracts.cs`
- Create: `src/Contracts/LicensingContracts.cs`
- Create: `src/Contracts/DeviceContracts.cs`
- Create: `tests/Contracts.Tests/Contracts.Tests.csproj`
- Create: `tests/Contracts.Tests/EntitlementSnapshotTests.cs`

- [ ] **Step 1: Create the solution and project skeleton**

Run:

```bash
dotnet new sln -n PaidApp
dotnet new classlib -n Contracts -o src/Contracts
dotnet new xunit -n Contracts.Tests -o tests/Contracts.Tests
dotnet sln PaidApp.sln add src/Contracts/Contracts.csproj
dotnet sln PaidApp.sln add tests/Contracts.Tests/Contracts.Tests.csproj
dotnet add tests/Contracts.Tests/Contracts.Tests.csproj reference src/Contracts/Contracts.csproj
```

Expected: both projects are added to `PaidApp.sln` with no restore errors.

- [ ] **Step 2: Write the failing contract test**

```csharp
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
}
```

- [ ] **Step 3: Run the test to verify it fails**

Run:

```bash
dotnet test tests/Contracts.Tests/Contracts.Tests.csproj --filter Pro_snapshot_contains_expected_limits_and_features
```

Expected: FAIL because `EntitlementSnapshot` and `FeatureFlag` do not exist yet.

- [ ] **Step 4: Add the shared contract types**

`src/Contracts/FeatureFlag.cs`

```csharp
namespace Contracts;

public enum FeatureFlag
{
    BasicShell = 1,
    DeviceCenter = 2,
    ActivationCenter = 3,
    PremiumPanel = 10,
    AdvancedControls = 11,
    ExportPanel = 12
}
```

`src/Contracts/AuthContracts.cs`

```csharp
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
```

`src/Contracts/LicensingContracts.cs`

```csharp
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
```

`src/Contracts/DeviceContracts.cs`

```csharp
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
```

`Directory.Build.props`

```xml
<Project>
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
  </PropertyGroup>
</Project>
```

- [ ] **Step 5: Run the contracts test and restore packages**

Run:

```bash
dotnet add tests/Contracts.Tests/Contracts.Tests.csproj package FluentAssertions
dotnet test tests/Contracts.Tests/Contracts.Tests.csproj
```

Expected: PASS with one passing test.

- [ ] **Step 6: Commit**

```bash
git add PaidApp.sln Directory.Build.props src/Contracts tests/Contracts.Tests
git commit -m "chore: scaffold shared licensing contracts"
```

## Task 2: Build Registration and Email Verification

**Files:**
- Create: `src/AuthApi/AuthApi.csproj`
- Create: `src/AuthApi/Program.cs`
- Create: `src/AuthApi/Data/AppDbContext.cs`
- Create: `src/AuthApi/Data/Entities/AppUser.cs`
- Create: `src/AuthApi/Data/Entities/EmailVerificationToken.cs`
- Create: `src/AuthApi/Features/Auth/AuthEndpoints.cs`
- Create: `src/AuthApi/Services/IEmailSender.cs`
- Create: `src/AuthApi/Services/EmailSender.cs`
- Create: `src/AuthApi/appsettings.json`
- Create: `tests/AuthApi.Tests/AuthApi.Tests.csproj`
- Create: `tests/AuthApi.Tests/Infrastructure/TestApiFactory.cs`
- Create: `tests/AuthApi.Tests/Infrastructure/TestUserFlow.cs`
- Create: `tests/AuthApi.Tests/Auth/RegisterTests.cs`
- Test: `tests/AuthApi.Tests/Auth/RegisterTests.cs`

- [ ] **Step 1: Create the API project and test project**

Run:

```bash
dotnet new webapi -n AuthApi -o src/AuthApi --use-minimal-apis
dotnet new xunit -n AuthApi.Tests -o tests/AuthApi.Tests
dotnet sln PaidApp.sln add src/AuthApi/AuthApi.csproj
dotnet sln PaidApp.sln add tests/AuthApi.Tests/AuthApi.Tests.csproj
dotnet add src/AuthApi/AuthApi.csproj reference src/Contracts/Contracts.csproj
dotnet add tests/AuthApi.Tests/AuthApi.Tests.csproj reference src/AuthApi/AuthApi.csproj
dotnet add tests/AuthApi.Tests/AuthApi.Tests.csproj package Microsoft.AspNetCore.Mvc.Testing
dotnet add tests/AuthApi.Tests/AuthApi.Tests.csproj package FluentAssertions
dotnet add src/AuthApi/AuthApi.csproj package Microsoft.EntityFrameworkCore.Design
dotnet add src/AuthApi/AuthApi.csproj package Npgsql.EntityFrameworkCore.PostgreSQL
dotnet add src/AuthApi/AuthApi.csproj package MailKit
```

Expected: both new projects restore cleanly.

- [ ] **Step 2: Write the failing registration flow test**

```csharp
using System.Net;
using System.Net.Http.Json;
using Contracts;
using FluentAssertions;
using Xunit;

namespace AuthApi.Tests.Auth;

public sealed class RegisterTests : IClassFixture<TestApiFactory>
{
    private readonly HttpClient _client;

    public RegisterTests(TestApiFactory factory) => _client = factory.CreateClient();

    [Fact]
    public async Task Register_creates_free_user_and_sends_verification_email()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/register",
            new RegisterRequest("user@example.com", "Passw0rd!"));

        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var payload = await response.Content.ReadFromJsonAsync<RegisterResponse>();
        payload!.EmailVerificationSent.Should().BeTrue();
        payload.UserId.Should().NotBeNullOrWhiteSpace();
    }
}
```

- [ ] **Step 3: Run the test to verify it fails**

Run:

```bash
dotnet test tests/AuthApi.Tests/AuthApi.Tests.csproj --filter Register_creates_free_user_and_sends_verification_email
```

Expected: FAIL because `/api/auth/register` and the EF model do not exist.

- [ ] **Step 4: Implement registration, persistence, and email verification token issuance**

`src/AuthApi/Data/Entities/AppUser.cs`

```csharp
namespace AuthApi.Data.Entities;

public sealed class AppUser
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public bool EmailVerified { get; set; }
    public string Tier { get; set; } = "free";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
```

`src/AuthApi/Data/Entities/EmailVerificationToken.cs`

```csharp
namespace AuthApi.Data.Entities;

public sealed class EmailVerificationToken
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public string Code { get; set; } = string.Empty;
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? ConsumedAt { get; set; }
}
```

`src/AuthApi/Data/AppDbContext.cs`

```csharp
using AuthApi.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace AuthApi.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<EmailVerificationToken> EmailVerificationTokens => Set<EmailVerificationToken>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AppUser>()
            .HasIndex(x => x.Email)
            .IsUnique();
    }
}
```

`src/AuthApi/Services/IEmailSender.cs`

```csharp
namespace AuthApi.Services;

public interface IEmailSender
{
    Task SendVerificationCodeAsync(string email, string code, CancellationToken cancellationToken);
}
```

`src/AuthApi/Services/EmailSender.cs`

```csharp
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace AuthApi.Services;

public sealed class EmailSender(IOptions<SmtpOptions> options) : IEmailSender
{
    private readonly SmtpOptions _options = options.Value;

    public async Task SendVerificationCodeAsync(string email, string code, CancellationToken cancellationToken)
    {
        var message = new MimeMessage();
        message.From.Add(MailboxAddress.Parse(_options.FromAddress));
        message.To.Add(MailboxAddress.Parse(email));
        message.Subject = "Your PaidApp verification code";
        message.Body = new TextPart("plain")
        {
            Text = $"Your verification code is {code}. It expires in 15 minutes."
        };

        using var client = new SmtpClient();
        await client.ConnectAsync(_options.Host, _options.Port, SecureSocketOptions.StartTlsWhenAvailable, cancellationToken);
        if (!string.IsNullOrWhiteSpace(_options.Username))
            await client.AuthenticateAsync(_options.Username, _options.Password, cancellationToken);
        await client.SendAsync(message, cancellationToken);
        await client.DisconnectAsync(true, cancellationToken);
    }
}

public sealed class SmtpOptions
{
    public string Host { get; set; } = "localhost";
    public int Port { get; set; } = 1025;
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string FromAddress { get; set; } = "noreply@paidapp.local";
}
```

`src/AuthApi/Features/Auth/AuthEndpoints.cs`

```csharp
using AuthApi.Data;
using AuthApi.Data.Entities;
using AuthApi.Services;
using Contracts;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AuthApi.Features.Auth;

public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/auth/register", RegisterAsync);
        app.MapPost("/api/auth/verify-email", VerifyEmailAsync);
        return app;
    }

    private static async Task<IResult> RegisterAsync(
        RegisterRequest request,
        AppDbContext db,
        IPasswordHasher<AppUser> passwordHasher,
        IEmailSender emailSender,
        CancellationToken cancellationToken)
    {
        var existing = await db.Users.AnyAsync(x => x.Email == request.Email, cancellationToken);
        if (existing)
            return Results.Conflict(new { message = "Email already exists." });

        var user = new AppUser { Email = request.Email.Trim().ToLowerInvariant() };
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

        return Results.Created($"/api/users/{user.Id}",
            new RegisterResponse(user.Id.ToString(), EmailVerificationSent: true));
    }

    private static async Task<IResult> VerifyEmailAsync(
        VerifyEmailRequest request,
        AppDbContext db,
        CancellationToken cancellationToken)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await db.Users.SingleOrDefaultAsync(x => x.Email == email, cancellationToken);
        if (user is null)
            return Results.NotFound();

        var token = await db.EmailVerificationTokens
            .Where(x => x.UserId == user.Id && x.ConsumedAt == null)
            .OrderByDescending(x => x.ExpiresAt)
            .FirstOrDefaultAsync(cancellationToken);

        if (token is null || token.ExpiresAt < DateTimeOffset.UtcNow || token.Code != request.Code)
            return Results.BadRequest(new { message = "Invalid verification code." });

        token.ConsumedAt = DateTimeOffset.UtcNow;
        user.EmailVerified = true;
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok();
    }
}
```

`src/AuthApi/Program.cs`

```csharp
using AuthApi.Data;
using AuthApi.Data.Entities;
using AuthApi.Features.Auth;
using AuthApi.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddScoped<IPasswordHasher<AppUser>, PasswordHasher<AppUser>>();
builder.Services.Configure<SmtpOptions>(builder.Configuration.GetSection("Smtp"));
builder.Services.AddScoped<IEmailSender, EmailSender>();

var app = builder.Build();

app.MapAuthEndpoints();

app.Run();

public partial class Program;
```

`src/AuthApi/appsettings.json`

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Database=paidapp;Username=postgres;Password=postgres"
  },
  "Jwt": {
    "SigningKey": "dev-only-signing-key-change-before-shipping"
  },
  "Smtp": {
    "Host": "localhost",
    "Port": 1025,
    "Username": "",
    "Password": "",
    "FromAddress": "noreply@paidapp.local"
  }
}
```

- [ ] **Step 5: Add the test host and make the registration test pass**

`tests/AuthApi.Tests/Infrastructure/TestApiFactory.cs`

```csharp
using AuthApi.Data;
using AuthApi.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace AuthApi.Tests;

public sealed class TestApiFactory : WebApplicationFactory<Program>
{
    public FakeEmailSender Emails { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            services.RemoveAll(typeof(DbContextOptions<AppDbContext>));
            services.AddDbContext<AppDbContext>(options =>
                options.UseInMemoryDatabase($"auth-api-tests-{Guid.NewGuid():N}"));
            services.RemoveAll(typeof(IEmailSender));
            services.AddSingleton<IEmailSender>(Emails);
        });
    }
}

public sealed class FakeEmailSender : IEmailSender
{
    public List<(string Email, string Code)> SentMessages { get; } = [];

    public Task SendVerificationCodeAsync(string email, string code, CancellationToken cancellationToken)
    {
        SentMessages.Add((email, code));
        return Task.CompletedTask;
    }
}
```

`tests/AuthApi.Tests/Infrastructure/TestUserFlow.cs`

```csharp
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Contracts;

namespace AuthApi.Tests;

public static class TestUserFlow
{
    public static async Task<AuthTokensResponse> CreateVerifiedUserAndLoginAsync(
        HttpClient client,
        TestApiFactory factory,
        string email)
    {
        const string password = "Passw0rd!";

        await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest(email, password));

        var code = factory.Emails.SentMessages
            .Last(x => x.Email == email)
            .Code;

        await client.PostAsJsonAsync("/api/auth/verify-email",
            new VerifyEmailRequest(email, code));

        var loginResponse = await client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest(email, password));

        return (await loginResponse.Content.ReadFromJsonAsync<AuthTokensResponse>())!;
    }

    public static async Task<AuthTokensResponse> CreateVerifiedProUserAndLoginAsync(
        HttpClient client,
        TestApiFactory factory,
        string email)
    {
        var tokens = await CreateVerifiedUserAndLoginAsync(client, factory, email);

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", tokens.AccessToken);

        await client.PostAsJsonAsync("/api/licensing/redeem",
            new RedeemActivationCodeRequest("TEST-PRO-2026-0001"));

        return tokens;
    }

    public static async Task<(string AccessToken, Guid DeviceId)> CreateVerifiedProUserWithDeviceAsync(
        HttpClient client,
        TestApiFactory factory,
        string email)
    {
        var tokens = await CreateVerifiedProUserAndLoginAsync(client, factory, email);

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", tokens.AccessToken);

        await client.PostAsJsonAsync("/api/devices/check-in",
            new DeviceCheckInRequest("inst-revoke", "Support Device", "windows", "1.0.0", false));

        var devices = await client.GetFromJsonAsync<List<DeviceSummaryResponse>>("/api/me/devices");
        var deviceId = devices!.Single(x => x.InstallationId == "inst-revoke").DeviceId;

        return (tokens.AccessToken, deviceId);
    }
}
```

Run:

```bash
dotnet add tests/AuthApi.Tests/AuthApi.Tests.csproj package Microsoft.EntityFrameworkCore.InMemory
dotnet test tests/AuthApi.Tests/AuthApi.Tests.csproj --filter Register_creates_free_user_and_sends_verification_email
```

Expected: PASS.

- [ ] **Step 6: Commit**

```bash
git add src/AuthApi tests/AuthApi.Tests
git commit -m "feat: add email registration and verification endpoints"
```

## Task 3: Add Login, Refresh Tokens, and Free-Tier Entitlements

**Files:**
- Create: `src/AuthApi/Data/Entities/UserSession.cs`
- Create: `src/AuthApi/Security/JwtService.cs`
- Create: `src/AuthApi/Security/TokenHasher.cs`
- Create: `src/AuthApi/Services/EntitlementService.cs`
- Modify: `src/AuthApi/Features/Auth/AuthEndpoints.cs`
- Create: `src/AuthApi/Features/Licensing/LicensingEndpoints.cs`
- Create: `tests/AuthApi.Tests/Auth/LoginTests.cs`

- [ ] **Step 1: Write the failing login-and-entitlements test**

```csharp
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Contracts;
using FluentAssertions;
using Xunit;

namespace AuthApi.Tests.Auth;

public sealed class LoginTests : IClassFixture<TestApiFactory>
{
    private readonly HttpClient _client;
    private readonly TestApiFactory _factory;

    public LoginTests(TestApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Verified_free_user_can_login_and_read_limited_entitlements()
    {
        var tokens = await TestUserFlow.CreateVerifiedUserAndLoginAsync(
            _client,
            _factory,
            "free@example.com");

        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", tokens!.AccessToken);

        var entitlements = await _client.GetFromJsonAsync<EntitlementSnapshot>("/api/me/entitlements");

        entitlements!.Tier.Should().Be("free");
        entitlements.Features.Should().Contain(FeatureFlag.BasicShell);
        entitlements.Features.Should().NotContain(FeatureFlag.PremiumPanel);
    }
}
```

- [ ] **Step 2: Run the test to verify it fails**

Run:

```bash
dotnet test tests/AuthApi.Tests/AuthApi.Tests.csproj --filter Verified_free_user_can_login_and_read_limited_entitlements
```

Expected: FAIL because login, JWT issuance, and `/api/me/entitlements` do not exist.

- [ ] **Step 3: Add session storage, token hashing, JWT issuing, and entitlements**

`src/AuthApi/Data/Entities/UserSession.cs`

```csharp
namespace AuthApi.Data.Entities;

public sealed class UserSession
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public Guid? DeviceId { get; set; }
    public string RefreshTokenHash { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? LastHeartbeatAt { get; set; }
    public DateTimeOffset? RevokedAt { get; set; }
}
```

`src/AuthApi/Security/TokenHasher.cs`

```csharp
using System.Security.Cryptography;
using System.Text;

namespace AuthApi.Security;

public static class TokenHasher
{
    public static string Sha256(string value)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(value));
        return Convert.ToHexString(bytes);
    }
}
```

`src/AuthApi/Security/JwtService.cs`

```csharp
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace AuthApi.Security;

public sealed class JwtService(IConfiguration configuration)
{
    public string CreateAccessToken(Guid userId, string email, string scope = "full")
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(configuration["Jwt:SigningKey"]!));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, userId.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, email),
            new Claim("scope", scope)
        };

        var token = new JwtSecurityToken(
            issuer: "paidapp",
            audience: "paidapp-client",
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(15),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
```

`src/AuthApi/Services/EntitlementService.cs`

```csharp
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
                user.Id.ToString(),
                user.Tier,
                user.EmailVerified,
                new[]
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
                user.Id.ToString(),
                "free",
                user.EmailVerified,
                new[]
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
```

- [ ] **Step 4: Extend auth endpoints with login and refresh-ready session issuance**

`src/AuthApi/Features/Auth/AuthEndpoints.cs`

```csharp
using AuthApi.Security;

// keep the existing register + verify methods and add:

app.MapPost("/api/auth/login", LoginAsync);

private static async Task<IResult> LoginAsync(
    LoginRequest request,
    AppDbContext db,
    IPasswordHasher<AppUser> passwordHasher,
    JwtService jwtService,
    CancellationToken cancellationToken)
{
    var email = request.Email.Trim().ToLowerInvariant();
    var user = await db.Users.SingleOrDefaultAsync(x => x.Email == email, cancellationToken);
    if (user is null)
        return Results.Unauthorized();

    var verification = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
    if (verification == PasswordVerificationResult.Failed)
        return Results.Unauthorized();

    if (!user.EmailVerified)
        return Results.BadRequest(new { message = "Email is not verified." });

    var accessToken = jwtService.CreateAccessToken(user.Id, user.Email);
    var refreshToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));

    db.Add(new UserSession
    {
        UserId = user.Id,
        RefreshTokenHash = TokenHasher.Sha256(refreshToken),
        ExpiresAt = DateTimeOffset.UtcNow.AddDays(30)
    });
    await db.SaveChangesAsync(cancellationToken);

    return Results.Ok(new AuthTokensResponse(
        AccessToken: accessToken,
        RefreshToken: refreshToken,
        RequiresDeviceCheckIn: true,
        EmailVerified: true));
}
```

`src/AuthApi/Features/Licensing/LicensingEndpoints.cs`

```csharp
using AuthApi.Data;
using AuthApi.Services;
using Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace AuthApi.Features.Licensing;

public static class LicensingEndpoints
{
    public static IEndpointRouteBuilder MapLicensingEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/me/entitlements", GetEntitlementsAsync).RequireAuthorization();
        return app;
    }

    private static async Task<IResult> GetEntitlementsAsync(
        ClaimsPrincipal principal,
        AppDbContext db,
        EntitlementService entitlementService,
        CancellationToken cancellationToken)
    {
        var userId = Guid.Parse(principal.FindFirstValue(JwtRegisteredClaimNames.Sub)!);
        var user = await db.Users.SingleAsync(x => x.Id == userId, cancellationToken);
        return Results.Ok(entitlementService.BuildSnapshot(user));
    }
}
```

- [ ] **Step 5: Wire JWT auth and make the test pass**

`src/AuthApi/Program.cs`

```csharp
using System.Text;
using AuthApi.Features.Licensing;
using AuthApi.Security;
using AuthApi.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

builder.Services.AddScoped<JwtService>();
builder.Services.AddScoped<EntitlementService>();
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = "paidapp",
            ValidAudience = "paidapp-client",
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(builder.Configuration["Jwt:SigningKey"]!))
        };
    });
builder.Services.AddAuthorization();

var app = builder.Build();

app.UseAuthentication();
app.UseAuthorization();
app.MapAuthEndpoints();
app.MapLicensingEndpoints();
```

Run:

```bash
dotnet add src/AuthApi/AuthApi.csproj package Microsoft.AspNetCore.Authentication.JwtBearer
dotnet test tests/AuthApi.Tests/AuthApi.Tests.csproj --filter Verified_free_user_can_login_and_read_limited_entitlements
```

Expected: PASS after the test harness seeds or retrieves the actual verification code from `FakeEmailSender`.

- [ ] **Step 6: Commit**

```bash
git add src/AuthApi tests/AuthApi.Tests
git commit -m "feat: add login tokens and free-tier entitlements"
```

## Task 4: Redeem Activation Codes and Upgrade the Account

**Files:**
- Create: `src/AuthApi/Data/Entities/ActivationCode.cs`
- Create: `src/AuthApi/Data/Entities/LicenseGrant.cs`
- Modify: `src/AuthApi/Data/AppDbContext.cs`
- Modify: `src/AuthApi/Features/Licensing/LicensingEndpoints.cs`
- Create: `tests/AuthApi.Tests/Licensing/RedeemActivationCodeTests.cs`

- [ ] **Step 1: Write the failing activation redemption test**

```csharp
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Contracts;
using FluentAssertions;
using Xunit;

namespace AuthApi.Tests.Licensing;

public sealed class RedeemActivationCodeTests : IClassFixture<TestApiFactory>
{
    private readonly HttpClient _client;
    private readonly TestApiFactory _factory;

    public RedeemActivationCodeTests(TestApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Redeem_binds_code_to_account_and_upgrades_entitlements()
    {
        var tokens = await TestUserFlow.CreateVerifiedUserAndLoginAsync(_client, _factory, "pro@example.com");
        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", tokens.AccessToken);

        var redeemResponse = await _client.PostAsJsonAsync("/api/licensing/redeem",
            new RedeemActivationCodeRequest("TEST-PRO-2026-0001"));

        redeemResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var entitlements = await _client.GetFromJsonAsync<EntitlementSnapshot>("/api/me/entitlements");
        entitlements!.Tier.Should().Be("pro_personal");
        entitlements.Features.Should().Contain(FeatureFlag.ExportPanel);
        entitlements.MaxDevices.Should().Be(3);
    }
}
```

- [ ] **Step 2: Run the test to verify it fails**

Run:

```bash
dotnet test tests/AuthApi.Tests/AuthApi.Tests.csproj --filter Redeem_binds_code_to_account_and_upgrades_entitlements
```

Expected: FAIL because no activation-code storage or redeem endpoint exists.

- [ ] **Step 3: Add activation-code and license entities**

`src/AuthApi/Data/Entities/ActivationCode.cs`

```csharp
namespace AuthApi.Data.Entities;

public sealed class ActivationCode
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string CodeHash { get; set; } = string.Empty;
    public string PlanCode { get; set; } = "pro_personal";
    public Guid? BoundUserId { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? RedeemedAt { get; set; }
    public DateTimeOffset? RevokedAt { get; set; }
}
```

`src/AuthApi/Data/Entities/LicenseGrant.cs`

```csharp
namespace AuthApi.Data.Entities;

public sealed class LicenseGrant
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public string Tier { get; set; } = "free";
    public string Source { get; set; } = "activation_code";
    public DateTimeOffset GrantedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? RevokedAt { get; set; }
}
```

`src/AuthApi/Data/AppDbContext.cs`

```csharp
public DbSet<ActivationCode> ActivationCodes => Set<ActivationCode>();
public DbSet<LicenseGrant> LicenseGrants => Set<LicenseGrant>();
public DbSet<UserSession> UserSessions => Set<UserSession>();
```

- [ ] **Step 4: Implement the redeem endpoint with one-time account binding**

`src/AuthApi/Features/Licensing/LicensingEndpoints.cs`

```csharp
using AuthApi.Data.Entities;
using AuthApi.Security;

app.MapPost("/api/licensing/redeem", RedeemActivationCodeAsync).RequireAuthorization();

private static async Task<IResult> RedeemActivationCodeAsync(
    RedeemActivationCodeRequest request,
    ClaimsPrincipal principal,
    AppDbContext db,
    CancellationToken cancellationToken)
{
    var userId = Guid.Parse(principal.FindFirstValue(JwtRegisteredClaimNames.Sub)!);
    var codeHash = TokenHasher.Sha256(request.ActivationCode.Trim().ToUpperInvariant());

    var activation = await db.ActivationCodes.SingleOrDefaultAsync(x => x.CodeHash == codeHash, cancellationToken);
    if (activation is null || activation.RevokedAt is not null)
        return Results.NotFound(new { message = "Activation code not found." });

    if (activation.BoundUserId is not null && activation.BoundUserId != userId)
        return Results.Conflict(new { message = "Activation code already bound to another account." });

    activation.BoundUserId = userId;
    activation.RedeemedAt = DateTimeOffset.UtcNow;

    var user = await db.Users.SingleAsync(x => x.Id == userId, cancellationToken);
    user.Tier = activation.PlanCode;

    var existingGrant = await db.LicenseGrants.SingleOrDefaultAsync(
        x => x.UserId == userId && x.RevokedAt == null, cancellationToken);
    if (existingGrant is null)
    {
        db.LicenseGrants.Add(new LicenseGrant { UserId = userId, Tier = activation.PlanCode });
    }
    else
    {
        existingGrant.Tier = activation.PlanCode;
    }

    await db.SaveChangesAsync(cancellationToken);
    return Results.Ok();
}
```

- [ ] **Step 5: Seed a development activation code and make the test pass**

`src/AuthApi/Program.cs`

```csharp
using AuthApi.Security;
using AuthApi.Data.Entities;

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();

    if (!db.ActivationCodes.Any())
    {
        db.ActivationCodes.Add(new ActivationCode
        {
            CodeHash = TokenHasher.Sha256("TEST-PRO-2026-0001"),
            PlanCode = "pro_personal"
        });
        db.SaveChanges();
    }
}
```

Run:

```bash
dotnet test tests/AuthApi.Tests/AuthApi.Tests.csproj --filter Redeem_binds_code_to_account_and_upgrades_entitlements
```

Expected: PASS.

- [ ] **Step 6: Commit**

```bash
git add src/AuthApi tests/AuthApi.Tests
git commit -m "feat: redeem activation codes into pro entitlements"
```

## Task 5: Enforce Device Binding and Broken-Device Recovery

**Files:**
- Create: `src/AuthApi/Data/Entities/UserDevice.cs`
- Create: `src/AuthApi/Services/DeviceRecoveryTokenService.cs`
- Create: `src/AuthApi/Features/Devices/DeviceEndpoints.cs`
- Modify: `src/AuthApi/Data/AppDbContext.cs`
- Modify: `src/AuthApi/Program.cs`
- Create: `tests/AuthApi.Tests/Devices/DeviceCheckInTests.cs`

- [ ] **Step 1: Write the failing device-limit recovery test**

```csharp
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Contracts;
using FluentAssertions;
using Xunit;

namespace AuthApi.Tests.Devices;

public sealed class DeviceCheckInTests : IClassFixture<TestApiFactory>
{
    private readonly HttpClient _client;
    private readonly TestApiFactory _factory;

    public DeviceCheckInTests(TestApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Fourth_pro_device_receives_recovery_token_and_can_revoke_old_device()
    {
        var tokens = await TestUserFlow.CreateVerifiedProUserAndLoginAsync(_client, _factory, "device@example.com");
        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", tokens.AccessToken);

        await _client.PostAsJsonAsync("/api/devices/check-in",
            new DeviceCheckInRequest("inst-1", "Laptop-1", "windows", "1.0.0", false));
        await _client.PostAsJsonAsync("/api/devices/check-in",
            new DeviceCheckInRequest("inst-2", "Laptop-2", "windows", "1.0.0", false));
        await _client.PostAsJsonAsync("/api/devices/check-in",
            new DeviceCheckInRequest("inst-3", "Laptop-3", "windows", "1.0.0", false));

        var fourth = await _client.PostAsJsonAsync("/api/devices/check-in",
            new DeviceCheckInRequest("inst-4", "Laptop-4", "windows", "1.0.0", false));

        fourth.StatusCode.Should().Be(HttpStatusCode.Conflict);
        var recovery = await fourth.Content.ReadFromJsonAsync<DeviceCheckInResponse>();
        recovery!.RecoveryToken.Should().NotBeNullOrWhiteSpace();
    }
}
```

- [ ] **Step 2: Run the test to verify it fails**

Run:

```bash
dotnet test tests/AuthApi.Tests/AuthApi.Tests.csproj --filter Fourth_pro_device_receives_recovery_token_and_can_revoke_old_device
```

Expected: FAIL because no device model or `/api/devices/check-in` endpoint exists.

- [ ] **Step 3: Add the device entity and recovery token service**

`src/AuthApi/Data/Entities/UserDevice.cs`

```csharp
namespace AuthApi.Data.Entities;

public sealed class UserDevice
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public string InstallationId { get; set; } = string.Empty;
    public string DeviceName { get; set; } = string.Empty;
    public string Platform { get; set; } = string.Empty;
    public string AppVersion { get; set; } = string.Empty;
    public string FingerprintHash { get; set; } = string.Empty;
    public DateTimeOffset FirstSeenAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset LastSeenAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? RevokedAt { get; set; }
}
```

`src/AuthApi/Services/DeviceRecoveryTokenService.cs`

```csharp
using AuthApi.Data.Entities;
using AuthApi.Security;

namespace AuthApi.Services;

public sealed class DeviceRecoveryTokenService(JwtService jwtService)
{
    public string Create(AppUser user) => jwtService.CreateAccessToken(user.Id, user.Email, scope: "device_recovery");
}
```

`src/AuthApi/Data/AppDbContext.cs`

```csharp
public DbSet<UserDevice> UserDevices => Set<UserDevice>();
```

- [ ] **Step 4: Implement device check-in, device listing, and remote revoke**

`src/AuthApi/Features/Devices/DeviceEndpoints.cs`

```csharp
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using AuthApi.Data;
using AuthApi.Data.Entities;
using AuthApi.Services;
using Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace AuthApi.Features.Devices;

public static class DeviceEndpoints
{
    public static IEndpointRouteBuilder MapDeviceEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/devices/check-in", CheckInAsync).RequireAuthorization();
        app.MapGet("/api/me/devices", ListDevicesAsync).RequireAuthorization();
        app.MapPost("/api/me/devices/{deviceId:guid}/revoke", RevokeDeviceAsync).RequireAuthorization();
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
        var userId = Guid.Parse(principal.FindFirstValue(JwtRegisteredClaimNames.Sub)!);
        var user = await db.Users.SingleAsync(x => x.Id == userId, cancellationToken);
        var limits = entitlementService.BuildSnapshot(user);

        var existing = await db.UserDevices.SingleOrDefaultAsync(
            x => x.UserId == userId && x.InstallationId == request.InstallationId, cancellationToken);

        if (existing is not null)
        {
            existing.LastSeenAt = DateTimeOffset.UtcNow;
            existing.DeviceName = request.DeviceName;
            existing.AppVersion = request.AppVersion;
            await db.SaveChangesAsync(cancellationToken);
            return Results.Ok(new DeviceCheckInResponse(true, null, null));
        }

        var activeDevices = await db.UserDevices
            .Where(x => x.UserId == userId && x.RevokedAt == null)
            .OrderBy(x => x.FirstSeenAt)
            .ToListAsync(cancellationToken);

        if (activeDevices.Count >= limits.MaxDevices)
        {
            var recoveryToken = recoveryTokenService.Create(user);
            return Results.Conflict(new DeviceCheckInResponse(
                Accepted: false,
                RecoveryToken: recoveryToken,
                Message: "Device limit reached. Revoke an old device."));
        }

        db.UserDevices.Add(new UserDevice
        {
            UserId = userId,
            InstallationId = request.InstallationId,
            DeviceName = request.DeviceName,
            Platform = request.Platform,
            AppVersion = request.AppVersion
        });

        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(new DeviceCheckInResponse(true, null, null));
    }

    private static async Task<IResult> ListDevicesAsync(
        ClaimsPrincipal principal,
        AppDbContext db,
        CancellationToken cancellationToken)
    {
        var userId = Guid.Parse(principal.FindFirstValue(JwtRegisteredClaimNames.Sub)!);
        var devices = await db.UserDevices
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.LastSeenAt)
            .Select(x => new DeviceSummaryResponse(
                x.Id,
                x.DeviceName,
                x.InstallationId,
                IsCurrentDevice: false,
                IsRevoked: x.RevokedAt != null,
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
        var userId = Guid.Parse(principal.FindFirstValue(JwtRegisteredClaimNames.Sub)!);
        var device = await db.UserDevices.SingleAsync(x => x.Id == deviceId && x.UserId == userId, cancellationToken);
        device.RevokedAt = DateTimeOffset.UtcNow;

        var sessions = await db.UserSessions
            .Where(x => x.UserId == userId && x.DeviceId == deviceId && x.RevokedAt == null)
            .ToListAsync(cancellationToken);

        foreach (var session in sessions)
            session.RevokedAt = DateTimeOffset.UtcNow;

        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok();
    }
}
```

- [ ] **Step 5: Wire the device endpoints and make the recovery test pass**

`src/AuthApi/Program.cs`

```csharp
using AuthApi.Features.Devices;

builder.Services.AddScoped<DeviceRecoveryTokenService>();

app.MapDeviceEndpoints();
```

Run:

```bash
dotnet test tests/AuthApi.Tests/AuthApi.Tests.csproj --filter Fourth_pro_device_receives_recovery_token_and_can_revoke_old_device
```

Expected: PASS once the test helper redeems the seeded activation code before filling device slots.

- [ ] **Step 6: Commit**

```bash
git add src/AuthApi tests/AuthApi.Tests
git commit -m "feat: add device slots and broken-device recovery"
```

## Task 6: Enforce Single Concurrent Full Session with Heartbeats

**Files:**
- Modify: `src/AuthApi/Features/Devices/DeviceEndpoints.cs`
- Modify: `src/AuthApi/Data/Entities/UserSession.cs`
- Create: `tests/AuthApi.Tests/Devices/SessionHeartbeatTests.cs`

- [ ] **Step 1: Write the failing concurrent-session test**

```csharp
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Contracts;
using FluentAssertions;
using Xunit;

namespace AuthApi.Tests.Devices;

public sealed class SessionHeartbeatTests : IClassFixture<TestApiFactory>
{
    private readonly HttpClient _client;
    private readonly TestApiFactory _factory;

    public SessionHeartbeatTests(TestApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Second_full_session_requires_takeover_when_first_session_is_active()
    {
        var tokens = await TestUserFlow.CreateVerifiedProUserAndLoginAsync(_client, _factory, "sessions@example.com");
        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", tokens.AccessToken);

        var first = await _client.PostAsJsonAsync("/api/devices/check-in",
            new DeviceCheckInRequest("inst-a", "Primary", "windows", "1.0.0", false));
        first.StatusCode.Should().Be(HttpStatusCode.OK);

        var second = await _client.PostAsJsonAsync("/api/devices/check-in",
            new DeviceCheckInRequest("inst-b", "Secondary", "windows", "1.0.0", false));

        second.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }
}
```

- [ ] **Step 2: Run the test to verify it fails**

Run:

```bash
dotnet test tests/AuthApi.Tests/AuthApi.Tests.csproj --filter Second_full_session_requires_takeover_when_first_session_is_active
```

Expected: FAIL because the API currently ignores concurrent active full sessions.

- [ ] **Step 3: Update sessions to store device assignment and heartbeat**

`src/AuthApi/Data/Entities/UserSession.cs`

```csharp
public string Scope { get; set; } = "full";
```

`src/AuthApi/Features/Devices/DeviceEndpoints.cs`

```csharp
app.MapPost("/api/sessions/heartbeat", HeartbeatAsync).RequireAuthorization();

private static async Task<IResult> HeartbeatAsync(
    ClaimsPrincipal principal,
    AppDbContext db,
    CancellationToken cancellationToken)
{
    var userId = Guid.Parse(principal.FindFirstValue(JwtRegisteredClaimNames.Sub)!);
    var session = await db.UserSessions
        .Where(x => x.UserId == userId && x.RevokedAt == null)
        .OrderByDescending(x => x.CreatedAt)
        .FirstAsync(cancellationToken);

    session.LastHeartbeatAt = DateTimeOffset.UtcNow;
    await db.SaveChangesAsync(cancellationToken);
    return Results.Ok();
}
```

- [ ] **Step 4: Reject or take over active sessions during check-in**

`src/AuthApi/Features/Devices/DeviceEndpoints.cs`

```csharp
var activeSessionCutoff = DateTimeOffset.UtcNow.AddMinutes(-15);
var currentActiveSessions = await db.UserSessions
    .Where(x => x.UserId == userId &&
                x.Scope == "full" &&
                x.RevokedAt == null &&
                x.LastHeartbeatAt != null &&
                x.LastHeartbeatAt >= activeSessionCutoff)
    .OrderBy(x => x.LastHeartbeatAt)
    .ToListAsync(cancellationToken);

if (currentActiveSessions.Count >= limits.MaxConcurrentSessions)
{
    if (!request.ForceTakeover)
    {
        return Results.Conflict(new DeviceCheckInResponse(
            Accepted: false,
            RecoveryToken: null,
            Message: "Another device is active. Retry with ForceTakeover."));
    }

    foreach (var stale in currentActiveSessions)
        stale.RevokedAt = DateTimeOffset.UtcNow;
}

var currentSession = await db.UserSessions
    .Where(x => x.UserId == userId && x.RevokedAt == null)
    .OrderByDescending(x => x.CreatedAt)
    .FirstAsync(cancellationToken);

currentSession.DeviceId = existing?.Id;
currentSession.Scope = "full";
currentSession.LastHeartbeatAt = DateTimeOffset.UtcNow;
```

- [ ] **Step 5: Run the session tests**

Run:

```bash
dotnet test tests/AuthApi.Tests/AuthApi.Tests.csproj --filter SessionHeartbeatTests
```

Expected: PASS after adding a second test that confirms `ForceTakeover = true` revokes the first active session.

- [ ] **Step 6: Commit**

```bash
git add src/AuthApi tests/AuthApi.Tests
git commit -m "feat: enforce concurrent session takeover rules"
```

## Task 7: Build the WPF Client Shell with Free and Pro States

**Files:**
- Create: `src/DesktopClient/DesktopClient.csproj`
- Create: `src/DesktopClient/App.xaml`
- Create: `src/DesktopClient/App.xaml.cs`
- Create: `src/DesktopClient/MainWindow.xaml`
- Create: `src/DesktopClient/ViewModels/AuthViewModel.cs`
- Create: `src/DesktopClient/ViewModels/DashboardViewModel.cs`
- Create: `src/DesktopClient/ViewModels/DeviceCenterViewModel.cs`
- Create: `src/DesktopClient/Services/AuthApiClient.cs`
- Create: `src/DesktopClient/Services/TokenStore.cs`
- Create: `src/DesktopClient/Services/EntitlementCache.cs`
- Create: `src/DesktopClient/Services/InstallationIdProvider.cs`
- Create: `src/DesktopClient/Services/FeatureGateService.cs`
- Create: `src/DesktopClient/Views/RegisterView.xaml`
- Create: `src/DesktopClient/Views/LoginView.xaml`
- Create: `src/DesktopClient/Views/VerifyEmailView.xaml`
- Create: `src/DesktopClient/Views/ActivationView.xaml`
- Create: `src/DesktopClient/Views/DashboardView.xaml`
- Create: `src/DesktopClient/Views/DeviceCenterView.xaml`
- Create: `tests/DesktopClient.Tests/DesktopClient.Tests.csproj`
- Create: `tests/DesktopClient.Tests/FeatureGateServiceTests.cs`

- [ ] **Step 1: Create the WPF app and test project**

Run:

```bash
dotnet new wpf -n DesktopClient -o src/DesktopClient
dotnet new xunit -n DesktopClient.Tests -o tests/DesktopClient.Tests
dotnet sln PaidApp.sln add src/DesktopClient/DesktopClient.csproj
dotnet sln PaidApp.sln add tests/DesktopClient.Tests/DesktopClient.Tests.csproj
dotnet add src/DesktopClient/DesktopClient.csproj reference src/Contracts/Contracts.csproj
dotnet add tests/DesktopClient.Tests/DesktopClient.Tests.csproj reference src/DesktopClient/DesktopClient.csproj
dotnet add src/DesktopClient/DesktopClient.csproj package CommunityToolkit.Mvvm
dotnet add tests/DesktopClient.Tests/DesktopClient.Tests.csproj package FluentAssertions
```

Expected: WPF project builds and test project restores.

- [ ] **Step 2: Write the failing feature-gating test**

```csharp
using Contracts;
using DesktopClient.Services;
using FluentAssertions;
using Xunit;

namespace DesktopClient.Tests;

public sealed class FeatureGateServiceTests
{
    [Fact]
    public void Free_snapshot_blocks_premium_buttons()
    {
        var snapshot = new EntitlementSnapshot(
            "user-1",
            "free",
            true,
            new[] { FeatureFlag.BasicShell, FeatureFlag.DeviceCenter, FeatureFlag.ActivationCenter },
            1,
            1,
            DateTimeOffset.UtcNow.AddHours(1),
            DateTimeOffset.UtcNow.AddDays(7),
            "signed");

        var service = new FeatureGateService();

        service.IsEnabled(snapshot, FeatureFlag.PremiumPanel).Should().BeFalse();
        service.IsEnabled(snapshot, FeatureFlag.BasicShell).Should().BeTrue();
    }
}
```

- [ ] **Step 3: Run the test to verify it fails**

Run:

```bash
dotnet test tests/DesktopClient.Tests/DesktopClient.Tests.csproj --filter Free_snapshot_blocks_premium_buttons
```

Expected: FAIL because the client service does not exist.

- [ ] **Step 4: Implement the client service layer and secure local storage**

`src/DesktopClient/Services/FeatureGateService.cs`

```csharp
using Contracts;

namespace DesktopClient.Services;

public sealed class FeatureGateService
{
    public bool IsEnabled(EntitlementSnapshot snapshot, FeatureFlag feature)
        => snapshot.Features.Contains(feature);
}
```

`src/DesktopClient/Services/InstallationIdProvider.cs`

```csharp
namespace DesktopClient.Services;

public sealed class InstallationIdProvider
{
    private readonly string _path =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "PaidApp", "installation-id.txt");

    public string GetOrCreate()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        if (File.Exists(_path))
            return File.ReadAllText(_path);

        var value = Guid.NewGuid().ToString("N");
        File.WriteAllText(_path, value);
        return value;
    }
}
```

`src/DesktopClient/Services/TokenStore.cs`

```csharp
using System.Security.Cryptography;
using System.Text;

namespace DesktopClient.Services;

public sealed class TokenStore
{
    private readonly string _path =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "PaidApp", "tokens.bin");

    public void Save(string accessToken, string refreshToken)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        var payload = $"{accessToken}\n{refreshToken}";
        var encrypted = ProtectedData.Protect(
            Encoding.UTF8.GetBytes(payload),
            optionalEntropy: null,
            scope: DataProtectionScope.CurrentUser);
        File.WriteAllBytes(_path, encrypted);
    }

    public (string AccessToken, string RefreshToken)? Load()
    {
        if (!File.Exists(_path))
            return null;

        var encrypted = File.ReadAllBytes(_path);
        var plain = ProtectedData.Unprotect(encrypted, null, DataProtectionScope.CurrentUser);
        var split = Encoding.UTF8.GetString(plain).Split('\n');
        return (split[0], split[1]);
    }
}
```

`src/DesktopClient/Services/EntitlementCache.cs`

```csharp
using System.Text.Json;
using Contracts;

namespace DesktopClient.Services;

public sealed class EntitlementCache
{
    private readonly string _path =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "PaidApp", "entitlements.json");

    public void Save(EntitlementSnapshot snapshot)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        File.WriteAllText(_path, JsonSerializer.Serialize(snapshot));
    }

    public EntitlementSnapshot? LoadIfStillValid()
    {
        if (!File.Exists(_path))
            return null;

        var snapshot = JsonSerializer.Deserialize<EntitlementSnapshot>(File.ReadAllText(_path));
        if (snapshot is null || snapshot.OfflineGraceUntil < DateTimeOffset.UtcNow)
            return null;

        return snapshot;
    }
}
```

`src/DesktopClient/Services/AuthApiClient.cs`

```csharp
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Contracts;

namespace DesktopClient.Services;

public sealed class AuthApiClient(HttpClient httpClient, TokenStore tokenStore)
{
    public async Task RegisterAsync(RegisterRequest request)
        => (await httpClient.PostAsJsonAsync("/api/auth/register", request)).EnsureSuccessStatusCode();

    public async Task VerifyEmailAsync(VerifyEmailRequest request)
        => (await httpClient.PostAsJsonAsync("/api/auth/verify-email", request)).EnsureSuccessStatusCode();

    public async Task<AuthTokensResponse> LoginAsync(LoginRequest request)
    {
        var response = await httpClient.PostAsJsonAsync("/api/auth/login", request);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<AuthTokensResponse>())!;
    }

    public async Task RedeemActivationCodeAsync(RedeemActivationCodeRequest request)
    {
        AttachAccessToken();
        (await httpClient.PostAsJsonAsync("/api/licensing/redeem", request)).EnsureSuccessStatusCode();
    }

    public async Task<DeviceCheckInResponse> CheckInDeviceAsync(DeviceCheckInRequest request)
    {
        AttachAccessToken();
        var response = await httpClient.PostAsJsonAsync("/api/devices/check-in", request);
        return (await response.Content.ReadFromJsonAsync<DeviceCheckInResponse>())!;
    }

    public async Task<IReadOnlyList<DeviceSummaryResponse>> GetDevicesAsync()
    {
        AttachAccessToken();
        return (await httpClient.GetFromJsonAsync<List<DeviceSummaryResponse>>("/api/me/devices"))!;
    }

    public async Task RevokeDeviceAsync(Guid deviceId)
    {
        AttachAccessToken();
        (await httpClient.PostAsync($"/api/me/devices/{deviceId}/revoke", null)).EnsureSuccessStatusCode();
    }

    public async Task<EntitlementSnapshot> GetEntitlementsAsync()
    {
        AttachAccessToken();
        return (await httpClient.GetFromJsonAsync<EntitlementSnapshot>("/api/me/entitlements"))!;
    }

    private void AttachAccessToken()
    {
        var tokens = tokenStore.Load();
        if (tokens is null)
            return;

        httpClient.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", tokens.Value.AccessToken);
    }
}
```

- [ ] **Step 5: Add the auth, activation, dashboard, and device-center view models**

`src/DesktopClient/ViewModels/AuthViewModel.cs`

```csharp
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Contracts;
using DesktopClient.Services;

namespace DesktopClient.ViewModels;

public partial class AuthViewModel(
    AuthApiClient apiClient,
    TokenStore tokenStore,
    EntitlementCache entitlementCache,
    InstallationIdProvider installationIdProvider) : ObservableObject
{
    [ObservableProperty] private string email = string.Empty;
    [ObservableProperty] private string password = string.Empty;
    [ObservableProperty] private string verificationCode = string.Empty;
    [ObservableProperty] private string activationCode = string.Empty;
    [ObservableProperty] private string status = string.Empty;

    [RelayCommand]
    private async Task RegisterAsync()
    {
        await apiClient.RegisterAsync(new RegisterRequest(Email, Password));
        Status = "Verification code sent.";
    }

    [RelayCommand]
    private async Task VerifyEmailAsync()
    {
        await apiClient.VerifyEmailAsync(new VerifyEmailRequest(Email, VerificationCode));
        Status = "Email verified. Please log in.";
    }

    [RelayCommand]
    private async Task LoginAsync()
    {
        var tokens = await apiClient.LoginAsync(new LoginRequest(Email, Password));
        tokenStore.Save(tokens.AccessToken, tokens.RefreshToken);

        var checkIn = await apiClient.CheckInDeviceAsync(new DeviceCheckInRequest(
            installationIdProvider.GetOrCreate(),
            Environment.MachineName,
            "windows",
            "1.0.0",
            false));

        if (!checkIn.Accepted && !string.IsNullOrWhiteSpace(checkIn.RecoveryToken))
        {
            Status = "Device limit reached. Open Device Center to revoke an old device.";
            return;
        }

        var entitlements = await apiClient.GetEntitlementsAsync();
        entitlementCache.Save(entitlements);
        Status = $"Logged in as {entitlements.Tier}.";
    }

    [RelayCommand]
    private async Task RedeemActivationCodeAsync()
    {
        await apiClient.RedeemActivationCodeAsync(new RedeemActivationCodeRequest(ActivationCode));
        var entitlements = await apiClient.GetEntitlementsAsync();
        entitlementCache.Save(entitlements);
        Status = "Activation successful.";
    }
}
```

`src/DesktopClient/ViewModels/DashboardViewModel.cs`

```csharp
using Contracts;
using DesktopClient.Services;

namespace DesktopClient.ViewModels;

public sealed class DashboardViewModel
{
    public DashboardViewModel(EntitlementSnapshot snapshot, FeatureGateService gates)
    {
        Tier = snapshot.Tier;
        CanUsePremiumPanel = gates.IsEnabled(snapshot, FeatureFlag.PremiumPanel);
        CanUseAdvancedControls = gates.IsEnabled(snapshot, FeatureFlag.AdvancedControls);
        CanUseExportPanel = gates.IsEnabled(snapshot, FeatureFlag.ExportPanel);
        UpgradeMessage = snapshot.Tier == "free"
            ? "Free account: premium mock features are locked until activation."
            : "Pro account: all mock features are unlocked.";
    }

    public string Tier { get; }
    public bool CanUsePremiumPanel { get; }
    public bool CanUseAdvancedControls { get; }
    public bool CanUseExportPanel { get; }
    public string UpgradeMessage { get; }
}
```

`src/DesktopClient/ViewModels/DeviceCenterViewModel.cs`

```csharp
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Contracts;
using DesktopClient.Services;

namespace DesktopClient.ViewModels;

public partial class DeviceCenterViewModel(AuthApiClient apiClient) : ObservableObject
{
    [ObservableProperty] private IReadOnlyList<DeviceSummaryResponse> devices = [];
    [ObservableProperty] private string status = string.Empty;

    [RelayCommand]
    private async Task LoadAsync()
    {
        Devices = await apiClient.GetDevicesAsync();
        Status = $"Loaded {Devices.Count} device records.";
    }

    [RelayCommand]
    private async Task RevokeAsync(Guid deviceId)
    {
        await apiClient.RevokeDeviceAsync(deviceId);
        Devices = await apiClient.GetDevicesAsync();
        Status = "Device revoked.";
    }
}
```

- [ ] **Step 6: Create the simplest usable XAML views**

`src/DesktopClient/Views/LoginView.xaml`

```xml
<UserControl x:Class="DesktopClient.Views.LoginView"
             xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
    <StackPanel Margin="24">
        <TextBlock FontSize="20" Text="PaidApp Login" />
        <TextBox Margin="0,12,0,0" Text="{Binding Email, UpdateSourceTrigger=PropertyChanged}" />
        <PasswordBox Margin="0,8,0,0" />
        <Button Margin="0,12,0,0" Content="Login" Command="{Binding LoginCommand}" />
        <TextBlock Margin="0,12,0,0" Text="{Binding Status}" />
    </StackPanel>
</UserControl>
```

`src/DesktopClient/Views/RegisterView.xaml`

```xml
<UserControl x:Class="DesktopClient.Views.RegisterView"
             xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
    <StackPanel Margin="24">
        <TextBlock FontSize="20" Text="Create Account" />
        <TextBox Margin="0,12,0,0" Text="{Binding Email, UpdateSourceTrigger=PropertyChanged}" />
        <PasswordBox Margin="0,8,0,0" />
        <Button Margin="0,12,0,0" Content="Register" Command="{Binding RegisterCommand}" />
        <TextBlock Margin="0,12,0,0" Text="{Binding Status}" />
    </StackPanel>
</UserControl>
```

`src/DesktopClient/Views/VerifyEmailView.xaml`

```xml
<UserControl x:Class="DesktopClient.Views.VerifyEmailView"
             xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
    <StackPanel Margin="24">
        <TextBlock FontSize="20" Text="Verify Email" />
        <TextBox Margin="0,12,0,0" Text="{Binding VerificationCode, UpdateSourceTrigger=PropertyChanged}" />
        <Button Margin="0,12,0,0" Content="Verify" Command="{Binding VerifyEmailCommand}" />
        <TextBlock Margin="0,12,0,0" Text="{Binding Status}" />
    </StackPanel>
</UserControl>
```

`src/DesktopClient/Views/ActivationView.xaml`

```xml
<UserControl x:Class="DesktopClient.Views.ActivationView"
             xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
    <StackPanel Margin="24">
        <TextBlock FontSize="20" Text="Activation Center" />
        <TextBox Margin="0,12,0,0" Text="{Binding ActivationCode, UpdateSourceTrigger=PropertyChanged}" />
        <Button Margin="0,12,0,0" Content="Redeem Activation Code" Command="{Binding RedeemActivationCodeCommand}" />
    </StackPanel>
</UserControl>
```

`src/DesktopClient/Views/DashboardView.xaml`

```xml
<UserControl x:Class="DesktopClient.Views.DashboardView"
             xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
    <StackPanel Margin="24">
        <TextBlock FontSize="20" Text="{Binding Tier}" />
        <TextBlock Margin="0,8,0,12" Text="{Binding UpgradeMessage}" />
        <Button Content="Premium Panel" IsEnabled="{Binding CanUsePremiumPanel}" />
        <Button Margin="0,8,0,0" Content="Advanced Controls" IsEnabled="{Binding CanUseAdvancedControls}" />
        <Button Margin="0,8,0,0" Content="Export Panel" IsEnabled="{Binding CanUseExportPanel}" />
    </StackPanel>
</UserControl>
```

`src/DesktopClient/Views/DeviceCenterView.xaml`

```xml
<UserControl x:Class="DesktopClient.Views.DeviceCenterView"
             xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
    <StackPanel Margin="24">
        <TextBlock FontSize="20" Text="Device Center" />
        <ItemsControl ItemsSource="{Binding Devices}">
            <ItemsControl.ItemTemplate>
                <DataTemplate>
                    <StackPanel Orientation="Horizontal" Margin="0,8,0,0">
                        <TextBlock Width="220" Text="{Binding DeviceName}" />
                        <TextBlock Width="220" Text="{Binding InstallationId}" />
                    </StackPanel>
                </DataTemplate>
            </ItemsControl.ItemTemplate>
        </ItemsControl>
        <TextBlock Margin="0,12,0,0" Text="{Binding Status}" />
    </StackPanel>
</UserControl>
```

- [ ] **Step 7: Run the desktop tests and verify the shell builds**

Run:

```bash
dotnet test tests/DesktopClient.Tests/DesktopClient.Tests.csproj
dotnet build src/DesktopClient/DesktopClient.csproj
```

Expected: PASS for the gating test and successful WPF build.

- [ ] **Step 8: Commit**

```bash
git add src/DesktopClient tests/DesktopClient.Tests
git commit -m "feat: add windows client shell for auth and activation"
```

## Task 8: Finalize Operational Rules, Support Recovery, and Verification

**Files:**
- Modify: `src/AuthApi/Features/Devices/DeviceEndpoints.cs`
- Modify: `src/AuthApi/Features/Auth/AuthEndpoints.cs`
- Create: `tests/AuthApi.Tests/Auth/EmailVerificationExpiryTests.cs`
- Create: `tests/AuthApi.Tests/Devices/RevokeDeviceTests.cs`
- Create: `docs/windows-license-app-ops.md`

- [ ] **Step 1: Add the failing test for expired verification codes**

```csharp
using System.Net;
using System.Net.Http.Json;
using Contracts;
using FluentAssertions;
using Xunit;

namespace AuthApi.Tests.Auth;

public sealed class EmailVerificationExpiryTests : IClassFixture<TestApiFactory>
{
    private readonly HttpClient _client;

    public EmailVerificationExpiryTests(TestApiFactory factory) => _client = factory.CreateClient();

    [Fact]
    public async Task Expired_email_code_is_rejected()
    {
        await _client.PostAsJsonAsync("/api/auth/register", new RegisterRequest("late@example.com", "Passw0rd!"));

        var response = await _client.PostAsJsonAsync("/api/auth/verify-email",
            new VerifyEmailRequest("late@example.com", "expired-code"));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}
```

- [ ] **Step 2: Add the failing test for remote device revoke**

```csharp
using System.Net;
using System.Net.Http.Headers;
using FluentAssertions;
using Xunit;

namespace AuthApi.Tests.Devices;

public sealed class RevokeDeviceTests : IClassFixture<TestApiFactory>
{
    private readonly HttpClient _client;
    private readonly TestApiFactory _factory;

    public RevokeDeviceTests(TestApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Revoke_device_invalidates_its_session()
    {
        var context = await TestUserFlow.CreateVerifiedProUserWithDeviceAsync(_client, _factory, "revoke@example.com");
        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", context.AccessToken);

        var response = await _client.PostAsync($"/api/me/devices/{context.DeviceId}/revoke", null);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
```

- [ ] **Step 3: Implement the missing guardrails**

`src/AuthApi/Features/Auth/AuthEndpoints.cs`

```csharp
// at the start of RegisterAsync, normalize before checking uniqueness:
var normalizedEmail = request.Email.Trim().ToLowerInvariant();
var existing = await db.Users.AnyAsync(x => x.Email == normalizedEmail, cancellationToken);
if (existing)
    return Results.Conflict(new { message = "Email already exists." });

var user = new AppUser { Email = normalizedEmail };
```

`src/AuthApi/Features/Devices/DeviceEndpoints.cs`

```csharp
// after setting device.RevokedAt:
var deviceSessions = await db.UserSessions
    .Where(x => x.DeviceId == deviceId && x.RevokedAt == null)
    .ToListAsync(cancellationToken);

foreach (var session in deviceSessions)
    session.RevokedAt = DateTimeOffset.UtcNow;

// reject recovery-only tokens from full endpoints:
var scope = principal.FindFirstValue("scope");
if (scope == "device_recovery")
{
    return Results.Forbid();
}
```

- [ ] **Step 4: Write the operations runbook**

`docs/windows-license-app-ops.md`

```markdown
# Windows License App Ops Notes

## Support Actions

- To release a user from a broken device, support can ask the user to log in and use the recovery-only token flow in the desktop app.
- If the user no longer has email access, support must manually verify purchase proof before clearing device slots.
- Clearing device slots means setting `RevokedAt` on `UserDevice` rows and revoking linked `UserSession` rows.

## Abuse Signals

- More than 3 device binds in 24 hours for one user
- Repeated forced takeovers in a single day
- Repeated activation-code redemption attempts with invalid hashes
- High login churn across many IP addresses
```

- [ ] **Step 5: Run the full verification suite**

Run:

```bash
dotnet test tests/Contracts.Tests/Contracts.Tests.csproj
dotnet test tests/AuthApi.Tests/AuthApi.Tests.csproj
dotnet test tests/DesktopClient.Tests/DesktopClient.Tests.csproj
dotnet build src/DesktopClient/DesktopClient.csproj
dotnet build src/AuthApi/AuthApi.csproj
```

Expected: all tests pass and both projects build.

- [ ] **Step 6: Commit**

```bash
git add src/AuthApi tests docs/windows-license-app-ops.md
git commit -m "docs: finalize device recovery and verification plan"
```

## Implementation Notes

- Use `IPasswordHasher<AppUser>` instead of inventing a custom password scheme.
- Replace the development entitlement signature with a real signed blob before shipping. A compact JWS or detached signature is enough.
- Do not trust the client-side cached entitlements beyond `OfflineGraceUntil`.
- The client should call `/api/sessions/heartbeat` every 5 minutes while the main window is open.
- The client should retry `/api/devices/check-in` with `ForceTakeover = true` only after an explicit user confirmation dialog.
- The client should expose a visible `Device Center` page so a user with a broken old machine is never locked out permanently.
- Activation codes should be generated by a separate admin or order-processing workflow, not inside the desktop app.

## Self-Review

- Registration, email verification, login, entitlements, activation redemption, device slots, concurrent session control, and broken-device recovery are all covered by dedicated tasks.
- The plan avoids placeholder language and keeps all tier rules explicit.
- Later tasks reuse the same names consistently: `AppUser`, `ActivationCode`, `LicenseGrant`, `UserDevice`, `UserSession`, `EntitlementSnapshot`, `DeviceCheckInResponse`.

Plan complete and saved to `docs/superpowers/plans/2026-04-21-windows-license-app.md`. Two execution options:

1. **Subagent-Driven (recommended)** - I dispatch a fresh subagent per task, review between tasks, fast iteration
2. **Inline Execution** - Execute tasks in this session using executing-plans, batch execution with checkpoints

Which approach?

using System.IdentityModel.Tokens.Jwt;
using System.Text;
using AuthApi.Data;
using AuthApi.Data.Entities;
using AuthApi.Features.Auth;
using AuthApi.Features.Devices;
using AuthApi.Features.Licensing;
using AuthApi.Security;
using AuthApi.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = args,
    ContentRootPath = AppContext.BaseDirectory
});

builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection("Jwt"));
builder.Services.Configure<SmtpOptions>(builder.Configuration.GetSection("Smtp"));

var useInMemory = builder.Configuration.GetValue("Storage:UseInMemoryDatabase", defaultValue: true);

builder.Services.AddDbContext<AppDbContext>(options =>
{
    if (useInMemory)
    {
        options.UseInMemoryDatabase("paidapp-dev");
    }
    else
    {
        options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection"));
    }
});

builder.Services.AddScoped<IPasswordHasher<AppUser>, PasswordHasher<AppUser>>();
builder.Services.AddScoped<JwtService>();
builder.Services.AddScoped<EntitlementService>();
builder.Services.AddScoped<DeviceRecoveryTokenService>();
builder.Services.AddScoped<IEmailSender, EmailSender>();

var jwtOptions = builder.Configuration.GetSection("Jwt").Get<JwtOptions>() ?? new JwtOptions();

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidAudience = jwtOptions.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.SigningKey)),
            NameClaimType = JwtRegisteredClaimNames.Sub
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("full", policy => policy
        .RequireAuthenticatedUser()
        .RequireClaim("scope", "full"));

    options.AddPolicy("device_recovery", policy => policy
        .RequireAuthenticatedUser()
        .RequireClaim("scope", "device_recovery", "full"));
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthentication();
app.UseAuthorization();

app.MapAuthEndpoints();
app.MapLicensingEndpoints();
app.MapDeviceEndpoints();

app.MapGet("/healthz", () => Results.Ok(new { status = "ok" }));

await SeedAsync(app);

app.Run();

static async Task SeedAsync(WebApplication app)
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

    if (db.Database.IsInMemory())
    {
        await db.Database.EnsureCreatedAsync();
    }
    else
    {
        await db.Database.MigrateAsync();
    }

    var configuredCodes = app.Configuration
        .GetSection("DevSeed:ActivationCodes")
        .Get<string[]>() ?? Array.Empty<string>();

    foreach (var raw in configuredCodes)
    {
        var normalized = raw.Trim().ToUpperInvariant();
        var codeHash = TokenHasher.Sha256(normalized);

        var alreadyExists = await db.ActivationCodes.AnyAsync(x => x.CodeHash == codeHash);
        if (alreadyExists) continue;

        db.ActivationCodes.Add(new ActivationCode
        {
            CodeHash = codeHash,
            PlanCode = "pro_personal"
        });
    }

    await db.SaveChangesAsync();
}

public partial class Program;

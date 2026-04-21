using AuthApi.Data;
using AuthApi.Data.Entities;
using AuthApi.Security;
using AuthApi.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace AuthApi.Tests.Infrastructure;

public sealed class TestApiFactory : WebApplicationFactory<Program>
{
    private readonly string _databaseName = $"paidapp-tests-{Guid.NewGuid():N}";

    public FakeEmailSender Emails { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        builder.ConfigureServices(services =>
        {
            services.RemoveAll(typeof(DbContextOptions<AppDbContext>));
            services.AddDbContext<AppDbContext>(options =>
                options.UseInMemoryDatabase(_databaseName));

            services.RemoveAll(typeof(IEmailSender));
            services.AddSingleton<IEmailSender>(Emails);
        });
    }

    public async Task<string> SeedProActivationCodeAsync(string planCode = "pro_personal")
    {
        var code = $"TEST-UNIQ-{Guid.NewGuid():N}".ToUpperInvariant();
        var hash = TokenHasher.Sha256(code);

        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        db.ActivationCodes.Add(new ActivationCode
        {
            CodeHash = hash,
            PlanCode = planCode
        });

        await db.SaveChangesAsync();
        return code;
    }
}

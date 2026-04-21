using System.IO;
using System.Net.Http;
using System.Windows;
using DesktopClient.Services;
using DesktopClient.ViewModels;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace DesktopClient;

public partial class App : Application
{
    public static IHost? AppHost { get; private set; }

    public App()
    {
        var builder = Host.CreateApplicationBuilder();

        builder.Configuration.SetBasePath(AppContext.BaseDirectory);
        builder.Configuration.AddJsonFile("appsettings.json", optional: true, reloadOnChange: true);

        builder.Services.Configure<ApiOptions>(builder.Configuration.GetSection("Api"));

        builder.Services.AddSingleton<SessionState>();
        builder.Services.AddSingleton<TokenStore>();
        builder.Services.AddSingleton<EntitlementCache>();
        builder.Services.AddSingleton<InstallationIdProvider>();
        builder.Services.AddSingleton<FeatureGateService>();

        builder.Services.AddHttpClient<AuthApiClient>((sp, client) =>
        {
            var options = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<ApiOptions>>().Value;
            client.BaseAddress = new Uri(options.BaseUrl);
        });

        builder.Services.AddSingleton<AuthViewModel>();
        builder.Services.AddSingleton<DashboardViewModel>();
        builder.Services.AddSingleton<DeviceCenterViewModel>();
        builder.Services.AddSingleton<MainWindowViewModel>();

        builder.Services.AddSingleton<MainWindow>();

        AppHost = builder.Build();
    }

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        if (AppHost is null)
            return;

        await AppHost.StartAsync();

        var mainWindow = AppHost.Services.GetRequiredService<MainWindow>();
        mainWindow.DataContext = AppHost.Services.GetRequiredService<MainWindowViewModel>();
        mainWindow.Show();
    }

    protected override async void OnExit(ExitEventArgs e)
    {
        if (AppHost is not null)
        {
            await AppHost.StopAsync();
            AppHost.Dispose();
        }

        base.OnExit(e);
    }
}

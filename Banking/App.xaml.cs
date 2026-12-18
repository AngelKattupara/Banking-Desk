using System.Windows;
using Banking.Core.Repositories;
using Banking.Core.Services;
using Banking.Presentation.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace Banking;

public partial class App : Application
{
    private ServiceProvider? _services;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var services = new ServiceCollection();
        ConfigureServices(services);
        _services = services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateOnBuild = true,
            ValidateScopes = true
        });
        MainWindow = _services.GetRequiredService<MainWindow>();
        MainWindow.Show();
    }

    // Composition root: dependencies are registered once and supplied by the container.
    public static void ConfigureServices(IServiceCollection services)
    {
        services.AddSingleton<ICustomerRepository, InMemoryCustomerRepository>();
        services.AddSingleton<IAccountRepository, InMemoryAccountRepository>();
        services.AddSingleton<IBankingService, BankingService>();
        services.AddSingleton<BankingViewModel>();
        services.AddTransient<MainWindow>();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _services?.Dispose();
        base.OnExit(e);
    }
}

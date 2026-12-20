using System;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using UPlatformAcademy.Desktop.Data;
using UPlatformAcademy.Desktop.Helpers;
using UPlatformAcademy.Desktop.Services;
using UPlatformAcademy.Desktop.ViewModels;
using UPlatformAcademy.Desktop.Views;

namespace UPlatformAcademy.Desktop;

public partial class App : Application
{
    public static IServiceProvider Services { get; private set; } = null!;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        var services = new ServiceCollection();

        services.AddDbContext<AppDbContext>(options =>
            options.UseSqlite($"Data Source={AppPaths.GetDatabasePath()}"));
        services.AddSingleton<SessionService>();
        services.AddScoped<AuthService>();
        services.AddScoped<CurriculumService>();
        services.AddScoped<QuizService>();
        services.AddScoped<StatsService>();
        services.AddSingleton<GeminiSettingsService>();
        services.AddScoped<GeminiAssistantService>();
        services.AddScoped<ContentImportExportService>();

        Services = services.BuildServiceProvider();

        using (var scope = Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            AppDbContext.InitializeDatabaseAsync(dbContext).GetAwaiter().GetResult();
        }

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new MainWindow
            {
                DataContext = new MainViewModel(),
            };
        }

        base.OnFrameworkInitializationCompleted();
    }
}
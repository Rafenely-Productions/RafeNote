using Microsoft.Extensions.Logging;
using RafeNote.App.Services;
using RafeNote.Core.Services;
using RafeNote.Infrastructure;
using Rafenely.UI.Foundation;
using Rafenely.UI.Foundation.Abstractions;
using Rafenely.UI.Foundation.Configuration;

namespace RafeNote.App;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
            });

        builder.Services.AddMauiBlazorWebView();

        builder.Services.AddSingleton<IPreferencesStore, MauiPreferencesStore>();

        builder.Services.AddRafenelyUI(options =>
        {
            options
                .WithAppTitle("RafeNote")
                .WithDefaultTheme(RafenelyUIOptions.DarkTheme)
                .AddNavItem("Capturar", "/", icon: "✦", order: 1, exactMatch: true)
                .AddNavItem("Rescate", "/review", icon: "↻", order: 2)
                .AddNavItem("Bóveda", "/vault", icon: "◫", order: 3)
                .AddNavItem("Ajustes", "/settings", icon: "⚙", order: 4);
        });

        var databasePath = Path.Combine(FileSystem.AppDataDirectory, "rafenote.db");
        builder.Services.AddRafeNoteInfrastructure(databasePath);
        builder.Services.AddScoped<ISparkService, SparkService>();

#if DEBUG
        builder.Services.AddBlazorWebViewDeveloperTools();
        builder.Logging.AddDebug();
#endif

        var app = builder.Build();
        Task.Run(() => app.Services.EnsureDatabaseCreatedAsync()).GetAwaiter().GetResult();

        return app;
    }
}

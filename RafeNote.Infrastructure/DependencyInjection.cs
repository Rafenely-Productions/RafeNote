using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using RafeNote.Core.Interfaces;
using RafeNote.Infrastructure.Data;
using RafeNote.Infrastructure.Repositories;
using RafeNote.Infrastructure.Services;

namespace RafeNote.Infrastructure;

/// <summary>
/// Dependency injection extensions for registering RafeNote infrastructure services.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Registers <see cref="RafeNoteDbContext"/> with SQLite, <see cref="ISparkRepository"/>,
    /// and <see cref="ISparkEnricher"/>.
    /// </summary>
    /// <param name="services">The service collection to configure.</param>
    /// <param name="databasePath">The file path (or <c>:memory:</c>) for the SQLite database.</param>
    /// <returns>The configured <see cref="IServiceCollection"/>.</returns>
    public static IServiceCollection AddRafeNoteInfrastructure(
        this IServiceCollection services,
        string databasePath)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrWhiteSpace(databasePath);

        services.AddDbContext<RafeNoteDbContext>(options =>
            options.UseSqlite($"Data Source={databasePath}"));

        services.AddScoped<ISparkRepository, SparkRepository>();
        services.AddScoped<ISparkEnricher, LocalSparkEnricher>();

        return services;
    }

    /// <summary>
    /// Ensures the SQLite database and schema exist for the configured <see cref="RafeNoteDbContext"/>.
    /// </summary>
    /// <param name="serviceProvider">The application service provider.</param>
    /// <param name="cancellationToken">Token to observe for cancellation.</param>
    public static async Task EnsureDatabaseCreatedAsync(
        this IServiceProvider serviceProvider,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(serviceProvider);

        using var scope = serviceProvider.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<RafeNoteDbContext>();
        await dbContext.Database.EnsureCreatedAsync(cancellationToken);
    }
}

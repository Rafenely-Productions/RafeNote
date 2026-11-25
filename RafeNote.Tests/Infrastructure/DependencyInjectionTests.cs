using Microsoft.Extensions.DependencyInjection;
using RafeNote.Core.Interfaces;
using RafeNote.Infrastructure;
using RafeNote.Infrastructure.Data;
using RafeNote.Infrastructure.Repositories;
using RafeNote.Infrastructure.Services;

namespace RafeNote.Tests.Infrastructure;

public sealed class DependencyInjectionTests
{
    [Fact]
    public async Task AddRafeNoteInfrastructure_ShouldRegisterServicesAndCreateDatabase()
    {
        var tempDbPath = Path.Combine(Path.GetTempPath(), $"rafenote-test-{Guid.NewGuid():N}.db");

        try
        {
            var services = new ServiceCollection();
            services.AddRafeNoteInfrastructure(tempDbPath);

            await using var provider = services.BuildServiceProvider();
            await provider.EnsureDatabaseCreatedAsync();

            using var scope = provider.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<RafeNoteDbContext>();
            var repository = scope.ServiceProvider.GetRequiredService<ISparkRepository>();
            var enricher = scope.ServiceProvider.GetRequiredService<ISparkEnricher>();

            Assert.NotNull(dbContext);
            Assert.IsType<SparkRepository>(repository);
            Assert.IsType<LocalSparkEnricher>(enricher);
            Assert.True(File.Exists(tempDbPath));
        }
        finally
        {
            if (File.Exists(tempDbPath))
            {
                File.Delete(tempDbPath);
            }
        }
    }
}

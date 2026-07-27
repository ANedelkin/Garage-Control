using Microsoft.EntityFrameworkCore;
using GarageControl.Infrastructure.Data;
using GarageControl.Infrastructure.Data.Seeding;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace GarageControl.Extensions
{
    public static class MigrationExtensions
    {
        public static async Task SeedDatabaseAsync(this IServiceProvider services)
        {
            using var scope = services.CreateScope();
            var serviceProvider = scope.ServiceProvider;
            var logger = serviceProvider.GetRequiredService<ILogger<Program>>();

            try
            {
                var context = serviceProvider.GetRequiredService<GarageControlDbContext>();
                await context.Database.MigrateAsync();
                await DbSeeder.SeedAsync(serviceProvider);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Database initialization failed during startup.");
                throw;
            }
        }
    }
}

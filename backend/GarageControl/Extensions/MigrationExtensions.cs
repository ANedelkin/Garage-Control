using Microsoft.EntityFrameworkCore;
using GarageControl.Infrastructure.Data;
using GarageControl.Infrastructure.Data.Seeding;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace GarageControl.Extensions
{
    public static class MigrationExtensions
    {
        public static async Task<bool> SeedDatabaseAsync(this IServiceProvider services, int maxAttempts = 5, TimeSpan? retryDelay = null)
        {
            using var scope = services.CreateScope();
            var serviceProvider = scope.ServiceProvider;
            var logger = serviceProvider.GetRequiredService<ILogger<Program>>();
            var delay = retryDelay ?? TimeSpan.FromSeconds(5);

            for (var attempt = 1; attempt <= maxAttempts; attempt++)
            {
                try
                {
                    var context = serviceProvider.GetRequiredService<GarageControlDbContext>();
                    await context.Database.MigrateAsync();
                    await DbSeeder.SeedAsync(serviceProvider);
                    logger.LogInformation("Database initialization completed successfully.");
                    return true;
                }
                catch (Exception ex)
                {
                    if (attempt < maxAttempts)
                    {
                        logger.LogWarning(ex,
                            "Database initialization attempt {Attempt}/{MaxAttempts} failed. Retrying in {DelaySeconds} seconds.",
                            attempt,
                            maxAttempts,
                            delay.TotalSeconds);
                        await Task.Delay(delay);
                        continue;
                    }

                    logger.LogError(ex, "Database initialization failed during startup after {Attempt}/{MaxAttempts} attempts.", attempt, maxAttempts);
                    return false;
                }
            }

            return false;
        }
    }
}

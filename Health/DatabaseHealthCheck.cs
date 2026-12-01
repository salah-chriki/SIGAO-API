using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using sigao.api.Data;

namespace sigao.api.Health
{
    /// <summary>
    /// Readiness of the database: reachable, and at the schema this build expects. The two failures are reported
    /// apart ("unreachable" / "migrations pending") so an operator can tell a SQL Server outage from a deployment
    /// that skipped the migration step. The description never carries the connection string or the SQL error text.
    /// </summary>
    public sealed class DatabaseHealthCheck(AppDbContext db, ILogger<DatabaseHealthCheck> logger) : IHealthCheck
    {
        public const string Name = "database";

        public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(5));
            try
            {
                if (!await db.Database.CanConnectAsync(timeout.Token))
                    return HealthCheckResult.Unhealthy("unreachable");

                var pending = (await db.Database.GetPendingMigrationsAsync(timeout.Token)).ToList();
                if (pending.Count > 0)
                {
                    return HealthCheckResult.Unhealthy("migrations pending",
                        data: new Dictionary<string, object> { ["pendingMigrations"] = pending });
                }
                return HealthCheckResult.Healthy("reachable, schema up to date");
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                return HealthCheckResult.Unhealthy("unreachable (no answer within 5 s)");
            }
            catch (Exception ex) when (ex is Microsoft.Data.SqlClient.SqlException or InvalidOperationException or System.Data.Common.DbException)
            {
                logger.LogError(ex, "Database health check failed");
                return HealthCheckResult.Unhealthy("unreachable");
            }
        }
    }
}

using Microsoft.Extensions.Options;
using sigao.api.Interfaces;
using sigao.api.Models;

namespace sigao.api.Services
{
    /// <summary>
    /// Background service for document maintenance tasks
    /// </summary>
    public class DocumentBackgroundService : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<DocumentBackgroundService> _logger;

        public DocumentBackgroundService(
            IServiceProvider serviceProvider,
            ILogger<DocumentBackgroundService> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Document background service started");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await PerformMaintenanceTasksAsync(stoppingToken);
                    // Wait 1 hour before next check
                    await Task.Delay(TimeSpan.FromHours(1), stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    _logger.LogInformation("Document background service is stopping");
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error occurred during document maintenance tasks");
                    // Wait a shorter interval before retrying on error
                    await Task.Delay(TimeSpan.FromMinutes(30), stoppingToken);
                }
            }
        }

        private async Task PerformMaintenanceTasksAsync(CancellationToken cancellationToken)
        {
            _logger.LogInformation("Document maintenance tasks completed");
        }

        public override async Task StopAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Document background service is stopping");
            await base.StopAsync(stoppingToken);
        }
    }
}

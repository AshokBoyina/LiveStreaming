namespace LivestreamingApp.Server.Services;

public class CleanupService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<CleanupService> _logger;

    public CleanupService(IServiceProvider serviceProvider, ILogger<CleanupService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _serviceProvider.CreateScope();
                
                var dashService = scope.ServiceProvider.GetRequiredService<DashStreamingService>();
                var joinLaterService = scope.ServiceProvider.GetRequiredService<JoinLaterService>();

                // Clean up old streams and join requests
                await dashService.CleanupOldStreamsAsync();
                await joinLaterService.CleanupOldRequestsAsync();

                _logger.LogInformation("Cleanup completed successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during cleanup");
            }

            // Run cleanup every hour
            await Task.Delay(TimeSpan.FromHours(1), stoppingToken);
        }
    }
}

using Medicines.Interfaces;

namespace Medicines
{
    public class ReminderWorker : BackgroundService
    {
        private static readonly TimeSpan Interval = TimeSpan.FromSeconds(30);

        private readonly ILogger<ReminderWorker> _logger;
        private readonly IServiceScopeFactory _scopeFactory;

        public ReminderWorker(ILogger<ReminderWorker> logger, IServiceScopeFactory scopeFactory)
        {
            _logger = logger;
            _scopeFactory = scopeFactory;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            using var timer = new PeriodicTimer(Interval);

            do
            {
                try
                {
                    // A scope per cycle: the DbContext can't be shared with the bot handlers
                    using var scope = _scopeFactory.CreateScope();

                    var reminderService = scope.ServiceProvider.GetRequiredService<IReminderService>();

                    await reminderService.SendDueRemindersAsync(stoppingToken);
                    await reminderService.SendStockAlertsAsync(stoppingToken);
                }
                catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
                {
                    _logger.LogError(ex, "An error occurred while sending the reminders");
                }
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
    }
}

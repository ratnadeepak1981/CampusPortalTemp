using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using CampusServicesPortal.Services.Interfaces;

namespace CampusServicesPortal.Services.Implementations
{
    public class BookingExpiryWorker : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<BookingExpiryWorker> _logger;

        public BookingExpiryWorker(IServiceScopeFactory scopeFactory, ILogger<BookingExpiryWorker> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Native Background Service initialized.");

            // Rule #12: Sweeper daemon loops explicitly every 60 seconds
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using (var scope = _scopeFactory.CreateScope())
                    {
                        // 1. Process Lab Reservation Expirations
                        var labService = scope.ServiceProvider.GetRequiredService<ILabService>();
                        await labService.ProcessExpiredHoldsAsync();

                        // 2. Process Event Registration Expirations
                        var eventService = scope.ServiceProvider.GetRequiredService<IEventService>();
                        await eventService.ProcessExpiredHoldsAsync();
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error executing background sweep.");
                }

                await Task.Delay(TimeSpan.FromSeconds(60), stoppingToken);
            }
        }
    }
}

using Medicines.Context;
using Medicines.Extensions;
using Microsoft.EntityFrameworkCore;

namespace Medicines
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = Host.CreateApplicationBuilder(args);
            builder.Services.AddHostedService<Worker>();
            builder.Services.AddHostedService<ReminderWorker>();
            builder.Services.ConfigureTelegramBotServiceOptions(builder.Configuration);
            builder.Services.ConvigureTelegramBotService();
            builder.Services.ConfigureRepositories();
            builder.Services.ConvigureMedicinesService();
            builder.Services.ConfigureUserService();
            builder.Services.ConfigureSqlContext(builder.Configuration);
            builder.Services.ConfigureCommandExtractionService();
            builder.Services.ConfigureReminderService();

            var host = builder.Build();

            using (var scope = host.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<RepositoryContext>();
                db.Database.Migrate();
            }

            host.Run();
        }
    }
}
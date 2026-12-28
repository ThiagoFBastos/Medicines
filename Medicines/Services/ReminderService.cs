using Medicines.Enums;
using Medicines.Interfaces;
using Medicines.Models;
using Medicines.Utils;
using Telegram.Bot.Exceptions;

namespace Medicines.Services
{
    public class ReminderService : IReminderService
    {
        public static readonly TimeSpan Tolerance = TimeSpan.FromMinutes(15);

        /// <summary>Below this number of pills the user is alerted.</summary>
        public const int LowStockThreshold = 5;

        public static readonly TimeSpan StockAlertInterval = TimeSpan.FromHours(2);

        // Local time in Medicine.TimeZone: there are no stock alerts at night
        private static readonly TimeOnly StockAlertsStart = new(8, 0);
        private static readonly TimeOnly StockAlertsEnd = new(22, 0);

        private const int Forbidden = 403;

        private readonly IRepositoryManager _repositoryManager;
        private readonly IReminderSender _sender;
        private readonly ILogger<ReminderService> _logger;
        private readonly TimeProvider _timeProvider;

        public ReminderService(IRepositoryManager repositoryManager, IReminderSender sender, ILogger<ReminderService> logger, TimeProvider? timeProvider = null)
        {
            _repositoryManager = repositoryManager;
            _sender = sender;
            _logger = logger;
            _timeProvider = timeProvider ?? TimeProvider.System;
        }

        public async Task<Result<int, EMedicinesStatusCode>> SendDueRemindersAsync(CancellationToken cancellationToken)
        {
            var now = _timeProvider.GetUtcNow();
            IEnumerable<Medicine> medicines;

            try
            {
                var localNow = TimeZoneInfo.ConvertTime(now, Medicine.TimeZone).DateTime;

                medicines = await _repositoryManager.MedicineRepository.GetMedicinesScheduledBetweenAsync(
                    TimeOnly.FromDateTime(localNow - Tolerance), TimeOnly.FromDateTime(localNow));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving the medicines to remind");
                return Result<int, EMedicinesStatusCode>.Failure(EMedicinesStatusCode.MEDICINE_LIST_ERROR);
            }

            int sent = 0;

            foreach (var medicine in medicines)
            {
                foreach (var schedule in medicine.Schedules)
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    if (schedule.GetDueDose(now, Tolerance) is null)
                        continue;

                    try
                    {
                        if (await RemindAsync(medicine, schedule, now, cancellationToken))
                            sent++;
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, $"An error occurred while reminding the medicine {medicine.Name} at {schedule.Time:HH:mm} for user {medicine.UserId}");
                    }
                }
            }

            return Result<int, EMedicinesStatusCode>.Success(sent);
        }

        public async Task<Result<int, EMedicinesStatusCode>> SendStockAlertsAsync(CancellationToken cancellationToken)
        {
            var now = _timeProvider.GetUtcNow();
            var localTime = TimeOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, Medicine.TimeZone).DateTime);

            if (!localTime.IsBetween(StockAlertsStart, StockAlertsEnd))
                return Result<int, EMedicinesStatusCode>.Success(0);

            IEnumerable<Medicine> medicines;

            try
            {
                medicines = await _repositoryManager.MedicineRepository.GetMedicinesNotStockAlertedSinceAsync(now - StockAlertInterval);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving the medicines to check the stock");
                return Result<int, EMedicinesStatusCode>.Failure(EMedicinesStatusCode.MEDICINE_LIST_ERROR);
            }

            int sent = 0;

            foreach (var medicine in medicines)
            {
                cancellationToken.ThrowIfCancellationRequested();

                int pills = medicine.RemainingPills(now);

                if (pills >= LowStockThreshold)
                    continue;

                try
                {
                    if (await AlertStockAsync(medicine, pills, now, cancellationToken))
                        sent++;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"An error occurred while alerting the stock of the medicine {medicine.Name} for user {medicine.UserId}");
                }
            }

            return Result<int, EMedicinesStatusCode>.Success(sent);
        }

        private async Task<bool> RemindAsync(Medicine medicine, MedicineSchedule schedule, DateTimeOffset now, CancellationToken cancellationToken)
        {
            var username = await GetUsernameAsync(medicine.UserId);
            var text = $"{username}, está na hora de tomar o remédio {medicine.Name} ({schedule.Time:HH:mm})";
            var previous = schedule.RemindedUntil;

            bool sent = await SendOnceAsync(medicine.UserId, text, silent: false,
                save: () => SaveRemindedUntilAsync(schedule, now),
                undo: () => SaveRemindedUntilAsync(schedule, previous),
                cancellationToken);

            if (sent)
                _logger.LogInformation($"The user {medicine.UserId} was reminded of the medicine {medicine.Name} at {schedule.Time:HH:mm}");

            return sent;
        }

        private async Task<bool> AlertStockAsync(Medicine medicine, int pills, DateTimeOffset now, CancellationToken cancellationToken)
        {
            var username = await GetUsernameAsync(medicine.UserId);
            var text = CreateStockText(username, medicine.Name, pills);

            // Less urgent than a dose: only the time of taking the medicine should make a sound
            bool sent = await SendOnceAsync(medicine.UserId, text, silent: true,
                save: () => _repositoryManager.MedicineRepository.SetStockAlertedAtAsync(medicine.Id, now),
                undo: () => _repositoryManager.MedicineRepository.SetStockAlertedAtAsync(medicine.Id, medicine.StockAlertedAt),
                cancellationToken);

            if (sent)
                _logger.LogInformation($"The user {medicine.UserId} was alerted that the medicine {medicine.Name} has {pills} pills left");

            return sent;
        }

        /// <summary>Returns false if the user blocked the bot. Any other error is undone and rethrown, so the next cycle can try again.</summary>
        private async Task<bool> SendOnceAsync(long userId, string text, bool silent, Func<Task> save, Func<Task> undo, CancellationToken cancellationToken)
        {
            // Saved before sending: if it failed afterwards, the same message would be sent on every cycle
            await save();

            try
            {
                await _sender.SendAsync(userId, text, silent, cancellationToken);
            }
            catch (ApiRequestException ex) when (ex.ErrorCode == Forbidden)
            {
                _logger.LogWarning($"The user {userId} can't receive messages from the bot: {ex.Message}");
                return false;
            }
            catch
            {
                await undo();
                throw;
            }

            return true;
        }

        private async Task<string> GetUsernameAsync(long userId)
            => (await _repositoryManager.UserRepository.GetUserByUserIdAsync(userId))?.Username ?? "Usuário";

        private async Task SaveRemindedUntilAsync(MedicineSchedule schedule, DateTimeOffset remindedUntil)
        {
            schedule.RemindedUntil = remindedUntil;
            _repositoryManager.MedicineScheduleRepository.UpdateSchedule(schedule);
            await _repositoryManager.SaveAsync();
        }

        private static string CreateStockText(string username, string medicine, int pills)
        {
            var status = pills switch
            {
                0 => $"o remédio {medicine} acabou",
                1 => $"resta apenas 1 comprimido do remédio {medicine}",
                _ => $"restam apenas {pills} comprimidos do remédio {medicine}"
            };

            return $"{username}, {status}. Use /pills para adicionar mais.";
        }
    }
}

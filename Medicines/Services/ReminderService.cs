using Medicines.Enums;
using Medicines.Interfaces;
using Medicines.Models;
using Medicines.Utils;
using Telegram.Bot.Exceptions;

namespace Medicines.Services
{
    public class ReminderService : IReminderService
    {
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
                    TimeOnly.FromDateTime(localNow - MedicineSchedule.ReminderWindow), TimeOnly.FromDateTime(localNow));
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

                    if (schedule.GetDueDose(now) is not { } dose)
                        continue;

                    try
                    {
                        if (await RemindAsync(medicine, schedule, dose, now,cancellationToken))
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

        public async Task<Result<bool, EMedicinesStatusCode>> StopReminderAsync(StopReminderData data, long userId)
        {
            try
            {
                await _repositoryManager.MedicineScheduleRepository.StopRemindersAsync(data.ScheduleId, userId, MedicineSchedule.GetReminderEnd(data.Dose));

                _logger.LogInformation($"The user {userId} stopped the reminders of the schedule {data.ScheduleId} for the dose of {data.Dose:u}");

                return Result<bool, EMedicinesStatusCode>.Success(true);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"An error occurred while stopping the reminders of the schedule {data.ScheduleId} for user {userId}");
                return Result<bool, EMedicinesStatusCode>.Failure(EMedicinesStatusCode.MEDICINE_UPDATE_ERROR);
            }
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

        private async Task<bool> RemindAsync(Medicine medicine, MedicineSchedule schedule, DateTimeOffset dose, DateTimeOffset now, CancellationToken cancellationToken)
        {
            var schedules = _repositoryManager.MedicineScheduleRepository;
            var username = await GetUsernameAsync(medicine.UserId);
            var text = $"{username}, está na hora de tomar o remédio {medicine.Name} ({schedule.Time:HH:mm})";

            // Fails if the user stopped the reminder or removed the time after the medicines were loaded
            if (!await schedules.TryChangeRemindedUntilAsync(schedule.Id, schedule.RemindedUntil, now))
                return false;

            bool sent = await SendOrUndoAsync(medicine.UserId, text, silent: false, new StopReminderData(schedule.Id, dose),
                undo: () => schedules.TryChangeRemindedUntilAsync(schedule.Id, now, schedule.RemindedUntil),
                cancellationToken);

            if (sent)
                _logger.LogInformation($"The user {medicine.UserId} was reminded of the medicine {medicine.Name} at {schedule.Time:HH:mm}");

            return sent;
        }

        private async Task<bool> AlertStockAsync(Medicine medicine, int pills, DateTimeOffset now, CancellationToken cancellationToken)
        {
            var username = await GetUsernameAsync(medicine.UserId);
            var text = CreateStockText(username, medicine.Name, pills);

            await _repositoryManager.MedicineRepository.SetStockAlertedAtAsync(medicine.Id, now);

            // Less urgent than a dose: only the time of taking the medicine should make a sound
            bool sent = await SendOrUndoAsync(medicine.UserId, text, silent: true, stopButton: null,
                undo: () => _repositoryManager.MedicineRepository.SetStockAlertedAtAsync(medicine.Id, medicine.StockAlertedAt),
                cancellationToken);

            if (sent)
                _logger.LogInformation($"The user {medicine.UserId} was alerted that the medicine {medicine.Name} has {pills} pills left");

            return sent;
        }

        /// <summary>
        /// The message must be saved as sent before calling this: if saving failed afterwards, it would be sent again on every cycle.
        /// Returns false if the user blocked the bot. Any other error is undone and rethrown, so the next cycle can try again.
        /// </summary>
        private async Task<bool> SendOrUndoAsync(long userId, string text, bool silent, StopReminderData? stopButton, Func<Task> undo, CancellationToken cancellationToken)
        {
            try
            {
                await _sender.SendAsync(userId, text, silent, stopButton, cancellationToken);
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

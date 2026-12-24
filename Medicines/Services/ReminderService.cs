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

                    if (schedule.GetDueDose(now, Tolerance) is not { } dose)
                        continue;

                    try
                    {
                        if (await RemindAsync(medicine, schedule, dose, now, cancellationToken))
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

        private async Task<bool> RemindAsync(Medicine medicine, MedicineSchedule schedule, DateTimeOffset dose, DateTimeOffset now, CancellationToken cancellationToken)
        {
            var user = await _repositoryManager.UserRepository.GetUserByUserIdAsync(medicine.UserId);
            var text = CreateText(user?.Username ?? "Usuário", medicine, schedule, dose);
            var previous = schedule.RemindedUntil;

            // Saved before sending: if it failed afterwards, the same message would be sent on every cycle
            await SaveRemindedUntilAsync(schedule, now);

            try
            {
                await _sender.SendAsync(medicine.UserId, text, cancellationToken);
            }
            catch (ApiRequestException ex) when (ex.ErrorCode == Forbidden)
            {
                _logger.LogWarning($"The user {medicine.UserId} can't receive messages from the bot: {ex.Message}");
                return false;
            }
            catch
            {
                // Lets the next cycle try again while the dose is within the tolerance
                await SaveRemindedUntilAsync(schedule, previous);
                throw;
            }

            _logger.LogInformation($"The user {medicine.UserId} was reminded of the medicine {medicine.Name} at {schedule.Time:HH:mm}");

            return true;
        }

        private async Task SaveRemindedUntilAsync(MedicineSchedule schedule, DateTimeOffset remindedUntil)
        {
            schedule.RemindedUntil = remindedUntil;
            _repositoryManager.MedicineScheduleRepository.UpdateSchedule(schedule);
            await _repositoryManager.SaveAsync();
        }

        private static string CreateText(string username, Medicine medicine, MedicineSchedule schedule, DateTimeOffset dose)
        {
            var text = $"{username}, está na hora de tomar o remédio {medicine.Name} ({schedule.Time:HH:mm})";

            // RemainingPills already discounts a dose at its time, so look right before it
            bool isOutOfPills = medicine.RemainingPills(dose.AddTicks(-1)) == 0;

            return isOutOfPills
                ? $"{text}\nAtenção: não há comprimidos registrados. Use /pills para adicionar mais."
                : text;
        }
    }
}

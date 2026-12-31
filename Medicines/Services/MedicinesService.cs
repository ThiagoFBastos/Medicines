using Medicines.Enums;
using Medicines.Interfaces;
using Medicines.Models;
using Medicines.Utils;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Telegram.Bot.Types;

namespace Medicines.Services
{
    public class MedicinesService : IMedicinesService
    {
        /// <summary>Maximum number of pills that can be informed in a single command.</summary>
        public const int MaxPillsPerOperation = 1000;

        /// <summary>Maximum number of similar names suggested when a medicine isn't found.</summary>
        public const int MaxSuggestions = 5;

        private readonly IRepositoryManager _repositoryManager;
        private readonly ILogger<MedicinesService> _logger;
        private readonly TimeProvider _timeProvider;

        public MedicinesService(IRepositoryManager repositoryManager, ILogger<MedicinesService> logger, TimeProvider? timeProvider = null)
        {
            _repositoryManager = repositoryManager;
            _logger = logger;
            _timeProvider = timeProvider ?? TimeProvider.System;
        }

        /// <summary>Copy meant for display: pills left at <paramref name="now"/> and ordered schedules.</summary>
        private static Medicine ToCurrentState(Medicine medicine, DateTimeOffset now) => new Medicine
        {
            Id = medicine.Id,
            Name = medicine.Name,
            PillsQuantity = medicine.RemainingPills(now),
            PillsCountedAt = now,
            UserId = medicine.UserId,
            Schedules = medicine.Schedules.OrderBy(s => s.Time).ToList(),
            RegisteredDate = TimeZoneInfo.ConvertTime(medicine.RegisteredDate, Medicine.TimeZone)
        };

        public async Task<Result<bool, EMedicinesStatusCode>> AddMedicineAsync(string name, int pillsQuantity, TimeOnly time, long userId)
        {
            try
            {
                if (pillsQuantity < 0)
                {
                    _logger.LogInformation($"The number of pills informed for medicine {name} for user {userId} is negative");
                    return Result<bool, EMedicinesStatusCode>.Failure(EMedicinesStatusCode.PILLS_NEGATIVE);
                }

                if (pillsQuantity > MaxPillsPerOperation)
                {
                    _logger.LogInformation($"The number of pills informed for medicine {name} for user {userId} exceeds the limit of {MaxPillsPerOperation} per operation");
                    return Result<bool, EMedicinesStatusCode>.Failure(EMedicinesStatusCode.PILLS_PER_OPERATION_EXCEEDED);
                }

                var result = await GetMedicineByNameAsync(name, userId);

                if (result.Value is not null)
                {
                    _logger.LogInformation($"The medicine {name} for user {userId} already exists");
                    return Result<bool, EMedicinesStatusCode>.Failure(EMedicinesStatusCode.MEDICINE_ALREADY_EXISTS);
                }

                var now = _timeProvider.GetUtcNow();

                var medicine = new Medicine
                {
                    Name = name,
                    PillsQuantity = pillsQuantity,
                    UserId = userId,
                    RegisteredDate = now,
                    PillsCountedAt = now,
                    Schedules = [MedicineSchedule.Create(time, now)]
                };

                if(!medicine.IsValid())
                {
                    _logger.LogInformation($"The medicine {name} for user {userId} isn't valid");
                    return Result<bool, EMedicinesStatusCode>.Failure(EMedicinesStatusCode.MEDICINE_DATA_INVALID);
                }

                _repositoryManager.MedicineRepository.AddMedicine(medicine);
                await _repositoryManager.SaveAsync();

                _logger.LogInformation($"The medicine {name} for user {userId} was added with {pillsQuantity} pills and {time:HH:mm} schedule time");

                return Result<bool, EMedicinesStatusCode>.Success(true);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"An error occurred while adding the medicine {name} for user {userId}");
                return Result<bool, EMedicinesStatusCode>.Failure(EMedicinesStatusCode.MEDICINE_ADD_ERROR);
            }
        }

        public async Task<Result<bool, EMedicinesStatusCode>> AddMedicinePillsAsync(string name, int pillsQuantity, long userId)
        {
            try
            {
                if (pillsQuantity is < -MaxPillsPerOperation or > MaxPillsPerOperation)
                {
                    _logger.LogInformation($"The number of pills informed for medicine {name} for user {userId} exceeds the limit of {MaxPillsPerOperation} per operation");
                    return Result<bool, EMedicinesStatusCode>.Failure(EMedicinesStatusCode.PILLS_PER_OPERATION_EXCEEDED);
                }

                var medicine = await _repositoryManager.MedicineRepository.GetMedicineByNameAsync(name, userId);

                if (medicine is null)
                {
                    _logger.LogInformation($"The medicine {name} for user {userId} wasn't found");
                    return Result<bool, EMedicinesStatusCode>.Failure(EMedicinesStatusCode.MEDICINE_NOT_FOUND);
                }

                var now = _timeProvider.GetUtcNow();
                long total = (long)medicine.RemainingPills(now) + pillsQuantity;

                if (total < 0)
                {
                    _logger.LogInformation($"The number of pills for medicine {name} for user {userId} would be less than zero");
                    return Result<bool, EMedicinesStatusCode>.Failure(EMedicinesStatusCode.PILLS_BELOW_ZERO);
                }

                if (total > int.MaxValue)
                {
                    _logger.LogInformation($"The number of pills for medicine {name} for user {userId} would exceed the maximum of {int.MaxValue}");
                    return Result<bool, EMedicinesStatusCode>.Failure(EMedicinesStatusCode.PILLS_LIMIT_EXCEEDED);
                }

                medicine.SettlePills(now);
                medicine.PillsQuantity = (int)total;

                if(!medicine.IsValid())
                {
                    _logger.LogInformation($"The medicine {name} for user {userId} isn't valid");
                    return Result<bool, EMedicinesStatusCode>.Failure(EMedicinesStatusCode.MEDICINE_DATA_INVALID);
                }

                _repositoryManager.MedicineRepository.UpdateMedicine(medicine);
                await _repositoryManager.SaveAsync();

                _logger.LogInformation($"The number of pills for medicine {name} for user {userId} was updated to {medicine.PillsQuantity}");

                return Result<bool, EMedicinesStatusCode>.Success(true);
            }
            catch(Exception ex)
            {
                _logger.LogError(ex, $"An error occurred while updating the number of pills of the medicine {name} for user {userId}");
                return Result<bool, EMedicinesStatusCode>.Failure(EMedicinesStatusCode.MEDICINE_UPDATE_ERROR);
            }
        }

        public async Task<Result<bool, EMedicinesStatusCode>> DeleteMedicineAsync(string name, long userId)
        {
            try
            {
                var medicine = await _repositoryManager.MedicineRepository.GetMedicineByNameAsync(name, userId);

                if (medicine is null)
                {
                    _logger.LogInformation($"The medicine {name} for user {userId} wasn't found");
                    return Result<bool, EMedicinesStatusCode>.Failure(EMedicinesStatusCode.MEDICINE_NOT_FOUND);
                }

                _repositoryManager.MedicineRepository.DeleteMedicine(medicine);
                await _repositoryManager.SaveAsync();

                _logger.LogInformation($"The medicine {name} for user {userId} was deleted");

                return Result<bool, EMedicinesStatusCode>.Success(true);
            }
            catch(Exception ex)
            {
                _logger.LogError(ex, $"An error occurred while deleting the medicine {name} for user {userId}");
                return Result<bool, EMedicinesStatusCode>.Failure(EMedicinesStatusCode.MEDICINE_DELETE_ERROR);
            }
        }

        public async Task<Result<IEnumerable<Medicine>, EMedicinesStatusCode>> GetAllMedicinesAsync(long userId)
        {
            try
            {
                var now = _timeProvider.GetUtcNow();

                var medicines = await _repositoryManager.MedicineRepository
                        .GetAllMedicinesAsync(userId);

                return Result<IEnumerable<Medicine>, EMedicinesStatusCode>.Success(medicines.Select(med => ToCurrentState(med, now)).ToList());
            }
            catch(Exception ex)
            {
                _logger.LogError(ex, $"An error occurred while retrieving the medicines for user {userId}");
                return Result<IEnumerable<Medicine>, EMedicinesStatusCode>.Failure(EMedicinesStatusCode.MEDICINE_LIST_ERROR);
            }
        }

        public async Task<Result<Medicine?, EMedicinesStatusCode>> GetMedicineByIdAsync(Guid id)
        {
            try
            {
                var medicine = await _repositoryManager.MedicineRepository.GetMedicineByIdAsync(id);

                return Result<Medicine?, EMedicinesStatusCode>.Success(medicine is null ? null : ToCurrentState(medicine, _timeProvider.GetUtcNow()));
            }
            catch(Exception ex)
            {
                _logger.LogError(ex, $"An error occurred while retrieving the medicine with id {id}");
                return Result<Medicine?, EMedicinesStatusCode>.Failure(EMedicinesStatusCode.MEDICINE_GET_ERROR);
            }
        }

        public async Task<Result<Medicine?, EMedicinesStatusCode>> GetMedicineByNameAsync(string name, long userId)
        {
            try
            {
                var medicine = await _repositoryManager.MedicineRepository.GetMedicineByNameAsync(name, userId);

                return Result<Medicine?, EMedicinesStatusCode>.Success(medicine is null ? null : ToCurrentState(medicine, _timeProvider.GetUtcNow()));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"An error occurred while retrieving the medicine {name} for user {userId}");
                return Result<Medicine?, EMedicinesStatusCode>.Failure(EMedicinesStatusCode.MEDICINE_GET_ERROR);
            }
        }

        public async Task<Result<IEnumerable<string>, EMedicinesStatusCode>> GetSimilarMedicineNamesAsync(string name, long userId)
        {
            try
            {
                var medicines = await _repositoryManager.MedicineRepository.GetAllMedicinesAsync(userId);

                var names = medicines
                    .Select(med => med.Name)
                    .OrderBy(medicineName => EditDistance.Calculate(name, medicineName))
                    .ThenBy(medicineName => medicineName, StringComparer.OrdinalIgnoreCase)
                    .Take(MaxSuggestions)
                    .ToList();

                return Result<IEnumerable<string>, EMedicinesStatusCode>.Success(names);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"An error occurred while retrieving the medicines similar to {name} for user {userId}");
                return Result<IEnumerable<string>, EMedicinesStatusCode>.Failure(EMedicinesStatusCode.MEDICINE_LIST_ERROR);
            }
        }

        public async Task<Result<bool, EMedicinesStatusCode>> UpdateMedicineAsync(string name, int pillsQuantity, long userId)
        {
            try
            {
                if (pillsQuantity < 0)
                {
                    _logger.LogInformation($"The number of pills informed for medicine {name} for user {userId} is negative");
                    return Result<bool, EMedicinesStatusCode>.Failure(EMedicinesStatusCode.PILLS_NEGATIVE);
                }

                if (pillsQuantity > MaxPillsPerOperation)
                {
                    _logger.LogInformation($"The number of pills informed for medicine {name} for user {userId} exceeds the limit of {MaxPillsPerOperation} per operation");
                    return Result<bool, EMedicinesStatusCode>.Failure(EMedicinesStatusCode.PILLS_PER_OPERATION_EXCEEDED);
                }

                var medicine = await _repositoryManager.MedicineRepository.GetMedicineByNameAsync(name, userId);

                if (medicine is null)
                {
                    _logger.LogInformation($"The medicine {name} for user {userId} wasn't found");
                    return Result<bool, EMedicinesStatusCode>.Failure(EMedicinesStatusCode.MEDICINE_NOT_FOUND);
                }

                medicine.PillsQuantity = pillsQuantity;
                medicine.PillsCountedAt = _timeProvider.GetUtcNow();

                if (!medicine.IsValid())
                {
                    _logger.LogInformation($"The medicine {name} for user {userId} isn't valid");
                    return Result<bool, EMedicinesStatusCode>.Failure(EMedicinesStatusCode.MEDICINE_DATA_INVALID);
                }

                _repositoryManager.MedicineRepository.UpdateMedicine(medicine);
                await _repositoryManager.SaveAsync();

                _logger.LogInformation($"The medicine {name} for user {userId} was updated to {pillsQuantity} pills");

                return Result<bool, EMedicinesStatusCode>.Success(true);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"An error occurred while updating the medicine {name} for user {userId}");
                return Result<bool, EMedicinesStatusCode>.Failure(EMedicinesStatusCode.MEDICINE_UPDATE_ERROR);
            }
        }

        public async Task<Result<bool, EMedicinesStatusCode>> AddMedicineTimeAsync(string name, TimeOnly time, long userId)
        {
            try
            {
                var medicine = await _repositoryManager.MedicineRepository.GetMedicineByNameAsync(name, userId);

                if (medicine is null)
                {
                    _logger.LogInformation($"The medicine {name} for user {userId} wasn't found");
                    return Result<bool, EMedicinesStatusCode>.Failure(EMedicinesStatusCode.MEDICINE_NOT_FOUND);
                }

                if (medicine.Schedules.Any(s => s.Time == time))
                {
                    _logger.LogInformation($"The medicine {name} for user {userId} already has the time {time:HH:mm}");
                    return Result<bool, EMedicinesStatusCode>.Failure(EMedicinesStatusCode.SCHEDULE_ALREADY_EXISTS);
                }

                var now = _timeProvider.GetUtcNow();

                medicine.SettlePills(now);

                var schedule = MedicineSchedule.Create(time, now);
                schedule.MedicineId = medicine.Id;

                // UpdateMedicine attaches the loaded schedules, so it must run before adding or deleting one
                _repositoryManager.MedicineRepository.UpdateMedicine(medicine);
                _repositoryManager.MedicineScheduleRepository.AddSchedule(schedule);
                await _repositoryManager.SaveAsync();

                _logger.LogInformation($"The time {time:HH:mm} was added to the medicine {name} for user {userId}");

                return Result<bool, EMedicinesStatusCode>.Success(true);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"An error occurred while adding a time to the medicine {name} for user {userId}");
                return Result<bool, EMedicinesStatusCode>.Failure(EMedicinesStatusCode.MEDICINE_UPDATE_ERROR);
            }
        }

        public async Task<Result<bool, EMedicinesStatusCode>> RemoveMedicineTimeAsync(string name, TimeOnly time, long userId)
        {
            try
            {
                var medicine = await _repositoryManager.MedicineRepository.GetMedicineByNameAsync(name, userId);

                if (medicine is null)
                {
                    _logger.LogInformation($"The medicine {name} for user {userId} wasn't found");
                    return Result<bool, EMedicinesStatusCode>.Failure(EMedicinesStatusCode.MEDICINE_NOT_FOUND);
                }

                var schedule = medicine.Schedules.FirstOrDefault(s => s.Time == time);

                if (schedule is null)
                {
                    _logger.LogInformation($"The medicine {name} for user {userId} doesn't have the time {time:HH:mm}");
                    return Result<bool, EMedicinesStatusCode>.Failure(EMedicinesStatusCode.SCHEDULE_NOT_FOUND);
                }

                if (medicine.Schedules.Count == 1)
                {
                    _logger.LogInformation($"The medicine {name} for user {userId} must keep at least one time");
                    return Result<bool, EMedicinesStatusCode>.Failure(EMedicinesStatusCode.SCHEDULE_LAST_ONE);
                }

                medicine.SettlePills(_timeProvider.GetUtcNow());

                // UpdateMedicine attaches the loaded schedules, so it must run before adding or deleting one
                _repositoryManager.MedicineRepository.UpdateMedicine(medicine);
                _repositoryManager.MedicineScheduleRepository.DeleteSchedule(schedule);
                await _repositoryManager.SaveAsync();

                _logger.LogInformation($"The time {time:HH:mm} was removed from the medicine {name} for user {userId}");

                return Result<bool, EMedicinesStatusCode>.Success(true);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"An error occurred while removing a time from the medicine {name} for user {userId}");
                return Result<bool, EMedicinesStatusCode>.Failure(EMedicinesStatusCode.MEDICINE_UPDATE_ERROR);
            }
        }

        public async Task<Result<bool, EMedicinesStatusCode>> UpdateMedicineScheduledTime(string name, TimeOnly? currentTime, TimeOnly newTime, long userId)
        {
            try
            {
                var medicine = await _repositoryManager.MedicineRepository.GetMedicineByNameAsync(name, userId);

                if (medicine is null)
                {
                    _logger.LogInformation($"The medicine {name} for user {userId} wasn't found");
                    return Result<bool, EMedicinesStatusCode>.Failure(EMedicinesStatusCode.MEDICINE_NOT_FOUND);
                }

                if (currentTime is null && medicine.Schedules.Count > 1)
                {
                    _logger.LogInformation($"The medicine {name} for user {userId} has more than one time and none was chosen");
                    return Result<bool, EMedicinesStatusCode>.Failure(EMedicinesStatusCode.SCHEDULE_AMBIGUOUS);
                }

                var schedule = currentTime is null
                    ? medicine.Schedules.FirstOrDefault()
                    : medicine.Schedules.FirstOrDefault(s => s.Time == currentTime);

                if (schedule is null)
                {
                    _logger.LogInformation($"The medicine {name} for user {userId} doesn't have the time {currentTime:HH:mm}");
                    return Result<bool, EMedicinesStatusCode>.Failure(EMedicinesStatusCode.SCHEDULE_NOT_FOUND);
                }

                if (medicine.Schedules.Any(s => s.Time == newTime))
                {
                    _logger.LogInformation($"The medicine {name} for user {userId} already has the time {newTime:HH:mm}");
                    return Result<bool, EMedicinesStatusCode>.Failure(EMedicinesStatusCode.SCHEDULE_ALREADY_EXISTS);
                }

                var now = _timeProvider.GetUtcNow();

                medicine.SettlePills(now);

                var newSchedule = MedicineSchedule.Create(newTime, now);
                newSchedule.MedicineId = medicine.Id;

                // UpdateMedicine attaches the loaded schedules, so it must run before adding or deleting one
                _repositoryManager.MedicineRepository.UpdateMedicine(medicine);
                _repositoryManager.MedicineScheduleRepository.DeleteSchedule(schedule);
                _repositoryManager.MedicineScheduleRepository.AddSchedule(newSchedule);
                await _repositoryManager.SaveAsync();

                _logger.LogInformation($"The time {schedule.Time:HH:mm} of the medicine {name} for user {userId} was changed to {newTime:HH:mm}");

                return Result<bool, EMedicinesStatusCode>.Success(true);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"An error occurred while changing a time of the medicine {name} for user {userId}");
                return Result<bool, EMedicinesStatusCode>.Failure(EMedicinesStatusCode.MEDICINE_UPDATE_ERROR);
            }
        }
    }
}

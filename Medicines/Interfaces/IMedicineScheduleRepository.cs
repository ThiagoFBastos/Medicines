using Medicines.Models;

namespace Medicines.Interfaces
{
    public interface IMedicineScheduleRepository: IRepositoryBase<MedicineSchedule>
    {
        void AddSchedule(MedicineSchedule schedule);
        void DeleteSchedule(MedicineSchedule schedule);

        /// <summary>Saves immediately, only if the current value is still <paramref name="expected"/>. Returns false if it changed or the schedule was deleted.</summary>
        Task<bool> TryChangeRemindedUntilAsync(Guid id, DateTimeOffset expected, DateTimeOffset value);

        /// <summary>Saves immediately. Does nothing if the schedule isn't from this user or was already reminded until later.</summary>
        Task StopRemindersAsync(Guid id, long userId, DateTimeOffset until);
    }
}

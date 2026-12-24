using Medicines.Models;

namespace Medicines.Interfaces
{
    public interface IMedicineScheduleRepository: IRepositoryBase<MedicineSchedule>
    {
        void AddSchedule(MedicineSchedule schedule);
        void UpdateSchedule(MedicineSchedule schedule);
        void DeleteSchedule(MedicineSchedule schedule);
    }
}

using Medicines.Context;
using Medicines.Interfaces;
using Medicines.Models;

namespace Medicines.Repository
{
    public class MedicineScheduleRepository: RepositoryBase<MedicineSchedule>, IMedicineScheduleRepository
    {
        public MedicineScheduleRepository(RepositoryContext context) : base(context)
        {

        }

        public void AddSchedule(MedicineSchedule schedule) => Add(schedule);

        public void UpdateSchedule(MedicineSchedule schedule) => Update(schedule);

        public void DeleteSchedule(MedicineSchedule schedule) => Delete(schedule);
    }
}

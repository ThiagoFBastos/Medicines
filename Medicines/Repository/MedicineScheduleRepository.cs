using Medicines.Context;
using Medicines.Interfaces;
using Medicines.Models;
using Microsoft.EntityFrameworkCore;

namespace Medicines.Repository
{
    public class MedicineScheduleRepository: RepositoryBase<MedicineSchedule>, IMedicineScheduleRepository
    {
        private readonly RepositoryContext _context;

        public MedicineScheduleRepository(RepositoryContext context) : base(context)
        {
            _context = context;
        }

        public void AddSchedule(MedicineSchedule schedule) => Add(schedule);

        public void DeleteSchedule(MedicineSchedule schedule) => Delete(schedule);

        public async Task<bool> TryChangeRemindedUntilAsync(Guid id, DateTimeOffset expected, DateTimeOffset value)
            => await FindByCondition(s => s.Id == id && s.RemindedUntil == expected)
                     .ExecuteUpdateAsync(set => set.SetProperty(s => s.RemindedUntil, value)) > 0;

        public Task StopRemindersAsync(Guid id, long userId, DateTimeOffset until)
            => FindByCondition(s => s.Id == id && s.RemindedUntil < until
                   && _context.Set<Medicine>().Any(med => med.Id == s.MedicineId && med.UserId == userId))
               .ExecuteUpdateAsync(set => set.SetProperty(s => s.RemindedUntil, until));
    }
}

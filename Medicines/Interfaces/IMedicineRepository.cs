using Medicines.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Medicines.Interfaces
{
    public interface IMedicineRepository: IRepositoryBase<Medicine>
    {
        void AddMedicine(Medicine medicine);
        Task<Medicine?> GetMedicineByIdAsync(Guid id);
        Task<Medicine?> GetMedicineByNameAsync(string name, long userId);
        Task<IEnumerable<Medicine>> GetAllMedicinesAsync(long userId);

        /// <summary>Medicines of every user with a time in [from, to]. The interval crosses midnight when from is after to.</summary>
        Task<IEnumerable<Medicine>> GetMedicinesScheduledBetweenAsync(TimeOnly from, TimeOnly to);

        /// <summary>Medicines of every user whose last stock alert was at or before <paramref name="since"/>, or that never had one.</summary>
        Task<IEnumerable<Medicine>> GetMedicinesNotStockAlertedSinceAsync(DateTimeOffset since);

        /// <summary>Saves immediately and changes nothing else, so it can't undo a simultaneous change made by the user.</summary>
        Task SetStockAlertedAtAsync(Guid id, DateTimeOffset? value);
        void UpdateMedicine(Medicine medicine);
        void DeleteMedicine(Medicine medicine);
    }
}

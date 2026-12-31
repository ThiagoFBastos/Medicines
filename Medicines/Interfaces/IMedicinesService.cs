using Medicines.Enums;
using Medicines.Models;
using Medicines.Utils;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Medicines.Interfaces
{
    public interface IMedicinesService
    {
        Task<Result<IEnumerable<Medicine>, EMedicinesStatusCode>> GetAllMedicinesAsync(long userId);
        Task<Result<Medicine?, EMedicinesStatusCode>> GetMedicineByIdAsync(Guid id);
        Task<Result<Medicine?, EMedicinesStatusCode>> GetMedicineByNameAsync(string name, long userId);

        /// <summary>Names of the user's medicines closest to <paramref name="name"/>, in ascending order of edit distance.</summary>
        Task<Result<IEnumerable<string>, EMedicinesStatusCode>> GetSimilarMedicineNamesAsync(string name, long userId);
        Task<Result<bool, EMedicinesStatusCode>> AddMedicineAsync(string name, int pillsQuantity, TimeOnly time, long userId);
        Task<Result<bool, EMedicinesStatusCode>> UpdateMedicineAsync(string name, int pillsQuantity, long userId);
        Task<Result<bool, EMedicinesStatusCode>> AddMedicinePillsAsync(string name, int pillsQuantity, long userId);
        Task<Result<bool, EMedicinesStatusCode>> AddMedicineTimeAsync(string name, TimeOnly time, long userId);
        Task<Result<bool, EMedicinesStatusCode>> RemoveMedicineTimeAsync(string name, TimeOnly time, long userId);
        Task<Result<bool, EMedicinesStatusCode>> UpdateMedicineScheduledTime(string name, TimeOnly? currentTime, TimeOnly newTime, long userId);
        Task<Result<bool, EMedicinesStatusCode>> DeleteMedicineAsync(string name, long userId);
    }
}

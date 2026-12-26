using Medicines.Enums;
using Medicines.Utils;

namespace Medicines.Interfaces
{
    public interface IReminderService
    {
        /// <summary>Sends one message for each dose that is due and returns how many were sent.</summary>
        Task<Result<int, EMedicinesStatusCode>> SendDueRemindersAsync(CancellationToken cancellationToken);

        /// <summary>Sends one message for each medicine that is running out or ran out of pills and returns how many were sent.</summary>
        Task<Result<int, EMedicinesStatusCode>> SendStockAlertsAsync(CancellationToken cancellationToken);
    }
}

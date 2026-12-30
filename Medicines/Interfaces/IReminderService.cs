using Medicines.Enums;
using Medicines.Utils;

namespace Medicines.Interfaces
{
    public interface IReminderService
    {
        /// <summary>Sends one message for each dose that is due or must be reminded again and returns how many were sent.</summary>
        Task<Result<int, EMedicinesStatusCode>> SendDueRemindersAsync(CancellationToken cancellationToken);

        /// <summary>Stops only the reminders: the pills are counted by the schedule, not by this. Succeeds if they had already ended.</summary>
        Task<Result<bool, EMedicinesStatusCode>> StopReminderAsync(StopReminderData data, long userId);

        /// <summary>Sends one message for each medicine that is running out or ran out of pills and returns how many were sent.</summary>
        Task<Result<int, EMedicinesStatusCode>> SendStockAlertsAsync(CancellationToken cancellationToken);
    }
}

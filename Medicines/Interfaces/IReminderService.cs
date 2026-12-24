using Medicines.Enums;
using Medicines.Utils;

namespace Medicines.Interfaces
{
    public interface IReminderService
    {
        /// <summary>Sends one message for each dose that is due and returns how many were sent.</summary>
        Task<Result<int, EMedicinesStatusCode>> SendDueRemindersAsync(CancellationToken cancellationToken);
    }
}
